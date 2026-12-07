// Catalogo de subastas por item: grilla, filtros y paginacion.

const filtros = {
    busqueda: '', estado: '', rareza: '', precioMin: '', precioMax: '',
    orden: '', pagina: 1, tamano: 9
};

const NOMBRES_ESTADO = {
    activa: 'Activa',
    vendida: 'Vendida',
    expirada: 'Expirada',
    cancelada: 'Cancelada'
};

document.addEventListener('DOMContentLoaded', () => {
    conectarFiltros();
    cargarCatalogo();
});

function mostrarEstado(estado) {
    document.getElementById('cargando-catalogo').hidden   = estado !== 'cargando';
    document.getElementById('grilla-catalogo').hidden     = estado !== 'exito';
    document.getElementById('vacio-catalogo').hidden      = estado !== 'vacio';
    document.getElementById('paginacion-catalogo').hidden = estado !== 'exito';
    if (estado !== 'error') ocultarAlerta('alerta-catalogo');

    if (estado === 'vacio') {
        const hayFiltros = ['busqueda', 'estado', 'rareza', 'precioMin', 'precioMax']
            .some(clave => filtros[clave] !== '');

        document.querySelector('#vacio-catalogo p').textContent = hayFiltros
            ? 'No hay subastas que coincidan con el filtro.'
            : 'No hay subastas publicadas todavía.';
    }
}

async function cargarCatalogo() {
    mostrarEstado('cargando');

    try {
        const datos = await api.get(`/auctions?${armarQuery()}`);

        if (datos.items.length === 0) {
            mostrarEstado('vacio');
            return;
        }

        dibujarGrilla(datos.items);
        mostrarEstado('exito');
        dibujarPaginacion(datos);
    } catch (error) {
        mostrarEstado('error');
        mostrarAlerta('alerta-catalogo', error.message);
    }
}

function crearTarjeta(subasta) {
    const columna = document.createElement('div');
    columna.className = 'col';

    columna.innerHTML = `
        <div class="card h-100 tarjeta-subasta">
            <div class="card-body d-flex flex-column">
                <div class="d-flex justify-content-between align-items-start mb-2">
                    <span class="js-rareza"></span>
                    <span class="badge text-bg-light border js-estado"></span>
                </div>
                <h2 class="h5 card-title mb-1">
                    <span class="js-nombre"></span>
                    <span class="badge text-bg-secondary js-cantidad" hidden></span>
                </h2>
                <p class="small text-muted mb-2">
                    Nivel <span class="js-nivel"></span> · vende <span class="js-vendedor"></span>
                </p>
                <p class="mb-1 small text-muted">Oferta más alta</p>
                <p class="fs-4 fw-semibold mb-1 js-precio"></p>
                <p class="mb-1 small text-muted js-ofertas"></p>
                <p class="mb-3 small text-muted js-compra-directa"></p>
                <p class="mb-3 js-tiempo"></p>
                <a class="btn btn-primary mt-auto js-detalle">Ver subasta</a>
            </div>
        </div>`;

    columna.querySelector('.js-rareza')
        .appendChild(crearEtiquetaRareza(subasta.rareza, subasta.rarezaNombre));
    columna.querySelector('.js-estado').textContent =
        NOMBRES_ESTADO[subasta.estado] ?? subasta.estado;
    columna.querySelector('.js-nombre').textContent = subasta.nombreItem;
    columna.querySelector('.js-nivel').textContent = subasta.nivelRequerido;
    columna.querySelector('.js-vendedor').textContent = subasta.nombreVendedor;
    columna.querySelector('.js-precio').textContent = formatearOro(subasta.precioActual);

    if (subasta.cantidad > 1) {
        const cantidad = columna.querySelector('.js-cantidad');
        cantidad.textContent = `x${subasta.cantidad}`;
        cantidad.hidden = false;
    }

    const ofertas = subasta.cantidadOfertas;
    columna.querySelector('.js-ofertas').textContent =
        ofertas === 1 ? '1 oferta' : ofertas === 0 ? 'Sin ofertas' : `${ofertas} ofertas`;

    const compra = columna.querySelector('.js-compra-directa');
    if (subasta.precioCompraDirecta) {
        compra.textContent = `Compra directa: ${formatearOro(subasta.precioCompraDirecta)}`;
    } else {
        compra.textContent = 'Sin compra directa';
    }

    dibujarTiempoTarjeta(columna.querySelector('.js-tiempo'), subasta);
    columna.querySelector('.js-detalle').href = `subasta.html?id=${subasta.id}`;

    return columna;
}

// La subasta vencida pero todavía "activa" está esperando al worker de cierre: decir
// "Finalizada" ahí sería adelantarse a lo que todavía no se liquidó.
function dibujarTiempoTarjeta(elemento, subasta) {
    if (subasta.estado === 'activa') {
        if (new Date(subasta.fechaFin) <= new Date()) {
            elemento.textContent = 'Finalizando…';
            return;
        }

        const span = document.createElement('span');
        span.className = 'contador js-contador';
        span.dataset.fechaFin = subasta.fechaFin;
        elemento.appendChild(span);
        return;
    }

    elemento.textContent = NOMBRES_ESTADO[subasta.estado] ?? subasta.estado;
}

// Los parametros vacios no se mandan: enviar "precioMin=" sin valor puede interpretarse
// distinto a no mandarlo.
function armarQuery() {
    const parametros = new URLSearchParams();
    Object.entries(filtros).forEach(([clave, valor]) => {
        if (valor !== '' && valor !== null && valor !== undefined) {
            parametros.append(clave, valor);
        }
    });
    return parametros.toString();
}

function dibujarGrilla(items) {
    const grilla = document.getElementById('grilla-catalogo');
    grilla.replaceChildren();

    items.forEach(subasta => grilla.appendChild(crearTarjeta(subasta)));
}

function dibujarPaginacion({ paginaActual, totalPaginas }) {
    const barra = document.getElementById('paginacion-catalogo');

    if (totalPaginas <= 1) { barra.hidden = true; return; }

    document.getElementById('pagina-actual').textContent = `${paginaActual} de ${totalPaginas}`;
    document.getElementById('pagina-anterior').parentElement
        .classList.toggle('disabled', paginaActual <= 1);
    document.getElementById('pagina-siguiente').parentElement
        .classList.toggle('disabled', paginaActual >= totalPaginas);
}

document.getElementById('pagina-anterior').addEventListener('click', () => {
    if (filtros.pagina > 1) { filtros.pagina--; cargarCatalogo(); }
});
document.getElementById('pagina-siguiente').addEventListener('click', () => {
    filtros.pagina++; cargarCatalogo();
});

function conectarFiltros() {
    const controles = {
        'filtro-busqueda': 'busqueda',
        'filtro-estado': 'estado',
        'filtro-rareza': 'rareza',
        'filtro-precio-min': 'precioMin',
        'filtro-precio-max': 'precioMax',
        'filtro-orden': 'orden'
    };

    Object.entries(controles).forEach(([id, clave]) => {
        document.getElementById(id).addEventListener('change', evento => {
            filtros[clave] = evento.target.value;
            aplicarFiltros();
        });
    });

    document.getElementById('limpiar-filtros').addEventListener('click', () => {
        document.getElementById('filtros-catalogo').reset();
        Object.values(controles).forEach(clave => { filtros[clave] = ''; });
        aplicarFiltros();
    });
}

function aplicarFiltros() {
    // Cualquier cambio de filtro vuelve a la pagina 1. Sin esto, alguien parado en la
    // pagina 3 que filtra por una rareza con dos resultados ve el estado vacio sobre
    // un filtro que si tiene resultados.
    filtros.pagina = 1;
    cargarCatalogo();
}
