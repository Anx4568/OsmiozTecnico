using System.Net;
using System.Net.Http.Json;

namespace Osmioz.Entradas.Tests;

[Collection(ColeccionApi.Nombre)]
public class SeguridadTests(ApiFactory api)
{
    [Theory]
    [InlineData("admin", "incorrecta")]
    [InlineData("nadie", "Admin123!")]
    public async Task Login_con_credenciales_incorrectas_devuelve_401(string usuario, string password)
    {
        using var cliente = api.CreateClient();
        var respuesta = await cliente.PostAsJsonAsync("/api/auth/login", new { usuario, password });
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Theory]
    [InlineData("/api/eventos")]
    [InlineData("/api/ventas")]
    public async Task Sin_token_devuelve_401(string ruta)
    {
        using var cliente = api.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync(ruta)).StatusCode);
    }

    [Fact]
    public async Task Admin_no_puede_vender()
    {
        using var admin = await api.ComoAdminAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.VenderAsync(1, 1)).StatusCode);
    }

    [Fact]
    public async Task Vendedor_no_puede_anular_ni_administrar_eventos()
    {
        using var vendedor = await api.ComoVendedorAsync();
        var evento = new { nombre = "X", fechaCelebracion = DateTimeOffset.UtcNow.AddDays(1), precioEntrada = 1, capacidadTotal = 1 };

        Assert.Equal(HttpStatusCode.Forbidden, (await vendedor.PostAsync("/api/ventas/1/anulacion", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await vendedor.PostAsJsonAsync("/api/eventos", evento)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await vendedor.PutAsJsonAsync("/api/eventos/1", evento)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await vendedor.PatchAsJsonAsync("/api/eventos/1/estado", new { activo = false })).StatusCode);
    }
}
