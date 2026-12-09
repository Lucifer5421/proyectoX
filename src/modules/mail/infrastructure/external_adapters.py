# ============================================================================
# MÓDULO: mail  |  CAPA: infrastructure  |  ARCHIVO: external_adapters.py
# QUÉ HACE: Adaptador externo del módulo mail.
# DETALLE: clases: WowMailAdapter
# ============================================================================
"""Adaptador externo del módulo mail.

El correo de subastaWOW vive en PostgreSQL. La entrega real dentro del
juego requeriría SOAP o `mod-auctionsim`; esta clase queda como punto de
extensión para una futura integración con el correo de AzerothCore.
"""


class WowMailAdapter:
    """Reservado para una integración futura con el correo de WoW."""
