// Mi personaje: oro, movimientos, inventario y correo. El oro vive en el personaje y
// las pujas activas lo descuentan al ofertar, así que "comprometido" se reconstruye
// desde las pujas que siguen activas.

const TIPOS_MOVIMIENTO = {
    deposito: { nombre: 'Depósito', clase: 'text-danger', signo: '− ' },
    comision: { nombre: 'Comisión', clase: 'text-danger', signo: '− ' },
    compra:   { nombre: 'Compra',   clase: 'text-danger', signo: '− ' },
    venta:    { nombre: 'Venta',    clase: 'text-success', signo: '+ ' }
};

const TAMANO_PAGINA = 10;
const MENSAJE_MONTO = 'Ingresá un monto mayor a cero, con hasta dos decimales.';
let paginaMovimientos = 1;

document.addEventListener('DOMContentLoaded', () => {
    if (!haySesion()) return;

    const campoMonto = document.getElementById('monto-recarga');
    limitarADosDecimales(campoMonto);
    campoMonto.addEventListener('input', () => {
        campoMonto.setCustomValidity('');
        document.getElementById('error-monto-recarga').textContent = MENSAJE_MONTO;
    });

    document.getElementById('formulario-recarga').addEventListener('submit', recargar);
    document.getElementById('boton-ver-mas').addEventListener('click', verMasMovimientos);

    cargarPersonaje();
});

function mostrarEstado(estado) {
    document.getElementById('cargando-personaje').hidden  = estado !== 'cargando';
    document.getElementById('contenido-personaje').hidden = estado !== 'exito';
    if (estado !== 'error') ocultarAlerta('alerta-personaje');
}

async function cargarPersonaje() {
    mostrarEstado('cargando');

    try {
        const [usuario, saldos, movimientos, inventario, correos] = await Promise.all([
            api.get('/users/me'),
            api.get('/wallets/me'),
            api.get('/wallets/me/entries?pagina=1&tamano=' + TAMANO_PAGINA),
            api.get('/users/me/inventory'),
            api.get('/users/me/mail')
        ]);

        document.getElementById('nombre-personaje').textContent =
            `${usuario.nombrePersonaje} · Nivel ${usuario.nivel}` +
            (usuario.clase ? ` · ${usuario.clase}` : '');

        dibujarSaldos(saldos);
        paginaMovimientos = 1;
        dibujarMovimientos(movimientos, false);
        dibujarInventario(inventario);
        dibujarCorreos(correos);
        mostrarEstado('exito');
    } catch (error) {
        mostrarEstado('error');
        mostrarAlerta('alerta-personaje', error.message);
    }
}

function dibujarSaldos({ oro, oroComprometido, oroTotal }) {
    document.getElementById('oro-disponible').textContent   = formatearOro(oro);
    document.getElementById('oro-comprometido').textContent = formatearOro(oroComprometido);
    document.getElementById('oro-total').textContent        = formatearOro(oroTotal);
}

function dibujarMovimientos(pagina, agregar) {
    const cuerpo = document.getElementById('cuerpo-movimientos');
    if (!agregar) cuerpo.replaceChildren();

    pagina.items.forEach(movimiento => cuerpo.appendChild(crearFilaMovimiento(movimiento)));

    const hayMovimientos = pagina.totalElementos > 0;
    document.getElementById('vacio-movimientos').hidden = hayMovimientos;
    document.getElementById('tabla-movimientos').hidden = !hayMovimientos;
    document.getElementById('boton-ver-mas').hidden = pagina.paginaActual >= pagina.totalPaginas;
}

function crearFilaMovimiento(movimiento) {
    const tipo = TIPOS_MOVIMIENTO[movimiento.tipo] ??
        { nombre: movimiento.tipo, clase: 'text-muted', signo: '' };

    const fecha = document.createElement('td');
    fecha.className = 'text-nowrap';
    fecha.textContent = formatearFecha(movimiento.fecha);

    const nombreTipo = document.createElement('td');
    nombreTipo.textContent = tipo.nombre;

    const detalle = document.createElement('td');
    detalle.textContent = movimiento.descripcion ?? '';
    if (movimiento.subastaId) {
        const enlace = document.createElement('a');
        enlace.href = `subasta.html?id=${movimiento.subastaId}`;
        enlace.textContent = movimiento.nombreItem;
        const linea = document.createElement('div');
        linea.className = 'small';
        linea.appendChild(enlace);
        detalle.appendChild(linea);
    }

    const monto = document.createElement('td');
    monto.className = `text-end text-nowrap fw-semibold ${tipo.clase}`;
    monto.textContent = tipo.signo + formatearOro(Math.abs(movimiento.monto));

    const fila = document.createElement('tr');
    fila.append(fecha, nombreTipo, detalle, monto);
    return fila;
}

function dibujarInventario(items) {
    const cuerpo = document.getElementById('cuerpo-inventario');
    cuerpo.replaceChildren();

    items.forEach(existencia => {
        const fila = document.createElement('tr');

        const nombre = document.createElement('td');
        nombre.textContent = existencia.nombre;
        const nivel = document.createElement('div');
        nivel.className = 'small text-muted';
        nivel.textContent = `Nivel ${existencia.nivelRequerido}`;
        nombre.appendChild(nivel);

        const rareza = document.createElement('td');
        rareza.appendChild(crearEtiquetaRareza(existencia.rareza, existencia.rarezaNombre));

        const cantidad = document.createElement('td');
        cantidad.className = 'text-end';
        cantidad.textContent = existencia.cantidad;

        fila.append(nombre, rareza, cantidad);
        cuerpo.appendChild(fila);
    });

    const hay = items.length > 0;
    document.getElementById('vacio-inventario').hidden = hay;
    document.getElementById('tabla-inventario').hidden = !hay;
}

function dibujarCorreos(correos) {
    const cuerpo = document.getElementById('cuerpo-correo');
    cuerpo.replaceChildren();

    correos.forEach(correo => cuerpo.appendChild(crearFilaCorreo(correo)));

    const hay = correos.length > 0;
    document.getElementById('vacio-correo').hidden = hay;
    document.getElementById('tabla-correo').hidden = !hay;
}

function crearFilaCorreo(correo) {
    const fila = document.createElement('tr');

    const asunto = document.createElement('td');
    asunto.textContent = correo.asunto;
    const fecha = document.createElement('div');
    fecha.className = 'small text-muted';
    fecha.textContent = formatearFecha(correo.fecha);
    asunto.appendChild(fecha);

    const contenido = document.createElement('td');
    const partes = [];
    if (correo.nombreItem) {
        partes.push(`${correo.cantidad} × ${correo.nombreItem}`);
    }
    if (correo.oro > 0) {
        partes.push(formatearOro(correo.oro));
    }
    contenido.textContent = partes.length ? partes.join(' + ') : '—';
    if (correo.estado === 'cobrado') {
        const estado = document.createElement('div');
        estado.className = 'small text-muted';
        estado.textContent = 'Cobrado';
        contenido.appendChild(estado);
    }

    const acciones = document.createElement('td');
    acciones.className = 'text-end';

    if (correo.sePuedeCobrar) {
        const boton = document.createElement('button');
        boton.type = 'button';
        boton.className = 'btn btn-sm btn-outline-primary';
        boton.textContent = 'Cobrar';
        boton.addEventListener('click', () => cobrar(correo, boton));
        acciones.appendChild(boton);
    }

    fila.append(asunto, contenido, acciones);
    return fila;
}

async function verMasMovimientos() {
    alternarCargando('boton-ver-mas', 'spinner-ver-mas', true);
    try {
        const siguiente = paginaMovimientos + 1;
        const pagina = await api.get(
            `/wallets/me/entries?pagina=${siguiente}&tamano=${TAMANO_PAGINA}`);
        paginaMovimientos = siguiente;
        dibujarMovimientos(pagina, true);
    } catch (error) {
        mostrarAlerta('alerta-personaje', error.message);
    } finally {
        alternarCargando('boton-ver-mas', 'spinner-ver-mas', false);
    }
}

async function recargar(evento) {
    evento.preventDefault();
    const formulario = evento.target;
    const campo = document.getElementById('monto-recarga');

    ocultarAlerta('alerta-recarga');

    if (!formulario.checkValidity()) {
        formulario.classList.add('was-validated');
        return;
    }

    alternarCargando('boton-recargar', 'spinner-recargar', true);

    try {
        const saldos = await api.post('/wallets/me/deposits', { monto: Number(campo.value) });
        dibujarSaldos(saldos);
        formulario.reset();
        formulario.classList.remove('was-validated');
        mostrarAlerta('alerta-recarga', 'Oro recargado.', 'success');
    } catch (error) {
        const errorDelCampo = error.erroresPorCampo?.Monto?.[0];
        if (errorDelCampo) {
            document.getElementById('error-monto-recarga').textContent = errorDelCampo;
            campo.setCustomValidity(errorDelCampo);
            formulario.classList.add('was-validated');
        } else {
            mostrarAlerta('alerta-recarga', error.message);
        }
        return;
    } finally {
        alternarCargando('boton-recargar', 'spinner-recargar', false);
    }

    await refrescarMovimientos();
}

async function refrescarMovimientos() {
    try {
        const pagina = await api.get(
            `/wallets/me/entries?pagina=1&tamano=${TAMANO_PAGINA}`);
        paginaMovimientos = 1;
        dibujarMovimientos(pagina, false);
    } catch {
        mostrarAlerta('alerta-personaje',
            'El oro se recargó, pero no se pudieron actualizar los movimientos.', 'warning');
    }
}

async function cobrar(correo, boton) {
    boton.disabled = true;
    boton.textContent = 'Cobrando…';

    try {
        await api.post(`/users/me/mail/${correo.id}/claim`, {});

        // El cobro puede cambiar el oro y el inventario: se recargan los tres bloques
        // juntos para que la pantalla no quede mostrando datos de antes.
        const [saldos, inventario, correos] = await Promise.all([
            api.get('/wallets/me'),
            api.get('/users/me/inventory'),
            api.get('/users/me/mail')
        ]);

        dibujarSaldos(saldos);
        dibujarInventario(inventario);
        dibujarCorreos(correos);
        mostrarAlerta('alerta-personaje', 'Correo cobrado.', 'success');
    } catch (error) {
        mostrarAlerta('alerta-personaje', error.message);
        boton.disabled = false;
        boton.textContent = 'Cobrar';
    }
}
