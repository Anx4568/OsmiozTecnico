using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace Osmioz.Entradas.Web.Api;

/// <summary>Única puerta de la Web hacia la API.</summary>
public class EntradasApiClient(HttpClient http, ILogger<EntradasApiClient> logger)
{
    public async Task<ApiResultado<SesionDto>> IniciarSesionAsync(string usuario, string password, CancellationToken ct) =>
        await EnviarAsync<SesionDto>(HttpMethod.Post, "api/auth/login", new { usuario, password }, ct, esLogin: true);

    public Task<ApiResultado<PaginaDto<EventoDto>>> ListarEventosAsync(
        string? nombre, DateTimeOffset? desde, DateTimeOffset? hasta, int pagina, int tamano, CancellationToken ct)
    {
        var ruta = QueryHelpers.AddQueryString("api/eventos", new Dictionary<string, string?>
        {
            ["nombre"] = nombre,
            ["desde"] = desde?.ToString("O", CultureInfo.InvariantCulture),
            ["hasta"] = hasta?.ToString("O", CultureInfo.InvariantCulture),
            ["pagina"] = pagina.ToString(CultureInfo.InvariantCulture),
            ["tamanoPagina"] = tamano.ToString(CultureInfo.InvariantCulture)
        });
        return EnviarAsync<PaginaDto<EventoDto>>(HttpMethod.Get, ruta, null, ct);
    }

    public Task<ApiResultado<EventoDto>> ObtenerEventoAsync(int id, CancellationToken ct) =>
        EnviarAsync<EventoDto>(HttpMethod.Get, $"api/eventos/{id}", null, ct);

    public Task<ApiResultado<EventoDto>> CrearEventoAsync(GuardarEvento evento, CancellationToken ct) =>
        EnviarAsync<EventoDto>(HttpMethod.Post, "api/eventos", evento, ct);

    public Task<ApiResultado<EventoDto>> ActualizarEventoAsync(int id, GuardarEvento evento, CancellationToken ct) =>
        EnviarAsync<EventoDto>(HttpMethod.Put, $"api/eventos/{id}", evento, ct);

    public Task<ApiResultado<object>> CambiarEstadoEventoAsync(int id, bool activo, CancellationToken ct) =>
        EnviarAsync<object>(HttpMethod.Patch, $"api/eventos/{id}/estado", new { activo }, ct);

    /// <summary>
    /// Si la API no responde, repite la petición una vez. Es seguro porque lleva la misma clave:
    /// si la primera llegó a guardarse, la API devuelve esa venta en lugar de crear otra.
    /// </summary>
    public async Task<ApiResultado<VentaDto>> RegistrarVentaAsync(int eventoId, int cantidad, Guid clave, CancellationToken ct)
    {
        Task<ApiResultado<VentaDto>> Enviar() =>
            EnviarAsync<VentaDto>(HttpMethod.Post, "api/ventas", new { eventoId, cantidad }, ct, claveIdempotencia: clave);

        var resultado = await Enviar();
        return resultado.SinRespuesta ? await Enviar() : resultado;
    }

    public Task<ApiResultado<PaginaDto<VentaDto>>> ListarVentasAsync(int pagina, int tamano, CancellationToken ct) =>
        EnviarAsync<PaginaDto<VentaDto>>(HttpMethod.Get, $"api/ventas?pagina={pagina}&tamanoPagina={tamano}", null, ct);

    public Task<ApiResultado<VentaDto>> ObtenerVentaAsync(int id, CancellationToken ct) =>
        EnviarAsync<VentaDto>(HttpMethod.Get, $"api/ventas/{id}", null, ct);

    public Task<ApiResultado<VentaDto>> AnularVentaAsync(int id, CancellationToken ct) =>
        EnviarAsync<VentaDto>(HttpMethod.Post, $"api/ventas/{id}/anulacion", null, ct);

    private async Task<ApiResultado<T>> EnviarAsync<T>(
        HttpMethod metodo, string ruta, object? cuerpo, CancellationToken ct, bool esLogin = false, Guid? claveIdempotencia = null) where T : class
    {
        try
        {
            using var peticion = new HttpRequestMessage(metodo, ruta);
            if (cuerpo is not null)
                peticion.Content = JsonContent.Create(cuerpo);
            if (claveIdempotencia is { } clave)
                peticion.Headers.Add("Idempotency-Key", clave.ToString());

            using var respuesta = await http.SendAsync(peticion, ct);

            if (respuesta.StatusCode == HttpStatusCode.Unauthorized && !esLogin)
                throw new SesionExpiradaException();
            if (!respuesta.IsSuccessStatusCode)
                return new(null, await LeerErrorAsync(respuesta, ct), respuesta.StatusCode);
            if (respuesta.StatusCode == HttpStatusCode.NoContent)
                return new(null, null, respuesta.StatusCode);

            return new(await respuesta.Content.ReadFromJsonAsync<T>(ct), null, respuesta.StatusCode);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogError(ex, "La API no respondió a {Metodo} {Ruta}", metodo, ruta);
            return new(null, "No se pudo conectar con el servidor. Inténtalo de nuevo en unos segundos.", null);
        }
    }

    /// <summary>Extrae el mensaje de un ProblemDetails, incluidos los errores de validación por campo.</summary>
    private static async Task<string> LeerErrorAsync(HttpResponseMessage respuesta, CancellationToken ct)
    {
        const string generico = "La operación no se pudo completar.";
        if (respuesta.StatusCode == HttpStatusCode.Forbidden)
            return "Tu rol no permite realizar esta operación.";

        try
        {
            var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>(ct);
            if (problema.TryGetProperty("errors", out var errores))
                return string.Join(" ", errores.EnumerateObject().SelectMany(c => c.Value.EnumerateArray()).Select(e => e.GetString()));
            return problema.TryGetProperty("detail", out var detalle) ? detalle.GetString() ?? generico : generico;
        }
        catch (JsonException)
        {
            return generico;
        }
    }
}
