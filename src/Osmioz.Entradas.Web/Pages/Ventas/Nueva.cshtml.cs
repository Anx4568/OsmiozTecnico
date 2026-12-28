using System.ComponentModel.DataAnnotations;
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

    public EventoDto? Evento { get; private set; }
    public string? MensajeError { get; private set; }

    public Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        Cantidad = 1;
        ModelState.Clear();
        return MostrarAsync(ct);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await MostrarAsync(ct);

        var resultado = await api.RegistrarVentaAsync(EventoId, Cantidad!.Value, ct);
        if (resultado.Ok)
        {
            var venta = resultado.Valor;
            TempData.AvisarExito($"Venta n.º {venta.Id} registrada: {venta.EntradasTexto} para «{venta.Evento}». Total: {venta.ImporteTotal:C}.");
            return RedirectToPage("/Ventas/Index");
        }

        if (resultado.SinRespuesta)
        {
            // Sin respuesta no se sabe si la venta llegó a guardarse: repetirla a ciegas podría duplicarla.
            TempData.AvisarError("No pudimos confirmar la venta. Revisa si aparece en tus ventas antes de repetirla.");
            return RedirectToPage("/Ventas/Index");
        }

        // Se vuelve a pedir el evento para mostrar el cupo real tras el rechazo.
        MensajeError = resultado.Error;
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
