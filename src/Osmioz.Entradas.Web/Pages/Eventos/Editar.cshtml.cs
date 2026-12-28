using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Osmioz.Entradas.Web.Api;
using Osmioz.Entradas.Web.Infraestructura;

namespace Osmioz.Entradas.Web.Pages.Eventos;

/// <summary>Crea un evento si no hay id en la ruta; si lo hay, lo edita.</summary>
public class EditarModel(EntradasApiClient api, ZonaHoraria zona) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; }

    [BindProperty]
    public Formulario Datos { get; set; } = new();

    public string? MensajeError { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (Id is null)
            return Page();

        var resultado = await api.ObtenerEventoAsync(Id.Value, ct);
        if (!resultado.Ok)
        {
            TempData.AvisarError(resultado.Error);
            return LocalRedirect("/Eventos");
        }

        var evento = resultado.Valor;
        Datos = new Formulario
        {
            Nombre = evento.Nombre,
            Fecha = zona.ALocal(evento.FechaCelebracion),
            Precio = evento.PrecioEntrada,
            Capacidad = evento.CapacidadTotal
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Page();

        var evento = new GuardarEvento(Datos.Nombre, zona.DesdeLocal(Datos.Fecha!.Value), Datos.Precio!.Value, Datos.Capacidad!.Value);
        var resultado = Id is null
            ? await api.CrearEventoAsync(evento, ct)
            : await api.ActualizarEventoAsync(Id.Value, evento, ct);

        if (!resultado.Ok)
        {
            MensajeError = resultado.Error;
            return Page();
        }

        TempData.AvisarExito($"Evento «{resultado.Valor.Nombre}» guardado.");
        return LocalRedirect("/Eventos");
    }

    public class Formulario
    {
        [Display(Name = "Nombre")]
        [Required(ErrorMessage = "Escribe el nombre.")]
        [StringLength(150, ErrorMessage = "Hasta 150 caracteres.")]
        public string Nombre { get; set; } = "";

        [Display(Name = "Fecha y hora")]
        [Required(ErrorMessage = "Indica la fecha y la hora.")]
        public DateTime? Fecha { get; set; }

        [Display(Name = "Precio de la entrada")]
        [Required(ErrorMessage = "Indica el precio.")]
        [Range(0, 99_999_999, ErrorMessage = "El precio no puede ser negativo.")]
        public decimal? Precio { get; set; }

        [Display(Name = "Capacidad total")]
        [Required(ErrorMessage = "Indica la capacidad.")]
        [Range(1, 1_000_000, ErrorMessage = "Entre 1 y 1 000 000.")]
        public int? Capacidad { get; set; }
    }
}
