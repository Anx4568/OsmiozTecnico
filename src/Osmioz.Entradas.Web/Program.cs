using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Osmioz.Entradas.Web.Api;
using Osmioz.Entradas.Web.Infraestructura;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddRazorPages(options =>
    {
        options.Conventions.AuthorizeFolder("/");
        options.Conventions.AllowAnonymousToPage("/Login");
        options.Conventions.AllowAnonymousToPage("/Error");
        options.Conventions.AuthorizePage("/Ventas/Nueva", "Vendedor");
        options.Conventions.AuthorizePage("/Eventos/Editar", "Admin");
    })
    .AddMvcOptions(options =>
    {
        var mensajes = options.ModelBindingMessageProvider;
        mensajes.SetValueMustNotBeNullAccessor(_ => "Este campo es obligatorio.");
        mensajes.SetValueMustBeANumberAccessor(_ => "Escribe un número.");
        mensajes.SetAttemptedValueIsInvalidAccessor((valor, _) => $"El valor «{valor}» no es válido.");
    });

// La API vuelve a comprobar el rol; aquí solo se evita mostrar pantallas que no corresponden.
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Admin", p => p.RequireRole("Admin"))
    .AddPolicy("Vendedor", p => p.RequireRole("Vendedor"));

// El JWT viaja cifrado dentro de una cookie HttpOnly: el JavaScript de la página no puede leerlo.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "Osmioz.Sesion";
        options.LoginPath = "/Login";
        options.AccessDeniedPath = "/Eventos";
        options.SlidingExpiration = false; // caduca junto con el token
    });

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<TokenHandler>();
builder.Services.AddHttpClient<EntradasApiClient>(http =>
    {
        http.BaseAddress = new Uri(builder.Configuration["Api:BaseUrl"]!);
        http.Timeout = TimeSpan.FromSeconds(15);
    })
    .AddHttpMessageHandler<TokenHandler>();
builder.Services.AddSingleton<ZonaHoraria>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Error");

var cultura = CultureInfo.GetCultureInfo("es-PE");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new(cultura),
    SupportedCultures = [cultura],
    SupportedUICultures = [cultura]
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<SesionExpiradaMiddleware>();

app.MapGet("/", () => Results.LocalRedirect("/Eventos"));
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
