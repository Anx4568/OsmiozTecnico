namespace Osmioz.Entradas.Web.Api;

// Contratos de la API vistos desde el cliente. Se declaran aquí para que la Web no dependa del proyecto de la API.

public record SesionDto(string Token, DateTime ExpiraEn, string Usuario, string NombreCompleto, string Rol);

public record PaginaDto<T>(IReadOnlyList<T> Elementos, int Pagina, int TamanoPagina, int TotalElementos, int TotalPaginas);

public record EventoDto(
    int Id,
    string Nombre,
    DateTime FechaCelebracion,
    decimal PrecioEntrada,
    int CapacidadTotal,
    int EntradasVendidas,
    int EntradasDisponibles,
    bool Activo,
    bool Finalizado)
{
    public bool SePuedeVender => Activo && !Finalizado && EntradasDisponibles > 0;

    public string Estado =>
        Finalizado ? "Finalizado" : !Activo ? "Inactivo" : EntradasDisponibles <= 0 ? "Agotado" : "Activo";

    public int PorcentajeVendido => (int)(100L * EntradasVendidas / CapacidadTotal);
}

public record VentaDto(
    int Id,
    int EventoId,
    string Evento,
    string Vendedor,
    int Cantidad,
    decimal PrecioUnitario,
    decimal ImporteTotal,
    DateTime Fecha,
    string Estado,
    DateTime? FechaAnulacion)
{
    public bool EstaAnulada => Estado == "Anulada";
    public string EntradasTexto => Cantidad == 1 ? "1 entrada" : $"{Cantidad:N0} entradas";
}

public record GuardarEvento(string Nombre, DateTimeOffset FechaCelebracion, decimal PrecioEntrada, int CapacidadTotal);
