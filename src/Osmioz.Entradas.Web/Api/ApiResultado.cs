using System.Diagnostics.CodeAnalysis;
using System.Net;

namespace Osmioz.Entradas.Web.Api;

/// <summary>Resultado de una llamada: o trae valor, o trae un mensaje listo para mostrar.</summary>
/// <param name="Status">Null si la API no llegó a responder.</param>
public record ApiResultado<T>(T? Valor, string? Error, HttpStatusCode? Status)
{
    [MemberNotNullWhen(true, nameof(Valor))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool Ok => Error is null;

    public bool SinRespuesta => !Ok && Status is null;
}

/// <summary>La API rechazó el token (vencido o no válido): hay que volver a iniciar sesión.</summary>
public class SesionExpiradaException : Exception;
