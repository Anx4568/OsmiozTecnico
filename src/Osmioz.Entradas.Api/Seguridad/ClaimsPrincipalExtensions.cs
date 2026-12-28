using System.Globalization;
using System.Security.Claims;

namespace Osmioz.Entradas.Api.Seguridad;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id del usuario autenticado, leído del claim "sub" del token.</summary>
    public static int ObtenerUsuarioId(this ClaimsPrincipal usuario) =>
        int.Parse(usuario.FindFirstValue("sub")!, CultureInfo.InvariantCulture);
}
