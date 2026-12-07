document.addEventListener('DOMContentLoaded', () => {
    const parametros = new URLSearchParams(location.search);
    const id = parametros.get('id');

    if (!id || !/^\d+$/.test(id)) {
        mostrarEstado('no-encontrada');
        return;
    }

    cargarDetalle(id);
});

function mostrarEstado(estado) {
    document.getElementById('cargando-subasta').hidden = estado !== 'cargando';
    document.getElementById('detalle-subasta').hidden  = estado !== 'detalle';
    document.getElementById('no-encontrada').hidden     = estado !== 'no-encontrada';
    if (estado !== 'error') ocultarAlerta('alerta-subasta');
}

async function cargarDetalle(id) {
    mostrarEstado('cargando');

    try {
        const detalle = await api.get(`/auctions/${id}`);
        dibujarDetalle(detalle);
        mostrarEstado('detalle');
    } catch (error) {
        if (error.status === 404) {
            mostrarEstado('no-encontrada');
        } else {
            mostrarEstado('error');
            mostrarAlerta('alerta-subasta', error.message);
        }
    }
}

function dibujarDetalle(detalle) {
    document.title = `${detalle.nombreItem} — SubastaYa`;

    document.getElementById('rareza').replaceChildren(
        crearEtiquetaRareza(detalle.rareza, detalle.rarezaNombre));
    document.getElementById('nivel').textContent = detalle.nivelRequerido;
    document.getElementById('nombre-item').textContent = detalle.nombreItem;
    document.getElementById('vendedor').textContent = detalle.nombreVendedor;

    const cantidad = document.getElementById('cantidad');
    cantidad.hidden = detalle.cantidad <= 1;
    cantidad.textContent = `x${detalle.cantidad}`;

    document.getElementById('precio-actual').textContent = formatearOro(detalle.precioActual);
    document.getElementById('precio-salida').textContent = formatearOro(detalle.precioSalida);
    document.getElementById('precio-base-item').textContent = formatearOro(detalle.precioBaseItem);
    document.getElementById('precio-compra-directa').textContent = detalle.tieneCompraDirecta
        ? formatearOro(detalle.precioCompraDirecta)
        : 'No disponible';
    document.getElementById('oferta-minima').textContent =
        formatearOro(detalle.precioActual + 0.01);
    document.getElementById('deposito').textContent = formatearOro(detalle.deposito);
    document.getElementById('comision').textContent = detalle.comision != null
        ? formatearOro(detalle.comision)
        : 'Se calcula al vender (5%)';

    const ofertas = detalle.cantidadOfertas;
    document.getElementById('ofertas').textContent =
        ofertas === 1 ? '1 oferta' : ofertas === 0 ? 'Sin ofertas' : `${ofertas} ofertas`;
    document.getElementById('lider').textContent = detalle.nombreGanadorActual ?? 'Todavía nadie';

    dibujarEstadoYTiempo(detalle);
    dibujarAcciones(detalle);

    // Avisa a sala.js y puja.js que el detalle está dibujado, con los datos usados.
    document.dispatchEvent(new CustomEvent('subasta:cargada', { detail: detalle }));
}

function dibujarEstadoYTiempo(detalle) {
    const badgeEstado = document.getElementById('estado');
    const tiempo = document.getElementById('tiempo');

    // Entre que vence la fecha de fin y el worker la procesa, la API todavía la informa
    // como activa. Mostrar "Finalizando…" evita contradecir al contador.
    const yaVencida = detalle.estado === 'activa' && new Date(detalle.fechaFin) <= new Date();
    const estadoVisual = yaVencida ? 'venciendo' : detalle.estado;

    const etiquetas = {
        activa: 'Activa',
        vendida: 'Vendida',
        expirada: 'Expirada',
        cancelada: 'Cancelada',
        venciendo: 'Finalizando…'
    };
    badgeEstado.textContent = etiquetas[estadoVisual] ?? estadoVisual;
    badgeEstado.className = 'badge ' + (
        estadoVisual === 'activa' ? 'text-bg-success' :
        estadoVisual === 'venciendo' ? 'text-bg-warning' :
        estadoVisual === 'vendida' ? 'text-bg-primary' :
        estadoVisual === 'expirada' ? 'text-bg-secondary' :
        'text-bg-dark'
    );

    if (estadoVisual === 'activa') {
        tiempo.replaceChildren();
        const span = document.createElement('span');
        span.className = 'contador';
        span.dataset.fechaFin = detalle.fechaFin;
        tiempo.appendChild(span);
    } else if (estadoVisual === 'venciendo') {
        tiempo.textContent = 'Esperando el cierre del sistema';
    } else if (estadoVisual === 'vendida') {
        tiempo.textContent = detalle.nombreGanadorActual
            ? `Ganó ${detalle.nombreGanadorActual}`
            : 'Vendida';
    } else if (estadoVisual === 'expirada') {
        tiempo.textContent = 'Terminó sin ofertas';
    } else {
        tiempo.textContent = 'El vendedor canceló la subasta';
    }
}

function dibujarAcciones(detalle) {
    const contenedor = document.getElementById('acciones-subasta');
    contenedor.replaceChildren();

    const activa = detalle.estado === 'activa' && new Date(detalle.fechaFin) > new Date();
    const usuario = obtenerUsuario();
    if (!activa || !usuario) return;

    const esVendedor = usuario.nombrePersonaje === detalle.nombreVendedor;

    if (esVendedor) {
        contenedor.appendChild(botonAccion(
            'Cancelar subasta',
            'btn-outline-danger',
            boton => cancelar(detalle, boton)));
        return;
    }

    if (detalle.tieneCompraDirecta) {
        contenedor.appendChild(botonAccion(
            `Comprar ya por ${formatearOro(detalle.precioCompraDirecta)}`,
            'btn-success',
            boton => comprar(detalle, boton)));
    }
}

function botonAccion(texto, clases, accion) {
    const boton = document.createElement('button');
    boton.type = 'button';
    boton.className = `btn ${clases}`;
    boton.textContent = texto;
    boton.addEventListener('click', () => accion(boton));
    return boton;
}

async function comprar(detalle, boton) {
    if (!confirm(`¿Comprar ${detalle.nombreItem} por ${formatearOro(detalle.precioCompraDirecta)}?`)) {
        return;
    }

    boton.disabled = true;
    boton.textContent = 'Comprando…';

    try {
        await api.post(`/auctions/${detalle.id}/buy`, {});
        await cargarDetalle(detalle.id);
        mostrarAvisoFlotante(
            'Compra realizada. El ítem te espera en “Mi personaje” → Correo.',
            { tipo: 'success', icono: '📦', duracionMs: 12000 });
    } catch (error) {
        mostrarAlerta('alerta-subasta', error.message);
        boton.disabled = false;
        boton.textContent = `Comprar ya por ${formatearOro(detalle.precioCompraDirecta)}`;
    }
}

async function cancelar(detalle, boton) {
    if (!confirm('¿Cancelar la subasta? Se devuelven las pujas activas y el ítem vuelve a tu inventario.')) {
        return;
    }

    boton.disabled = true;
    boton.textContent = 'Cancelando…';

    try {
        await api.post(`/auctions/${detalle.id}/cancel`, {});
        await cargarDetalle(detalle.id);
        mostrarAvisoFlotante(
            'Subasta cancelada. El ítem volvió a tu inventario.',
            { tipo: 'success', icono: '↩️', duracionMs: 10000 });
    } catch (error) {
        mostrarAlerta('alerta-subasta', error.message);
        boton.disabled = false;
        boton.textContent = 'Cancelar subasta';
    }
}
