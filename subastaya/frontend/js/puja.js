// Formulario de oferta del detalle de la subasta.
//
// Todo vive dentro de esta función: los scripts de la pantalla comparten el ámbito
// global y sala.js ya usa nombres como subastaId, conexion o recargarEstado. Declarar
// cualquiera de ellos otra vez rompe la página entera, no solo el formulario.
(() => {
    'use strict';

    let detalle = null;
    let montoMinimo = 0;
    let situacionDibujada = null;
    // El usuario escribió en el campo: desde ese momento su monto no se pisa solo.
    let montoTocado = false;
    // Su oferta acaba de entrar: lo único que cambia es el texto de la confirmación.
    let recienOferto = false;

    // El detalle se redibuja cada vez que llega una oferta, se reconecta la sala o el
    // sistema cierra la subasta. No se redibuja si la situación no cambió: redibujar
    // borraría lo que el usuario está escribiendo y le sacaría el foco.
    document.addEventListener('subasta:cargada', evento => {
        detalle = evento.detail;
        montoMinimo = detalle.precioActual + 0.01;
        dibujar();
    });

    // Aviso de sala.js cuando entra una oferta nueva sin recargar el detalle: alcanza
    // con corregir el mínimo y, si cambió quien lidera, la situación.
    document.addEventListener('sala:actualizada', evento => {
        if (!detalle) return;
        detalle = { ...detalle, ...evento.detail };
        montoMinimo = evento.detail.montoMinimo;
        dibujar();
    });

    // Entre que vence la fecha de fin y el worker la procesa, la API la sigue
    // informando como activa. Ofertar ahí devuelve 422: mejor no ofrecerlo.
    function puedeRecibirOfertas() {
        return detalle.estado === 'activa' && new Date(detalle.fechaFin) > new Date();
    }

    function situacionActual() {
        if (!puedeRecibirOfertas()) return 'cerrada';

        const usuario = obtenerUsuario();
        if (!usuario) return 'anonimo';
        if (usuario.nombrePersonaje === detalle.nombreVendedor) return 'vendedor';
        if (usuario.nombrePersonaje === detalle.nombreGanadorActual) return 'lider';
        return 'puede';
    }

    function dibujar() {
        const situacion = situacionActual();

        if (situacion === situacionDibujada) {
            if (situacion === 'puede') actualizarMinimo();
            return;
        }

        situacionDibujada = situacion;
        montoTocado = false;

        const contenedor = document.getElementById('formulario-puja');
        contenedor.replaceChildren(construir(situacion));
    }

    function construir(situacion) {
        if (situacion === 'cerrada') return document.createDocumentFragment();
        if (situacion === 'anonimo') return enlaceDeIngreso();
        if (situacion === 'vendedor') {
            return aviso('Es tu subasta: no podés ofertar en lo que publicaste.');
        }
        if (situacion === 'lider') {
            const texto = recienOferto
                ? 'Oferta registrada: vas ganando. Esperá a que alguien te supere para volver a ofertar.'
                : 'Vas ganando. Esperá a que alguien te supere para volver a ofertar.';
            recienOferto = false;
            return aviso(texto, 'success');
        }
        return formulario();
    }

    function aviso(texto, tipo = 'secondary') {
        const bloque = document.createElement('p');
        bloque.className = `alert alert-${tipo} py-2 mb-2`;
        bloque.textContent = texto;
        return bloque;
    }

    function enlaceDeIngreso() {
        const bloque = document.createElement('div');
        bloque.className = 'mb-2';

        const texto = document.createElement('p');
        texto.className = 'mb-2';
        texto.textContent = 'Para ofertar necesitás iniciar sesión.';

        const enlace = document.createElement('a');
        enlace.className = 'btn btn-primary';
        // Vuelve a esta subasta después de ingresar, en vez de dejarlo en el catálogo.
        enlace.href = `login.html?volverA=${encodeURIComponent('subasta.html' + location.search)}`;
        enlace.textContent = 'Ingresar para ofertar';

        bloque.append(texto, enlace);
        return bloque;
    }

    function formulario() {
        const bloque = document.createElement('div');

        const etiqueta = document.createElement('label');
        etiqueta.className = 'form-label';
        etiqueta.htmlFor = 'monto-puja';
        etiqueta.textContent = 'Tu oferta';

        const grupo = document.createElement('div');
        grupo.className = 'input-group';

        const campo = document.createElement('input');
        campo.type = 'number';
        campo.className = 'form-control';
        campo.id = 'monto-puja';
        campo.step = '0.01';
        campo.min = String(montoMinimo);
        // Arranca con el mínimo ya escrito: es un clic en vez de averiguar el número, y
        // hace que reintentar después de un conflicto sea inmediato.
        campo.value = String(montoMinimo);
        campo.addEventListener('input', () => { montoTocado = true; });
        limitarADosDecimales(campo);

        const sufijo = document.createElement('span');
        sufijo.className = 'input-group-text';
        sufijo.textContent = 'oro';

        const boton = document.createElement('button');
        boton.type = 'submit';
        boton.className = 'btn btn-primary';
        boton.id = 'boton-ofertar';

        const spinner = document.createElement('span');
        spinner.className = 'spinner-border spinner-border-sm me-1';
        spinner.id = 'spinner-ofertar';
        spinner.hidden = true;

        boton.append(spinner, document.createTextNode('Ofertar'));
        grupo.append(campo, sufijo, boton);

        const ayuda = document.createElement('p');
        ayuda.className = 'form-text mb-2';
        ayuda.id = 'ayuda-puja';
        ayuda.textContent = `Mínimo: ${formatearOro(montoMinimo)}`;

        const error = document.createElement('p');
        error.className = 'text-danger small mb-2';
        error.id = 'error-puja';
        error.hidden = true;

        // Contenedor del diálogo de conflicto: vacío hasta que la API devuelve un 409.
        const conflicto = document.createElement('div');
        conflicto.id = 'conflicto-puja';

        const formulario = document.createElement('form');
        formulario.noValidate = true;
        formulario.addEventListener('submit', evento => {
            evento.preventDefault();
            ofertar(campo.value);
        });
        formulario.append(etiqueta, grupo, ayuda, error, conflicto);

        bloque.append(formulario);
        return bloque;
    }

    // El mínimo sube con cada oferta ajena. El monto del usuario no se pisa si ya lo
    // tocó: se le avisa que el mínimo subió y decide él.
    function actualizarMinimo() {
        const campo = document.getElementById('monto-puja');
        const ayuda = document.getElementById('ayuda-puja');
        if (!campo || !ayuda) return;

        campo.min = String(montoMinimo);
        ayuda.textContent = `Mínimo: ${formatearOro(montoMinimo)}`;

        if (!montoTocado) {
            campo.value = String(montoMinimo);
            return;
        }

        if (Number(campo.value) < montoMinimo) {
            mostrarError(`Otra oferta subió el mínimo a ${formatearOro(montoMinimo)}.`);
        }
    }

    function mostrarError(texto) {
        const error = document.getElementById('error-puja');
        if (!error) return;
        error.textContent = texto;
        error.hidden = false;
    }

    function limpiarMensajes() {
        const error = document.getElementById('error-puja');
        if (error) error.hidden = true;
        document.getElementById('conflicto-puja')?.replaceChildren();
    }

    async function ofertar(valor) {
        limpiarMensajes();

        const monto = Number(valor);
        if (!valor || Number.isNaN(monto)) {
            mostrarError('Escribí cuánto querés ofertar.');
            return;
        }
        if (monto < montoMinimo) {
            mostrarError(`La oferta debe ser de al menos ${formatearOro(montoMinimo)}.`);
            return;
        }

        alternarCargando('boton-ofertar', 'spinner-ofertar', true);

        // Se marca antes de mandar, no después: la oferta propia puede volver por el
        // canal en vivo antes que la respuesta del POST.
        recienOferto = true;

        try {
            const puja = await api.post(`/auctions/${detalle.id}/bids`, { monto });

            // La sala es el único punto por donde entra una oferta nueva, venga del canal
            // en vivo o de esta respuesta.
            registrarPujaEnSala(puja);
            montoTocado = false;
        } catch (error) {
            recienOferto = false;
            manejarError(error);
        } finally {
            // En el finally y no al final del try: si el botón queda deshabilitado
            // después de un error, el usuario no puede volver a ofertar.
            alternarCargando('boton-ofertar', 'spinner-ofertar', false);
        }
    }

    function manejarError(error) {
        // 409: otra oferta entró mientras preparaba la suya. En vez de un cartel rojo se
        // le ofrece el reintento con el monto nuevo.
        if (error.status === 409 && error.cuerpo && error.cuerpo.montoMinimo) {
            mostrarConflicto(error.cuerpo);
            return;
        }

        if (error.status === 400 && error.erroresPorCampo) {
            const mensajes = Object.values(error.erroresPorCampo)[0];
            mostrarError(Array.isArray(mensajes) ? mensajes[0] : String(mensajes));
            return;
        }

        mostrarError(error.message);
    }

    function mostrarConflicto(conflicto) {
        const contenedor = document.getElementById('conflicto-puja');
        if (!contenedor) return;

        montoMinimo = conflicto.montoMinimo;

        const bloque = document.createElement('div');
        bloque.className = 'alert alert-warning py-2';

        const texto = document.createElement('p');
        texto.className = 'mb-2';
        texto.textContent =
            `Alguien ofertó antes que vos. La oferta actual es de ${formatearOro(conflicto.precioActual)}.`;

        const reintentar = document.createElement('button');
        reintentar.type = 'button';
        reintentar.className = 'btn btn-primary btn-sm me-2';
        reintentar.textContent = `Ofertar ${formatearOro(conflicto.montoMinimo)}`;
        reintentar.addEventListener('click', () => ofertar(String(conflicto.montoMinimo)));

        const cancelar = document.createElement('button');
        cancelar.type = 'button';
        cancelar.className = 'btn btn-outline-secondary btn-sm';
        cancelar.textContent = 'Cancelar';
        cancelar.addEventListener('click', () => limpiarMensajes());

        bloque.append(texto, reintentar, cancelar);
        contenedor.replaceChildren(bloque);

        const campo = document.getElementById('monto-puja');
        if (campo) {
            campo.min = String(conflicto.montoMinimo);
            campo.value = String(conflicto.montoMinimo);
            montoTocado = false;
        }
        const ayuda = document.getElementById('ayuda-puja');
        if (ayuda) ayuda.textContent = `Mínimo: ${formatearOro(conflicto.montoMinimo)}`;
    }
})();
