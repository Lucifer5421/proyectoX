# ============================================================================
# MÓDULO: auth  |  CAPA: application  |  ARCHIVO: dtos.py
# QUÉ HACE: Contratos de datos (DTO) de entrada y salida del módulo auth.
# DETALLE: clases: RegistroIn, LoginIn, JugadorOut, PersonajeOut, SesionOut,
#          PerfilOut, BilleteraOut
# ============================================================================
"""Contratos de datos (DTO) de entrada y salida del módulo auth."""

from datetime import datetime
from decimal import Decimal
from typing import Optional

from pydantic import BaseModel, ConfigDict, Field


# ---------------------------------------------------------------------------
# Entrada
# ---------------------------------------------------------------------------
class RegistroIn(BaseModel):
    """Datos para crear una cuenta y su primer personaje."""

    nombre: str = Field(min_length=1, max_length=64)
    email: str = Field(min_length=3, max_length=128)
    password: str = Field(min_length=6, max_length=128)
    personaje: str = Field(min_length=1, max_length=64)
    nivel: int = Field(default=1, ge=1)
    clase: str = Field(default="Aventurero", max_length=30)


class LoginIn(BaseModel):
    """Credenciales de acceso. El personaje es opcional si hay varios."""

    email: str
    password: str
    id_personaje: Optional[int] = None


# ---------------------------------------------------------------------------
# Salida
# ---------------------------------------------------------------------------
class JugadorOut(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    id_jugador: int
    nombre: str
    email: str
    fecha_registro: Optional[datetime]


class PersonajeOut(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    id_personaje: int
    id_jugador: int
    nombre: str
    nivel: int
    clase: str
    oro: Decimal


class SesionOut(BaseModel):
    """Respuesta del login/registro: token y datos de la cuenta."""

    access_token: str
    token_type: str = "bearer"
    jugador: JugadorOut
    personaje: PersonajeOut


class PerfilOut(BaseModel):
    """Cuenta y personaje del token actual."""

    jugador: JugadorOut
    personaje: PersonajeOut


class BilleteraOut(BaseModel):
    """Oro disponible, oro retenido en pujas y total del personaje."""

    id_personaje: int
    oro: Decimal
    oro_retenido: Decimal
    oro_total: Decimal
