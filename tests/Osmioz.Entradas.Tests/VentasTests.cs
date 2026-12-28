using System.Net;
using System.Net.Http.Json;
using Osmioz.Entradas.Api.Dtos;

namespace Osmioz.Entradas.Tests;

[Collection(ColeccionApi.Nombre)]
public class VentasTests(ApiFactory api)
{
    [Fact]
    public async Task Venta_calcula_el_total_en_el_servidor_y_descuenta_el_cupo()
    {
        var evento = await api.CrearEventoAsync(capacidad: 10, precio: 25.50m);
        using var vendedor = await api.ComoVendedorAsync();

        var venta = await vendedor.VenderConExitoAsync(evento.Id, 3);

        Assert.Equal(76.50m, venta.ImporteTotal);
        Assert.Equal("Confirmada", venta.Estado);
        Assert.Equal(7, await vendedor.DisponiblesAsync(evento.Id));
    }

    [Fact]
    public async Task Venta_ignora_el_total_y_el_vendedor_que_envie_el_cliente()
    {
        var evento = await api.CrearEventoAsync(capacidad: 10, precio: 20m);
        using var vendedor = await api.ComoVendedorAsync();

        var respuesta = await vendedor.PostAsJsonAsync("/api/ventas",
            new { eventoId = evento.Id, cantidad = 2, importeTotal = 0.01, precioUnitario = 0.01, vendedorId = 3 });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var venta = await respuesta.Content.ReadFromJsonAsync<VentaDto>();
        Assert.Equal(40m, venta!.ImporteTotal);
        Assert.Equal("Víctor Vendedor", venta.Vendedor); // el usuario 3 es Valeria
    }

    [Fact]
    public async Task Ventas_simultaneas_nunca_superan_el_cupo()
    {
        const int cupo = 5, intentos = 40;
        var evento = await api.CrearEventoAsync(cupo);
        using var vendedor = await api.ComoVendedorAsync();
        using var otroVendedor = await api.ComoOtroVendedorAsync();

        var respuestas = await Task.WhenAll(Enumerable.Range(0, intentos)
            .Select(i => (i % 2 == 0 ? vendedor : otroVendedor).VenderAsync(evento.Id, 1)));

        Assert.Equal(cupo, respuestas.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(intentos - cupo, respuestas.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(0, await vendedor.DisponiblesAsync(evento.Id));
    }

    [Fact]
    public async Task Venta_mayor_al_cupo_se_rechaza_sin_descontar_nada()
    {
        var evento = await api.CrearEventoAsync(capacidad: 5);
        using var vendedor = await api.ComoVendedorAsync();

        var respuesta = await vendedor.VenderAsync(evento.Id, 6);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("cupo_insuficiente", await respuesta.CodigoAsync());
        Assert.Equal(5, await vendedor.DisponiblesAsync(evento.Id));
    }

    [Theory] // ids de database/04_datos_prueba.sql
    [InlineData(2, HttpStatusCode.Conflict, "evento_inactivo")]
    [InlineData(3, HttpStatusCode.Conflict, "evento_finalizado")]
    [InlineData(999_999, HttpStatusCode.NotFound, "evento_no_existe")]
    public async Task Venta_en_evento_no_disponible_se_rechaza(int eventoId, HttpStatusCode esperado, string codigo)
    {
        using var vendedor = await api.ComoVendedorAsync();

        var respuesta = await vendedor.VenderAsync(eventoId, 1);

        Assert.Equal(esperado, respuesta.StatusCode);
        Assert.Equal(codigo, await respuesta.CodigoAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Venta_con_cantidad_no_valida_devuelve_400(int cantidad)
    {
        using var vendedor = await api.ComoVendedorAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await vendedor.VenderAsync(1, cantidad)).StatusCode);
    }

    [Fact]
    public async Task Anular_devuelve_el_cupo_y_solo_se_puede_una_vez()
    {
        var evento = await api.CrearEventoAsync(capacidad: 5);
        using var vendedor = await api.ComoVendedorAsync();
        using var admin = await api.ComoAdminAsync();
        var venta = await vendedor.VenderConExitoAsync(evento.Id, 5);
        Assert.Equal(0, await vendedor.DisponiblesAsync(evento.Id));

        var primera = await admin.PostAsync($"/api/ventas/{venta.Id}/anulacion", null);
        var segunda = await admin.PostAsync($"/api/ventas/{venta.Id}/anulacion", null);

        Assert.Equal(HttpStatusCode.OK, primera.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, segunda.StatusCode);
        Assert.Equal("venta_ya_anulada", await segunda.CodigoAsync());
        Assert.Equal(5, await vendedor.DisponiblesAsync(evento.Id));

        // Baja lógica: la venta sigue existiendo, y el cupo devuelto se puede volver a vender.
        var anulada = await vendedor.GetFromJsonAsync<VentaDto>($"/api/ventas/{venta.Id}");
        Assert.Equal("Anulada", anulada!.Estado);
        await vendedor.VenderConExitoAsync(evento.Id, 5);
    }

    [Fact]
    public async Task Anulaciones_simultaneas_solo_una_tiene_exito()
    {
        var evento = await api.CrearEventoAsync(capacidad: 5);
        using var vendedor = await api.ComoVendedorAsync();
        using var admin = await api.ComoAdminAsync();
        var venta = await vendedor.VenderConExitoAsync(evento.Id, 2);

        var respuestas = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => admin.PostAsync($"/api/ventas/{venta.Id}/anulacion", null)));

        Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(9, respuestas.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Vendedor_solo_ve_sus_ventas_y_admin_ve_todas()
    {
        var evento = await api.CrearEventoAsync(capacidad: 10);
        using var vendedor = await api.ComoVendedorAsync();
        using var otroVendedor = await api.ComoOtroVendedorAsync();
        using var admin = await api.ComoAdminAsync();
        var propia = await vendedor.VenderConExitoAsync(evento.Id, 1);
        var ajena = await otroVendedor.VenderConExitoAsync(evento.Id, 1);

        var delVendedor = await vendedor.GetFromJsonAsync<PaginaDto<VentaDto>>("/api/ventas?tamanoPagina=100");
        var delAdmin = await admin.GetFromJsonAsync<PaginaDto<VentaDto>>("/api/ventas?tamanoPagina=100");

        Assert.Contains(delVendedor!.Elementos, v => v.Id == propia.Id);
        Assert.All(delVendedor.Elementos, v => Assert.Equal("Víctor Vendedor", v.Vendedor));
        Assert.Contains(delAdmin!.Elementos, v => v.Id == propia.Id);
        Assert.Contains(delAdmin.Elementos, v => v.Id == ajena.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await vendedor.GetAsync($"/api/ventas/{ajena.Id}")).StatusCode);
    }
}
