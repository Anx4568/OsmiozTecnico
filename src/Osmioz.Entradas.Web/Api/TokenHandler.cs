using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication;

namespace Osmioz.Entradas.Web.Api;

/// <summary>Añade a cada petición el JWT guardado en la cookie de sesión.</summary>
public class TokenHandler(IHttpContextAccessor contexto) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken ct)
    {
        if (contexto.HttpContext is { User.Identity.IsAuthenticated: true } http &&
            await http.GetTokenAsync("access_token") is { } token)
        {
            peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await base.SendAsync(peticion, ct);
    }
}
