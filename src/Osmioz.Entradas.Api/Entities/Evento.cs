namespace Osmioz.Entradas.Api.Entities;

public class Evento
{
    public int Id { get; set; }
    public required string Nombre { get; set; }
    public DateTime FechaCelebracion { get; set; }
    public decimal PrecioEntrada { get; set; }
    public int CapacidadTotal { get; set; }
    public bool Activo { get; set; } = true;
    public ICollection<Venta> Ventas { get; } = [];
}
