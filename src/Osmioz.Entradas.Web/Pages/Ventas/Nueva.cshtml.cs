using System.ComponentModel.DataAnnotations;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Osmioz.Entradas.Web.Api;
using Osmioz.Entradas.Web.Infraestructura;

namespace Osmioz.Entradas.Web.Pages.Ventas;

public class NuevaModel(EntradasApiClient api) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int EventoId { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Indica cuántas entradas quieres vender.")]
    [Range(1, int.MaxValue, ErrorMessage = "Debe ser 1 o más.")]
    public int? Cantidad { get; set; }

    /// <summary>Identifica este formulario: enviarlo dos veces no registra dos ventas.</summary>
    [BindProperty]
    public Guid Clave { get; set; }

    public EventoDto? Evento { get; private set; }
    public string? MensajeError { get; private set; }

    public Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        Cantidad = 1;
        ModelState.Clear();
        Clave = Guid.NewGuid();
        return MostrarAsync(ct);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await MostrarAsync(ct);

        var resultado = await api.RegistrarVentaAsync(EventoId, Cantidad!.Value, Clave, ct);
        if (resultado.Ok)
        {
            if (resultado.Status == HttpStatusCode.OK)
                TempData.AvisarExito("Esta venta ya estaba registrada. No se creó otra.");
            return RedirectToPage("/Ventas/Detalle", new { id = resultado.Valor.Id });
        }

        if (resultado.SinRespuesta)
        {
            // Sin respuesta no se sabe si la venta llegó a guardarse, y un formulario nuevo llevaría otra clave.
            TempData.AvisarError("No pudimos confirmar la venta. Revisa si aparece en tus ventas antes de repetirla.");
            return RedirectToPage("/Ventas/Index");
        }

        // Se vuelve a pedir el evento para mostrar el cupo real tras el rechazo.
        MensajeError = resultado.Error;
        ModelState.Remove(nameof(Clave)); // el rechazo es definitivo: el siguiente envío es otra venta
        Clave = Guid.NewGuid();
        return await MostrarAsync(ct);
    }

    private async Task<IActionResult> MostrarAsync(CancellationToken ct)
    {
        var resultado = await api.ObtenerEventoAsync(EventoId, ct);
        if (!resultado.Ok)
        {
            TempData.AvisarError(resultado.Error);
            return LocalRedirect("/Eventos");
        }

        Evento = resultado.Valor;
        return Page();
    }
}
