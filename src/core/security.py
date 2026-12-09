# ============================================================================
# MÓDULO: core  |  CAPA: base  |  ARCHIVO: security.py
# QUÉ HACE: Hashea contraseñas y firma/verifica los tokens de sesión (JWT HS256).
# DETALLE: funciones: hash_password, verify_password, create_access_token, decode_access_token
# ============================================================================
"""Seguridad de la aplicación sin dependencias externas.

- Contraseñas: PBKDF2-HMAC-SHA256 con sal aleatoria.
- Sesiones: JWT firmado con HS256 usando la biblioteca estándar.
"""

import base64
import hashlib
import hmac
import json
import os
import time
from typing import Any, Dict

from src.core.config import ACCESS_TOKEN_MINUTES, SECRET_KEY

_PBKDF2_ITERATIONS = 240_000
_PBKDF2_ALGORITHM = "pbkdf2_sha256"


# ---------------------------------------------------------------------------
# Utilidades base64url
# ---------------------------------------------------------------------------
def _b64encode(data: bytes) -> str:
    """Codifica bytes en base64url sin relleno (formato JWT)."""
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode("ascii")


def _b64decode(data: str) -> bytes:
    """Decodifica base64url aceptando o no el relleno."""
    relleno = "=" * (-len(data) % 4)
    return base64.urlsafe_b64decode(data + relleno)


# ---------------------------------------------------------------------------
# Contraseñas
# ---------------------------------------------------------------------------
def hash_password(password: str) -> str:
    """Devuelve un hash PBKDF2 con sal aleatoria y formato verificable."""
    salt = os.urandom(16)
    digest = hashlib.pbkdf2_hmac(
        "sha256", password.encode("utf-8"), salt, _PBKDF2_ITERATIONS
    )
    return (
        f"{_PBKDF2_ALGORITHM}${_PBKDF2_ITERATIONS}$"
        f"{salt.hex()}${digest.hex()}"
    )


def verify_password(password: str, stored: str) -> bool:
    """Compara una contraseña con el hash guardado en la base."""
    try:
        algoritmo, iteraciones, salt_hex, hash_hex = stored.split("$")
        if algoritmo != _PBKDF2_ALGORITHM:
            return False
        digest = hashlib.pbkdf2_hmac(
            "sha256",
            password.encode("utf-8"),
            bytes.fromhex(salt_hex),
            int(iteraciones),
        )
        return hmac.compare_digest(digest.hex(), hash_hex)
    except (ValueError, TypeError):
        return False


# ---------------------------------------------------------------------------
# Tokens de sesión (JWT HS256)
# ---------------------------------------------------------------------------
def create_access_token(
    *,
    id_jugador: int,
    id_personaje: int,
    expires_minutes: int = ACCESS_TOKEN_MINUTES,
) -> str:
    """Crea un JWT con el jugador, el personaje y la fecha de expiración."""
    ahora = int(time.time())
    header = {"alg": "HS256", "typ": "JWT"}
    payload = {
        "sub": str(id_jugador),
        "personaje": int(id_personaje),
        "iat": ahora,
        "exp": ahora + expires_minutes * 60,
    }

    partes = [
        _b64encode(
            json.dumps(header, separators=(",", ":")).encode("utf-8")
        ),
        _b64encode(
            json.dumps(payload, separators=(",", ":")).encode("utf-8")
        ),
    ]
    firma = hmac.new(
        SECRET_KEY.encode("utf-8"),
        ".".join(partes).encode("ascii"),
        hashlib.sha256,
    ).digest()
    partes.append(_b64encode(firma))
    return ".".join(partes)


def decode_access_token(token: str) -> Dict[str, Any]:
    """Verifica la firma y la expiración; devuelve el payload del JWT."""
    try:
        header_b64, payload_b64, firma_b64 = token.split(".")
    except ValueError as exc:
        raise ValueError("Token mal formado.") from exc

    esperada = hmac.new(
        SECRET_KEY.encode("utf-8"),
        f"{header_b64}.{payload_b64}".encode("ascii"),
        hashlib.sha256,
    ).digest()
    if not hmac.compare_digest(esperada, _b64decode(firma_b64)):
        raise ValueError("La firma del token no es válida.")

    try:
        payload = json.loads(_b64decode(payload_b64).decode("utf-8"))
    except (ValueError, UnicodeDecodeError) as exc:
        raise ValueError("El contenido del token no es válido.") from exc

    if int(payload.get("exp", 0)) < int(time.time()):
        raise ValueError("El token venció; vuelve a iniciar sesión.")
    if "sub" not in payload or "personaje" not in payload:
        raise ValueError("El token no contiene la sesión del personaje.")
    return payload
