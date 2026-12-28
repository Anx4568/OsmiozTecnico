using System.ComponentModel.DataAnnotations;

namespace Osmioz.Entradas.Api.Dtos;

public record LoginRequest
{
    [Required(ErrorMessage = "El usuario es obligatorio.")]
    [StringLength(50)]
    public string Usuario { get; init; } = "";

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(128)]
    public string Password { get; init; } = "";
}

public record LoginResponse(string Token, DateTime ExpiraEn, string Usuario, string NombreCompleto, string Rol);
