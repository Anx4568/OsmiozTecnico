using System.ComponentModel.DataAnnotations;

namespace Osmioz.Entradas.Api.Seguridad;

public class JwtOptions
{
    public const string Seccion = "Jwt";

    [Required(ErrorMessage = "Falta Jwt:Key. Configúrala con: dotnet user-secrets set \"Jwt:Key\" \"<clave>\" --project src/Osmioz.Entradas.Api")]
    [MinLength(32, ErrorMessage = "Jwt:Key debe tener al menos 32 caracteres.")]
    public string Key { get; init; } = "";

    [Required]
    public string Issuer { get; init; } = "";

    [Required]
    public string Audience { get; init; } = "";

    [Range(1, 1440)]
    public int MinutosExpiracion { get; init; } = 60;
}
