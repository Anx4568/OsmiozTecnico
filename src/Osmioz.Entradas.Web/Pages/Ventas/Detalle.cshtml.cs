using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Osmioz.Entradas.Web.Api;
using Osmioz.Entradas.Web.Infraestructura;

namespace Osmioz.Entradas.Web.Pages.Ventas;

/// <summary>Comprobante de la venta y cupo que queda en el evento. Es la pantalla que sigue a una venta.</summary>
public class DetalleModel(EntradasApiClient api) : PageModel
{
    public VentaDto? Venta { get; private set; }

    /// <summary>Null si no se pudo consultar: el comprobante se muestra igual, sin el cupo.</summary>
    public EventoDto? Evento { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        var venta = await api.ObtenerVentaAsync(id, ct);
        if (!venta.Ok)
        {
            TempData.AvisarError(venta.Error);
            return LocalRedirect("/Ventas");
        }

        Venta = venta.Valor;
        Evento = (await api.ObtenerEventoAsync(Venta.EventoId, ct)).Valor;
        return Page();
    }
}
