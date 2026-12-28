using Microsoft.AspNetCore.Authentication;
using Osmioz.Entradas.Web.Api;

namespace Osmioz.Entradas.Web.Infraestructura;

/// <summary>Si la API rechaza el token, cierra la sesión y lleva al login con un aviso.</summary>
public class SesionExpiradaMiddleware(RequestDelegate siguiente)
{
    public async Task InvokeAsync(HttpContext http)
    {
        try
        {
            await siguiente(http);
        }
        catch (SesionExpiradaException) when (!http.Response.HasStarted)
        {
            await http.SignOutAsync();
            http.Response.Redirect("/Login?expirada=true");
        }
    }
}
