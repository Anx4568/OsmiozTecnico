using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Osmioz.Entradas.Api.Seguridad;

namespace Osmioz.Entradas.Tests;

[Collection(ColeccionApi.Nombre)]
public class LimiteLoginTests(ApiFactory api)
{
    [Fact]
    public async Task Tras_cinco_fallos_responde_429_aunque_varie_la_escritura_del_usuario()
    {
        using var cliente = api.CreateClient();
        // Usuario sin otras pruebas de login propias: el bloqueo dura más que la ejecución.
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await EntrarAsync(cliente, "bloqueado", "mal")).StatusCode);

        var respuesta = await EntrarAsync(cliente, "BLOQUEADO ", "mal");

        Assert.Equal(HttpStatusCode.TooManyRequests, respuesta.StatusCode);
        Assert.Equal("demasiados_intentos", await respuesta.CodigoAsync());
        Assert.InRange(respuesta.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 300);
        (await api.ComoVendedorAsync()).Dispose(); // los demás usuarios siguen entrando
    }

    [Fact]
    public async Task Un_login_correcto_reinicia_la_cuenta()
    {
        using var cliente = api.CreateClient();
        for (var vuelta = 0; vuelta < 2; vuelta++)
        {
            for (var i = 0; i < 4; i++)
                Assert.Equal(HttpStatusCode.Unauthorized, (await EntrarAsync(cliente, "vendedor2", "mal")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await EntrarAsync(cliente, "vendedor2", "Vendedor123!")).StatusCode);
        }
    }

    [Fact]
    public void El_bloqueo_termina_al_pasar_el_tiempo()
    {
        var reloj = new RelojManual();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var limitador = new LimitadorLogin(cache,
            Options.Create(new LimiteLoginOptions { MaxIntentos = 2, MinutosBloqueo = 5 }), reloj);

        Assert.Null(limitador.Anotar("a"));
        Assert.Null(limitador.Anotar("a"));
        Assert.Equal(TimeSpan.FromMinutes(5), limitador.Anotar("a"));

        reloj.Ahora += TimeSpan.FromMinutes(5);
        Assert.Null(limitador.Anotar("a"));
    }

    private static Task<HttpResponseMessage> EntrarAsync(HttpClient cliente, string usuario, string password) =>
        cliente.PostAsJsonAsync("/api/auth/login", new { usuario, password });

    private sealed class RelojManual : TimeProvider
    {
        public DateTimeOffset Ahora { get; set; } = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Ahora;
    }
}
