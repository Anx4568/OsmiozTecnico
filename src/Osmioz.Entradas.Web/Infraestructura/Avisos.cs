using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Osmioz.Entradas.Web.Infraestructura;

/// <summary>Mensajes que sobreviven a la redirección y se muestran una sola vez (ver _Avisos.cshtml).</summary>
public static class Avisos
{
    public const string Exito = "AvisoExito";
    public const string Error = "AvisoError";

    public static void AvisarExito(this ITempDataDictionary temp, string mensaje) => temp[Exito] = mensaje;
    public static void AvisarError(this ITempDataDictionary temp, string mensaje) => temp[Error] = mensaje;
}
