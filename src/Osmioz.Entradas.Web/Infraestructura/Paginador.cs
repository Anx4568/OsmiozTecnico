namespace Osmioz.Entradas.Web.Infraestructura;

/// <summary>Datos del paginador (ver _Paginador.cshtml). Ruta conserva los filtros activos.</summary>
public record Paginador(int Pagina, int TotalPaginas, Dictionary<string, string> Ruta)
{
    public Dictionary<string, string> RutaDe(int pagina) => new(Ruta) { ["pagina"] = pagina.ToString() };
}
