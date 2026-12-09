# ============================================================================
# MÓDULO: auth  |  CAPA: domain  |  ARCHIVO: repositories.py
# QUÉ HACE: Contratos de repositorio del módulo auth.
# DETALLE: clases: JugadorRepository, PersonajeRepository, CredencialRepository
# ============================================================================
"""Contratos de repositorio del módulo auth."""

from abc import ABC, abstractmethod
from decimal import Decimal
from typing import List, Optional

from src.modules.auth.domain.models import Credencial, Jugador, Personaje


class JugadorRepository(ABC):
    @abstractmethod
    def obtener(self, id_jugador: int) -> Optional[Jugador]:
        ...

    @abstractmethod
    def obtener_por_email(self, email: str) -> Optional[Jugador]:
        ...

    @abstractmethod
    def listar(self) -> List[Jugador]:
        ...

    @abstractmethod
    def crear(self, jugador: Jugador) -> Jugador:
        ...


class PersonajeRepository(ABC):
    @abstractmethod
    def obtener(self, id_personaje: int) -> Optional[Personaje]:
        ...

    @abstractmethod
    def listar(self) -> List[Personaje]:
        ...

    @abstractmethod
    def listar_por_jugador(self, id_jugador: int) -> List[Personaje]:
        ...

    @abstractmethod
    def crear(self, personaje: Personaje) -> Personaje:
        ...

    @abstractmethod
    def actualizar_oro(self, id_personaje: int, oro: Decimal) -> None:
        ...


class CredencialRepository(ABC):
    @abstractmethod
    def obtener_por_jugador(
        self, id_jugador: int
    ) -> Optional[Credencial]:
        ...

    @abstractmethod
    def crear(self, credencial: Credencial) -> Credencial:
        ...

    @abstractmethod
    def actualizar(self, credencial: Credencial) -> None:
        ...
