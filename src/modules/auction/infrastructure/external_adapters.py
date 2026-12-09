# ============================================================================
# MÓDULO: auction  |  CAPA: infrastructure  |  ARCHIVO: external_adapters.py
# QUÉ HACE: Adaptador externo del módulo auction (subastas).
# DETALLE: clases: WowAuctionAdapter
# ============================================================================
"""Adaptador externo del módulo auction (subastas).

Las subastas de subastaWOW viven en PostgreSQL y no se consultan en tiempo de
ejecución contra AzerothCore. La integración con WoW se limita al sync de
solo lectura de auth e inventory. Esta clase queda como punto de extensión
para una futura lectura de subastas del servidor.
"""


class WowAuctionAdapter:
    """Reservado para una integración futura con las subastas de WoW."""
