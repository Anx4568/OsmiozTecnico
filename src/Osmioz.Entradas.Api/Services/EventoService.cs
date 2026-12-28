using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Osmioz.Entradas.Api.Data;
using Osmioz.Entradas.Api.Dtos;
using Osmioz.Entradas.Api.Entities;
using Osmioz.Entradas.Api.Errors;

namespace Osmioz.Entradas.Api.Services;

public class EventoService(EntradasDbContext db, ILogger<EventoService> logger)
{
    // Disponibles = capacidad - entradas de ventas confirmadas. Las anuladas no suman: su cupo ya volvió.
    private static readonly Expression<Func<Evento, EventoDto>> ADto = e => new EventoDto(
        e.Id,
        e.Nombre,
        e.FechaCelebracion,
        e.PrecioEntrada,
        e.CapacidadTotal,
        e.Ventas.Where(v => v.Estado == EstadoVenta.Confirmada).Sum(v => v.Cantidad),
        e.CapacidadTotal - e.Ventas.Where(v => v.Estado == EstadoVenta.Confirmada).Sum(v => v.Cantidad),
        e.Activo,
        e.FechaCelebracion <= DateTime.UtcNow);

    public Task<PaginaDto<EventoDto>> ListarAsync(FiltroEventosQuery filtro, CancellationToken ct)
    {
        var consulta = db.Eventos.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Nombre))
        {
            var nombre = filtro.Nombre.Trim();
            consulta = consulta.Where(e => e.Nombre.Contains(nombre));
        }

        if (filtro.Desde is { } desde)
        {
            var desdeUtc = desde.UtcDateTime;
            consulta = consulta.Where(e => e.FechaCelebracion >= desdeUtc);
        }

        if (filtro.Hasta is { } hasta)
        {
            var hastaUtc = hasta.UtcDateTime;
            consulta = consulta.Where(e => e.FechaCelebracion < hastaUtc);
        }

        return consulta
            .OrderBy(e => e.FechaCelebracion).ThenBy(e => e.Id)
            .Select(ADto)
            .PaginarAsync(filtro, ct);
    }

    public async Task<EventoDto> ObtenerAsync(int id, CancellationToken ct) =>
        await db.Eventos.AsNoTracking().Where(e => e.Id == id).Select(ADto).SingleOrDefaultAsync(ct)
        ?? throw NoExiste(id);

    public async Task<EventoDto> CrearAsync(GuardarEventoRequest request, CancellationToken ct)
    {
        var evento = new Evento { Nombre = request.Nombre.Trim() };
        Aplicar(evento, request);

        db.Eventos.Add(evento);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Evento {EventoId} creado", evento.Id);
        return await ObtenerAsync(evento.Id, ct);
    }

    public async Task<EventoDto> ActualizarAsync(int id, GuardarEventoRequest request, CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);

        // Mismo bloqueo que usa el procedimiento de venta: nadie vende mientras se valida la nueva capacidad.
        var evento = await db.Eventos
            .FromSql($"SELECT * FROM dbo.Eventos WITH (UPDLOCK, ROWLOCK) WHERE Id = {id}")
            .SingleOrDefaultAsync(ct) ?? throw NoExiste(id);

        var vendidas = await db.Ventas
            .Where(v => v.EventoId == id && v.Estado == EstadoVenta.Confirmada)
            .SumAsync(v => v.Cantidad, ct);

        if (request.CapacidadTotal < vendidas)
            throw ReglaNegocioException.Conflicto("capacidad_menor_a_vendidas",
                $"Ya hay {vendidas} entradas vendidas; la capacidad no puede ser menor.");

        Aplicar(evento, request);
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        logger.LogInformation("Evento {EventoId} actualizado", id);
        return await ObtenerAsync(id, ct);
    }

    public async Task CambiarEstadoAsync(int id, bool activo, CancellationToken ct)
    {
        var filas = await db.Eventos.Where(e => e.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Activo, activo), ct);
        if (filas == 0)
            throw NoExiste(id);

        logger.LogInformation("Evento {EventoId} con activo = {Activo}", id, activo);
    }

    private static void Aplicar(Evento evento, GuardarEventoRequest request)
    {
        // La columna guarda segundos: se recorta para comparar con lo ya guardado.
        var fecha = request.FechaCelebracion!.Value.UtcDateTime;
        fecha = new DateTime(fecha.Ticks - fecha.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);

        // Un evento ya celebrado se puede corregir, pero no se puede fijar una fecha nueva en el pasado.
        if (fecha != evento.FechaCelebracion && fecha <= DateTime.UtcNow)
            throw ReglaNegocioException.DatoInvalido("fecha_pasada", "La fecha de celebración debe ser futura.");

        evento.Nombre = request.Nombre.Trim();
        evento.FechaCelebracion = fecha;
        evento.PrecioEntrada = decimal.Round(request.PrecioEntrada!.Value, 2, MidpointRounding.AwayFromZero);
        evento.CapacidadTotal = request.CapacidadTotal!.Value;
    }

    private static ReglaNegocioException NoExiste(int id) =>
        ReglaNegocioException.NoEncontrado("evento_no_existe", $"No existe el evento {id}.");
}
