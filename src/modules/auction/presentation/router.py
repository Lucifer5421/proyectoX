# ============================================================================
# MÓDULO: auction  |  CAPA: presentation  |  ARCHIVO: router.py
# QUÉ HACE: Capa de presentación (API REST) del módulo de subastas.
# DETALLE: endpoints: POST /, GET /, GET /{id_subasta}, POST /{id_subasta}/bids,
#          GET /{id_subasta}/bids, POST /{id_subasta}/buy,
#          POST /{id_subasta}/close, POST /{id_subasta}/cancel
# ============================================================================
"""Capa de presentación (API REST) del módulo de subastas.

Los endpoints de escritura aceptan el token de sesión: si viene, el vendedor
o el comprador se toman del personaje autenticado y se ignora el id del
cuerpo. Sin token siguen funcionando con el id explícito (modo demostración).
"""

from typing import List, Optional

from fastapi import APIRouter, Depends, HTTPException
from sqlalchemy.orm import Session

from src.core.database import get_db
from src.modules.auction.application.dtos import (
    CancelarIn,
    CompraDirectaIn,
    PublicarSubastaIn,
    PujaIn,
    PujaOut,
    SubastaOut,
)
from src.modules.auction.application.services import AuctionService
from src.modules.auth.domain.models import Personaje
from src.modules.auth.presentation.dependencies import get_optional_personaje

router = APIRouter(prefix="/auctions", tags=["Subastas"])

NO_AUTENTICADO = HTTPException(
    status_code=401,
    detail="Inicia sesión o envía el id del personaje.",
)


def get_service(db: Session = Depends(get_db)) -> AuctionService:
    return AuctionService(db)


def _id_personaje(token: Optional[Personaje], enviado: Optional[int]) -> int:
    """Prioriza el personaje del token; si no hay, usa el id del cuerpo."""
    if token is not None:
        return token.id_personaje
    if enviado is None:
        raise NO_AUTENTICADO
    return enviado


# ---------------------------------------------------------------------------
# Subastas
# ---------------------------------------------------------------------------
@router.post("/", response_model=SubastaOut, status_code=201)
def publicar_subasta(
    data: PublicarSubastaIn,
    personaje: Optional[Personaje] = Depends(get_optional_personaje),
    service: AuctionService = Depends(get_service),
):
    try:
        datos = data.model_copy(
            update={
                "id_vendedor": _id_personaje(
                    personaje, data.id_vendedor
                )
            }
        )
        return service.publicar_subasta(datos)
    except Exception as exc:
        raise HTTPException(status_code=400, detail=str(exc))


@router.get("/", response_model=List[SubastaOut])
def listar_subastas(
    q: Optional[str] = None,
    id_vendedor: Optional[int] = None,
    id_comprador: Optional[int] = None,
    id_personaje: Optional[int] = None,
    usable: bool = False,
    sort: Optional[str] = None,
    service: AuctionService = Depends(get_service),
):
    try:
        return service.listar_subastas(
            q=q,
            id_vendedor=id_vendedor,
            id_comprador=id_comprador,
            id_personaje=id_personaje,
            usable=usable,
            sort=sort,
        )
    except Exception as exc:
        raise HTTPException(status_code=400, detail=str(exc))


@router.get("/{id_subasta}", response_model=SubastaOut)
def obtener_subasta(
    id_subasta: int,
    service: AuctionService = Depends(get_service),
):
    try:
        return service.obtener_subasta(id_subasta)
    except Exception as exc:
        raise HTTPException(status_code=404, detail=str(exc))


@router.post("/{id_subasta}/bids", response_model=PujaOut, status_code=201)
def pujar(
    id_subasta: int,
    data: PujaIn,
    personaje: Optional[Personaje] = Depends(get_optional_personaje),
    service: AuctionService = Depends(get_service),
):
    try:
        datos = data.model_copy(
            update={
                "id_comprador": _id_personaje(
                    personaje, data.id_comprador
                )
            }
        )
        return service.pujar(id_subasta, datos)
    except Exception as exc:
        raise HTTPException(status_code=400, detail=str(exc))


@router.get("/{id_subasta}/bids", response_model=List[PujaOut])
def listar_pujas(
    id_subasta: int,
    id_comprador: Optional[int] = None,
    service: AuctionService = Depends(get_service),
):
    return service.listar_pujas(id_subasta, id_comprador)


@router.post("/{id_subasta}/buy", response_model=PujaOut)
def comprar_directo(
    id_subasta: int,
    data: Optional[CompraDirectaIn] = None,
    personaje: Optional[Personaje] = Depends(get_optional_personaje),
    service: AuctionService = Depends(get_service),
):
    try:
        enviado = data.id_comprador if data else None
        datos = CompraDirectaIn(
            id_comprador=_id_personaje(personaje, enviado)
        )
        return service.comprar_directo(id_subasta, datos)
    except Exception as exc:
        raise HTTPException(status_code=400, detail=str(exc))


@router.post("/{id_subasta}/close", response_model=Optional[PujaOut])
def cerrar_subasta(
    id_subasta: int,
    service: AuctionService = Depends(get_service),
):
    try:
        return service.cerrar_subasta(id_subasta)
    except Exception as exc:
        raise HTTPException(status_code=400, detail=str(exc))


@router.post("/{id_subasta}/cancel", response_model=SubastaOut)
def cancelar_subasta(
    id_subasta: int,
    data: Optional[CancelarIn] = None,
    personaje: Optional[Personaje] = Depends(get_optional_personaje),
    service: AuctionService = Depends(get_service),
):
    try:
        enviado = data.id_vendedor if data else None
        id_vendedor = _id_personaje(personaje, enviado)
        return service.cancelar_subasta(id_subasta, id_vendedor)
    except Exception as exc:
        raise HTTPException(status_code=400, detail=str(exc))
