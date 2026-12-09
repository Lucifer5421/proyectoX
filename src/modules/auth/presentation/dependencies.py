# ============================================================================
# MÓDULO: auth  |  CAPA: presentation  |  ARCHIVO: dependencies.py
# QUÉ HACE: Dependencias de FastAPI para leer el token y resolver el personaje.
# DETALLE: funciones: get_current_personaje, get_optional_personaje
# ============================================================================
"""Dependencias de autenticación de la API."""

from typing import Optional

from fastapi import Depends, HTTPException, status
from fastapi.security import HTTPAuthorizationCredentials, HTTPBearer
from sqlalchemy.orm import Session

from src.core.database import get_db
from src.core.security import decode_access_token
from src.modules.auth.application.services import AuthService
from src.modules.auth.domain.exceptions import AuthError
from src.modules.auth.domain.models import Personaje

bearer_scheme = HTTPBearer(auto_error=False)


def _personaje_desde_token(
    credentials: HTTPAuthorizationCredentials,
    db: Session,
) -> Personaje:
    try:
        payload = decode_access_token(credentials.credentials)
        id_personaje = int(payload["personaje"])
    except (ValueError, KeyError, TypeError) as exc:
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Sesión inválida o vencida.",
            headers={"WWW-Authenticate": "Bearer"},
        ) from exc

    try:
        return AuthService(db).obtener_personaje(id_personaje)
    except AuthError as exc:
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail=str(exc),
            headers={"WWW-Authenticate": "Bearer"},
        ) from exc


def get_current_personaje(
    credentials: Optional[HTTPAuthorizationCredentials] = Depends(
        bearer_scheme
    ),
    db: Session = Depends(get_db),
) -> Personaje:
    """Exige un token válido y devuelve el personaje de la sesión."""
    if credentials is None:
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Falta el token de sesión.",
            headers={"WWW-Authenticate": "Bearer"},
        )
    return _personaje_desde_token(credentials, db)


def get_optional_personaje(
    credentials: Optional[HTTPAuthorizationCredentials] = Depends(
        bearer_scheme
    ),
    db: Session = Depends(get_db),
) -> Optional[Personaje]:
    """Igual que `get_current_personaje`, pero sin token devuelve None."""
    if credentials is None:
        return None
    return _personaje_desde_token(credentials, db)
