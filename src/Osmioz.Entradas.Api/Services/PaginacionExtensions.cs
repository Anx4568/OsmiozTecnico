using Microsoft.EntityFrameworkCore;
using Osmioz.Entradas.Api.Dtos;

namespace Osmioz.Entradas.Api.Services;

public static class PaginacionExtensions
{
    /// <summary>Cuenta y recorta en SQL Server (COUNT y OFFSET/FETCH). La consulta debe venir ya ordenada.</summary>
    public static async Task<PaginaDto<T>> PaginarAsync<T>(this IQueryable<T> consulta, PaginacionQuery pagina, CancellationToken ct)
    {
        var total = await consulta.CountAsync(ct);
        var elementos = await consulta
            .Skip((pagina.Pagina - 1) * pagina.TamanoPagina)
            .Take(pagina.TamanoPagina)
            .ToListAsync(ct);

        return new PaginaDto<T>(elementos, pagina.Pagina, pagina.TamanoPagina, total);
    }
}
