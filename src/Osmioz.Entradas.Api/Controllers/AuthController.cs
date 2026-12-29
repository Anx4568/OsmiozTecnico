using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Osmioz.Entradas.Api.Dtos;
using Osmioz.Entradas.Api.Services;

namespace Osmioz.Entradas.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    /// <summary>Devuelve un token JWT para el usuario.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var sesion = await auth.IniciarSesionAsync(request, ct);
        return sesion is null
            ? Problem(statusCode: StatusCodes.Status401Unauthorized, detail: "Usuario o contraseña incorrectos.")
            : sesion;
    }
}
