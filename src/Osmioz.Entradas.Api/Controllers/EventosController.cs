using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Osmioz.Entradas.Api.Dtos;
using Osmioz.Entradas.Api.Seguridad;
using Osmioz.Entradas.Api.Services;

namespace Osmioz.Entradas.Api.Controllers;

[ApiController]
[Route("api/eventos")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class EventosController(EventoService eventos) : ControllerBase
{
    /// <summary>Lista eventos con su cupo, filtrados por nombre y fecha y paginados en la base de datos.</summary>
    [HttpGet]
    [ProducesResponseType<PaginaDto<EventoDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<PaginaDto<EventoDto>> Listar([FromQuery] FiltroEventosQuery filtro, CancellationToken ct) =>
        eventos.ListarAsync(filtro, ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<EventoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<EventoDto> Obtener(int id, CancellationToken ct) => eventos.ObtenerAsync(id, ct);

    /// <summary>Crea un evento activo. Solo Admin.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<EventoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<EventoDto>> Crear(GuardarEventoRequest request, CancellationToken ct)
    {
        var evento = await eventos.CrearAsync(request, ct);
        return CreatedAtAction(nameof(Obtener), new { id = evento.Id }, evento);
    }

    /// <summary>Reemplaza los datos del evento. Solo Admin.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<EventoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<EventoDto> Actualizar(int id, GuardarEventoRequest request, CancellationToken ct) =>
        eventos.ActualizarAsync(id, request, ct);

    /// <summary>Activa o desactiva el evento. Solo Admin.</summary>
    [HttpPatch("{id:int}/estado")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(int id, CambiarEstadoEventoRequest request, CancellationToken ct)
    {
        await eventos.CambiarEstadoAsync(id, request.Activo!.Value, ct);
        return NoContent();
    }
}
