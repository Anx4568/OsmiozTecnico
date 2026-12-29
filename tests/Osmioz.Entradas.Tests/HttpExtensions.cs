using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Osmioz.Entradas.Api.Dtos;

namespace Osmioz.Entradas.Tests;

public static class HttpExtensions
{
    public static Task<HttpResponseMessage> VenderAsync(this HttpClient cliente, int eventoId, int cantidad) =>
        cliente.PostAsJsonAsync("/api/ventas", new { eventoId, cantidad });

    public static async Task<HttpResponseMessage> VenderConClaveAsync(this HttpClient cliente, Guid clave, int eventoId, int cantidad)
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Post, "/api/ventas")
        {
            Content = JsonContent.Create(new { eventoId, cantidad })
        };
        peticion.Headers.Add("Idempotency-Key", clave.ToString());
        return await cliente.SendAsync(peticion);
    }

    public static async Task<VentaDto> VenderConExitoAsync(this HttpClient cliente, int eventoId, int cantidad)
    {
        var respuesta = await cliente.VenderAsync(eventoId, cantidad);
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<VentaDto>())!;
    }

    public static async Task<int> DisponiblesAsync(this HttpClient cliente, int eventoId) =>
        (await cliente.GetFromJsonAsync<EventoDto>($"/api/eventos/{eventoId}"))!.EntradasDisponibles;

    /// <summary>Lee el campo "codigo" que acompaña a los rechazos por reglas de negocio.</summary>
    public static async Task<string?> CodigoAsync(this HttpResponseMessage respuesta) =>
        (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("codigo").GetString();
}
