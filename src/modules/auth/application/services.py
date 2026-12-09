# ============================================================================
# MÓDULO: auth  |  CAPA: application  |  ARCHIVO: services.py
# QUÉ HACE: Casos de uso del módulo auth: cuentas, personajes, oro y sesiones.
# DETALLE: clases: AuthService
# ============================================================================
"""Casos de uso del módulo auth.

Gestiona cuentas, personajes, credenciales y el oro de los personajes. No
conoce FastAPI ni HTTP.
"""

from decimal import Decimal
from typing import List, Optional, Tuple

from sqlalchemy.orm import Session

from src.core.security import hash_password, verify_password
from src.modules.auth.application.dtos import LoginIn, RegistroIn
from src.modules.auth.domain.exceptions import (
    AuthError,
    CredencialesInvalidas,
    CuentaYaExiste,
    FondosInsuficientes,
    JugadorNoEncontrado,
    PersonajeNoEncontrado,
)
from src.modules.auth.domain.models import Credencial, Jugador, Personaje
from src.modules.auth.infrastructure.repository_impl import (
    CredencialRepositoryImpl,
    JugadorRepositoryImpl,
    PersonajeRepositoryImpl,
)

ORO_INICIAL = Decimal("1000.00")


def _email_valido(email: str) -> bool:
    """Validación mínima sin dependencias: algo@dominio.algo."""
    if email.count("@") != 1:
        return False
    local, dominio = email.split("@")
    return bool(local) and "." in dominio and not dominio.startswith(".")


class AuthService:
    def __init__(self, session: Session):
        self.session = session
        self.jugadores = JugadorRepositoryImpl(session)
        self.personajes = PersonajeRepositoryImpl(session)
        self.credenciales = CredencialRepositoryImpl(session)

    # ------------------------------------------------------------------
    # Consultas
    # ------------------------------------------------------------------
    def obtener_jugador(self, id_jugador: int) -> Jugador:
        jugador = self.jugadores.obtener(id_jugador)
        if not jugador:
            raise JugadorNoEncontrado(
                f"El jugador {id_jugador} no existe."
            )
        return jugador

    def obtener_jugador_por_email(self, email: str) -> Optional[Jugador]:
        return self.jugadores.obtener_por_email(email.strip().lower())

    def listar_jugadores(self) -> List[Jugador]:
        return self.jugadores.listar()

    def obtener_personaje(self, id_personaje: int) -> Personaje:
        personaje = self.personajes.obtener(id_personaje)
        if not personaje:
            raise PersonajeNoEncontrado(
                f"El personaje {id_personaje} no existe."
            )
        return personaje

    def listar_personajes(self) -> List[Personaje]:
        return self.personajes.listar()

    def listar_personajes_de_jugador(
        self, id_jugador: int
    ) -> List[Personaje]:
        return self.personajes.listar_por_jugador(id_jugador)

    # ------------------------------------------------------------------
    # Registro e inicio de sesión
    # ------------------------------------------------------------------
    def registrar(self, data: RegistroIn) -> Tuple[Jugador, Personaje]:
        """Crea jugador, primer personaje y credencial en una sola operación."""
        email = data.email.strip().lower()
        if not _email_valido(email):
            raise AuthError("El correo no tiene un formato válido.")
        if self.jugadores.obtener_por_email(email):
            raise CuentaYaExiste("Ese correo ya tiene una cuenta.")

        nombre_personaje = data.personaje.strip()
        if any(
            personaje.nombre.casefold() == nombre_personaje.casefold()
            for personaje in self.personajes.listar()
        ):
            raise CuentaYaExiste("Ese nombre de personaje ya está en uso.")

        jugador = self.jugadores.crear(
            Jugador(nombre=data.nombre.strip(), email=email)
        )
        personaje = self.personajes.crear(
            Personaje(
                nombre=nombre_personaje,
                id_jugador=jugador.id_jugador,
                nivel=data.nivel,
                clase=data.clase.strip() or "Aventurero",
                oro=ORO_INICIAL,
            )
        )
        self.credenciales.crear(
            Credencial(
                id_jugador=jugador.id_jugador,
                password_hash=hash_password(data.password),
            )
        )
        return jugador, personaje

    def autenticar(
        self,
        data: LoginIn,
    ) -> Tuple[Jugador, Personaje]:
        """Verifica correo y contraseña y devuelve la cuenta con su personaje."""
        jugador = self.jugadores.obtener_por_email(
            data.email.strip().lower()
        )
        if not jugador:
            raise CredencialesInvalidas("Correo o contraseña incorrectos.")

        credencial = self.credenciales.obtener_por_jugador(
            jugador.id_jugador
        )
        if not credencial or not verify_password(
            data.password, credencial.password_hash
        ):
            raise CredencialesInvalidas("Correo o contraseña incorrectos.")

        personajes = self.personajes.listar_por_jugador(jugador.id_jugador)
        if not personajes:
            raise AuthError("La cuenta no tiene personajes.")

        if data.id_personaje is None:
            return jugador, personajes[0]

        personaje = next(
            (
                p
                for p in personajes
                if p.id_personaje == data.id_personaje
            ),
            None,
        )
        if not personaje:
            raise PersonajeNoEncontrado(
                "Ese personaje no pertenece a la cuenta."
            )
        return jugador, personaje

    def guardar_credencial(
        self, id_jugador: int, password: str, actualizar: bool = False
    ) -> Credencial:
        """Crea o reemplaza la credencial de un jugador."""
        credencial = self.credenciales.obtener_por_jugador(id_jugador)
        if credencial and actualizar:
            credencial.password_hash = hash_password(password)
            self.credenciales.actualizar(credencial)
            return credencial
        if credencial:
            return credencial
        return self.credenciales.crear(
            Credencial(
                id_jugador=id_jugador,
                password_hash=hash_password(password),
            )
        )

    # ------------------------------------------------------------------
    # Oro del personaje
    # ------------------------------------------------------------------
    def actualizar_oro(self, id_personaje: int, oro: Decimal) -> None:
        self.personajes.actualizar_oro(id_personaje, oro)

    def debitar_oro(self, id_personaje: int, monto: Decimal) -> Personaje:
        personaje = self.obtener_personaje(id_personaje)
        if personaje.oro < monto:
            raise FondosInsuficientes(
                "El personaje no tiene oro suficiente."
            )
        personaje.oro -= monto
        self.personajes.actualizar_oro(
            personaje.id_personaje, personaje.oro
        )
        return personaje

    def acreditar_oro(self, id_personaje: int, monto: Decimal) -> Personaje:
        personaje = self.obtener_personaje(id_personaje)
        personaje.oro += monto
        self.personajes.actualizar_oro(
            personaje.id_personaje, personaje.oro
        )
        return personaje
