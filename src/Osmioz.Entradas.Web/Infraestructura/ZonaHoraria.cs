namespace Osmioz.Entradas.Web.Infraestructura;

/// <summary>La API trabaja en UTC; esta clase convierte desde y hacia la hora que ve el usuario.</summary>
public class ZonaHoraria(IConfiguration configuracion)
{
    private readonly TimeZoneInfo _zona = TimeZoneInfo.FindSystemTimeZoneById(configuracion["ZonaHoraria"] ?? "UTC");

    public DateTime ALocal(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc.ToUniversalTime(), _zona);

    public DateTimeOffset DesdeLocal(DateTime local)
    {
        var sinZona = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        return new DateTimeOffset(sinZona, _zona.GetUtcOffset(sinZona)).ToUniversalTime();
    }

    public string Mostrar(DateTime utc) => ALocal(utc).ToString("dd/MM/yyyy HH:mm");

    public string MostrarLarga(DateTime utc) => ALocal(utc).ToString("dddd d 'de' MMMM 'de' yyyy, HH:mm");
}
