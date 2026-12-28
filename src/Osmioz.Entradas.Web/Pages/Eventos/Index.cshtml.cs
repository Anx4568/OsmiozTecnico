using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Osmioz.Entradas.Web.Api;
using Osmioz.Entradas.Web.Infraestructura;

namespace Osmioz.Entradas.Web.Pages.Eventos;

public class IndexModel(EntradasApiClient api, ZonaHoraria zona) : PageModel
{
    private const int TamanoPagina = 6;

    [BindProperty(SupportsGet = true)]
    public string? Nombre { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? Desde { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? Hasta { get; set; }

    [BindProperty(SupportsGet = true)]
    public int Pagina { get; set; } = 1;

    public PaginaDto<EventoDto>? Eventos { get; private set; }
    public string? MensajeError { get; private set; }

    /// <summary>Filtros activos, para conservarlos al paginar o cambiar un estado.</summary>
    public Dictionary<string, string> RutaActual { get; } = [];

    public async Task OnGetAsync(CancellationToken ct)
    {
        CargarRuta();
        // "Hasta" incluye el día completo, por eso se pide hasta el inicio del siguiente.
        var resultado = await api.ListarEventosAsync(
            Nombre, InicioDelDia(Desde), InicioDelDia(Hasta?.AddDays(1)), Math.Max(1, Pagina), TamanoPagina, ct);
        Eventos = resultado.Valor;
        MensajeError = resultado.Error;
    }

    public async Task<IActionResult> OnPostEstadoAsync([FromForm] int id, [FromForm] bool activo, CancellationToken ct)
    {
        var resultado = await api.CambiarEstadoEventoAsync(id, activo, ct);
        if (resultado.Ok)
            TempData.AvisarExito(activo ? "Evento activado." : "Evento desactivado.");
        else
            TempData.AvisarError(resultado.Error);

        CargarRuta();
        return RedirectToPage(null, null, RutaActual);
    }

    private DateTimeOffset? InicioDelDia(DateOnly? dia) =>
        dia is null ? null : zona.DesdeLocal(dia.Value.ToDateTime(TimeOnly.MinValue));

    private void CargarRuta()
    {
        if (!string.IsNullOrWhiteSpace(Nombre)) RutaActual["nombre"] = Nombre;
        if (Desde is { } desde) RutaActual["desde"] = desde.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (Hasta is { } hasta) RutaActual["hasta"] = hasta.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (Pagina > 1) RutaActual["pagina"] = Pagina.ToString(CultureInfo.InvariantCulture);
    }
}
