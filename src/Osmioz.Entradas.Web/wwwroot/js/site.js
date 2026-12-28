// Confirmación de acciones delicadas y protección contra el doble clic al enviar.
$(document).on('submit', 'form[method="post"]', function (evento) {
    const pregunta = this.dataset.confirmar;
    if (evento.isDefaultPrevented() || (pregunta && !confirm(pregunta))) {
        evento.preventDefault();
        return;
    }
    $(this).find('button').prop('disabled', true);
});

// Al volver con el botón Atrás, el navegador puede restaurar la página con los botones desactivados.
window.addEventListener('pageshow', evento => {
    if (evento.persisted) $('form[method="post"] button').prop('disabled', false);
});

// Total orientativo del formulario de venta. El importe válido lo calcula el servidor.
const cantidad = document.querySelector('[data-precio]');
if (cantidad) {
    const total = document.getElementById('total');
    const moneda = new Intl.NumberFormat('es-PE', { style: 'currency', currency: 'PEN' });
    const actualizar = () => {
        const unidades = Number(cantidad.value);
        total.textContent = Number.isInteger(unidades) && unidades > 0
            ? moneda.format(unidades * Number(cantidad.dataset.precio))
            : '–';
    };
    cantidad.addEventListener('input', actualizar);
    actualizar();
}
