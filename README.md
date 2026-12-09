# SubastaWOW — Sistema de subastas para WoW Classic

**Informe técnico — Módulo de Base de Datos**

---

## Resumen ejecutivo

SubastaWOW implementa un sistema de subastas inspirado en la casa de subastas de
*World of Warcraft Classic*. El trabajo toma como fuente de verdad el **modelo
lógico 2.1** (`docs/modelo_subastas_2.1.drawio`) y como guía funcional el video
de la clase
[¿Cómo comprar y vender en la casa de subastas? WoW Classic](https://youtu.be/cNxya6UBwAo)
(dracdargent), que describe la publicación, la búsqueda, las pujas, la
compra directa, el correo y la cancelación de subastas.

La solución se construye como un **monolito modular con arquitectura DDD**:
cinco módulos de dominio, diez tablas en PostgreSQL y una API REST que expone
los casos de uso. El servidor de WoW queda aislado: la integración es una
herramienta de línea de comandos de solo lectura.

| Aspecto | Implementación |
|---|---|
| Objetivo | Gestionar subastas de ítems entre personajes de WoW |
| Dominio | Jugador, personaje, ítem, inventario, subasta, puja, depósito, comisión, transacción y correo |
| Arquitectura | Monolito modular DDD (`domain` → `application` → `infrastructure` → `presentation`) |
| Modelo | Conceptual, lógico y de módulos en `docs/modelo_subastas_2.1.drawio` (3 páginas) |
| Base de datos | PostgreSQL 15 con DDL puro en `init.sql` |
| API | FastAPI en `http://localhost:8002`; documentación interactiva en `/docs` |
| Web | Interfaz integrada en `http://localhost:8002/ui/` (HTML, CSS y JavaScript) |
| Stack | Python 3.11, FastAPI, SQLAlchemy 2, PostgreSQL 15, Docker Compose |
| Entregable | Base de datos, API, web, documentación técnica y pruebas automatizadas |

---

## 1. Alcance y decisiones de diseño

| Decisión | Resultado | Justificación |
|---|---|---|
| Motor de datos | PostgreSQL en contenedor propio | Aísla el riesgo, permite demostrar el sistema sin modificar la base de datos del juego. |
| Organización | Cinco módulos del modelo 2.1: `auth`, `inventory`, `auction`, `finance` y `mail` | Los nombres corresponden a responsabilidades del dominio de subastas, no a nombres prestados. |
| Cobertura | Base de datos + API + presentación + documentación | Las cuatro capas DDD forman parte del objetivo académico; entregar solo SQL dejaría fuera la API. |
| Integración con WoW | Opcional y de solo lectura | `mod-auctionsim` requiere recompilar AzerothCore y no es necesario para la entrega. |

El detalle de cada decisión está en
[`docs/decisiones_alcance.md`](docs/decisiones_alcance.md).

---

## 2. Arquitectura y módulos

```text
FastAPI (presentation)
        ↓
Casos de uso (application)
        ↓
Entidades y reglas (domain)
        ↓
Repositorios y ORM (infrastructure)
        ↓
PostgreSQL
```

| Módulo | Tablas del modelo 2.1 | Responsabilidad | Superficie pública |
|---|---|---|---|
| `auth` | `jugador`, `personaje` (+ `auth_credencial`) | Cuentas, inicio de sesión, personajes, oro y panel del jugador | `/auth` y `/users/me` |
| `inventory` | `item`, `inventario` | Catálogo de objetos y existencias por personaje | `/inventory` |
| `auction` | `subasta`, `puja` | Publicación, pujas, compra directa, cierre y cancelación | `/auctions` |
| `finance` | `deposito`, `comision`, `transaccion` | Depósitos, comisiones y movimientos de oro | Módulo interno, sin endpoints |
| `mail` | `correo` | Buzón interno del personaje; entrega y cobro | `/mail` y `/users/me/mail` |

`finance` no expone API: `AuctionService` invoca a `FinanceService` al publicar,
pujar, comprar o cerrar una subasta. La comunicación entre módulos se realiza
siempre a través de servicios de aplicación.

**Autenticación.** El login usa la tabla técnica `auth_credencial` (hash
PBKDF2-HMAC-SHA256) sin modificar las diez tablas del modelo 2.1. La API emite
un JWT firmado con HS256; los endpoints de escritura toman el personaje del
token y, si no hay token, siguen aceptando el `id` del cuerpo en modo
demostración.

**Persistencia.** El esquema físico se define en SQL en `init.sql`. SQLAlchemy
se utiliza en la capa de infraestructura: `models_db.py` mapea cada tabla a una
clase Python y `repository_impl.py` ejecuta las consultas mediante una sesión.
El dominio y la capa de aplicación no dependen de SQLAlchemy ni de FastAPI.

---

## 3. Mapa rápido del código

Todos los archivos Python de `src/` comienzan con una cabecera de cinco líneas:

```python
# ============================================================================
# MÓDULO: auction  |  CAPA: domain  |  ARCHIVO: models.py
# QUÉ HACE: Entidades y reglas de negocio puras del módulo de subastas.
# DETALLE: clases: EstadoSubasta, EstadoPuja, Puja, Subasta
# ============================================================================
```

- **MÓDULO**: `auth`, `inventory`, `auction`, `finance` o `mail`. También
  aparecen `core` (configuración y base de datos), `integraciones/wow` y
  `aplicación` (`src/main.py`).
- **CAPA**: `domain`, `application`, `infrastructure`, `presentation`, además
  de `base`, `integración` y `composición`.
- **QUÉ HACE**: función del archivo en una frase.
- **DETALLE**: entidades, clases, funciones o endpoints que contiene.

Los archivos SQL usan el mismo esquema en comentarios `-- MÓDULO ...` y
`-- QUÉ HACE: ...`. La leyenda completa está en
[`docs/estructura_modulos.md`](docs/estructura_modulos.md).

---

## 4. Estructura del proyecto

```text
subastaWOW/
├── README.md
├── .env.example                 # plantilla de configuración (sin secretos)
├── docker-compose.yml
├── Dockerfile
├── init.sql                     # DDL puro del modelo 2.1
├── requirements.txt
├── docs/
│   ├── decisiones_alcance.md
│   ├── estructura_modulos.md
│   ├── integracion_wow.md
│   ├── modelo_conceptual.md
│   ├── modelo_logico.md
│   ├── modelo_subastas_2.1.drawio
│   ├── modelo_subastas_2.1.pdf
│   ├── modelo_conceptual_subastas.png
│   ├── modelo_logico_subastas.png
│   └── reglas_negocio.md
├── sql/
│   ├── 01_schema.sql            # copia manual de init.sql
│   ├── 02_seed.sql              # datos de demostración
│   └── 03_integracion_wow.sql   # migración y claves técnicas de WoW
├── src/
│   ├── main.py                  # composición de la API y montaje de la web
│   ├── core/                    # configuración, seguridad y sesión de base de datos
│   ├── integrations/wow/        # sincronización de solo lectura
│   ├── presentation/static/     # web: index.html, styles.css y app.js
│   └── modules/
│       ├── auth/                # jugador, personaje y credencial
│       │   ├── application/     # servicios y DTOs (+ casos_uso-orquestacion.txt)
│       │   ├── domain/          # entidades y reglas (+ reglas_negocio.txt)
│       │   ├── infrastructure/  # ORM, repositorios (+ implementacion_tecnica.txt)
│       │   └── presentation/    # routers y dependencia del token (+ capa_exposicion.txt)
│       ├── inventory/           # item, inventario
│       │   ├── application/
│       │   ├── domain/
│       │   ├── infrastructure/
│       │   └── presentation/
│       ├── auction/             # subasta, puja
│       │   ├── application/
│       │   ├── domain/
│       │   ├── infrastructure/
│       │   └── presentation/
│       ├── finance/             # depósito, comisión, transacción
│       │   ├── application/
│       │   ├── domain/
│       │   └── infrastructure/  # sin presentation: módulo interno
│       └── mail/                # correo
│           ├── application/
│           ├── domain/
│           ├── infrastructure/
│           └── presentation/
├── scripts/
│   └── demo_subastas.py         # demostración completa por terminal
├── tests/                       # 44 pruebas en 5 archivos + __init__.py
│   ├── test_auth.py
│   ├── test_auction.py
│   ├── test_modules.py
│   ├── test_structure.py
│   └── test_wow_sync.py
└── wow-server/                  # stack WoW de prueba, sin credenciales
```

Cada archivo lleva una cabecera `MÓDULO / CAPA / ARCHIVO / QUÉ HACE / DETALLE`,
explicada en la sección 3; el inventario completo está en
[`docs/estructura_modulos.md`](docs/estructura_modulos.md). `finance` no tiene
`presentation/` porque no expone endpoints. `auth` conserva cuatro documentos
`.txt` de apoyo: casos de uso, reglas de negocio, implementación técnica y
exposición de la capa de presentación.

---

## 5. Modelo de datos

Las diez tablas del modelo lógico 2.1 están repartidas entre los cinco módulos:

```text
JUGADOR (1) ──< (N) PERSONAJE
PERSONAJE (N) ──< INVENTARIO >── (M) ITEM
PERSONAJE (1) ──< (N) SUBASTA
ITEM (1) ──< (N) SUBASTA
SUBASTA (1) ──< (N) PUJA
PERSONAJE (1) ──< (N) PUJA
SUBASTA (1) ── (1) TRANSACCION
SUBASTA (1) ── (1) DEPOSITO
SUBASTA (1) ── (1) COMISION
PERSONAJE (1) ──< (N) CORREO
ITEM (1) ──< (N) CORREO
```

Decisiones relevantes del modelo:

- El oro pertenece a `personaje`, no a `jugador`.
- `personaje.nombre` es único.
- `transaccion` no repite `id_vendedor`: se deduce de `subasta`.
- `correo.estado` usa `pendiente`, `leido`, `cobrado` o `devuelto`.
- Cada bloque del DDL documenta módulo, PK, FK, cardinalidad y restricciones.

`wow_account_id`, `wow_guid` y `wow_entry` son columnas técnicas de la
integración con AzerothCore; no forman parte del modelo lógico 2.1.

La web integrada usa una tabla técnica más, `auth_credencial`, con una fila por
jugador (`id_jugador` único, `password_hash` y `fecha_actualizacion`). Guarda
el hash de la contraseña de la aplicación sin tocar las diez tablas del modelo.
Está incluida en `init.sql` y en `sql/01_schema.sql`; el seed crea las
contraseñas de demostración y la API la completa si el volumen ya existía.

Para abrir el diagrama, usa [diagrams.net](https://app.diagrams.net/) con
`docs/modelo_subastas_2.1.drawio`. Sus tres páginas son `modelo conceptual
subastas`, `modelo logico subastas` y `modulos`. También hay exportaciones en
PNG y PDF. Las versiones de lectura rápida son
[`docs/modelo_conceptual.md`](docs/modelo_conceptual.md) y
[`docs/modelo_logico.md`](docs/modelo_logico.md).

---

## 6. Reglas de negocio implementadas

- Depósito del **5 %** del precio de salida al publicar.
- Duraciones permitidas: **2, 8 o 24 horas**.
- Cada puja debe superar la actual en al menos **0.01** (1 cobre).
- El oro de la puja se retiene y se reembolsa al postor superado.
- La compra directa cierra la subasta y entrega el ítem por correo.
- Al vencer, gana la puja más alta; el pago del vendedor (importe menos la
  comisión del **5 %**) llega a su correo. Sin pujas, la subasta expira y el
  ítem se devuelve.
- El vendedor puede cancelar una subasta activa: se reembolsan las pujas y el
  ítem vuelve a su inventario.
- El correo de una compra registra el importe pagado en `oro` y en el asunto;
  el cobro del correo entrega el ítem u oro y lo marca como `cobrado`.
- El login valida la contraseña contra `auth_credencial` y emite un JWT; el
  panel `/users/me` reúne perfil, billetera, inventario, correo, pujas y
  publicaciones del personaje autenticado.
- `item.precio_base` equivale al “precio del vendedor” mostrado en la guía.
- `GET /auctions/` admite búsqueda por nombre (`q`), filtros por vendedor,
  comprador y objetos utilizables según el nivel del personaje, y orden por
  precio, rareza, nivel, tiempo restante o vendedor.
- Cada subasta expone `id_ganador_actual` y `tiempo_restante` en segundos.
- El ítem permanece retenido mientras la subasta está activa.

El listado completo está en [`docs/reglas_negocio.md`](docs/reglas_negocio.md).

---

## 7. API REST

La documentación interactiva está en `http://localhost:8002/docs`. Los
endpoints marcados como “sesión” leen el personaje del token
`Authorization: Bearer <token>`; sin token aceptan el `id` del cuerpo para
mantener los ejemplos de demostración.

| Método | Ruta | Descripción |
|---|---|---|
| `POST` | `/auth/register` | Crear cuenta, personaje y credencial. Devuelve el token. |
| `POST` | `/auth/sessions` | Iniciar sesión con correo y contraseña. Devuelve el token. |
| `GET` | `/auth/me` | Cuenta y personaje del token. |
| `GET` | `/auth/players` | Listar cuentas de jugador. |
| `GET` | `/auth/characters` | Listar personajes y su oro. |
| `GET` | `/auth/characters/{id}` | Detalle de un personaje. |
| `GET` | `/users/me` | Panel del personaje autenticado. |
| `GET` | `/users/me/wallet` | Oro disponible, retenido en pujas y total. |
| `GET` | `/users/me/inventory` | Inventario del personaje con datos del catálogo. |
| `GET` | `/users/me/mail` | Correo del personaje con el nombre del ítem. |
| `POST` | `/users/me/mail/{id}/claim` | Cobrar un correo (ítem u oro). |
| `GET` | `/users/me/bids` | Pujas del personaje con datos de la subasta. |
| `GET` | `/users/me/auctions` | Publicaciones del personaje. |
| `POST` | `/auctions/` | Publicar una subasta. Sesión o `id_vendedor`. |
| `GET` | `/auctions/` | Listar activas; admite `q`, `id_vendedor`, `id_comprador`, `id_personaje`, `usable` y `sort`. |
| `GET` | `/auctions/{id}` | Detalle de una subasta. |
| `POST` | `/auctions/{id}/bids` | Pujar (mínimo +0.01 sobre la puja actual). Sesión o `id_comprador`. |
| `GET` | `/auctions/{id}/bids` | Listar pujas; admite `id_comprador`. |
| `POST` | `/auctions/{id}/buy` | Compra directa. Sesión o `id_comprador`. |
| `POST` | `/auctions/{id}/close` | Cerrar una subasta vencida. |
| `POST` | `/auctions/{id}/cancel` | Cancelar una subasta propia. Sesión o `id_vendedor`. |
| `GET` | `/inventory/items` | Listar el catálogo de ítems. |
| `GET` | `/inventory/characters/{id}` | Inventario de un personaje. |
| `GET` | `/mail/{id_personaje}` | Correo de un personaje (solo lectura). |
| `GET` | `/` | Verificación de estado. |
| `GET` | `/ui/` | Interfaz web integrada. |

Valores aceptados en `sort`: `precio_asc`, `precio_desc`, `rareza`, `nivel`,
`tiempo` y `vendedor`. Para filtrar objetos utilizables se requiere
`usable=true` junto con `id_personaje`.

### Ejemplos

Iniciar sesión y guardar el token:

```bash
TOKEN=$(curl -s -X POST http://localhost:8002/auth/sessions \
  -H "Content-Type: application/json" \
  -d '{"email":"luis@example.com","password":"Test1234"}' \
  | python3 -c 'import sys,json; print(json.load(sys.stdin)["access_token"])')
```

Publicar una subasta autenticada (Luis vende Tela de lino, ítem 3):

```bash
curl -X POST http://localhost:8002/auctions/ \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "id_item": 3,
    "precio_salida": 10,
    "precio_compra_directa": 25,
    "duracion_horas": 24,
    "cantidad": 1
  }'
```

Buscar y ordenar (no requiere sesión):

```bash
curl "http://localhost:8002/auctions/?q=espada&sort=precio_asc"
curl "http://localhost:8002/auctions/?usable=true&id_personaje=1"
```

Pujar y comprar con la sesión de Aracely:

```bash
ARACELY=$(curl -s -X POST http://localhost:8002/auth/sessions \
  -H "Content-Type: application/json" \
  -d '{"email":"aracely@example.com","password":"Test1234"}' \
  | python3 -c 'import sys,json; print(json.load(sys.stdin)["access_token"])')

curl -X POST http://localhost:8002/auctions/1/bids \
  -H "Authorization: Bearer $ARACELY" \
  -H "Content-Type: application/json" \
  -d '{"monto": 120}'

curl -X POST http://localhost:8002/auctions/1/buy \
  -H "Authorization: Bearer $ARACELY" \
  -H "Content-Type: application/json" -d '{}'
```

Cobrar el correo del comprador (usar el `id_correo` real):

```bash
curl http://localhost:8002/users/me/mail \
  -H "Authorization: Bearer $ARACELY"
curl -X POST http://localhost:8002/users/me/mail/1/claim \
  -H "Authorization: Bearer $ARACELY"
```

Los identificadores `1` y `2` corresponden a los datos de demostración. Si la
base ya contiene otros registros, consulta los identificadores reales antes de
ejecutar los ejemplos.

---

## 8. Puesta en marcha

### Requisitos

- Docker y Docker Compose.

### Arranque

```bash
cd subastaWOW
cp .env.example .env   # solo si no existe .env
docker compose up -d --build
```

La API queda disponible en `http://localhost:8002` y Swagger en
`http://localhost:8002/docs`.

En el primer arranque, PostgreSQL ejecuta `init.sql` (solo DDL) y después
`sql/02_seed.sql` (datos de demostración). Si el volumen ya existe, estos
archivos no se vuelven a ejecutar.

### Verificación y parada

```bash
docker compose ps
curl http://localhost:8002/

docker compose down          # conserva el volumen
docker compose down -v       # elimina también la base de datos
```

El contenedor de PostgreSQL usa el puerto **5433** en el host y la API el
**8002**, para no interferir con otros servicios.

---

## 8.1 Web integrada

La interfaz web se sirve desde la misma API en `http://localhost:8002/ui/`
(`/app` redirige a esa ruta). Los archivos están en
`src/presentation/static/` y se montan como estáticos, así que no hace falta
un servidor aparte.

| Archivo | Función |
|---|---|
| `index.html` | Estructura de las pantallas: acceso, subastas, publicación, actividades, inventario y correo. |
| `styles.css` | Tema oscuro, tarjetas, formularios, avisos y diseño adaptable. |
| `app.js` | Cliente de la API: sesión JWT, búsqueda, pujas, compra, cobro y cancelación. |

La web permite:

- Crear una cuenta o iniciar sesión con `luis@example.com` o
  `aracely@example.com`, contraseña `Test1234`.
- Ver el oro disponible, el retenido en pujas y el total del personaje.
- Buscar subastas por nombre y ordenarlas por precio, rareza, nivel o cierre.
- Publicar un ítem del inventario con duración de 2, 8 o 24 horas, precio de
  salida y compra directa opcional.
- Pujar, comprar de inmediato y cancelar publicaciones propias.
- Revisar el correo, cobrar ítems u oro y ver el inventario actualizado.

El token se guarda en `localStorage` y se envía como
`Authorization: Bearer <token>`. No se envían correos electrónicos reales: el
buzón es la tabla `correo` del juego.

---

## 9. Pruebas y validación

```bash
python3 -m venv .venv
source .venv/bin/activate
pip install -r requirements.txt
pytest -q
```

La suite contiene **44 pruebas** y cubre:

- Hash de contraseñas y tokens de sesión (`tests/test_auth.py`).
- Reglas puras del dominio: duración, pujas, incremento mínimo, ganador actual,
  tiempo restante, cancelación, compra directa, depósito, comisión, cierre y
  expiración (`tests/test_auction.py`).
- Entidades de los cinco módulos (`tests/test_modules.py`).
- Estructura modular y pureza del DDL (`tests/test_structure.py`).
- Mapeo y sincronización de datos de WoW (`tests/test_wow_sync.py`).

Las pruebas no requieren PostgreSQL ni MySQL. Como validación adicional se
comprobó la compilación de los módulos, la carga del DDL y del seed en una base
temporal, y el flujo HTTP completo: login, perfil, billetera, publicación,
puja con reembolso, compra directa, cobro de correo y cancelación.

---

## 10. Integración con el servidor WoW

El servidor de prueba (AzerothCore + Docker + Tailscale + API) está documentado
en [`wow-server/README.md`](wow-server/README.md). Es una copia sin
credenciales: el código oficial de AzerothCore se obtiene con
`wow-server/scripts/setup-wow-server.sh`.

La API de subastas usa PostgreSQL y **no se conecta a WoW en tiempo de
ejecución**. La integración es un CLI de solo lectura que copia cuentas,
personajes, oro, ítems e inventario reales:

```bash
wow-server/scripts/sync-wow.sh --dry-run   # simular la operación
wow-server/scripts/sync-wow.sh             # aplicar la sincronización
wow-server/scripts/sync-wow.sh --skip-gold # conservar el oro de la demostración
```

El proceso nunca escribe en las tablas `acore_*`. Para una base ya creada,
aplica la migración:

```bash
docker exec -i subastaWOW-db sh -c \
  'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"' \
  < sql/03_integracion_wow.sql
```

Detalle completo en [`docs/integracion_wow.md`](docs/integracion_wow.md).

---

## 11. Aclaraciones técnicas

- **No se envían correos electrónicos.** El módulo `mail` representa el buzón
  interno del juego: inserta filas en `correo` para el `id_destinatario`. No hay
  SMTP ni notificaciones externas; `jugador.email` es únicamente un
  identificador único de la cuenta.
- **`.env.example`** es la plantilla de configuración de Docker. Se copia a
  `.env` (ignorado por Git), no contiene secretos ni direcciones de correo y
  debe conservarse en el repositorio para documentar las variables.
- **`origin`** es la URL de Git (`https://github.com/Lucifer5421/subastaWOW.git`),
  utilizada solo por `git push` y `git pull`. No contiene credenciales; la
  autenticación se gestiona con `gh`.
- **`mod-auctionsim`** es un complemento opcional de AzerothCore. La entrega
  actual cubre base de datos, API, documentación y sincronización de solo
  lectura; la entrega de objetos dentro del cliente requeriría este módulo o
  una integración SOAP.

---

## 12. Referencias

1. **Guía funcional de la casa de subastas:**
   [¿Cómo comprar y vender en la casa de subastas? WoW Classic](https://youtu.be/cNxya6UBwAo),
   dracdargent. Video tomado como guía de la clase para identificar los casos
   de uso de búsqueda, publicación, pujas, compra, correo y cancelación.
2. **Modelo lógico 2.1:** `docs/modelo_subastas_2.1.drawio` y su exportación en
   `docs/modelo_subastas_2.1.pdf`. Fuente de verdad de entidades, relaciones y
   asignación a módulos.
3. **Material de la clase:** transcripción de la sesión, documento de
   observaciones y sugerencias del ingeniero, y documento de actores de WoW.
4. **Documentación interna:** [estructura de módulos](docs/estructura_modulos.md),
   [reglas de negocio](docs/reglas_negocio.md),
   [decisiones de alcance](docs/decisiones_alcance.md) e
   [integración con WoW](docs/integracion_wow.md).

---


## 13. Manual de operación por terminal

Cada operación se presenta con un título, qué hace y el comando para copiar.
Los ejemplos usan los datos de demostración: Luis es el personaje `1` y Aracely
el `2`; las cuentas son `luis@example.com` y `aracely@example.com`, contraseña
`Test1234`. Las operaciones autenticadas usan un JWT guardado en una variable
`LUIS` o `ARACELY`. Los `id` corresponden a un seed limpio; si la base ya se
usó, reemplazarlos por los que devuelvan las listas.

### 13.1 Arranque y apagado

#### Prender la API de referencia (Python)
**De qué se encarga:** levanta PostgreSQL y la API FastAPI en Docker. La primera
vez ejecuta `init.sql` y el seed automáticamente.

```bash
cd subastaWOW
cp .env.example .env      # solo la primera vez
docker compose up -d --build
curl http://localhost:8002/
```

#### Apagar la API de referencia
**De qué se encarga:** detiene los contenedores y conserva los datos de la base.

```bash
docker compose down
```

#### Apagar y borrar la base de la API Python
**De qué se encarga:** detiene todo y elimina el volumen; el próximo arranque
vuelve a crear el esquema y los datos de demostración.

```bash
docker compose down -v
```

#### Ver los logs de la API Python
**De qué se encarga:** muestra en vivo los mensajes de la API para diagnosticar
errores.

```bash
docker compose logs -f auction-app
```

#### Reiniciar la base de la API Python
**De qué se encarga:** borra los datos y deja la base como recién creada.

```bash
docker compose down -v
docker compose up -d --build
```

#### Prender el servidor WoW
**De qué se encarga:** levanta la base MySQL, el login y el mundo. La
configuración desplegada está en `~/preyecro_docker/azerothcore-wotlk`; la parte
custom versionada está en `wow-server/`.

```bash
cd ~/preyecro_docker/azerothcore-wotlk
docker compose up -d ac-database ac-authserver ac-worldserver
docker compose ps
```

#### Ver los logs del servidor WoW
**De qué se encarga:** muestra en vivo el login y el mundo para detectar
errores de conexión.

```bash
docker logs -f ac-authserver
docker logs -f ac-worldserver
```

#### Apagar el servidor WoW
**De qué se encarga:** detiene el login y el mundo; la base se puede dejar
encendida o apagar aparte.

```bash
cd ~/preyecro_docker/azerothcore-wotlk
docker compose stop ac-worldserver ac-authserver
```

#### Comprobar la cuenta NELISA y el realm
**De qué se encarga:** verifica que la cuenta esté desbloqueada y que el realm
apunte a la IP y puerto correctos.

```bash
PW=$(grep DOCKER_DB_ROOT_PASSWORD .env | cut -d= -f2-)
docker exec ac-database mysql -uroot -p"$PW" -e \
  "SELECT username,locked,failed_logins FROM acore_auth.account WHERE username='NELISA';
   SELECT name,address,port,flag FROM acore_auth.realmlist;"
```

#### Corregir el realm si aparece offline
**De qué se encarga:** pone el realm en línea (`flag=0`) y reinicia el login.
El valor `2` significa offline.

```bash
PW=$(grep DOCKER_DB_ROOT_PASSWORD .env | cut -d= -f2-)
docker exec ac-database mysql -uroot -p"$PW" -e \
  "UPDATE acore_auth.realmlist SET flag=0 WHERE id=1;"
docker restart ac-authserver
```

### 13.2 Operar la API Python (puerto 8002)

#### Iniciar sesión y guardar los tokens
**De qué se encarga:** obtiene el JWT de Luis y de Aracely para autenticar las
operaciones de escritura y el panel propio.

```bash
LUIS=$(curl -s -X POST http://localhost:8002/auth/sessions \
  -H "Content-Type: application/json" \
  -d '{"email":"luis@example.com","password":"Test1234"}' \
  | python3 -c 'import sys,json; print(json.load(sys.stdin)["access_token"])')

ARACELY=$(curl -s -X POST http://localhost:8002/auth/sessions \
  -H "Content-Type: application/json" \
  -d '{"email":"aracely@example.com","password":"Test1234"}' \
  | python3 -c 'import sys,json; print(json.load(sys.stdin)["access_token"])')
```

#### Ver el catálogo de ítems
**De qué se encarga:** lista todos los ítems con rareza, nivel requerido y
precio base.

```bash
curl -s http://localhost:8002/inventory/items | jq
```

#### Buscar subastas por nombre
**De qué se encarga:** busca coincidencias por nombre de ítem y permite ordenar
el resultado.

```bash
curl -s "http://localhost:8002/auctions/?q=espada&sort=precio_asc" | jq
```

#### Filtrar por vendedor o comprador
**De qué se encarga:** muestra las subastas publicadas por un personaje o en
las que participó como comprador.

```bash
curl -s "http://localhost:8002/auctions/?id_vendedor=1" | jq
curl -s "http://localhost:8002/auctions/?id_comprador=2" | jq
```

#### Filtrar ítems usables
**De qué se encarga:** descarta las subastas cuyo nivel requerido supera al del
personaje.

```bash
curl -s "http://localhost:8002/auctions/?usable=true&id_personaje=2" | jq
```

#### Ver el detalle de una subasta
**De qué se encarga:** muestra estado, precio actual, ganador y tiempo
restante.

```bash
curl -s http://localhost:8002/auctions/1 | jq
```

#### Ver el historial de pujas
**De qué se encarga:** lista las ofertas de una subasta con comprador, monto,
estado y fecha.

```bash
curl -s http://localhost:8002/auctions/1/bids | jq
```

#### Ver el inventario de un personaje
**De qué se encarga:** muestra los ítems y cantidades que tiene un personaje.

```bash
curl -s http://localhost:8002/inventory/characters/1 | jq
```

#### Ver los personajes y su oro
**De qué se encarga:** lista los personajes con nivel, clase y oro disponible.

```bash
curl -s http://localhost:8002/auth/characters | jq
```

#### Ver el correo de un personaje
**De qué se encarga:** muestra los correos generados por compras, ventas,
expiraciones y devoluciones.

```bash
curl -s http://localhost:8002/mail/2 | jq
```

#### Vender (publicar una subasta)
**De qué se encarga:** retiene el ítem del inventario, cobra el depósito del
5 % del precio de salida y publica la subasta a nombre del personaje con
sesión.

```bash
curl -s -X POST http://localhost:8002/auctions/ \
  -H "Authorization: Bearer $LUIS" \
  -H "Content-Type: application/json" \
  -d '{
    "id_item": 3,
    "precio_salida": 10,
    "precio_compra_directa": 25,
    "duracion_horas": 24,
    "cantidad": 1
  }' | jq
```

#### Pujar
**De qué se encarga:** retiene el oro de la oferta y reembolsa a los postores
superados. La puja mínima es la actual + 0.01.

```bash
curl -s -X POST http://localhost:8002/auctions/1/bids \
  -H "Authorization: Bearer $ARACELY" \
  -H "Content-Type: application/json" \
  -d '{"monto": 120}' | jq
```

#### Comprar ya
**De qué se encarga:** cierra la subasta al instante al precio de compra
directa y genera el correo del comprador.

```bash
curl -s -X POST http://localhost:8002/auctions/1/buy \
  -H "Authorization: Bearer $ARACELY" \
  -H "Content-Type: application/json" -d '{}' | jq
```

#### Cerrar una subasta vencida
**De qué se encarga:** adjudica la puja ganadora o marca la subasta como
expirada, y genera el correo correspondiente.

```bash
curl -s -X POST http://localhost:8002/auctions/1/close | jq
```

#### Cancelar una subasta propia
**De qué se encarga:** reembolsa las pujas activas y devuelve el ítem al
inventario del vendedor autenticado.

```bash
curl -s -X POST http://localhost:8002/auctions/2/cancel \
  -H "Authorization: Bearer $LUIS" \
  -H "Content-Type: application/json" -d '{}' | jq
```

El cobro del correo y las actividades del personaje se explican en la sección
13.3.

### 13.3 Operar la web y el panel propio

#### Abrir la web de subastas
**De qué se encarga:** abre en el navegador la interfaz que sirve la propia API;
desde ahí se inicia sesión, se busca, se publica, se puja, se compra y se cobra
el correo.

```bash
xdg-open http://localhost:8002/ui/
```

#### Crear una cuenta nueva
**De qué se encarga:** registra jugador, primer personaje y credencial, y
devuelve un token. La cuenta nueva recibe 1000 de oro.

```bash
curl -s -X POST http://localhost:8002/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "nombre": "Demo",
    "email": "demo@example.com",
    "password": "Test1234",
    "personaje": "Demo",
    "nivel": 1,
    "clase": "Aventurero"
  }' | jq
```

#### Ver el perfil autenticado
**De qué se encarga:** muestra la cuenta y el personaje asociados al token.

```bash
curl -s http://localhost:8002/auth/me   -H "Authorization: Bearer $LUIS" | jq
```

#### Ver la billetera
**De qué se encarga:** muestra el oro disponible, el retenido en pujas activas y
el total del personaje.

```bash
curl -s http://localhost:8002/users/me/wallet   -H "Authorization: Bearer $ARACELY" | jq
```

#### Ver mi inventario
**De qué se encarga:** lista los ítems del personaje con rareza, nivel requerido,
precio base y cantidad.

```bash
curl -s http://localhost:8002/users/me/inventory   -H "Authorization: Bearer $LUIS" | jq
```

#### Ver mi correo
**De qué se encarga:** muestra los correos pendientes y cobrados, con el nombre
del ítem y el oro registrado.

```bash
curl -s http://localhost:8002/users/me/mail   -H "Authorization: Bearer $ARACELY" | jq
```

#### Cobrar un correo
**De qué se encarga:** pasa el ítem al inventario y/o acredita el oro del correo.
Usar el `id_correo` real que devuelve la lista.

```bash
curl -s -X POST http://localhost:8002/users/me/mail/1/claim   -H "Authorization: Bearer $ARACELY" | jq
```

#### Ver mis pujas
**De qué se encarga:** muestra las ofertas del personaje con el estado de la
subasta y el ítem.

```bash
curl -s http://localhost:8002/users/me/bids   -H "Authorization: Bearer $ARACELY" | jq
```

#### Ver mis publicaciones
**De qué se encarga:** muestra las subastas que publicó el personaje en
cualquier estado.

```bash
curl -s http://localhost:8002/users/me/auctions   -H "Authorization: Bearer $LUIS" | jq
```

### 13.4 Consultas SQL de solo lectura

#### Entrar a la base de la API Python
**De qué se encarga:** abre `psql` sobre el PostgreSQL del puerto 5433.

```bash
docker exec -it subastaWOW-db psql -U wow_auction_user -d wow_auctions
```

#### Buscar subastas por ítem
**De qué se encarga:** consulta las subastas activas cuyo nombre coincide.

```sql
SELECT s.id_subasta, i.nombre, s.estado, s.precio_salida, s.fecha_fin
FROM subasta s
JOIN item i ON i.id_item = s.id_item
WHERE s.estado = 'activa' AND i.nombre ILIKE '%espada%';
```

#### Ver las pujas de una subasta
**De qué se encarga:** lista las ofertas con comprador, monto y estado.

```sql
SELECT p.id_puja, per.nombre, p.monto, p.estado, p.fecha
FROM puja p
JOIN personaje per ON per.id_personaje = p.id_comprador
WHERE p.id_subasta = 1
ORDER BY p.fecha DESC;
```

#### Ver el oro por personaje
**De qué se encarga:** muestra el saldo disponible de cada personaje.

```sql
SELECT id_personaje, nombre, oro FROM personaje ORDER BY id_personaje;
```

Salir de `psql` con `\q`. Usar SQL **solo para leer**: si se escribe a mano se
saltean el depósito, la comisión, el escrow y la generación de correo.

### 13.5 Errores comunes

| Síntoma | Causa y solución |
|---|---|
| `jq: command not found` | Instalar con `sudo apt install jq`. |
| `401` en la API | Token ausente o vencido: volver a iniciar sesión y regenerar `LUIS` o `ARACELY`. |
| `409` al registrarse | El correo o el nombre del personaje ya existen. |
| `400` al pujar o comprar | Es una subasta propia, ya venció, no tiene compra directa o el monto no supera la puja actual + 0.01. |
| `No valid realms specified` | `realmlist.flag` en `2`: corregirlo a `0` y reiniciar `ac-authserver`. |
| La web no refleja un cambio | Recargar con `Ctrl+F5`; el contenedor recarga `src/` automáticamente. |
| La web queda en la pantalla de acceso | El token venció o se borró: iniciar sesión de nuevo. |

### 13.6 Demostración completa en vivo

#### Ejecutar todos los flujos desde la terminal
**De qué se encarga:** enciende el servidor, ejecuta las 44 pruebas y recorre
catálogo, qué está en venta, tiempo restante, publicación, pujas, reembolso,
compra directa, correo, cancelación y expiración, mostrando cada resultado en
pantalla.

```bash
python3 scripts/demo_subastas.py --reset
```

`--reset` elimina el volumen de PostgreSQL y parte del seed limpio; sin esa
opción se conserva la base actual. `--rapido` omite las pausas de demostración.
Al terminar, la web queda disponible en `http://localhost:8002/ui/`.
