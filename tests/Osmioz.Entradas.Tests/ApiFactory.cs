using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Osmioz.Entradas.Api.Dtos;

namespace Osmioz.Entradas.Tests;

/// <summary>
/// Levanta la API en memoria contra SQL Server real. La base OsmiozEntradas_Test se borra y se crea
/// con los scripts de la carpeta database en cada ejecución.
/// </summary>
public partial class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string BaseReal = "OsmiozEntradas";
    private const string BasePruebas = "OsmiozEntradas_Test";

    private static readonly SqlConnectionStringBuilder Conexion = new(
        Environment.GetEnvironmentVariable("OSMIOZ_TEST_CONNECTION")
        ?? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true")
    {
        // Fijo a propósito: las pruebas nunca deben borrar otra base.
        InitialCatalog = BasePruebas
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Entradas", Conexion.ConnectionString);
        builder.UseSetting("Jwt:Key", "clave-solo-para-pruebas-automatizadas-0123456789");
    }

    public async Task InitializeAsync()
    {
        var master = new SqlConnectionStringBuilder(Conexion.ConnectionString) { InitialCatalog = "master" };
        await using var sql = new SqlConnection(master.ConnectionString);
        await sql.OpenAsync();
        await EjecutarAsync(sql, $"""
            IF DB_ID(N'{BasePruebas}') IS NOT NULL
            BEGIN
                ALTER DATABASE {BasePruebas} SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE {BasePruebas};
            END
            """);

        var scripts = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "database"), "*.sql").Order();
        foreach (var script in scripts)
        {
            var contenido = (await File.ReadAllTextAsync(script)).Replace(BaseReal, BasePruebas);
            foreach (var lote in SeparadorGo().Split(contenido).Where(l => !string.IsNullOrWhiteSpace(l)))
                await EjecutarAsync(sql, lote);
        }
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;

    public Task<HttpClient> ComoAdminAsync() => IniciarSesionAsync("admin", "Admin123!");
    public Task<HttpClient> ComoVendedorAsync() => IniciarSesionAsync("vendedor", "Vendedor123!");
    public Task<HttpClient> ComoOtroVendedorAsync() => IniciarSesionAsync("vendedor2", "Vendedor123!");

    /// <summary>Cada prueba usa su propio evento para no depender de las demás.</summary>
    public async Task<EventoDto> CrearEventoAsync(int capacidad, decimal precio = 10m, string nombre = "Evento de prueba")
    {
        using var admin = await ComoAdminAsync();
        var respuesta = await admin.PostAsJsonAsync("/api/eventos", new
        {
            nombre,
            fechaCelebracion = DateTimeOffset.UtcNow.AddDays(30),
            precioEntrada = precio,
            capacidadTotal = capacidad
        });
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<EventoDto>())!;
    }

    private async Task<HttpClient> IniciarSesionAsync(string usuario, string password)
    {
        var cliente = CreateClient();
        var respuesta = await cliente.PostAsJsonAsync("/api/auth/login", new { usuario, password });
        respuesta.EnsureSuccessStatusCode();
        var sesion = await respuesta.Content.ReadFromJsonAsync<LoginResponse>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.Token);
        return cliente;
    }

    private static async Task EjecutarAsync(SqlConnection sql, string texto)
    {
        await using var comando = new SqlCommand(texto, sql);
        await comando.ExecuteNonQueryAsync();
    }

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex SeparadorGo();
}

[CollectionDefinition(Nombre)]
public class ColeccionApi : ICollectionFixture<ApiFactory>
{
    public const string Nombre = "Api";
}
