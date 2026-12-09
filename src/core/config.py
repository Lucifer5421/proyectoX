# ============================================================================
# MÓDULO: core  |  CAPA: base  |  ARCHIVO: config.py
# QUÉ HACE: Lee la configuración del entorno (.env) y expone los ajustes de la aplicación.
# DETALLE: lee .env y expone la URL de la base de datos y la clave de las sesiones
# ============================================================================
import os

from dotenv import load_dotenv

load_dotenv()

DATABASE_URL = os.getenv(
    "DATABASE_URL",
    "postgresql+psycopg2://wow_auction_user:wow_auction_password@localhost:5433/wow_auctions",
)
APP_ENV = os.getenv("APP_ENV", "development")
APP_PORT = int(os.getenv("APP_PORT", "8002"))

# Clave con la que se firman los tokens de sesión. En producción debe venir
# del entorno; el valor por omisión solo sirve para desarrollo local.
SECRET_KEY = os.getenv("SECRET_KEY", "cambia-esta-clave-en-produccion")
ACCESS_TOKEN_MINUTES = int(os.getenv("ACCESS_TOKEN_MINUTES", "720"))
