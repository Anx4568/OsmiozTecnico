using System.ComponentModel.DataAnnotations;

namespace Osmioz.Entradas.Api.Dtos;

public record PaginacionQuery
{
    [Range(1, 100_000, ErrorMessage = "La página debe ser 1 o mayor.")]
    public int Pagina { get; init; } = 1;

    [Range(1, 100, ErrorMessage = "El tamaño de página debe estar entre 1 y 100.")]
    public int TamanoPagina { get; init; } = 10;
}

public record PaginaDto<T>(IReadOnlyList<T> Elementos, int Pagina, int TamanoPagina, int TotalElementos)
{
    public int TotalPaginas => (int)Math.Ceiling(TotalElementos / (double)TamanoPagina);
}
