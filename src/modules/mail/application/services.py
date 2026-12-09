# ============================================================================
# MÓDULO: mail  |  CAPA: application  |  ARCHIVO: services.py
# QUÉ HACE: Casos de uso del módulo mail: listar y cobrar el correo.
# DETALLE: clases: MailService
# ============================================================================
"""Casos de uso del módulo mail.

Gestiona la entrega de ítems y oro al destinatario de una subasta. No
conoce FastAPI: el router solo traduce HTTP a estas operaciones.

Regla del modelo: el correo de una compra contiene el ítem y registra el
importe pagado en `oro` como dato informativo. Por eso, al cobrar, el oro
solo se acredita cuando el correo no trae ítem (por ejemplo, una devolución
de oro).
"""

from typing import List

from sqlalchemy.orm import Session

from src.modules.auth.application.services import AuthService
from src.modules.mail.domain.exceptions import (
    CorreoNoEncontrado,
    MailError,
)
from src.modules.mail.domain.models import Correo, EstadoCorreo
from src.modules.mail.infrastructure.repository_impl import (
    CorreoRepositoryImpl,
)
from src.modules.inventory.application.services import InventoryService


class MailService:
    """Servicio de aplicación del correo del personaje."""

    def __init__(self, session: Session):
        self.session = session
        self.correos = CorreoRepositoryImpl(session)
        self.auth = AuthService(session)
        self.inventory = InventoryService(session)

    def crear_correo(self, correo: Correo) -> Correo:
        """Registra un correo pendiente de entrega."""
        return self.correos.crear(correo)

    def listar_correo(self, id_personaje: int) -> List[Correo]:
        """Devuelve el correo de un personaje."""
        return self.correos.listar_por_destinatario(id_personaje)

    def obtener_correo(self, id_correo: int) -> Correo:
        correo = self.correos.obtener(id_correo)
        if not correo:
            raise CorreoNoEncontrado(
                f"El correo {id_correo} no existe."
            )
        return correo

    def reclamar(self, id_correo: int, id_personaje: int) -> Correo:
        """Entrega el ítem u oro del correo y lo marca como cobrado."""
        correo = self.obtener_correo(id_correo)
        if correo.id_destinatario != id_personaje:
            raise CorreoNoEncontrado(
                "Ese correo no pertenece al personaje."
            )
        if correo.estado in (
            EstadoCorreo.COBRADO,
            EstadoCorreo.DEVUELTO,
        ):
            raise MailError("El correo ya fue cobrado.")

        if correo.id_item is not None and correo.cantidad > 0:
            self.inventory.agregar_item(
                id_personaje, correo.id_item, correo.cantidad
            )
        elif correo.oro > 0:
            # Sin ítem: el correo transporta oro (devoluciones).
            self.auth.acreditar_oro(id_personaje, correo.oro)

        self.correos.actualizar_estado(
            id_correo, EstadoCorreo.COBRADO.value
        )
        return self.obtener_correo(id_correo)
