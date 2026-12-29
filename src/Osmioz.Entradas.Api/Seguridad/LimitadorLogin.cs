using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Osmioz.Entradas.Api.Seguridad;

public class LimiteLoginOptions
{
    public const string Seccion = "LimiteLogin";

    [Range(1, 100)]
    public int MaxIntentos { get; init; } = 5;

    [Range(1, 1440)]
    public int MinutosBloqueo { get; init; } = 5;
}

/// <summary>
/// Cuenta los intentos de login por usuario. No se cuenta por IP porque la Web llama a la API desde el servidor:
/// todos los vendedores comparten su dirección y uno solo podría bloquear a los demás.
/// </summary>
public class LimitadorLogin(IMemoryCache cache, IOptions<LimiteLoginOptions> opciones, TimeProvider reloj)
{
    private readonly Lock _candado = new();

    /// <summary>
    /// Anota un intento antes de comprobar la contraseña, para que varios a la vez no se salten el límite.
    /// Devuelve cuánto falta para poder probar de nuevo, o null si el intento está permitido.
    /// </summary>
    public TimeSpan? Anotar(string clave)
    {
        var ahora = reloj.GetUtcNow();
        lock (_candado)
        {
            if (!cache.TryGetValue(Entrada(clave), out Intentos? intentos) || intentos!.Vence <= ahora)
            {
                var duracion = TimeSpan.FromMinutes(opciones.Value.MinutosBloqueo);
                intentos = new Intentos(ahora + duracion);
                cache.Set(Entrada(clave), intentos, duracion);
            }

            if (intentos.Total >= opciones.Value.MaxIntentos)
                return intentos.Vence - ahora;

            intentos.Total++;
            return null;
        }
    }

    /// <summary>Un login correcto deja la cuenta a cero.</summary>
    public void Reiniciar(string clave) => cache.Remove(Entrada(clave));

    private static string Entrada(string clave) => $"login:{clave}";

    private sealed class Intentos(DateTimeOffset vence)
    {
        public DateTimeOffset Vence { get; } = vence;
        public int Total { get; set; }
    }
}
