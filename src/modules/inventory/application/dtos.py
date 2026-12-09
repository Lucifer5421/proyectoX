# ============================================================================
# MÓDULO: inventory  |  CAPA: application  |  ARCHIVO: dtos.py
# QUÉ HACE: Contratos de datos (DTO) de salida del módulo inventory (catálogo e inventario).
# DETALLE: clases: ItemOut, InventarioOut, InventarioDetalleOut
# ============================================================================
"""Contratos de datos (DTO) de salida del módulo inventory (catálogo e inventario)."""

from decimal import Decimal

from pydantic import BaseModel, ConfigDict


class ItemOut(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    id_item: int
    nombre: str
    rareza: str
    nivel_requerido: int
    precio_base: Decimal


class InventarioOut(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    id_inventario: int
    id_personaje: int
    id_item: int
    cantidad: int


class InventarioDetalleOut(BaseModel):
    """Inventario propio con los datos del catálogo ya resueltos."""

    id_item: int
    nombre: str
    rareza: str
    nivel_requerido: int
    precio_base: Decimal
    cantidad: int
