using System.Globalization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Osmioz.Entradas.Api.Errors;

/// <summary>Único punto donde las excepciones se registran y se traducen a una respuesta HTTP.</summary>
public class ManejadorErrores(IProblemDetailsService problemDetails, ILogger<ManejadorErrores> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        // El cliente cerró la conexión: no hay a quién responder ni es un fallo del servidor.
        if (exception is OperationCanceledException && http.RequestAborted.IsCancellationRequested)
            return true;

        ProblemDetails problema;
        if (exception is ReglaNegocioException regla)
        {
            logger.LogWarning("{Metodo} {Ruta} rechazada: {Codigo}", http.Request.Method, http.Request.Path, regla.Codigo);
            problema = new ProblemDetails { Status = regla.Status, Detail = regla.Message };
            problema.Extensions["codigo"] = regla.Codigo;
            if (regla.ReintentarEn is { } espera)
                http.Response.Headers.RetryAfter = Math.Ceiling(espera.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }
        else
        {
            logger.LogError(exception, "Error no controlado en {Metodo} {Ruta}", http.Request.Method, http.Request.Path);
            // El detalle técnico se queda en el log.
            problema = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Detail = "Ocurrió un error inesperado. Inténtalo de nuevo."
            };
        }

        http.Response.StatusCode = problema.Status!.Value;
        return await problemDetails.TryWriteAsync(new() { HttpContext = http, ProblemDetails = problema, Exception = exception });
    }
}
