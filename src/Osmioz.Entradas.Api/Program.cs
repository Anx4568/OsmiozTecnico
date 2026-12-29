using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Osmioz.Entradas.Api.Data;
using Osmioz.Entradas.Api.Entities;
using Osmioz.Entradas.Api.Errors;
using Osmioz.Entradas.Api.Seguridad;
using Osmioz.Entradas.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorErrores>();

builder.Services.AddDbContext<EntradasDbContext>((servicios, options) =>
    options.UseSqlServer(servicios.GetRequiredService<IConfiguration>().GetConnectionString("Entradas")));

builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddMemoryCache();
builder.Services.TryAddSingleton(TimeProvider.System);
builder.Services.AddOptions<LimiteLoginOptions>()
    .BindConfiguration(LimiteLoginOptions.Seccion)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<LimitadorLogin>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<EventoService>();
builder.Services.AddScoped<VentaService>();

// La API no arranca sin una clave JWT válida: mejor fallar al inicio que en el primer login.
builder.Services.AddOptions<JwtOptions>()
    .BindConfiguration(JwtOptions.Seccion)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, opciones) =>
    {
        var jwt = opciones.Value;
        bearer.MapInboundClaims = false; // conserva los nombres "sub", "name" y "role" del token
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = "name",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddSwaggerGen(swagger =>
{
    swagger.SwaggerDoc("v1", new OpenApiInfo { Title = "Osmioz Entradas API", Version = "v1" });
    swagger.IncludeXmlComments(typeof(Program).Assembly);
    swagger.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Pega el token que devuelve POST /api/auth/login, sin escribir \"Bearer\"."
    });
    swagger.AddSecurityRequirement(documento => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", documento)] = []
    });
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(); // 401, 403 y 404 sin cuerpo también salen como ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

/// <summary>Visible para que las pruebas levanten la API con WebApplicationFactory.</summary>
public partial class Program;
