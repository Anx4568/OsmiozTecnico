using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Osmioz.Entradas.Api.Dtos;
using Osmioz.Entradas.Api.Seguridad;
using Osmioz.Entradas.Api.Services;

namespace Osmioz.Entradas.Api.Controllers;

[ApiController]
[Route("api/ventas")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class VentasController(VentaService ventas) : ControllerBase
{
    /// <summary>Registra una venta a nombre del vendedor autenticado. Solo Vendedor.</summary>
    /// <param name="request">Evento y cantidad de entradas.</param>
    /// <param name="claveIdempotencia">
    /// GUID opcional. Si se repite la petición con la misma clave, devuelve la venta original con 200 y no crea otra.
    /// </param>
    /// <param name="ct"></param>
    [HttpPost]
    [Authorize(Roles = Roles.Vendedor)]
    [ProducesResponseType<VentaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<VentaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VentaDto>> Registrar(
        RegistrarVentaRequest request,
        [FromHeader(Name = "Idempotency-Key")] Guid? claveIdempotencia,
        CancellationToken ct)
    {
        var (venta, creada) = await ventas.RegistrarAsync(request, User.ObtenerUsuarioId(), claveIdempotencia, ct);
        return creada ? CreatedAtAction(nameof(Obtener), new { id = venta.Id }, venta) : venta;
    }

    /// <summary>Lista ventas: todas para Admin, solo las propias para Vendedor.</summary>
    [HttpGet]
    [ProducesResponseType<PaginaDto<VentaDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<PaginaDto<VentaDto>> Listar([FromQuery] PaginacionQuery pagina, CancellationToken ct) =>
        ventas.ListarAsync(pagina, VendedorVisible(), ct);

    /// <summary>Detalle de una venta. Para un vendedor, las ventas ajenas responden 404.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<VentaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<VentaDto> Obtener(int id, CancellationToken ct) => ventas.ObtenerAsync(id, VendedorVisible(), ct);

    /// <summary>Anula una venta y devuelve sus entradas al cupo. Solo Admin y una única vez.</summary>
    [HttpPost("{id:int}/anulacion")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<VentaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<VentaDto> Anular(int id, CancellationToken ct) => ventas.AnularAsync(id, User.ObtenerUsuarioId(), ct);

    // Solo Admin ve todo; cualquier otro rol queda limitado a lo suyo.
    private int? VendedorVisible() => User.IsInRole(Roles.Admin) ? null : User.ObtenerUsuarioId();
}
