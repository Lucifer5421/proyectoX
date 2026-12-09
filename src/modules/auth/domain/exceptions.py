# ============================================================================
# MÓDULO: auth  |  CAPA: domain  |  ARCHIVO: exceptions.py
# QUÉ HACE: Excepciones de negocio del módulo auth.
# DETALLE: clases: AuthError, JugadorNoEncontrado, PersonajeNoEncontrado,
#          FondosInsuficientes, CuentaYaExiste, CredencialesInvalidas
# ============================================================================
"""Excepciones de negocio del módulo auth."""


class AuthError(Exception):
    """Error base del dominio de autenticación/cuentas."""


class JugadorNoEncontrado(AuthError):
    pass


class PersonajeNoEncontrado(AuthError):
    pass


class FondosInsuficientes(AuthError):
    pass


class CuentaYaExiste(AuthError):
    """El correo o el nombre del personaje ya están registrados."""


class CredencialesInvalidas(AuthError):
    """El correo o la contraseña no coinciden con una cuenta."""
