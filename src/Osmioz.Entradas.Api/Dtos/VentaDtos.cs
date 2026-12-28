using System.ComponentModel.DataAnnotations;

namespace Osmioz.Entradas.Api.Dtos;

/// <summary>
/// Solo evento y cantidad. El total lo calcula el servidor y el vendedor sale del token:
/// si el cliente envía esos campos, se ignoran.
/// </summary>
public record RegistrarVentaRequest
{
    [Required(ErrorMessage = "El evento es obligatorio.")]
    public int? EventoId { get; init; }

    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser 1 o mayor.")]
    public int? Cantidad { get; init; }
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
    DateTime? FechaAnulacion);
