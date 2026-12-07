// Publicar: elige un ítem del inventario, fija precios y duración (2, 8 o 24 horas).
// El backend retiene el ítem y cobra un depósito del 5% del precio de salida.

const inventarioPorId = new Map();
let oroDisponible = 0;

// Las claves del 400 son los nombres de las propiedades del DTO de C#.
const CAMPOS = {
    IdItem: 'item',
    Cantidad: 'cantidad',
    PrecioSalida: 'precio-salida',
    PrecioCompraDirecta: 'precio-compra-directa',
    DuracionHoras: 'duracion'
};

document.addEventListener('DOMContentLoaded', async () => {
    limitarADosDecimales(document.getElementById('precio-salida'));
    limitarADosDecimales(document.getElementById('precio-compra-directa'));

    document.getElementById('item').addEventListener('change', alElegirItem);
    document.getElementById('precio-salida').addEventListener('input', actualizarDeposito);
    document.getElementById('formulario-publicar').addEventListener('submit', publicar);

    await cargarDatos();
});

async function cargarDatos() {
    try {
        const [inventario, billetera] = await Promise.all([
            api.get('/users/me/inventory'),
            api.get('/wallets/me')
        ]);

        oroDisponible = billetera.oro;
        document.getElementById('oro-disponible').textContent = formatearOro(oroDisponible);

        const select = document.getElementById('item');
        inventario.forEach(existencia => {
            inventarioPorId.set(String(existencia.idItem), existencia);

            const opcion = document.createElement('option');
            opcion.value = existencia.idItem;
            opcion.textContent =
                `${existencia.nombre} (x${existencia.cantidad}) · ` +
                `${existencia.rarezaNombre} · Nivel ${existencia.nivelRequerido}`;
            select.appendChild(opcion);
        });

        if (inventario.length === 0) {
            const opcion = document.createElement('option');
            opcion.value = '';
            opcion.disabled = true;
            opcion.textContent = 'Tu inventario está vacío';
            select.appendChild(opcion);
            mostrarAlerta('alerta-publicar',
                'No tenés ítems en el inventario. Revisá “Mi personaje” o reclamá tu correo.',
                'warning');
        }

        actualizarDeposito();
    } catch (error) {
        mostrarAlerta('alerta-publicar',
            `No se pudieron cargar tus datos: ${error.message}`, 'danger');
    }
}

function alElegirItem() {
    const existencia = inventarioPorId.get(document.getElementById('item').value);
    const detalle = document.getElementById('detalle-item');
    const cantidad = document.getElementById('cantidad');

    if (!existencia) {
        detalle.textContent = '';
        cantidad.max = '';
        return;
    }

    cantidad.max = String(existencia.cantidad);
    if (Number(cantidad.value) > existencia.cantidad || Number(cantidad.value) < 1) {
        cantidad.value = '1';
    }

    detalle.textContent =
        `Disponibles: ${existencia.cantidad}. Precio base del ítem: ` +
        `${formatearOro(existencia.precioBase)}.`;

    // Comodidad: el precio base del ítem es un buen punto de partida para el vendedor.
    const precio = document.getElementById('precio-salida');
    if (!precio.value) {
        precio.value = existencia.precioBase;
        actualizarDeposito();
    }
}

function actualizarDeposito() {
    const precio = Number(document.getElementById('precio-salida').value);
    const deposito = precio > 0 ? Math.round(precio * 5) / 100 : 0;
    const etiqueta = document.getElementById('deposito-estimado');

    etiqueta.textContent = formatearOro(deposito);

    if (deposito > oroDisponible) {
        etiqueta.className = 'fs-5 fw-semibold mb-0 text-danger';
        etiqueta.textContent += ' — no te alcanza';
    } else {
        etiqueta.className = 'fs-5 fw-semibold mb-0';
    }
}

function marcarCampoConError(idCampo, mensaje) {
    const campo = document.getElementById(idCampo);
    campo.setCustomValidity(mensaje);
    campo.classList.add('is-invalid');
    const error = document.getElementById(`error-${idCampo}`);
    if (error) error.textContent = mensaje;
}

function mostrarErroresDeCampo(erroresPorCampo) {
    Object.entries(erroresPorCampo).forEach(([clave, mensajes]) => {
        const idCampo = CAMPOS[clave];
        const mensaje = Array.isArray(mensajes) ? mensajes[0] : mensajes;
        if (idCampo) {
            marcarCampoConError(idCampo, mensaje);
        } else {
            mostrarAlerta('alerta-publicar', mensaje, 'danger');
        }
    });
}

function limpiarErrores(formulario) {
    formulario.querySelectorAll('.form-control, .form-select').forEach(campo => {
        campo.setCustomValidity('');
        campo.classList.remove('is-invalid');
    });
}

async function publicar(evento) {
    evento.preventDefault();
    const formulario = evento.target;

    ocultarAlerta('alerta-publicar');
    limpiarErrores(formulario);

    const existencia = inventarioPorId.get(document.getElementById('item').value);
    const cantidad = Number(document.getElementById('cantidad').value);

    if (existencia && cantidad > existencia.cantidad) {
        marcarCampoConError('cantidad', `Solo tenés ${existencia.cantidad} de ese ítem.`);
    }

    if (!formulario.checkValidity()) {
        formulario.classList.add('was-validated');
        formulario.querySelector(':invalid')?.focus();
        return;
    }

    const datos = {
        idItem: Number(document.getElementById('item').value),
        cantidad,
        precioSalida: Number(document.getElementById('precio-salida').value),
        precioCompraDirecta: document.getElementById('precio-compra-directa').value
            ? Number(document.getElementById('precio-compra-directa').value)
            : null,
        duracionHoras: Number(document.getElementById('duracion').value)
    };

    alternarCargando('boton-publicar', 'spinner-publicar', true);

    try {
        const creada = await api.post('/auctions', datos);
        window.location.href = `subasta.html?id=${creada.id}`;
    } catch (error) {
        if (error.status === 400 && error.erroresPorCampo) {
            mostrarErroresDeCampo(error.erroresPorCampo);
        } else {
            mostrarAlerta('alerta-publicar', error.message, 'danger');
        }
    } finally {
        alternarCargando('boton-publicar', 'spinner-publicar', false);
    }
}
