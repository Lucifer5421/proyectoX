"""Pruebas de las primitivas de sesión: hash de contraseñas y JWT.

No necesitan base de datos ni servidor: validan `src/core/security.py`.
"""

import pytest

from src.core.security import (
    create_access_token,
    decode_access_token,
    hash_password,
    verify_password,
)


def test_hash_password_verifica_la_contrasena_correcta():
    stored = hash_password("Test1234")

    assert stored.startswith("pbkdf2_sha256$")
    assert verify_password("Test1234", stored)
    assert not verify_password("otra-clave", stored)


def test_verify_password_rechaza_un_hash_mal_formado():
    assert not verify_password("Test1234", "texto-sin-formato")


def test_token_incluye_jugador_personaje_y_expiracion():
    token = create_access_token(
        id_jugador=7, id_personaje=9, expires_minutes=5
    )
    payload = decode_access_token(token)

    assert payload["sub"] == "7"
    assert payload["personaje"] == 9
    assert payload["exp"] > payload["iat"]


def test_token_vencido_o_alterado_se_rechaza():
    vencido = create_access_token(
        id_jugador=1, id_personaje=2, expires_minutes=-1
    )
    with pytest.raises(ValueError):
        decode_access_token(vencido)

    alterado = create_access_token(id_jugador=1, id_personaje=2) + "x"
    with pytest.raises(ValueError):
        decode_access_token(alterado)
