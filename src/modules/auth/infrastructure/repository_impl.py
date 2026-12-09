# ============================================================================
# MÓDULO: auth  |  CAPA: infrastructure  |  ARCHIVO: repository_impl.py
# QUÉ HACE: Repositorios con SQLAlchemy ORM: convierten las entidades ORM
#           (models_db.py) en entidades de dominio y consultan PostgreSQL.
#           No contienen SQL crudo; eso está en init.sql.
# DETALLE: clases: JugadorRepositoryImpl, PersonajeRepositoryImpl,
#          CredencialRepositoryImpl
# ============================================================================
"""Repositorios con SQLAlchemy ORM: convierten las entidades ORM (models_db.py)
en entidades de dominio y consultan PostgreSQL. No contienen SQL crudo."""

from decimal import Decimal
from typing import List, Optional

from sqlalchemy.orm import Session

from src.modules.auth.domain.models import Credencial, Jugador, Personaje
from src.modules.auth.domain.repositories import (
    CredencialRepository,
    JugadorRepository,
    PersonajeRepository,
)
from src.modules.auth.infrastructure import models_db as db


def _jugador(row: db.JugadorModel) -> Jugador:
    return Jugador(
        id_jugador=row.id_jugador,
        nombre=row.nombre,
        email=row.email,
        fecha_registro=row.fecha_registro,
    )


def _personaje(row: db.PersonajeModel) -> Personaje:
    return Personaje(
        id_personaje=row.id_personaje,
        id_jugador=row.id_jugador,
        nombre=row.nombre,
        nivel=row.nivel,
        clase=row.clase or "",
        oro=row.oro,
    )


def _credencial(row: db.AuthCredencialModel) -> Credencial:
    return Credencial(
        id_credencial=row.id_credencial,
        id_jugador=row.id_jugador,
        password_hash=row.password_hash,
        fecha_actualizacion=row.fecha_actualizacion,
    )


class JugadorRepositoryImpl(JugadorRepository):
    def __init__(self, session: Session):
        self.session = session

    def obtener(self, id_jugador: int) -> Optional[Jugador]:
        row = self.session.get(db.JugadorModel, id_jugador)
        return _jugador(row) if row else None

    def obtener_por_email(self, email: str) -> Optional[Jugador]:
        row = (
            self.session.query(db.JugadorModel)
            .filter(db.JugadorModel.email == email)
            .first()
        )
        return _jugador(row) if row else None

    def listar(self) -> List[Jugador]:
        rows = (
            self.session.query(db.JugadorModel)
            .order_by(db.JugadorModel.id_jugador.asc())
            .all()
        )
        return [_jugador(row) for row in rows]

    def crear(self, jugador: Jugador) -> Jugador:
        row = db.JugadorModel(
            nombre=jugador.nombre,
            email=jugador.email,
        )
        self.session.add(row)
        self.session.commit()
        self.session.refresh(row)
        jugador.id_jugador = row.id_jugador
        jugador.fecha_registro = row.fecha_registro
        return jugador


class PersonajeRepositoryImpl(PersonajeRepository):
    def __init__(self, session: Session):
        self.session = session

    def obtener(self, id_personaje: int) -> Optional[Personaje]:
        row = self.session.get(db.PersonajeModel, id_personaje)
        return _personaje(row) if row else None

    def listar(self) -> List[Personaje]:
        rows = (
            self.session.query(db.PersonajeModel)
            .order_by(db.PersonajeModel.id_personaje.asc())
            .all()
        )
        return [_personaje(row) for row in rows]

    def listar_por_jugador(self, id_jugador: int) -> List[Personaje]:
        rows = (
            self.session.query(db.PersonajeModel)
            .filter(db.PersonajeModel.id_jugador == id_jugador)
            .order_by(db.PersonajeModel.id_personaje.asc())
            .all()
        )
        return [_personaje(row) for row in rows]

    def crear(self, personaje: Personaje) -> Personaje:
        row = db.PersonajeModel(
            id_jugador=personaje.id_jugador,
            nombre=personaje.nombre,
            nivel=personaje.nivel,
            clase=personaje.clase,
            oro=personaje.oro,
        )
        self.session.add(row)
        self.session.commit()
        self.session.refresh(row)
        personaje.id_personaje = row.id_personaje
        return personaje

    def actualizar_oro(self, id_personaje: int, oro: Decimal) -> None:
        row = self.session.get(db.PersonajeModel, id_personaje)
        if row:
            row.oro = oro
            self.session.commit()


class CredencialRepositoryImpl(CredencialRepository):
    def __init__(self, session: Session):
        self.session = session

    def obtener_por_jugador(
        self, id_jugador: int
    ) -> Optional[Credencial]:
        row = (
            self.session.query(db.AuthCredencialModel)
            .filter(db.AuthCredencialModel.id_jugador == id_jugador)
            .first()
        )
        return _credencial(row) if row else None

    def crear(self, credencial: Credencial) -> Credencial:
        row = db.AuthCredencialModel(
            id_jugador=credencial.id_jugador,
            password_hash=credencial.password_hash,
        )
        self.session.add(row)
        self.session.commit()
        self.session.refresh(row)
        credencial.id_credencial = row.id_credencial
        credencial.fecha_actualizacion = row.fecha_actualizacion
        return credencial

    def actualizar(self, credencial: Credencial) -> None:
        row = self.session.get(
            db.AuthCredencialModel, credencial.id_credencial
        )
        if row:
            row.password_hash = credencial.password_hash
            self.session.commit()
