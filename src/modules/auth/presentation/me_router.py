# ============================================================================
# MÓDULO: auth  |  CAPA: presentation  |  ARCHIVO: me_router.py
# QUÉ HACE: Endpoints del personaje autenticado: perfil, billetera, inventario,
#           correo, pujas y publicaciones.
# DETALLE: router /users/me
# ============================================================================
"""Panel del personaje autenticado.

Este router compone los módulos auth, inventory, auction y mail para que la
web pueda pedir todo lo del jugador en una sola ruta estable.
"""

from typing import List

from fastapi import APIRouter, Depends, HTTPException
from sqlalchemy.orm import Session

from src.core.database import get_db
from src.modules.auction.application.dtos import MiPujaOut, MiSubastaOut
from src.modules.auction.application.services import AuctionService
from src.modules.auth.application.dtos import (
    BilleteraOut,
    JugadorOut,
    PerfilOut,
    PersonajeOut,
)
from src.modules.auth.application.services import AuthService
from src.modules.auth.domain.models import Personaje
from src.modules.auth.presentation.dependencies import get_current_personaje
from src.modules.inventory.application.dtos import InventarioDetalleOut
from src.modules.inventory.application.services import InventoryService
from src.modules.mail.application.dtos import CorreoDetalleOut
from src.modules.mail.application.services import MailService
from src.modules.mail.domain.exceptions import CorreoNoEncontrado, MailError

router = APIRouter(prefix="/users/me", tags=["Mi cuenta"])


def _correo_detalle(
    correo,
    items: dict,
) -> CorreoDetalleOut:
    item = items.get(correo.id_item) if correo.id_item else None
    return CorreoDetalleOut(
        id_correo=correo.id_correo,
        id_destinatario=correo.id_destinatario,
        asunto=correo.asunto,
        id_item=correo.id_item,
        cantidad=correo.cantidad,
        oro=correo.oro,
        estado=(
            correo.estado.value
            if hasattr(correo.estado, "value")
            else correo.estado
        ),
        fecha=correo.fecha,
        item_nombre=item.nombre if item else None,
    )


@router.get("", response_model=PerfilOut)
def mi_perfil(
    personaje: Personaje = Depends(get_current_personaje),
    db: Session = Depends(get_db),
):
    jugador = AuthService(db).obtener_jugador(personaje.id_jugador)
    return PerfilOut(
        jugador=JugadorOut.model_validate(jugador),
        personaje=PersonajeOut.model_validate(personaje),
    )


@router.get("/wallet", response_model=BilleteraOut)
def mi_billetera(
    personaje: Personaje = Depends(get_current_personaje),
    db: Session = Depends(get_db),
):
    return BilleteraOut(
        **AuctionService(db).billetera(personaje.id_personaje)
    )


@router.get("/inventory", response_model=List[InventarioDetalleOut])
def mi_inventario(
    personaje: Personaje = Depends(get_current_personaje),
    db: Session = Depends(get_db),
):
    inventory = InventoryService(db)
    items = {item.id_item: item for item in inventory.listar_items()}
    return [
        InventarioDetalleOut(
            id_item=row.id_item,
            nombre=items[row.id_item].nombre,
            rareza=items[row.id_item].rareza,
            nivel_requerido=items[row.id_item].nivel_requerido,
            precio_base=items[row.id_item].precio_base,
            cantidad=row.cantidad,
        )
        for row in inventory.listar_inventario(personaje.id_personaje)
    ]


@router.get("/mail", response_model=List[CorreoDetalleOut])
def mi_correo(
    personaje: Personaje = Depends(get_current_personaje),
    db: Session = Depends(get_db),
):
    items = {item.id_item: item for item in InventoryService(db).listar_items()}
    correos = MailService(db).listar_correo(personaje.id_personaje)
    return [_correo_detalle(correo, items) for correo in correos]


@router.post(
    "/mail/{id_correo}/claim",
    response_model=CorreoDetalleOut,
)
def cobrar_correo(
    id_correo: int,
    personaje: Personaje = Depends(get_current_personaje),
    db: Session = Depends(get_db),
):
    try:
        correo = MailService(db).reclamar(
            id_correo, personaje.id_personaje
        )
    except CorreoNoEncontrado as exc:
        raise HTTPException(status_code=404, detail=str(exc))
    except MailError as exc:
        raise HTTPException(status_code=400, detail=str(exc))

    items = {item.id_item: item for item in InventoryService(db).listar_items()}
    return _correo_detalle(correo, items)


@router.get("/bids", response_model=List[MiPujaOut])
def mis_pujas(
    personaje: Personaje = Depends(get_current_personaje),
    db: Session = Depends(get_db),
):
    auction = AuctionService(db)
    items = {item.id_item: item for item in InventoryService(db).listar_items()}
    respuesta: List[MiPujaOut] = []
    for puja in auction.listar_pujas_de(personaje.id_personaje):
        subasta = auction.obtener_subasta(puja.id_subasta)
        item = items[subasta.id_item]
        respuesta.append(
            MiPujaOut(
                id_puja=puja.id_puja,
                id_subasta=puja.id_subasta,
                id_item=subasta.id_item,
                item_nombre=item.nombre,
                monto=puja.monto,
                estado=puja.estado.value,
                fecha=puja.fecha,
                subasta_estado=subasta.estado.value,
                subasta_fecha_fin=subasta.fecha_fin,
                subasta_puja_actual=subasta.puja_actual,
            )
        )
    return respuesta


@router.get("/auctions", response_model=List[MiSubastaOut])
def mis_publicaciones(
    personaje: Personaje = Depends(get_current_personaje),
    db: Session = Depends(get_db),
):
    auction = AuctionService(db)
    items = {item.id_item: item for item in InventoryService(db).listar_items()}
    return [
        MiSubastaOut(
            id_subasta=subasta.id_subasta,
            id_item=subasta.id_item,
            item_nombre=items[subasta.id_item].nombre,
            cantidad=subasta.cantidad,
            precio_salida=subasta.precio_salida,
            precio_compra_directa=subasta.precio_compra_directa,
            puja_actual=subasta.puja_actual,
            estado=subasta.estado.value,
            fecha_inicio=subasta.fecha_inicio,
            fecha_fin=subasta.fecha_fin,
            tiempo_restante=subasta.tiempo_restante,
            id_ganador_actual=subasta.ganador_actual,
        )
        for subasta in auction.listar_subastas_de(personaje.id_personaje)
    ]
