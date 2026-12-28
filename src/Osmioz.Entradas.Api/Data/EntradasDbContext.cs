using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Osmioz.Entradas.Api.Entities;

namespace Osmioz.Entradas.Api.Data;

/// <summary>El esquema lo crean los scripts de la carpeta database; aquí solo se mapea.</summary>
public class EntradasDbContext(DbContextOptions<EntradasDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Evento> Eventos => Set<Evento>();
    public DbSet<Venta> Ventas => Set<Venta>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<DateTime>().HaveConversion<ConversorUtc>().HaveColumnType("datetime2(0)");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(usuario =>
        {
            usuario.ToTable("Usuarios");
            usuario.Property(u => u.NombreUsuario).HasMaxLength(50);
            usuario.Property(u => u.NombreCompleto).HasMaxLength(100);
            usuario.Property(u => u.PasswordHash).HasMaxLength(200);
            usuario.Property(u => u.Rol).HasMaxLength(20).IsUnicode(false);
        });

        modelBuilder.Entity<Evento>(evento =>
        {
            evento.ToTable("Eventos");
            evento.Property(e => e.Nombre).HasMaxLength(150);
            evento.Property(e => e.PrecioEntrada).HasPrecision(10, 2);
        });

        modelBuilder.Entity<Venta>(venta =>
        {
            venta.ToTable("Ventas");
            venta.Property(v => v.PrecioUnitario).HasPrecision(10, 2);
            venta.Property(v => v.ImporteTotal).HasPrecision(18, 2);
            venta.Property(v => v.Estado).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
            venta.HasOne(v => v.Evento).WithMany(e => e.Ventas).HasForeignKey(v => v.EventoId);
            venta.HasOne(v => v.Vendedor).WithMany().HasForeignKey(v => v.VendedorId);
        });
    }

    /// <summary>SQL Server no guarda la zona: al leer se marca como UTC para que el JSON lleve la "Z".</summary>
    private sealed class ConversorUtc() : ValueConverter<DateTime, DateTime>(
        valor => valor,
        valor => DateTime.SpecifyKind(valor, DateTimeKind.Utc));
}
