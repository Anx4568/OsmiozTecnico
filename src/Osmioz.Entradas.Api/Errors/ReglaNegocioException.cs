namespace Osmioz.Entradas.Api.Errors;

/// <summary>Una petición bien autenticada que no se puede cumplir. El manejador central la convierte en ProblemDetails.</summary>
public class ReglaNegocioException(int status, string codigo, string mensaje) : Exception(mensaje)
{
    public int Status { get; } = status;

    /// <summary>Identificador estable para que el cliente distinga el motivo sin leer el texto.</summary>
    public string Codigo { get; } = codigo;

    /// <summary>Tiempo de espera que se informa en la cabecera Retry-After.</summary>
    public TimeSpan? ReintentarEn { get; private init; }

    public static ReglaNegocioException DatoInvalido(string codigo, string mensaje) =>
        new(StatusCodes.Status400BadRequest, codigo, mensaje);

    public static ReglaNegocioException NoEncontrado(string codigo, string mensaje) =>
        new(StatusCodes.Status404NotFound, codigo, mensaje);

    public static ReglaNegocioException Conflicto(string codigo, string mensaje) =>
        new(StatusCodes.Status409Conflict, codigo, mensaje);

    public static ReglaNegocioException DemasiadosIntentos(string codigo, string mensaje, TimeSpan reintentarEn) =>
        new(StatusCodes.Status429TooManyRequests, codigo, mensaje) { ReintentarEn = reintentarEn };
}
