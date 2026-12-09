# Estructura modular de subastaWOW

Este documento fija la estructura de `subastaWOW` a partir del **modelo lógico
2.1** (`docs/modelo_subastas_2.1.drawio`) y de una arquitectura monolítica
modular con capas DDD.

Los módulos de SubastaWOW responden al dominio de subastas de
*World of Warcraft*: `auth`, `inventory`, `auction`, `finance` y `mail`.

## Cómo leer cada archivo (cabeceras)

Todo archivo Python de `src/` empieza con una cabecera de cinco líneas:

```python
# ============================================================================
# MÓDULO: auction  |  CAPA: domain  |  ARCHIVO: models.py
# QUÉ HACE: Entidades y reglas de negocio puras del módulo de subastas.
# DETALLE: clases: EstadoSubasta, EstadoPuja, Puja, Subasta
# ============================================================================
```

- **MÓDULO**: `auth`, `inventory`, `auction`, `finance` o `mail`. Aparte están
  `core` (configuración y base de datos compartidas), `integraciones/wow`
  (sincronización de solo lectura) y `aplicación` (`src/main.py`).
- **CAPA**: `domain` (reglas sin frameworks), `application` (casos de uso),
  `infrastructure` (SQLAlchemy, repositorios y adaptadores), `presentation`
  (endpoints REST), más `base`, `integración` y `composición` para los casos
  anteriores.
- **QUÉ HACE**: la función del archivo en una frase.
- **DETALLE**: entidades, clases, funciones o endpoints concretos que contiene.

Los archivos SQL usan el mismo esquema en comentarios `-- MÓDULO ...` y
`-- QUÉ HACE: ...`. En `init.sql` y `sql/01_schema.sql` cada tabla documenta
además su PK, FK, cardinalidad y restricciones.

## 1. Módulos

```text
src/modules/
├── auth/        # jugador y personaje
├── inventory/   # item e inventario
├── auction/     # subasta y puja
├── finance/     # depósito, comisión y transacción
└── mail/        # correo del personaje
```

| Módulo | Contenido | Tablas del modelo 2.1 |
|---|---|---|
| `auth` | Cuentas, personajes y credenciales | `jugador`, `personaje` (+ `auth_credencial`) |
| `inventory` | Catálogo e inventario | `item`, `inventario` |
| `auction` | Subastas y pujas | `subasta`, `puja` |
| `finance` | Movimientos económicos | `deposito`, `comision`, `transaccion` |
| `mail` | Entrega por correo | `correo` |

Las 10 tablas del modelo 2.1 quedan asignadas a un módulo, sin tablas huérfanas
y sin módulos vacíos. `auth_credencial` es una tabla técnica de la aplicación
web: guarda el hash PBKDF2 de la contraseña y no altera las diez tablas del
modelo.

## 2. Relaciones del modelo 2.1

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

Cada bloque del DDL documenta la relación y la cardinalidad de su tabla.

## 3. Archivos por módulo

Los módulos con API (`auth`, `inventory`, `auction`, `mail`) tienen esta forma:

```text
<modulo>/
├── application/
│   ├── dtos.py
│   └── services.py
├── domain/
│   ├── exceptions.py
│   ├── models.py
│   └── repositories.py
├── infrastructure/
│   ├── external_adapters.py
│   ├── models_db.py
│   └── repository_impl.py
└── presentation/
    └── router.py
```

`auth` añade `presentation/dependencies.py` (dependencia del JWT),
`presentation/me_router.py` (panel `/users/me`) e
`infrastructure/bootstrap.py` (credenciales de demostración). La web se sirve
desde `src/presentation/static/` con `index.html`, `styles.css` y `app.js`;
`src/core/security.py` contiene el hash de contraseñas y la firma del token.

`finance` es un módulo **interno**: no expone endpoints propios, por eso no
tiene `presentation/router.py` ni DTOs. Su servicio (`FinanceService`) se usa
desde `auction` al publicar, cerrar o comprar una subasta.

```text
finance/
├── application/
│   └── services.py
├── domain/
│   ├── exceptions.py
│   ├── models.py
│   └── repositories.py
└── infrastructure/
    ├── external_adapters.py
    ├── models_db.py
    └── repository_impl.py
```

`auth` conserva los cuatro archivos de documentación de la estructura de
referencia:

```text
auth/
├── application/casos_uso-orquestacion.txt
├── domain/reglas_negocio.txt
├── infrastructure/implementacion_tecnica.txt
└── presentation/capa_exposicion.txt
```

### `__init__.py`

- `auth` no tiene `__init__.py`.
- `inventory`, `auction`, `finance` y `mail` tienen `__init__.py` solo en la
  raíz del módulo.
- Las carpetas `application`, `domain`, `infrastructure` y `presentation` no
  llevan `__init__.py`.

## 4. Capas y dependencias

- `domain` no importa FastAPI, SQLAlchemy ni PostgreSQL. Contiene entidades,
  validaciones (`ValueError`) y contratos de repositorio.
- `application` orquesta el dominio y los repositorios; no conoce FastAPI.
- `infrastructure` implementa los repositorios, contiene las entidades ORM y
  los adaptadores externos. Sí se usa **SQLAlchemy**: `models_db.py` mapea las
  tablas y `repository_impl.py` las consulta con la sesión. El SQL crudo para
  crear las tablas está en `init.sql`; el dominio y `application` no usan
  SQLAlchemy directamente.
- `presentation` depende de `application` y expone la API REST.
- La comunicación entre módulos se hace por servicios de aplicación:
  `AuthService`, `InventoryService`, `FinanceService` y `MailService`.
- `AuthService` centraliza cuentas, credenciales y oro del personaje;
  `MailService` entrega el ítem u oro al cobrar un correo.

## 5. Adaptadores externos

La integración con AzerothCore es de **solo lectura**:

- `auth/infrastructure/external_adapters.py`: cuentas y personajes.
- `inventory/infrastructure/external_adapters.py`: catálogo e inventario.
- `auction`, `finance` y `mail` no consultan WoW en tiempo de ejecución; sus
  adaptadores quedan como puntos de extensión.

El cliente MySQL y el plan de sincronización viven en
`src/integrations/wow/`. Esa carpeta es propia de SubastaWOW y centraliza toda
la comunicación con AzerothCore.

## 6. `init.sql` y `main.py`

- `init.sql` está en la **raíz** del proyecto.
- Contiene **solo DDL**: `CREATE TABLE`, PK, FK, `UNIQUE`, `CHECK` e índices.
  No contiene `INSERT`, `UPDATE`, `DELETE` ni `SELECT`.
- Cada tabla tiene un bloque de comentarios con su módulo, su PK, sus FK, su
  cardinalidad y sus reglas.
- Los datos de demostración viven únicamente en `sql/02_seed.sql`.
- `sql/01_schema.sql` es una copia exacta de `init.sql` para ejecuciones
  manuales.
- `src/main.py` importa los `models_db.py` en orden de llaves foráneas:
  `auth`, `inventory`, `auction`, `finance` y `mail`.
- `src/main.py` registra los routers de `auth`, `inventory`, `auction` y
  `mail`; además registra el panel `/users/me` y monta la web en `/ui`.
  `finance` no se registra porque no tiene endpoints propios.

## 7. Checklist modelo 2.1 → módulo → DDL

| Tabla | Módulo | Comentario en `init.sql` | Estado |
|---|---|---|---|
| `jugador` | `auth` | `auth · JUGADOR` | ✅ |
| `personaje` | `auth` | `auth · PERSONAJE` | ✅ |
| `item` | `inventory` | `inventory · ITEM` | ✅ |
| `inventario` | `inventory` | `inventory · INVENTARIO` | ✅ |
| `subasta` | `auction` | `auction · SUBASTA` | ✅ |
| `puja` | `auction` | `auction · PUJA` | ✅ |
| `deposito` | `finance` | `finance · DEPOSITO` | ✅ |
| `comision` | `finance` | `finance · COMISION` | ✅ |
| `transaccion` | `finance` | `finance · TRANSACCION` | ✅ |
| `correo` | `mail` | `mail · CORREO` | ✅ |
| `auth_credencial` (técnica) | `auth` | `auth · AUTH_CREDENCIAL` | ✅ |

Las columnas `wow_account_id`, `wow_guid` y `wow_entry` son columnas técnicas
de la integración de solo lectura con AzerothCore. No forman parte del modelo
lógico 2.1 y están marcadas como tales en el DDL.
