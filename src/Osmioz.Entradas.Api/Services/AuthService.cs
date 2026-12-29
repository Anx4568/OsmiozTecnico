using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Osmioz.Entradas.Api.Data;
using Osmioz.Entradas.Api.Dtos;
using Osmioz.Entradas.Api.Entities;
using Osmioz.Entradas.Api.Errors;
using Osmioz.Entradas.Api.Seguridad;

namespace Osmioz.Entradas.Api.Services;

public class AuthService(
    EntradasDbContext db,
    IPasswordHasher<Usuario> hasher,
    IOptions<JwtOptions> opciones,
    LimitadorLogin limitador,
    ILogger<AuthService> logger)
{
    /// <summary>Devuelve null si las credenciales no son válidas, sin indicar cuál de los dos datos falló.</summary>
    public async Task<LoginResponse?> IniciarSesionAsync(LoginRequest request, CancellationToken ct)
    {
        var usuario = await db.Usuarios.AsNoTracking()
            .SingleOrDefaultAsync(u => u.NombreUsuario == request.Usuario, ct);

        // Por id si el usuario existe: SQL Server da por iguales variantes como "admin" y "ADMIN ".
        // Los que no existen también se limitan, para que la respuesta no revele cuáles son reales.
        var clave = usuario is null ? $"nombre:{request.Usuario.Trim().ToUpperInvariant()}" : $"id:{usuario.Id}";
        if (limitador.Anotar(clave) is { } espera)
        {
            var minutos = (int)Math.Ceiling(espera.TotalMinutes);
            throw ReglaNegocioException.DemasiadosIntentos("demasiados_intentos",
                $"Demasiados intentos. Prueba de nuevo en {(minutos == 1 ? "1 minuto" : $"{minutos} minutos")}.", espera);
        }

        if (usuario is null ||
            hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("Intento de inicio de sesión fallido");
            return null;
        }

        limitador.Reiniciar(clave);
        logger.LogInformation("Inicio de sesión del usuario {UsuarioId} ({Rol})", usuario.Id, usuario.Rol);
        return CrearToken(usuario);
    }

    private LoginResponse CrearToken(Usuario usuario)
    {
        var jwt = opciones.Value;
        var expira = DateTime.UtcNow.AddMinutes(jwt.MinutosExpiracion);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", usuario.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim("name", usuario.NombreCompleto),
                new Claim("role", usuario.Rol)
            ]),
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Expires = expira,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)), SecurityAlgorithms.HmacSha256)
        });

        return new LoginResponse(token, expira, usuario.NombreUsuario, usuario.NombreCompleto, usuario.Rol);
    }
}
