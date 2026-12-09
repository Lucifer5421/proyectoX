# ============================================================================
# MÓDULO: aplicación  |  CAPA: composición  |  ARCHIVO: main.py
# QUÉ HACE: Compone la FastAPI: importa modelos, registra routers y crea las tablas.
# DETALLE: API, panel /users/me, web estática en /ui y health check en /
# ============================================================================
from pathlib import Path

from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import RedirectResponse
from fastapi.staticfiles import StaticFiles

from src.core.database import Base, engine

# Importar los modelos ORM antes de create_all. El orden respeta las llaves
# foráneas del modelo lógico 2.1:
#   auth -> inventory -> auction -> finance -> mail
import src.modules.auth.infrastructure.models_db  # noqa: F401  # auth: jugador, personaje, credencial
import src.modules.inventory.infrastructure.models_db  # noqa: F401  # inventory: item, inventario
import src.modules.auction.infrastructure.models_db  # noqa: F401  # auction: subasta, puja
import src.modules.finance.infrastructure.models_db  # noqa: F401  # finance: depósito, comisión, transacción
import src.modules.mail.infrastructure.models_db  # noqa: F401  # mail: correo

from src.modules.auth.infrastructure.bootstrap import (
    asegurar_credenciales_demo,
)
from src.modules.auth.presentation.me_router import (
    router as me_router,
)
from src.modules.auth.presentation.router import router as auth_router  # auth: /auth
from src.modules.inventory.presentation.router import (  # inventory: /inventory
    router as inventory_router,
)
from src.modules.auction.presentation.router import router as auction_router  # auction: /auctions
from src.modules.mail.presentation.router import router as mail_router  # mail: /mail
# finance no se registra: es un módulo interno usado por auction.

# create_all es idempotente: si init.sql ya creó las tablas, no hace nada.
Base.metadata.create_all(bind=engine)

app = FastAPI(
    title="SubastaWOW — Subastas WoW",
    version="2.0.0",
    description=(
        "Monolito modular DDD para subastas de World of Warcraft. "
        "Módulos internos: auth, inventory, auction, finance y mail. "
        "Incluye una web para operar la subasta desde el navegador."
    ),
)

# La web se sirve desde la misma API; CORS queda abierto para desarrollo.
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=False,
    allow_methods=["*"],
    allow_headers=["*"],
)

app.include_router(auth_router)
app.include_router(me_router)
app.include_router(inventory_router)
app.include_router(auction_router)
app.include_router(mail_router)

_STATIC_DIR = Path(__file__).resolve().parent / "presentation" / "static"
if _STATIC_DIR.is_dir():
    app.mount(
        "/ui",
        StaticFiles(directory=_STATIC_DIR, html=True),
        name="ui",
    )


@app.on_event("startup")
def _bootstrap():
    asegurar_credenciales_demo()


@app.get("/")
def health_check():
    return {
        "status": "running",
        "architecture": "Modular DDD (Domain-Driven Design)",
        "web": "/ui/",
        "docs": "/docs",
        "modules": [
            "auth",
            "inventory",
            "auction",
            "finance",
            "mail",
        ],
    }


@app.get("/app", include_in_schema=False)
def redirigir_a_la_web():
    return RedirectResponse(url="/ui/")
