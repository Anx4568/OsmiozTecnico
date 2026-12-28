using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Osmioz.Entradas.Web.Api;

namespace Osmioz.Entradas.Web.Pages;

public class LoginModel(EntradasApiClient api) : PageModel
{
    [BindProperty]
    public Credenciales Datos { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool Expirada { get; set; }

    public string? MensajeError { get; private set; }

    public IActionResult OnGet() => User.Identity?.IsAuthenticated == true ? LocalRedirect("/Eventos") : Page();

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        Expirada = false;
        if (!ModelState.IsValid)
            return Page();

        var resultado = await api.IniciarSesionAsync(Datos.Usuario, Datos.Password, ct);
        if (!resultado.Ok)
        {
            MensajeError = resultado.Error;
            return Page();
        }

        var sesion = resultado.Valor;
        var identidad = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, sesion.NombreCompleto), new Claim(ClaimTypes.Role, sesion.Rol)],
            CookieAuthenticationDefaults.AuthenticationScheme);
        var propiedades = new AuthenticationProperties { ExpiresUtc = sesion.ExpiraEn };
        propiedades.StoreTokens([new AuthenticationToken { Name = "access_token", Value = sesion.Token }]);

        await HttpContext.SignInAsync(new ClaimsPrincipal(identidad), propiedades);
        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : "/Eventos");
    }

    public async Task<IActionResult> OnPostSalirAsync()
    {
        await HttpContext.SignOutAsync();
        return RedirectToPage("/Login");
    }

    public class Credenciales
    {
        [Display(Name = "Usuario")]
        [Required(ErrorMessage = "Escribe tu usuario.")]
        public string Usuario { get; set; } = "";

        [Display(Name = "Contraseña")]
        [Required(ErrorMessage = "Escribe tu contraseña.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";
    }
}
