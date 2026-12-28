namespace Osmioz.Entradas.Api.Entities;

public enum EstadoVenta
{
    Confirmada,
    Anulada
}

public class Venta
{
    public int Id { get; set; }
    public int EventoId { get; set; }
    public Evento Evento { get; set; } = null!;
    public int VendedorId { get; set; }
    public Usuario Vendedor { get; set; } = null!;
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal ImporteTotal { get; set; }
    public DateTime Fecha { get; set; }
    public EstadoVenta Estado { get; set; }
    public DateTime? FechaAnulacion { get; set; }
    public int? AnuladaPorId { get; set; }
}
