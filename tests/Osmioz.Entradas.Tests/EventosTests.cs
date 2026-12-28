using System.Net;
using System.Net.Http.Json;
using Osmioz.Entradas.Api.Dtos;

namespace Osmioz.Entradas.Tests;

[Collection(ColeccionApi.Nombre)]
public class EventosTests(ApiFactory api)
{
    [Fact]
    public async Task Listado_filtra_por_nombre_y_pagina()
    {
        var marca = Guid.NewGuid().ToString("N");
        for (var i = 1; i <= 3; i++)
            await api.CrearEventoAsync(capacidad: 5, nombre: $"{marca} {i}");
        using var vendedor = await api.ComoVendedorAsync();

        var pagina = await vendedor.GetFromJsonAsync<PaginaDto<EventoDto>>(
            $"/api/eventos?nombre={marca}&pagina=2&tamanoPagina=2");

        Assert.Equal(3, pagina!.TotalElementos);
        Assert.Equal(2, pagina.TotalPaginas);
        Assert.Single(pagina.Elementos);
    }

    [Fact]
    public async Task Listado_filtra_por_fecha()
    {
        using var vendedor = await api.ComoVendedorAsync();
        var ahora = Uri.EscapeDataString(DateTimeOffset.UtcNow.ToString("O"));

        var pasados = await vendedor.GetFromJsonAsync<PaginaDto<EventoDto>>($"/api/eventos?hasta={ahora}&tamanoPagina=100");
        var futuros = await vendedor.GetFromJsonAsync<PaginaDto<EventoDto>>($"/api/eventos?desde={ahora}&tamanoPagina=100");

        Assert.NotEmpty(pasados!.Elementos);
        Assert.All(pasados.Elementos, e => Assert.True(e.Finalizado));
        Assert.NotEmpty(futuros!.Elementos);
        Assert.All(futuros.Elementos, e => Assert.False(e.Finalizado));
    }

    [Fact]
    public async Task Capacidad_no_puede_bajar_de_lo_vendido()
    {
        var evento = await api.CrearEventoAsync(capacidad: 10);
        using var vendedor = await api.ComoVendedorAsync();
        using var admin = await api.ComoAdminAsync();
        await vendedor.VenderConExitoAsync(evento.Id, 4);

        var rechazada = await admin.PutAsJsonAsync($"/api/eventos/{evento.Id}", Datos(evento, capacidad: 3));
        var aceptada = await admin.PutAsJsonAsync($"/api/eventos/{evento.Id}", Datos(evento, capacidad: 4));

        Assert.Equal(HttpStatusCode.Conflict, rechazada.StatusCode);
        Assert.Equal(HttpStatusCode.OK, aceptada.StatusCode);
        Assert.Equal(0, await vendedor.DisponiblesAsync(evento.Id));
    }

    [Fact]
    public async Task Cambiar_el_precio_no_altera_ventas_anteriores()
    {
        var evento = await api.CrearEventoAsync(capacidad: 10, precio: 10m);
        using var vendedor = await api.ComoVendedorAsync();
        using var admin = await api.ComoAdminAsync();
        var venta = await vendedor.VenderConExitoAsync(evento.Id, 2);

        (await admin.PutAsJsonAsync($"/api/eventos/{evento.Id}", Datos(evento, precio: 99m))).EnsureSuccessStatusCode();

        Assert.Equal(20m, (await vendedor.GetFromJsonAsync<VentaDto>($"/api/ventas/{venta.Id}"))!.ImporteTotal);
        Assert.Equal(99m, (await vendedor.VenderConExitoAsync(evento.Id, 1)).ImporteTotal);
    }

    [Fact]
    public async Task Desactivar_un_evento_impide_venderlo()
    {
        var evento = await api.CrearEventoAsync(capacidad: 10);
        using var vendedor = await api.ComoVendedorAsync();
        using var admin = await api.ComoAdminAsync();

        var respuesta = await admin.PatchAsJsonAsync($"/api/eventos/{evento.Id}/estado", new { activo = false });

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal("evento_inactivo", await (await vendedor.VenderAsync(evento.Id, 1)).CodigoAsync());
    }

    [Fact]
    public async Task Crear_evento_con_fecha_pasada_devuelve_400()
    {
        using var admin = await api.ComoAdminAsync();
        var respuesta = await admin.PostAsJsonAsync("/api/eventos", new
        {
            nombre = "Tarde", fechaCelebracion = DateTimeOffset.UtcNow.AddDays(-1), precioEntrada = 1, capacidadTotal = 1
        });
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    private static object Datos(EventoDto evento, int? capacidad = null, decimal? precio = null) => new
    {
        nombre = evento.Nombre,
        fechaCelebracion = evento.FechaCelebracion,
        precioEntrada = precio ?? evento.PrecioEntrada,
        capacidadTotal = capacidad ?? evento.CapacidadTotal
    };
}
