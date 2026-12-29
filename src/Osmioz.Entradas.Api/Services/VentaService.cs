using System.Data;
using System.Linq.Expressions;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Osmioz.Entradas.Api.Data;
using Osmioz.Entradas.Api.Dtos;
using Osmioz.Entradas.Api.Entities;
using Osmioz.Entradas.Api.Errors;

namespace Osmioz.Entradas.Api.Services;

public class VentaService(EntradasDbContext db, ILogger<VentaService> logger)
{
    /// <summary>Número de error de SQL Server al repetir un valor en un índice único.</summary>
    private const int IndiceUnicoDuplicado = 2601;

    private static readonly Expression<Func<Venta, VentaDto>> ADto = v => new VentaDto(
        v.Id,
        v.EventoId,
        v.Evento.Nombre,
        v.Vendedor.NombreCompleto,
        v.Cantidad,
        v.PrecioUnitario,
        v.ImporteTotal,
        v.Fecha,
        v.Estado.ToString(),
        v.FechaAnulacion);

    /// <summary>Registra la venta con el procedimiento almacenado, que bloquea el evento y controla el cupo.</summary>
    /// <returns>La venta, y si se creó ahora o ya existía con la misma clave de idempotencia.</returns>
    public async Task<(VentaDto Venta, bool Creada)> RegistrarAsync(
        RegistrarVentaRequest request, int vendedorId, Guid? claveIdempotencia, CancellationToken ct)
    {
        var parametros = new DynamicParameters();
        parametros.Add("@EventoId", request.EventoId, DbType.Int32);
        parametros.Add("@VendedorId", vendedorId, DbType.Int32);
        parametros.Add("@Cantidad", request.Cantidad, DbType.Int32);
        parametros.Add("@ClaveIdempotencia", claveIdempotencia, DbType.Guid);
        parametros.Add("@Resultado", dbType: DbType.Int32, direction: ParameterDirection.Output);
        parametros.Add("@VentaId", dbType: DbType.Int32, direction: ParameterDirection.Output);
        parametros.Add("@Disponibles", dbType: DbType.Int32, direction: ParameterDirection.Output);

        try
        {
            await db.Database.GetDbConnection().ExecuteAsync(new CommandDefinition(
                "dbo.usp_Venta_Registrar", parametros, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        }
        catch (SqlException ex) when (ex.Number == IndiceUnicoDuplicado)
        {
            // La misma clave usada a la vez en dos eventos distintos: los bloqueos no coinciden y decide el índice.
            throw ClaveReutilizada();
        }

        var resultado = (ResultadoVenta)parametros.Get<int>("@Resultado");
        if (resultado is not (ResultadoVenta.Registrada or ResultadoVenta.YaRegistrada))
            throw AExcepcion(resultado, request, parametros.Get<int?>("@Disponibles"));

        var ventaId = parametros.Get<int>("@VentaId");
        var creada = resultado == ResultadoVenta.Registrada;
        if (creada)
            logger.LogInformation("Venta {VentaId} registrada: evento {EventoId}, {Cantidad} entradas, vendedor {VendedorId}",
                ventaId, request.EventoId, request.Cantidad, vendedorId);
        else
            logger.LogInformation("Petición repetida: se devuelve la venta {VentaId} sin crear otra", ventaId);

        return (await db.Ventas.AsNoTracking().Where(v => v.Id == ventaId).Select(ADto).SingleAsync(ct), creada);
    }

    /// <summary>Si se indica <paramref name="vendedorId"/>, limita el resultado a las ventas de ese vendedor.</summary>
    public Task<PaginaDto<VentaDto>> ListarAsync(PaginacionQuery pagina, int? vendedorId, CancellationToken ct) =>
        Visibles(vendedorId)
            .OrderByDescending(v => v.Fecha).ThenByDescending(v => v.Id)
            .Select(ADto)
            .PaginarAsync(pagina, ct);

    /// <inheritdoc cref="ListarAsync"/>
    public async Task<VentaDto> ObtenerAsync(int id, int? vendedorId, CancellationToken ct) =>
        await Visibles(vendedorId).Where(v => v.Id == id).Select(ADto).SingleOrDefaultAsync(ct)
        ?? throw NoExiste(id);

    public async Task<VentaDto> AnularAsync(int id, int adminId, CancellationToken ct)
    {
        // Un solo UPDATE condicionado al estado: si dos anulaciones coinciden, solo una modifica la fila.
        var filas = await db.Ventas
            .Where(v => v.Id == id && v.Estado == EstadoVenta.Confirmada)
            .ExecuteUpdateAsync(s => s
                .SetProperty(v => v.Estado, EstadoVenta.Anulada)
                .SetProperty(v => v.FechaAnulacion, DateTime.UtcNow)
                .SetProperty(v => v.AnuladaPorId, adminId), ct);

        var venta = await ObtenerAsync(id, vendedorId: null, ct);
        if (filas == 0)
            throw ReglaNegocioException.Conflicto("venta_ya_anulada", $"La venta {id} ya estaba anulada.");

        logger.LogInformation("Venta {VentaId} anulada por {AdminId}: vuelven {Cantidad} entradas al evento {EventoId}",
            id, adminId, venta.Cantidad, venta.EventoId);
        return venta;
    }

    private IQueryable<Venta> Visibles(int? vendedorId)
    {
        var ventas = db.Ventas.AsNoTracking();
        return vendedorId is null ? ventas : ventas.Where(v => v.VendedorId == vendedorId);
    }

    private static ReglaNegocioException NoExiste(int id) =>
        ReglaNegocioException.NoEncontrado("venta_no_existe", $"No existe la venta {id}.");

    private static ReglaNegocioException ClaveReutilizada() =>
        ReglaNegocioException.Conflicto("clave_reutilizada",
            "Esta venta ya se envió con otros datos. Revisa tus ventas antes de repetirla.");

    private static Exception AExcepcion(ResultadoVenta resultado, RegistrarVentaRequest request, int? disponibles) => resultado switch
    {
        ResultadoVenta.EventoNoExiste =>
            ReglaNegocioException.NoEncontrado("evento_no_existe", $"No existe el evento {request.EventoId}."),
        ResultadoVenta.EventoInactivo =>
            ReglaNegocioException.Conflicto("evento_inactivo", "El evento está inactivo y no admite ventas."),
        ResultadoVenta.EventoFinalizado =>
            ReglaNegocioException.Conflicto("evento_finalizado", "El evento ya se celebró y no admite ventas."),
        ResultadoVenta.CupoInsuficiente when disponibles <= 0 =>
            ReglaNegocioException.Conflicto("cupo_insuficiente", "Las entradas de este evento están agotadas."),
        ResultadoVenta.CupoInsuficiente =>
            ReglaNegocioException.Conflicto("cupo_insuficiente",
                $"No hay cupo suficiente: pediste {request.Cantidad} y quedan {disponibles}."),
        ResultadoVenta.CantidadInvalida =>
            ReglaNegocioException.DatoInvalido("cantidad_invalida", "La cantidad debe ser 1 o mayor."),
        ResultadoVenta.ClaveReutilizada => ClaveReutilizada(),
        _ => new InvalidOperationException($"usp_Venta_Registrar devolvió un resultado desconocido: {resultado}.")
    };

    /// <summary>Valores de @Resultado en dbo.usp_Venta_Registrar.</summary>
    private enum ResultadoVenta
    {
        Registrada = 0,
        EventoNoExiste = 1,
        EventoInactivo = 2,
        EventoFinalizado = 3,
        CupoInsuficiente = 4,
        CantidadInvalida = 5,
        YaRegistrada = 6,
        ClaveReutilizada = 7
    }
}
