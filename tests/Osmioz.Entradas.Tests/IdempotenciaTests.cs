using System.Net;
using System.Net.Http.Json;
using Osmioz.Entradas.Api.Dtos;

namespace Osmioz.Entradas.Tests;

[Collection(ColeccionApi.Nombre)]
public class IdempotenciaTests(ApiFactory api)
{
    [Fact]
    public async Task Repetir_con_la_misma_clave_devuelve_la_venta_original_aunque_ya_no_haya_cupo()
    {
        var evento = await api.CrearEventoAsync(capacidad: 2);
        using var vendedor = await api.ComoVendedorAsync();
        var clave = Guid.NewGuid();

        var primera = await vendedor.VenderConClaveAsync(clave, evento.Id, 2);
        var repetida = await vendedor.VenderConClaveAsync(clave, evento.Id, 2);

        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);
        Assert.Equal(HttpStatusCode.OK, repetida.StatusCode);
        Assert.Equal((await primera.Content.ReadFromJsonAsync<VentaDto>())!.Id,
            (await repetida.Content.ReadFromJsonAsync<VentaDto>())!.Id);
        Assert.Equal(0, await vendedor.DisponiblesAsync(evento.Id));
    }

    [Fact]
    public async Task Envios_simultaneos_con_la_misma_clave_crean_una_sola_venta()
    {
        var evento = await api.CrearEventoAsync(capacidad: 50);
        using var vendedor = await api.ComoVendedorAsync();
        var clave = Guid.NewGuid();

        var respuestas = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(_ => vendedor.VenderConClaveAsync(clave, evento.Id, 1)));

        Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(19, respuestas.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(49, await vendedor.DisponiblesAsync(evento.Id));
    }

    [Fact]
    public async Task Misma_clave_con_otros_datos_se_rechaza()
    {
        var evento = await api.CrearEventoAsync(capacidad: 10);
        using var vendedor = await api.ComoVendedorAsync();
        var clave = Guid.NewGuid();
        await vendedor.VenderConClaveAsync(clave, evento.Id, 1);

        var respuesta = await vendedor.VenderConClaveAsync(clave, evento.Id, 3);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("clave_reutilizada", await respuesta.CodigoAsync());
        Assert.Equal(9, await vendedor.DisponiblesAsync(evento.Id));
    }

    [Fact]
    public async Task Misma_clave_a_la_vez_en_eventos_distintos_crea_una_sola_venta()
    {
        using var vendedor = await api.ComoVendedorAsync();
        var eventos = new List<EventoDto>();
        for (var i = 0; i < 6; i++)
            eventos.Add(await api.CrearEventoAsync(capacidad: 5));
        var clave = Guid.NewGuid();

        var respuestas = await Task.WhenAll(eventos.Select(e => vendedor.VenderConClaveAsync(clave, e.Id, 1)));

        Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(5, respuestas.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task La_clave_de_un_vendedor_no_afecta_a_otro()
    {
        var evento = await api.CrearEventoAsync(capacidad: 10);
        using var vendedor = await api.ComoVendedorAsync();
        using var otroVendedor = await api.ComoOtroVendedorAsync();
        var clave = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Created, (await vendedor.VenderConClaveAsync(clave, evento.Id, 1)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await otroVendedor.VenderConClaveAsync(clave, evento.Id, 1)).StatusCode);
    }
}
