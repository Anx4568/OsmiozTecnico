using System.ComponentModel.DataAnnotations;

namespace Osmioz.Entradas.Api.Dtos;

public record EventoDto(
    int Id,
    string Nombre,
    DateTime FechaCelebracion,
    decimal PrecioEntrada,
    int CapacidadTotal,
    int EntradasVendidas,
    int EntradasDisponibles,
    bool Activo,
    bool Finalizado);

public record GuardarEventoRequest
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150, ErrorMessage = "El nombre admite hasta 150 caracteres.")]
    public string Nombre { get; init; } = "";

    /// <summary>Fecha con zona horaria, por ejemplo 2030-05-20T20:00:00-05:00.</summary>
    [Required(ErrorMessage = "La fecha es obligatoria.")]
    public DateTimeOffset? FechaCelebracion { get; init; }

    [Required(ErrorMessage = "El precio es obligatorio.")]
    [Range(0, 99_999_999, ErrorMessage = "El precio no puede ser negativo.")]
    public decimal? PrecioEntrada { get; init; }

    [Required(ErrorMessage = "La capacidad es obligatoria.")]
    [Range(1, 1_000_000, ErrorMessage = "La capacidad debe estar entre 1 y 1 000 000.")]
    public int? CapacidadTotal { get; init; }
}

public record CambiarEstadoEventoRequest
{
    [Required(ErrorMessage = "Indica si el evento queda activo.")]
    public bool? Activo { get; init; }
}

public record FiltroEventosQuery : PaginacionQuery
{
    /// <summary>Texto contenido en el nombre.</summary>
    [StringLength(150)]
    public string? Nombre { get; init; }

    /// <summary>Eventos que se celebran en este instante o después.</summary>
    public DateTimeOffset? Desde { get; init; }

    /// <summary>Eventos que se celebran antes de este instante.</summary>
    public DateTimeOffset? Hasta { get; init; }
}
