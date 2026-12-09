# ============================================================================
# MÓDULO: auth  |  CAPA: presentation  |  ARCHIVO: router.py
# QUÉ HACE: Capa de presentación del módulo auth.
# DETALLE: endpoints: POST /register, POST /sessions, GET /me, GET /players,
#          GET /characters, GET /characters/{id_personaje}
# ============================================================================
"""Capa de presentación del módulo auth."""

from typing import List

from fastapi import APIRouter, Depends, HTTPException
from sqlalchemy.orm import Session

from src.core.database import get_db
from src.core.security import create_access_token
from src.modules.auth.application.dtos import (
    JugadorOut,
    LoginIn,
    PerfilOut,
    PersonajeOut,
    RegistroIn,
    SesionOut,
)
from src.modules.auth.application.services import AuthService
from src.modules.auth.domain.exceptions import (
    AuthError,
    CredencialesInvalidas,
    CuentaYaExiste,
    PersonajeNoEncontrado,
)
from src.modules.auth.domain.models import Jugador, Personaje
from src.modules.auth.presentation.dependencies import get_current_personaje

router = APIRouter(prefix="/auth", tags=["Autenticación"])


def get_service(db: Session = Depends(get_db)) -> AuthService:
    return AuthService(db)


def _sesion(jugador: Jugador, personaje: Personaje) -> SesionOut:
    return SesionOut(
        access_token=create_access_token(
            id_jugador=jugador.id_jugador,
            id_personaje=personaje.id_personaje,
        ),
        jugador=JugadorOut.model_validate(jugador),
        personaje=PersonajeOut.model_validate(personaje),
    )


@router.post("/register", response_model=SesionOut, status_code=201)
def registrar_cuenta(
    data: RegistroIn,
    service: AuthService = Depends(get_service),
):
    try:
        jugador, personaje = service.registrar(data)
    except CuentaYaExiste as exc:
        raise HTTPException(status_code=409, detail=str(exc))
    except (AuthError, ValueError) as exc:
        raise HTTPException(status_code=400, detail=str(exc))
    return _sesion(jugador, personaje)


@router.post("/sessions", response_model=SesionOut)
def iniciar_sesion(
    data: LoginIn,
    service: AuthService = Depends(get_service),
):
    try:
        jugador, personaje = service.autenticar(data)
    except CredencialesInvalidas as exc:
        raise HTTPException(status_code=401, detail=str(exc))
    except PersonajeNoEncontrado as exc:
        raise HTTPException(status_code=404, detail=str(exc))
    except AuthError as exc:
        raise HTTPException(status_code=400, detail=str(exc))
    return _sesion(jugador, personaje)


@router.get("/me", response_model=PerfilOut)
def mi_perfil(
    personaje: Personaje = Depends(get_current_personaje),
    service: AuthService = Depends(get_service),
):
    jugador = service.obtener_jugador(personaje.id_jugador)
    return PerfilOut(
        jugador=JugadorOut.model_validate(jugador),
        personaje=PersonajeOut.model_validate(personaje),
    )


@router.get("/players", response_model=List[JugadorOut])
def listar_jugadores(service: AuthService = Depends(get_service)):
    return service.listar_jugadores()


@router.get("/characters", response_model=List[PersonajeOut])
def listar_personajes(service: AuthService = Depends(get_service)):
    return service.listar_personajes()


@router.get("/characters/{id_personaje}", response_model=PersonajeOut)
def obtener_personaje(
    id_personaje: int,
    service: AuthService = Depends(get_service),
):
    try:
        return service.obtener_personaje(id_personaje)
    except Exception as exc:
        raise HTTPException(status_code=404, detail=str(exc))
