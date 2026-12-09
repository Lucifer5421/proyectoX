# SubastaYa — aplicación web adaptada al modelo 2.1

Aplicación web de subastas para el Trabajo Práctico de la cátedra **Proyecto de
Software** (Ingeniería en Informática, UNAJ). Esta versión parte del proyecto
original SubastaYa y se adaptó para que su base de datos y sus flujos coincidan
con el **modelo lógico 2.1** de ProyectoX (`docs/modelo_subastas_2.1.drawio`).

La app vive dentro de `proyectoX/subastaya/` y usa las diez tablas del modelo más
una tabla técnica de autenticación, `auth_credencial`. No modifica las entidades
del resto del repositorio.

## Stack tecnológico

| Capa | Tecnología | Versión |
|---|---|---|
| SDK | .NET | 10 (`net10.0`) |
| Backend | C# / ASP.NET Core Web API | 10 |
| ORM | Entity Framework Core (Code-First) | 10 |
| Base de datos | PostgreSQL | 16 |
| Driver | Npgsql.EntityFrameworkCore.PostgreSQL | 10 |
| Autenticación | JWT Bearer | — |
| Tiempo real | SignalR | ASP.NET Core 10 |
| Frontend | HTML, CSS y JavaScript + Bootstrap | 5.3.3 |

## Arquitectura

Tres proyectos con dependencias hacia adentro:

```text
SubastaYa.Api  ──►  SubastaYa.Infrastructure  ──►  SubastaYa.Domain
 Controllers          AppDbContext                  Entidades
 Servicios            Configuraciones EF            Enums
 DTOs                 Migraciones                   ReglasSubasta
 Hubs y workers       Seed                          Tiempo
```

`Domain` no conoce a nadie; `Infrastructure` conoce a `Domain`; `Api` conoce a
las dos. Las entidades no llevan atributos de EF ni de ASP.NET.

## Correspondencia con el modelo 2.1

| Concepto de la app | Tabla(s) |
|---|---|
| Cuenta y personaje | `jugador`, `personaje` (+ `auth_credencial`) |
| Catálogo e inventario | `item`, `inventario` |
| Subasta y ofertas | `subasta`, `puja` |
| Dinero | `personaje.oro`, `deposito`, `comision`, `transaccion` |
| Entrega y devolución | `correo` |

- El oro pertenece al `personaje`, no al jugador.
- La rareza vive en `item.rareza` (`comun`, `poco_comun`, `raro`, `epica`,
  `legendaria`); no hay tabla de categorías.
- `auth_credencial` guarda el hash de la contraseña (PBKDF2) y una fila por
  jugador. Es la única tabla que no pertenece al modelo 2.1.
- `item.precio_base` equivale al “precio del vendedor” de la guía.
- `correo.estado` usa `pendiente`, `leido`, `cobrado` o `devuelto`.

## Reglas implementadas

- Duraciones permitidas: **2, 8 o 24 horas**.
- Depósito del **5 %** del precio de salida al publicar; no se reembolsa.
- Comisión del **5 %** del monto final al vender.
- Cada puja debe superar la actual en al menos **0.01**.
- El oro del comprador se descuenta al ofertar y se reembolsa si lo superan.
- Compra directa: cierra la subasta al instante si el precio está configurado.
- Al vencer gana la puja más alta; sin pujas la subasta expira y el ítem vuelve
  por correo. El vendedor cobra el importe menos la comisión también por correo.
- Cancelación del vendedor: reembolsa las pujas activas y devuelve el ítem.
- Anti-sniping: una oferta dentro de los últimos **60 segundos** extiende el
  cierre **2 minutos** (configurable en `appsettings.json`).
- El ítem permanece retenido mientras la subasta está activa.
- No se implementan roles: cualquier jugador autenticado puede comprar, vender y
  ofertar.

### Concurrencia

El modelo 2.1 no tiene columnas de versión. Las operaciones que leen, calculan y
escriben (pujar, comprar, cancelar, cobrar) abren una transacción y bloquean la
fila con `SELECT ... FOR UPDATE` sobre `subasta`, `personaje` y `correo`. Así dos
ofertas simultáneas no pueden quedar ambas como ganadoras ni retener oro dos
veces.

## Usuarios de prueba

Se cargan al arrancar con la base vacía. Contraseña: **`Test1234`**.

| Email | Personaje | Oro inicial | Para qué sirve |
|---|---|---|---|
| `luis@example.com` | Luis | 9 947.50 | Publica la espada y una poción vencida |
| `aracely@example.com` | Aracely | 3 795.00 | Lidera la espada con 1 200 en garantía |

El sembrado también crea ítems, inventarios, tres subastas y un correo de
devolución. Los saldos cambian apenas el worker procesa la subasta vencida.

## Puesta en marcha

### Requisitos

- .NET SDK 10.
- Docker y Docker Compose.
- `dotnet-ef` 10 (`dotnet tool install --global dotnet-ef`).
- Un servidor de archivos estáticos para el frontend (Live Server o
  `python3 -m http.server`).

### 1. Base de datos

```bash
docker compose up -d
```

PostgreSQL queda en `localhost:5432` (base, usuario y contraseña `subastaya`,
`subastaya`, `subastaya_dev`) y pgAdmin en `http://localhost:5050`
(`admin@subastaya.com` / `admin`).

### 2. Secretos

La cadena de conexión y la clave JWT no se versionan:

```bash
dotnet user-secrets set "ConnectionStrings:Default" \
  "Host=localhost;Port=5432;Database=subastaya;Username=subastaya;Password=subastaya_dev" \
  -p src/SubastaYa.Api

dotnet user-secrets set "Jwt:Clave" \
  "clave-de-desarrollo-de-al-menos-32-caracteres" -p src/SubastaYa.Api
```

La clave JWT debe tener **32 caracteres o más**.

### 3. Crear las tablas

```bash
dotnet ef database update \
  -p src/SubastaYa.Infrastructure -s src/SubastaYa.Api
```

La migración `InicialModelo21` crea las diez tablas del modelo y
`auth_credencial`.

### 4. Ejecutar la API

```bash
export ASPNETCORE_ENVIRONMENT=Development
dotnet run --project src/SubastaYa.Api
```

Queda en `http://localhost:5093` y Swagger en
`http://localhost:5093/swagger`. El entorno `Development` es necesario para leer
los user-secrets y para cargar los datos de prueba.

El worker `AdjudicacionWorker` cierra las subastas vencidas cada pocos segundos,
de forma idempotente, y genera los correos de entrega, pago o devolución.

### 5. Frontend

Servir `frontend/` en `http://127.0.0.1:5500` (por ejemplo, con Live Server o
`python3 -m http.server 5500`). La dirección de la API se configura en
`frontend/js/config.js`. La política CORS acepta `127.0.0.1:5500` y
`localhost:5500`.

Páginas: catálogo (`index.html`), detalle y pujas (`subasta.html`), publicar
(`publicar.html`), “Mi personaje” con oro, movimientos, inventario y correo
(`billetera.html`), y actividades (`mis-actividades.html`).

### Empezar de nuevo

Con la API detenida:

```bash
dotnet ef database drop -f -p src/SubastaYa.Infrastructure -s src/SubastaYa.Api
dotnet ef database update -p src/SubastaYa.Infrastructure -s src/SubastaYa.Api
```


## Operar desde la terminal

Cada operación se presenta con un título, qué hace y el comando para copiar.
Todos los comandos se ejecutan desde `subastaya/` y usan `curl` y `jq` contra la
API. Los `id` corresponden a un seed limpio; si la base ya se usó, reemplazarlos
por los que devuelvan las listas.

### Arranque y apagado

#### Prender la base de datos
**De qué se encarga:** levanta PostgreSQL 16 en el puerto 5432.

```bash
docker compose up -d db
```

#### Prender la API
**De qué se encarga:** arranca la API en `http://127.0.0.1:5093` con el entorno
de desarrollo, necesario para leer los user-secrets.

```bash
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$PATH:$HOME/.dotnet/tools"
export ASPNETCORE_ENVIRONMENT=Development

dotnet run --project src/SubastaYa.Api --no-launch-profile \
  --urls http://127.0.0.1:5093
```

#### Servir el frontend
**De qué se encarga:** publica el sitio estático en `http://127.0.0.1:5500`.

```bash
cd frontend
python3 -m http.server 5500 --bind 127.0.0.1
```

#### Comprobar que la API responde
**De qué se encarga:** confirma que el catálogo se puede consultar; debe
devolver `200`.

```bash
curl -s -o /dev/null -w '%{http_code}\n' \
  http://127.0.0.1:5093/api/v1/auctions
```

#### Apagar la aplicación
**De qué se encarga:** detiene la API y el frontend con `Ctrl+C`, y apaga la
base sin borrar los datos.

```bash
# Ctrl+C en las terminales de la API y del frontend
docker compose stop db
```

#### Recompilar después de un cambio
**De qué se encarga:** compila los tres proyectos y deja la API lista para
reiniciar.

```bash
dotnet build SubastaYa.sln
```

#### Reiniciar la base
**De qué se encarga:** vacía el esquema; la migración y el seed se aplican al
volver a arrancar la API.

```bash
# con la API detenida
docker exec subastaya-db psql -U subastaya -d subastaya \
  -c 'DROP SCHEMA public CASCADE; CREATE SCHEMA public;'

dotnet ef database update -p src/SubastaYa.Infrastructure -s src/SubastaYa.Api
```

### Sesión

#### Iniciar sesión y guardar los tokens
**De qué se encarga:** obtiene el JWT de Luis y de Aracely para autenticar los
demás comandos.

```bash
API=http://localhost:5093/api/v1

LUIS=$(curl -s -X POST "$API/auth/sessions" \
  -H 'Content-Type: application/json' \
  -d '{"email":"luis@example.com","password":"Test1234"}' | jq -r .token)

ARACELY=$(curl -s -X POST "$API/auth/sessions" \
  -H 'Content-Type: application/json' \
  -d '{"email":"aracely@example.com","password":"Test1234"}' | jq -r .token)
```

### Búsquedas

#### Ver el catálogo de ítems
**De qué se encarga:** lista los ítems con rareza, nivel requerido y precio
base.

```bash
curl -s "$API/items" | jq
```

#### Buscar subastas
**De qué se encarga:** busca por nombre de ítem y filtra por estado.

```bash
curl -s "$API/auctions?busqueda=espada&estado=activa" | jq
```

#### Filtrar por rareza y precio
**De qué se encarga:** filtra por rareza y rango de precio, con orden
configurable.

```bash
curl -s "$API/auctions?rareza=raro&precioMax=3000&orden=precio_asc" | jq
```

#### Ver el detalle de una subasta
**De qué se encarga:** muestra estado, precio actual, ganador y tiempo
restante.

```bash
curl -s "$API/auctions/1" | jq
```

#### Ver el historial de pujas
**De qué se encarga:** lista las ofertas con comprador, monto, estado y fecha.

```bash
curl -s "$API/auctions/1/bids" | jq
```

#### Ver el inventario propio
**De qué se encarga:** muestra los ítems y cantidades del personaje
autenticado.

```bash
curl -s "$API/users/me/inventory" -H "Authorization: Bearer $LUIS" | jq
```

### Operaciones

#### Vender (publicar una subasta)
**De qué se encarga:** descuenta el depósito del 5 % del precio de salida,
retiene el ítem y publica la subasta.

```bash
curl -s -X POST "$API/auctions" \
  -H "Authorization: Bearer $LUIS" \
  -H 'Content-Type: application/json' \
  -d '{
    "idItem": 3,
    "cantidad": 1,
    "precioSalida": 200,
    "precioCompraDirecta": 400,
    "duracionHoras": 24
  }' | jq
```

#### Pujar
**De qué se encarga:** descuenta el oro de la oferta; si otro postor la supera,
el oro se devuelve. La puja mínima es la actual + 0.01.

```bash
curl -s -X POST "$API/auctions/2/bids" \
  -H "Authorization: Bearer $LUIS" \
  -H 'Content-Type: application/json' \
  -d '{"monto": 150}' | jq
```

#### Comprar ya
**De qué se encarga:** cierra la subasta al precio de compra directa y deja el
ítem y el oro pagado en el correo del comprador.

```bash
curl -s -X POST "$API/auctions/1/buy" \
  -H "Authorization: Bearer $ARACELY" | jq
```

#### Ver oro y movimientos
**De qué se encarga:** muestra oro disponible, oro comprometido en pujas y el
historial de movimientos.

```bash
curl -s "$API/wallets/me" -H "Authorization: Bearer $ARACELY" | jq

curl -s "$API/wallets/me/entries?pagina=1&tamano=10" \
  -H "Authorization: Bearer $ARACELY" | jq
```

#### Ver el correo
**De qué se encarga:** lista los correos pendientes y cobrados del personaje.

```bash
curl -s "$API/users/me/mail" -H "Authorization: Bearer $ARACELY" | jq
```

#### Cobrar un correo
**De qué se encarga:** acredita el oro y/o pasa el ítem al inventario. Usar el
`id` real que devuelve la lista.

```bash
curl -s -X POST "$API/users/me/mail/2/claim" \
  -H "Authorization: Bearer $ARACELY" | jq
```

#### Cancelar una subasta propia
**De qué se encarga:** reembolsa las pujas activas y devuelve el ítem al
inventario. Usar el `id` de una subasta activa propia.

```bash
curl -s "$API/users/me/auctions" -H "Authorization: Bearer $LUIS" | jq

curl -s -X POST "$API/auctions/4/cancel" \
  -H "Authorization: Bearer $LUIS" | jq
```

#### Ver actividades
**De qué se encarga:** muestra las subastas en las que el personaje participó y
las que publicó.

```bash
curl -s "$API/users/me/bids" -H "Authorization: Bearer $ARACELY" | jq

curl -s "$API/users/me/auctions" -H "Authorization: Bearer $LUIS" | jq
```

### Errores comunes

| Síntoma | Causa y solución |
|---|---|
| `401` | Token ausente o vencido: volver a iniciar sesión. |
| `403` al pujar | Es una subasta propia. |
| `422` al pujar | El monto no supera la puja actual + 0.01 (en concurrencia, otro postor llegó antes). |
| `404` al cobrar | El `id` del correo no existe o no es de ese personaje. |
| No arranca la API | Falta `ASPNETCORE_ENVIRONMENT=Development` o los user-secrets. |

## API principal

Base: `http://localhost:5093/api/v1`.

| Método | Ruta | Descripción |
|---|---|---|
| `POST` | `/auth/sessions` | Iniciar sesión; devuelve el JWT. |
| `POST` | `/users` | Registrar jugador y personaje (oro inicial 1 000). |
| `GET` | `/users/me` | Jugador, personaje y oro. |
| `GET` | `/users/me/inventory` | Inventario del personaje. |
| `GET` | `/users/me/mail` | Buzón. |
| `POST` | `/users/me/mail/{id}/claim` | Cobrar ítem u oro de un correo. |
| `GET` | `/users/me/bids` | Subastas en las que participó. |
| `GET` | `/users/me/auctions` | Subastas publicadas. |
| `GET` | `/items` | Catálogo de ítems. |
| `GET` | `/auctions` | Listar con filtros, orden y paginación. |
| `POST` | `/auctions` | Publicar desde el inventario. |
| `GET` | `/auctions/{id}` | Detalle. |
| `POST` | `/auctions/{id}/bids` | Ofertar. |
| `GET` | `/auctions/{id}/bids` | Historial de ofertas. |
| `POST` | `/auctions/{id}/buy` | Compra directa. |
| `POST` | `/auctions/{id}/cancel` | Cancelar una subasta propia. |
| `GET` | `/wallets/me` | Oro disponible, comprometido y total. |
| `GET` | `/wallets/me/entries` | Movimientos paginados. |
| `POST` | `/wallets/me/deposits` | Recarga simulada de oro. |

Filtros de `/auctions`: `busqueda`, `estado`, `rareza`, `precioMin`,
`precioMax`, `idVendedor`, `idComprador`, `idPersonaje`, `usable`, `orden`,
`pagina` y `tamano`. Valores de `orden`: `precio_asc`, `precio_desc`, `rareza`,
`nivel`, `tiempo`, `vendedor` o `reciente`.

El hub de SignalR está en `/hubs/subastas` y emite `NuevaPuja`,
`SubastaFinalizada` y `SubastaCancelada`.

### Ejemplo rápido

```bash
TOKEN=$(curl -s -X POST http://localhost:5093/api/v1/auth/sessions \
  -H "Content-Type: application/json" \
  -d '{"email":"luis@example.com","password":"Test1234"}' | jq -r .token)

curl -s http://localhost:5093/api/v1/auctions \
  -H "Authorization: Bearer $TOKEN"

curl -s -X POST http://localhost:5093/api/v1/auctions/2/bids \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"monto":150}'
```

## Prueba de concurrencia

Con la API corriendo y la base sembrada:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/prueba-concurrencia.ps1
```

El script crea postores de prueba con oro recargado y dispara varias ofertas
simultáneas por el mismo monto. El resultado esperado es **una sola aceptada**
(`201`) y el resto rechazadas (`409` o `422`). Termina con código 1 si una ronda
acepta más de una oferta.

Verificación en la base: cada subasta debe tener una sola puja `activa` después
de cada ronda.

## Notas

- **No se envían correos electrónicos.** `correo` es el buzón interno del juego.
- **No hay roles.** El JWT identifica jugador y personaje; no hay permisos por
  tipo de usuario.
- **No hay integración con `mod-auctionsim`.** La entrega dentro del cliente de
  WoW queda fuera de esta entrega; los ítems y el oro se gestionan en la base y
  se reclaman desde la web.
- El repositorio original del proyecto está en
  [Pabl0ScB/SubastaYa](https://github.com/Pabl0ScB/SubastaYa).
