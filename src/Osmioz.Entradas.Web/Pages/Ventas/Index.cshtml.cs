using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Osmioz.Entradas.Web.Api;
using Osmioz.Entradas.Web.Infraestructura;

namespace Osmioz.Entradas.Web.Pages.Ventas;

public class IndexModel(EntradasApiClient api) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Pagina { get; set; } = 1;

    public PaginaDto<VentaDto>? Ventas { get; private set; }
    public string? MensajeError { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        var resultado = await api.ListarVentasAsync(Math.Max(1, Pagina), tamano: 10, ct);
        Ventas = resultado.Valor;
        MensajeError = resultado.Error;
    }

    public async Task<IActionResult> OnPostAnularAsync([FromForm] int id, CancellationToken ct)
    {
        var resultado = await api.AnularVentaAsync(id, ct);
        if (resultado.Ok)
            TempData.AvisarExito($"Venta n.º {id} anulada. Cupo devuelto: {resultado.Valor.EntradasTexto} de «{resultado.Valor.Evento}».");
        else
            TempData.AvisarError(resultado.Error);

        return RedirectToPage(new { pagina = Pagina });
    }
}
