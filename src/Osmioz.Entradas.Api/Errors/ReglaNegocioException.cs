namespace Osmioz.Entradas.Api.Errors;

/// <summary>Una petición bien autenticada que no se puede cumplir. El manejador central la convierte en ProblemDetails.</summary>
public class ReglaNegocioException(int status, string codigo, string mensaje) : Exception(mensaje)
{
    public int Status { get; } = status;

    /// <summary>Identificador estable para que el cliente distinga el motivo sin leer el texto.</summary>
    public string Codigo { get; } = codigo;

    public static ReglaNegocioException DatoInvalido(string codigo, string mensaje) =>
        new(StatusCodes.Status400BadRequest, codigo, mensaje);

    public static ReglaNegocioException NoEncontrado(string codigo, string mensaje) =>
        new(StatusCodes.Status404NotFound, codigo, mensaje);

    public static ReglaNegocioException Conflicto(string codigo, string mensaje) =>
        new(StatusCodes.Status409Conflict, codigo, mensaje);
}
