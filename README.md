# ProyectoX — Sistema de subastas para WoW Classic

**Informe técnico — Módulo de Base de Datos**

---

## Resumen ejecutivo

ProyectoX implementa un sistema de subastas inspirado en la casa de subastas de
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
| Stack | Python 3.11, FastAPI, SQLAlchemy 2, PostgreSQL 15, Docker Compose |
| Entregable | Base de datos, API, documentación técnica y pruebas automatizadas |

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
| `auth` | `jugador`, `personaje` | Cuentas, personajes y oro disponible | `/auth` |
| `inventory` | `item`, `inventario` | Catálogo de objetos y existencias por personaje | `/inventory` |
| `auction` | `subasta`, `puja` | Publicación, pujas, compra directa, cierre y cancelación | `/auctions` |
| `finance` | `deposito`, `comision`, `transaccion` | Depósitos, comisiones y movimientos de oro | Módulo interno, sin endpoints |
| `mail` | `correo` | Buzón interno del personaje | `/mail` |

`finance` no expone API: `AuctionService` invoca a `FinanceService` al publicar,
pujar, comprar o cerrar una subasta. La comunicación entre módulos se realiza
siempre a través de servicios de aplicación.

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
proyectoX/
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
│   ├── main.py                  # composición de la API
│   ├── core/                    # configuración y sesión de base de datos
│   ├── integrations/wow/        # sincronización de solo lectura
│   └── modules/
│       ├── auth/                # jugador, personaje
│       │   ├── application/     # servicios y DTOs (+ casos_uso-orquestacion.txt)
│       │   ├── domain/          # entidades y reglas (+ reglas_negocio.txt)
│       │   ├── infrastructure/  # ORM, repositorios (+ implementacion_tecnica.txt)
│       │   └── presentation/    # router (+ capa_exposicion.txt)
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
├── tests/                       # 40 pruebas en 4 archivos + __init__.py
│   ├── test_auction.py
│   ├── test_modules.py
│   ├── test_structure.py
│   └── test_wow_sync.py
├── subastaya/                   # aplicación web .NET adaptada al modelo 2.1
│   ├── SubastaYa.sln
│   ├── frontend/                # HTML + Bootstrap + JavaScript
│   └── src/
│       ├── SubastaYa.Domain/        # entidades, enums y reglas
│       ├── SubastaYa.Infrastructure/# EF Core, configuraciones, migración y seed
│       └── SubastaYa.Api/           # API REST, JWT, SignalR y worker de cierre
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

La aplicación web de `subastaya/` agrega una tabla técnica más,
`auth_credencial`, con una fila por jugador (`id_jugador` único, `password_hash`
y `fecha_actualizacion`). Guarda el hash de la contraseña de la aplicación sin
tocar las diez tablas del modelo. Está incluida en `init.sql` y en
`sql/01_schema.sql`, y la migración de EF Core la crea junto con el resto.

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
- Al vencer, gana la puja más alta; el vendedor recibe el importe menos la
  comisión del **5 %**. Sin pujas, la subasta expira y el ítem se devuelve.
- El vendedor puede cancelar una subasta activa: se reembolsan las pujas y el
  ítem vuelve a su inventario.
- El correo de una compra registra el importe pagado en `oro` y en el asunto.
- `item.precio_base` equivale al “precio del vendedor” mostrado en la guía.
- `GET /auctions/` admite búsqueda por nombre (`q`), filtros por vendedor,
  comprador y objetos utilizables según el nivel del personaje, y orden por
  precio, rareza, nivel, tiempo restante o vendedor.
- Cada subasta expone `id_ganador_actual` y `tiempo_restante` en segundos.
- El ítem permanece retenido mientras la subasta está activa.

El listado completo está en [`docs/reglas_negocio.md`](docs/reglas_negocio.md).

---

## 7. API REST

| Método | Ruta | Descripción |
|---|---|---|
| `POST` | `/auctions/` | Publicar una subasta. |
| `GET` | `/auctions/` | Listar activas; admite `q`, `id_vendedor`, `id_comprador`, `id_personaje`, `usable` y `sort`. |
| `GET` | `/auctions/{id}` | Detalle de una subasta. |
| `POST` | `/auctions/{id}/bids` | Pujar (mínimo +0.01 sobre la puja actual). |
| `GET` | `/auctions/{id}/bids` | Listar pujas; admite `id_comprador`. |
| `POST` | `/auctions/{id}/buy` | Compra directa. |
| `POST` | `/auctions/{id}/close` | Cerrar una subasta vencida. |
| `POST` | `/auctions/{id}/cancel` | Cancelar una subasta propia (cuerpo: `id_vendedor`). |
| `GET` | `/auth/players` | Listar cuentas de jugador. |
| `GET` | `/auth/characters` | Listar personajes y su oro. |
| `GET` | `/auth/characters/{id}` | Detalle de un personaje. |
| `GET` | `/inventory/items` | Listar el catálogo de ítems. |
| `GET` | `/inventory/characters/{id}` | Inventario de un personaje. |
| `GET` | `/mail/{id_personaje}` | Correo de un personaje. |
| `GET` | `/` | Verificación de estado. |

Valores aceptados en `sort`: `precio_asc`, `precio_desc`, `rareza`, `nivel`,
`tiempo` y `vendedor`. Para filtrar objetos utilizables se requiere
`usable=true` junto con `id_personaje`.

### Ejemplos

Publicar una subasta (Luis vende Tela de lino, ítem 3):

```bash
curl -X POST http://localhost:8002/auctions/ \
  -H "Content-Type: application/json" \
  -d '{
    "id_vendedor": 1,
    "id_item": 3,
    "precio_salida": 10,
    "precio_compra_directa": 25,
    "duracion_horas": 24,
    "cantidad": 1
  }'
```

Buscar y ordenar:

```bash
curl "http://localhost:8002/auctions/?q=espada&sort=precio_asc"
curl "http://localhost:8002/auctions/?usable=true&id_personaje=1"
```

Pujar y comprar:

```bash
curl -X POST http://localhost:8002/auctions/1/bids \
  -H "Content-Type: application/json" \
  -d '{"id_comprador": 2, "monto": 120}'

curl -X POST http://localhost:8002/auctions/1/buy \
  -H "Content-Type: application/json" \
  -d '{"id_comprador": 2}'
```

Consultar el correo del comprador:

```bash
curl http://localhost:8002/mail/2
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
cd proyectoX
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

## 8.1 Aplicación web SubastaYa (.NET)

`subastaya/` es una aplicación web completa que usa **las mismas diez tablas**
del modelo 2.1 (más `auth_credencial`) y expone una API REST y una interfaz
navegable. No reemplaza a la API de referencia en Python: convive con ella y
sirve como implementación funcional del modelo.

### Tecnologías

- .NET 10 / ASP.NET Core, EF Core y Npgsql.
- PostgreSQL 16.
- JWT para autenticación y SignalR para las ofertas en vivo.
- Frontend estático con Bootstrap 5 y JavaScript sin framework.

### Estructura

```text
subastaya/
├── SubastaYa.sln
├── docker-compose.yml          # PostgreSQL 16 + pgAdmin
├── frontend/                   # catálogo, publicar, mi personaje, actividades y detalle
└── src/
    ├── SubastaYa.Domain/       # entidades, enums, ReglasSubasta y Tiempo
    ├── SubastaYa.Infrastructure/
    │   ├── Persistencia/       # AppDbContext y ConsultasBloqueadas (FOR UPDATE)
    │   ├── Configuraciones/    # mapeo exacto de tablas, columnas y CHECK
    │   ├── Migraciones/        # InicialModelo21
    │   └── Seed/               # datos de demostración
    └── SubastaYa.Api/
        ├── Controllers/        # auth, users, items, inventory, auctions, bids, wallets, mail
        ├── Servicios/          # reglas de negocio y transacciones
        ├── DTOs/               # contratos de entrada y salida
        ├── Hubs/               # hub de SignalR
        └── Workers/            # cierre automático de subastas vencidas
```

### Correspondencia con el modelo

| Concepto de la app | Tablas del modelo 2.1 |
|---|---|
| Cuenta y personaje | `jugador`, `personaje` (+ `auth_credencial`) |
| Catálogo e inventario | `item`, `inventario` |
| Publicación y ofertas | `subasta`, `puja` |
| Dinero | `personaje.oro`, `deposito`, `comision`, `transaccion` |
| Entrega y devolución | `correo` |

- El login usa `auth_credencial.password_hash` (PBKDF2); el JWT lleva el
  `id_jugador` en `sub` y el `id_personaje` en un claim propio.
- La rareza del ítem (`comun`, `poco_comun`, `raro`, `epica`, `legendaria`) se
  guarda en `item.rareza`; no existe una tabla de categorías.
- El oro del comprador se descuenta al ofertar. Al ser superado se le devuelve
  automáticamente; el vendedor cobra por correo, no de forma directa.
- La concurrencia se resuelve con `SELECT ... FOR UPDATE` sobre la subasta, el
  personaje y el correo, porque el modelo no tiene columnas de versión.
- `deposito` es la garantía del vendedor (5 % del precio de salida, no
  reembolsable). `comision` es el 5 % del monto final.
- La entrega del ítem comprado y el pago al vendedor se reclaman desde el
  buzón (`POST /api/v1/users/me/mail/{id}/claim`). No se envían correos reales.

### Configuración y arranque

Requiere el SDK de .NET 10. Los secretos no se versionan: se cargan con
`dotnet user-secrets` o variables de entorno.

```bash
cd subastaya
docker compose up -d           # PostgreSQL en 5432 y pgAdmin en 5050

export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$PATH:$HOME/.dotnet/tools"
export ASPNETCORE_ENVIRONMENT=Development

dotnet user-secrets set "ConnectionStrings:Default" \
  "Host=localhost;Port=5432;Database=subastaya;Username=subastaya;Password=subastaya_dev" \
  --project src/SubastaYa.Api
dotnet user-secrets set "Jwt:Clave" "<clave-local-de-al-menos-32-caracteres>" \
  --project src/SubastaYa.Api

dotnet ef database update \
  --project src/SubastaYa.Infrastructure --startup-project src/SubastaYa.Api
dotnet run --project src/SubastaYa.Api --no-launch-profile \
  --urls http://127.0.0.1:5093
```

La API queda en `http://127.0.0.1:5093` y el frontend se sirve como archivos
estáticos (por ejemplo, `python3 -m http.server 5500` dentro de `frontend/`).
En `Development` se cargan los datos de demostración: `luis@example.com` y
`aracely@example.com`, contraseña `Test1234`.

### Rutas principales

| Método | Ruta | Descripción |
|---|---|---|
| `POST` | `/api/v1/auth/sessions` | Iniciar sesión y obtener el JWT. |
| `POST` | `/api/v1/users` | Registrar jugador y personaje. |
| `GET` | `/api/v1/users/me` | Datos del jugador y su personaje. |
| `GET` | `/api/v1/items` | Catálogo de ítems. |
| `GET` | `/api/v1/users/me/inventory` | Inventario del personaje. |
| `GET` | `/api/v1/users/me/mail` | Buzón del personaje. |
| `POST` | `/api/v1/users/me/mail/{id}/claim` | Cobrar ítem u oro de un correo. |
| `GET` | `/api/v1/auctions` | Listar subastas con filtros y paginación. |
| `POST` | `/api/v1/auctions` | Publicar una subasta desde el inventario. |
| `GET` | `/api/v1/auctions/{id}` | Detalle de una subasta. |
| `POST` | `/api/v1/auctions/{id}/bids` | Ofertar. |
| `POST` | `/api/v1/auctions/{id}/buy` | Compra directa. |
| `POST` | `/api/v1/auctions/{id}/cancel` | Cancelar una subasta propia. |
| `GET` | `/api/v1/wallets/me` | Oro disponible, comprometido y total. |
| `GET` | `/api/v1/users/me/bids` | Subastas en las que participó. |
| `GET` | `/api/v1/users/me/auctions` | Subastas que publicó. |

El hub de SignalR está en `/hubs/subastas` y emite `NuevaPuja`,
`SubastaFinalizada` y `SubastaCancelada`. `AdjudicacionWorker` cierra las
subastas vencidas de forma idempotente y genera el correo correspondiente.

---

## 9. Pruebas y validación

```bash
python3 -m venv .venv
source .venv/bin/activate
pip install -r requirements.txt
pytest -q
```

La suite contiene **40 pruebas** y cubre:

- Reglas puras del dominio: duración, pujas, incremento mínimo, ganador actual,
  tiempo restante, cancelación, compra directa, depósito, comisión, cierre y
  expiración (`tests/test_auction.py`).
- Entidades de los cinco módulos (`tests/test_modules.py`).
- Estructura modular y pureza del DDL (`tests/test_structure.py`).
- Mapeo y sincronización de datos de WoW (`tests/test_wow_sync.py`).

Las pruebas no requieren PostgreSQL ni MySQL. Como validación adicional se
comprobó la compilación de los módulos, la carga del DDL y del seed en una base
temporal, y las respuestas HTTP de los endpoints.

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
docker exec -i proyectoX-db sh -c \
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
- **`origin`** es la URL de Git (`https://github.com/Lucifer5421/proyectoX.git`),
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

Esta sección reúne los comandos para prender, apagar y operar el proyecto
completo sin abrir el navegador. Los ejemplos usan los datos de demostración:
en la API Python, Luis es el personaje `1` y Aracely el `2`; en la aplicación
.NET, `luis@example.com` y `aracely@example.com` (contraseña `Test1234`).

### 13.1 Arranque y apagado

#### API de referencia (Python + PostgreSQL)

```bash
cd proyectoX
cp .env.example .env          # solo la primera vez
docker compose up -d --build

docker compose ps
curl http://localhost:8002/   # {"status":"running",...}
```

- Swagger: `http://localhost:8002/docs`.
- Logs: `docker compose logs -f auction-app`.
- Apagar conservando los datos: `docker compose down`.
- Apagar y borrar la base (el próximo arranque vuelve a ejecutar `init.sql` y
  `sql/02_seed.sql`): `docker compose down -v`.

#### Aplicación .NET SubastaYa

```bash
cd proyectoX/subastaya
docker compose up -d db

export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$PATH:$HOME/.dotnet/tools"
export ASPNETCORE_ENVIRONMENT=Development

dotnet ef database update -p src/SubastaYa.Infrastructure -s src/SubastaYa.Api
dotnet run --project src/SubastaYa.Api --no-launch-profile \
  --urls http://127.0.0.1:5093
```

En otra terminal, el frontend:

```bash
cd proyectoX/subastaya/frontend
python3 -m http.server 5500 --bind 127.0.0.1
```

- API y Swagger: `http://127.0.0.1:5093/swagger`.
- Apagar: `Ctrl+C` en cada terminal y `docker compose stop db`.
- Después de cambiar código: `dotnet build SubastaYa.sln` y reiniciar la API.
- Reiniciar la base: detener la API, ejecutar
  `docker exec subastaya-db psql -U subastaya -d subastaya -c 'DROP SCHEMA public CASCADE; CREATE SCHEMA public;'`,
  `dotnet ef database update ...` y volver a arrancar (el seed se carga solo).

#### Servidor WoW

La configuración desplegada vive en `~/preyecro_docker/azerothcore-wotlk`; la
parte custom versionada está en `wow-server/`.

```bash
cd ~/preyecro_docker/azerothcore-wotlk
docker compose up -d ac-database ac-authserver ac-worldserver
docker compose ps
```

- Login `3724` y mundo `8085`, publicados en la IP de Tailscale.
- Logs: `docker logs -f ac-authserver` y `docker logs -f ac-worldserver`.
- Apagar: `docker compose stop ac-worldserver ac-authserver`.
- Apagar todo, incluida la base: `docker compose stop`.

Comprobar cuenta y realm:

```bash
PW=$(grep DOCKER_DB_ROOT_PASSWORD .env | cut -d= -f2-)
docker exec ac-database mysql -uroot -p"$PW" -e \
  "SELECT username,locked,failed_logins FROM acore_auth.account WHERE username='NELISA';
   SELECT name,address,port,flag FROM acore_auth.realmlist;"
```

`flag=0` significa **en línea**. Si aparece `2` (offline):

```bash
docker exec ac-database mysql -uroot -p"$PW" -e \
  "UPDATE acore_auth.realmlist SET flag=0 WHERE id=1;"
docker restart ac-authserver
```

### 13.2 Operar la API Python (puerto 8002)

Las respuestas devuelven los importes como texto (`"100.00"`). Los
identificadores de los ejemplos corresponden al seed; si la base ya tiene otros
registros, consultarlos antes con `GET /auth/characters` y
`GET /inventory/items`.

#### Buscar ítems y subastas

```bash
# Catálogo completo de ítems
curl -s http://localhost:8002/inventory/items | jq

# Buscar por nombre y ordenar
curl -s "http://localhost:8002/auctions/?q=espada&sort=precio_asc" | jq
curl -s "http://localhost:8002/auctions/?q=tela&sort=tiempo" | jq

# Filtrar por vendedor o por comprador (ids de personaje)
curl -s "http://localhost:8002/auctions/?id_vendedor=1" | jq
curl -s "http://localhost:8002/auctions/?id_comprador=2" | jq

# Solo ítems que el personaje puede usar según su nivel
curl -s "http://localhost:8002/auctions/?usable=true&id_personaje=2" | jq

# Detalle, pujas, inventario, personajes y correo
curl -s http://localhost:8002/auctions/1 | jq
curl -s http://localhost:8002/auctions/1/bids | jq
curl -s http://localhost:8002/inventory/characters/1 | jq
curl -s http://localhost:8002/auth/characters | jq
curl -s http://localhost:8002/mail/2 | jq
```

Valores de `sort`: `precio_asc`, `precio_desc`, `rareza`, `nivel`, `tiempo` y
`vendedor`.

#### Vender (publicar)

Luis (personaje `1`) publica 1 Tela de lino (ítem `3`) con salida 10 y compra
directa 25:

```bash
curl -s -X POST http://localhost:8002/auctions/ \
  -H "Content-Type: application/json" \
  -d '{
    "id_vendedor": 1,
    "id_item": 3,
    "precio_salida": 10,
    "precio_compra_directa": 25,
    "duracion_horas": 24,
    "cantidad": 1
  }' | jq
```

El ítem debe estar en el inventario; se retiene al publicar y se cobra un
depósito del **5 %** del precio de salida. `precio_compra_directa` es opcional.

#### Pujar

```bash
curl -s -X POST http://localhost:8002/auctions/2/bids \
  -H "Content-Type: application/json" \
  -d '{"id_comprador": 2, "monto": 10.01}' | jq
```

La puja mínima es la actual + 0.01. El oro se retiene y se devuelve si otro
postor supera la oferta.

#### Comprar ya

```bash
curl -s -X POST http://localhost:8002/auctions/2/buy \
  -H "Content-Type: application/json" \
  -d '{"id_comprador": 2}' | jq
```

#### Cerrar una subasta vencida

```bash
curl -s -X POST http://localhost:8002/auctions/1/close | jq
```

Devuelve la puja ganadora o `null` si expiró sin ofertas, y genera el correo.

#### Cancelar una subasta propia

```bash
curl -s -X POST http://localhost:8002/auctions/2/cancel \
  -H "Content-Type: application/json" \
  -d '{"id_vendedor": 1}' | jq
```

Reembolsa las pujas activas y devuelve el ítem al inventario.

> En esta API de referencia el correo es de solo lectura: sirve para verificar
> la entrega. La aplicación .NET sí permite cobrarlo desde la web o la API.

### 13.3 Operar la aplicación .NET (puerto 5093)

Primero se guardan los tokens de la sesión actual de la terminal. Los `id` de
los ejemplos corresponden a un seed limpio: si la base ya se usó, reemplazarlos
por los que devuelvan las listas (por ejemplo, `GET /auctions`).

```bash
API=http://localhost:5093/api/v1

LUIS=$(curl -s -X POST "$API/auth/sessions" \
  -H 'Content-Type: application/json' \
  -d '{"email":"luis@example.com","password":"Test1234"}' | jq -r .token)

ARACELY=$(curl -s -X POST "$API/auth/sessions" \
  -H 'Content-Type: application/json' \
  -d '{"email":"aracely@example.com","password":"Test1234"}' | jq -r .token)
```

```bash
# Catálogo y búsqueda
curl -s "$API/items" | jq
curl -s "$API/auctions?busqueda=espada&estado=activa" | jq
curl -s "$API/auctions?rareza=raro&precioMax=3000&orden=precio_asc" | jq

# Inventario y publicación
curl -s "$API/users/me/inventory" -H "Authorization: Bearer $LUIS" | jq
curl -s -X POST "$API/auctions" -H "Authorization: Bearer $LUIS" \
  -H 'Content-Type: application/json' \
  -d '{"idItem":3,"cantidad":1,"precioSalida":200,
       "precioCompraDirecta":400,"duracionHoras":24}' | jq

# Pujar y comprar
curl -s -X POST "$API/auctions/2/bids" -H "Authorization: Bearer $LUIS" \
  -H 'Content-Type: application/json' -d '{"monto":150}' | jq
curl -s -X POST "$API/auctions/1/buy" -H "Authorization: Bearer $ARACELY" | jq

# Oro, correo y cobro
curl -s "$API/wallets/me" -H "Authorization: Bearer $ARACELY" | jq
curl -s "$API/users/me/mail" -H "Authorization: Bearer $ARACELY" | jq
curl -s -X POST "$API/users/me/mail/2/claim" \
  -H "Authorization: Bearer $ARACELY" | jq

# Cancelar una subasta propia y ver actividades
curl -s "$API/users/me/auctions" -H "Authorization: Bearer $LUIS" | jq
curl -s -X POST "$API/auctions/4/cancel" -H "Authorization: Bearer $LUIS" | jq
curl -s "$API/users/me/bids" -H "Authorization: Bearer $ARACELY" | jq
```

El `4` de la cancelación es solo un ejemplo: usar el `id` de una subasta
`activa` propia. Lo mismo vale para el `2` del cobro de correo: usar el `id`
real que devuelve `GET /users/me/mail`.

Filtros de `/auctions`: `busqueda`, `estado`, `rareza`, `precioMin`,
`precioMax`, `idVendedor`, `idComprador`, `idPersonaje`, `usable`, `orden`,
`pagina` y `tamano`. Duraciones válidas: **2, 8 o 24 horas**. El detalle
completo de rutas y reglas está en
[`subastaya/README.md`](subastaya/README.md).

### 13.4 Consultas SQL de solo lectura

```bash
# API Python (PostgreSQL 5433)
docker exec -it proyectoX-db psql -U wow_auction_user -d wow_auctions

# Aplicación .NET (PostgreSQL 5432)
docker exec -it subastaya-db psql -U subastaya -d subastaya
```

```sql
-- Buscar subastas activas por nombre de ítem
SELECT s.id_subasta, i.nombre, s.estado, s.precio_salida, s.fecha_fin
FROM subasta s
JOIN item i ON i.id_item = s.id_item
WHERE s.estado = 'activa' AND i.nombre ILIKE '%espada%';

-- Pujas de una subasta
SELECT p.id_puja, per.nombre, p.monto, p.estado, p.fecha
FROM puja p
JOIN personaje per ON per.id_personaje = p.id_comprador
WHERE p.id_subasta = 1
ORDER BY p.fecha DESC;

-- Oro por personaje
SELECT id_personaje, nombre, oro FROM personaje ORDER BY id_personaje;
```

Salir de `psql` con `\q`. Conviene usar SQL **solo para leer**: si se escribe a
mano se saltean el depósito, la comisión, el escrow y la generación de correo.

### 13.5 Errores comunes

| Síntoma | Causa y solución |
|---|---|
| `jq: command not found` | Instalar con `sudo apt install jq`. |
| La API .NET no arranca o no encuentra la conexión | Falta `ASPNETCORE_ENVIRONMENT=Development` o los user-secrets. |
| `401` en la aplicación .NET | Token ausente o vencido: volver a iniciar sesión. |
| `403` al pujar | Es una subasta propia. |
| `422` al pujar | El monto no supera la puja actual + 0.01 (en concurrencia, otro postor ganó antes). |
| `No valid realms specified` | `realmlist.flag` en `2`: corregirlo a `0` y reiniciar `ac-authserver`. |
| La aplicación .NET no refleja un cambio | `dotnet build SubastaYa.sln` y reiniciar la API. |
