# ============================================================================
# MÓDULO: auth  |  CAPA: infrastructure  |  ARCHIVO: bootstrap.py
# QUÉ HACE: Asegura que las cuentas de demostración tengan contraseña.
# DETALLE: función: asegurar_credenciales_demo
# ============================================================================
"""Bootstrap de credenciales para las cuentas de demostración.

`sql/02_seed.sql` ya crea las credenciales en una base nueva. Esta función
cubre el caso de un volumen existente: si Luis o Aracely no tienen
credencial, se les asigna la contraseña de demostración `Test1234`.
Nunca se ejecuta en producción ni reemplaza una contraseña existente.
"""

from src.core.config import APP_ENV
from src.core.database import SessionLocal
from src.core.security import hash_password
from src.modules.auth.domain.models import Credencial
from src.modules.auth.infrastructure.repository_impl import (
    CredencialRepositoryImpl,
    JugadorRepositoryImpl,
)

CUENTAS_DEMO = {
    "luis@example.com": "Test1234",
    "aracely@example.com": "Test1234",
}


def asegurar_credenciales_demo() -> None:
    """Crea la credencial de las cuentas demo solo si falta."""
    if APP_ENV == "production":
        return

    session = SessionLocal()
    try:
        jugadores = JugadorRepositoryImpl(session)
        credenciales = CredencialRepositoryImpl(session)
        for email, password in CUENTAS_DEMO.items():
            jugador = jugadores.obtener_por_email(email)
            if not jugador:
                continue
            if credenciales.obtener_por_jugador(jugador.id_jugador):
                continue
            credenciales.crear(
                Credencial(
                    id_jugador=jugador.id_jugador,
                    password_hash=hash_password(password),
                )
            )
            print(
                f"[bootstrap] credencial creada para {email} "
                "(contraseña de demostración)."
            )
    finally:
        session.close()
