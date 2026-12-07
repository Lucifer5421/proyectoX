// Mis actividades: las subastas en las que el personaje ofertó y las que publicó.

const NOMBRES_ESTADO = {
    activa: 'Activa',
    vendida: 'Vendida',
    expirada: 'Expirada',
    cancelada: 'Cancelada'
};

const COLORES_RESULTADO = {
    'Liderando': 'text-bg-success',
    'Superado':  'text-bg-warning',
    'Ganada':    'text-bg-primary',
    'No ganada': 'text-bg-secondary'
};

const COLORES_ADJUDICACION = {
    'Vendida':   'text-bg-success',
    'En curso':  'text-bg-info',
    'Cerrando':  'text-bg-warning',
    'Expirada':  'text-bg-secondary',
    'Cancelada': 'text-bg-dark'
};

const PESTANAS = {
    compras:       { ruta: '/users/me/bids',     crearFila: crearFilaCompra,      cargada: false },
    publicaciones: { ruta: '/users/me/auctions', crearFila: crearFilaPublicacion, cargada: false }
};

document.addEventListener('DOMContentLoaded', () => {
    if (!haySesion()) return;

    cargarPestana('compras');

    document.getElementById('pestana-publicaciones').addEventListener('shown.bs.tab', () => {
        if (!PESTANAS.publicaciones.cargada) cargarPestana('publicaciones');
    });
});

function mostrarEstado(prefijo, estado) {
    document.getElementById(`cargando-${prefijo}`).hidden = estado !== 'cargando';
    document.getElementById(`vacio-${prefijo}`).hidden    = estado !== 'vacio';
    document.getElementById(`tabla-${prefijo}`).hidden    = estado !== 'exito';
    if (estado !== 'error') ocultarAlerta(`alerta-${prefijo}`);
}

async function cargarPestana(prefijo) {
    const pestana = PESTANAS[prefijo];
    mostrarEstado(prefijo, 'cargando');

    try {
        const filas = await api.get(pestana.ruta);
        pestana.cargada = true;

        if (filas.length === 0) {
            mostrarEstado(prefijo, 'vacio');
            return;
        }

        const cuerpo = document.getElementById(`cuerpo-${prefijo}`);
        cuerpo.replaceChildren(...filas.map(pestana.crearFila));
        mostrarEstado(prefijo, 'exito');
    } catch (error) {
        mostrarEstado(prefijo, 'error');
        mostrarAlerta(`alerta-${prefijo}`, error.message);
    }
}

function crearFilaCompra(participacion) {
    return crearFila([
        celdaSubasta(participacion.subastaId, participacion.nombreItem),
        celdaTexto(formatearOro(participacion.miOfertaMaxima), 'text-end text-nowrap'),
        celdaTexto(formatearOro(participacion.precioActual), 'text-end text-nowrap'),
        celdaTexto(formatearFecha(participacion.fechaFin), 'text-nowrap'),
        celdaEtiqueta(participacion.resultado, COLORES_RESULTADO[participacion.resultado])
    ]);
}

function crearFilaPublicacion(publicacion) {
    const adjudicacion = celdaEtiqueta(
        publicacion.estadoAdjudicacion,
        COLORES_ADJUDICACION[publicacion.estadoAdjudicacion]);

    // Ganador, comisión y depósito van como detalle dentro de la misma celda para no
    // sumar tres columnas más a una tabla que ya tiene seis.
    const detalles = [];
    if (publicacion.nombreGanador) detalles.push(`Ganó: ${publicacion.nombreGanador}`);
    if (publicacion.comision > 0) detalles.push(`Comisión: ${formatearOro(publicacion.comision)}`);
    if (publicacion.deposito > 0) detalles.push(`Depósito: ${formatearOro(publicacion.deposito)}`);

    if (detalles.length) {
        const linea = document.createElement('div');
        linea.className = 'small text-muted mt-1';
        linea.textContent = detalles.join(' · ');
        adjudicacion.appendChild(linea);
    }

    return crearFila([
        celdaSubasta(publicacion.id, publicacion.nombreItem),
        celdaTexto(NOMBRES_ESTADO[publicacion.estado] ?? publicacion.estado),
        celdaTexto(publicacion.cantidadOfertas, 'text-end'),
        celdaTexto(formatearOro(publicacion.precioActual), 'text-end text-nowrap'),
        celdaTexto(formatearOro(publicacion.recaudado), 'text-end text-nowrap'),
        adjudicacion
    ]);
}

function crearFila(celdas) {
    const fila = document.createElement('tr');
    fila.append(...celdas);
    return fila;
}

function celdaTexto(texto, clases = '') {
    const celda = document.createElement('td');
    celda.className = clases;
    celda.textContent = texto;
    return celda;
}

function celdaSubasta(id, nombreItem) {
    const celda = document.createElement('td');
    const enlace = document.createElement('a');
    enlace.href = `subasta.html?id=${id}`;
    enlace.textContent = nombreItem;
    celda.appendChild(enlace);
    return celda;
}

function celdaEtiqueta(texto, clases) {
    const celda = document.createElement('td');
    const etiqueta = document.createElement('span');
    etiqueta.className = `badge ${clases ?? 'text-bg-secondary'}`;
    etiqueta.textContent = texto;
    celda.appendChild(etiqueta);
    return celda;
}
