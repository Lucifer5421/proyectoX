# ============================================================================
# MÓDULO: auction  |  CAPA: application  |  ARCHIVO: dtos.py
# QUÉ HACE: Contratos de datos (DTO) de entrada y salida del módulo auction (subastas).
# DETALLE: clases: PublicarSubastaIn, PujaIn, CompraDirectaIn, CancelarIn,
#          SubastaOut, PujaOut, MiSubastaOut, MiPujaOut
# ============================================================================
"""Contratos de datos (DTO) de entrada y salida del módulo auction (subastas)."""

from datetime import datetime
from decimal import Decimal
from typing import Optional

from pydantic import BaseModel, ConfigDict, Field


# ---------------------------------------------------------------------------
# Entrada
# ---------------------------------------------------------------------------
class PublicarSubastaIn(BaseModel):
    """Datos para publicar. El vendedor sale del token si está presente."""

    id_vendedor: Optional[int] = None
    id_item: int
    precio_salida: Decimal = Field(gt=0)
    precio_compra_directa: Optional[Decimal] = Field(default=None, gt=0)
    duracion_horas: int = Field(default=24)
    cantidad: int = Field(default=1, ge=1)


class PujaIn(BaseModel):
    """Oferta. El comprador sale del token si está presente."""

    id_comprador: Optional[int] = None
    monto: Decimal = Field(gt=0)


class CompraDirectaIn(BaseModel):
    """Compra directa. El comprador sale del token si está presente."""

    id_comprador: Optional[int] = None


class CancelarIn(BaseModel):
    """Cancelación. El vendedor sale del token si está presente."""

    id_vendedor: Optional[int] = None


# ---------------------------------------------------------------------------
# Salida
# ---------------------------------------------------------------------------
class SubastaOut(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    id_subasta: int
    id_vendedor: int
    id_item: int
    cantidad: int
    precio_salida: Decimal
    precio_compra_directa: Optional[Decimal]
    duracion_horas: int
    estado: str
    fecha_inicio: datetime
    fecha_fin: Optional[datetime]
    puja_actual: Decimal
    id_ganador_actual: Optional[int] = None
    tiempo_restante: Optional[int] = None


class PujaOut(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    id_puja: int
    id_subasta: int
    id_comprador: int
    monto: Decimal
    estado: str
    fecha: datetime


class MiSubastaOut(BaseModel):
    """Publicación propia con el nombre del ítem ya resuelto."""

    id_subasta: int
    id_item: int
    item_nombre: str
    cantidad: int
    precio_salida: Decimal
    precio_compra_directa: Optional[Decimal]
    puja_actual: Decimal
    estado: str
    fecha_inicio: datetime
    fecha_fin: Optional[datetime]
    tiempo_restante: Optional[int]
    id_ganador_actual: Optional[int] = None


class MiPujaOut(BaseModel):
    """Puja propia con los datos de la subasta y del ítem."""

    id_puja: int
    id_subasta: int
    id_item: int
    item_nombre: str
    monto: Decimal
    estado: str
    fecha: datetime
    subasta_estado: str
    subasta_fecha_fin: Optional[datetime]
    subasta_puja_actual: Decimal
