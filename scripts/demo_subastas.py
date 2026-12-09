#!/usr/bin/env python3
"""Demostración completa de SubastaWOW desde la terminal.

Enciende el servidor, ejecuta las pruebas y recorre los flujos de subasta:
catálogo, qué está en venta, tiempo restante, publicación, pujas, reembolsos,
compra directa, correo, cancelación y expiración.

Uso:
    python3 scripts/demo_subastas.py --reset
    python3 scripts/demo_subastas.py            # conserva la base actual
    python3 scripts/demo_subastas.py --rapido   # sin pausas de demostración
"""

from __future__ import annotations

import argparse
import json
import subprocess
import sys
import time
import urllib.error
import urllib.request
from datetime import datetime
from decimal import Decimal

BASE = "http://localhost:8002"
APP = "subastaWOW-app"
DB = "subastaWOW-db"

# ---------------------------------------------------------------------------
# Presentación por terminal
# ---------------------------------------------------------------------------
class Color:
    CIAN = "\033[96m"
    VERDE = "\033[92m"
    AMARILLO = "\033[93m"
    ROJO = "\033[91m"
    GRIS = "\033[90m"
    NEGRITA = "\033[1m"
    FIN = "\033[0m"


def color(texto: object, codigo: str) -> str:
    if not sys.stdout.isatty():
        return str(texto)
    return f"{codigo}{texto}{Color.FIN}"


def log(mensaje: str) -> None:
    print(f"[{datetime.now():%H:%M:%S}] {mensaje}", flush=True)


def paso(titulo: str) -> None:
    print()
    print(color("=" * 72, Color.CIAN))
    print(color(f" {titulo}", Color.NEGRITA + Color.CIAN))
    print(color("=" * 72, Color.CIAN))


def dato(etiqueta: str, valor: object) -> None:
    print(f"  {color('✔', Color.VERDE)} {etiqueta}: {valor}", flush=True)


def aviso(mensaje: str) -> None:
    print(f"  {color('!', Color.AMARILLO)} {mensaje}", flush=True)


def pausa(segundos: float = 0.45) -> None:
    if not RAPIDO:
        time.sleep(segundos)


def tabla(cabeceras, filas) -> None:
    filas = [[str(c) for c in fila] for fila in filas]
    anchos = [len(str(c)) for c in cabeceras]
    for fila in filas:
        for i, valor in enumerate(fila):
            anchos[i] = max(anchos[i], len(valor))
    print("  " + "  ".join(
        color(str(c).ljust(anchos[i]), Color.NEGRITA)
        for i, c in enumerate(cabeceras)
    ))
    print("  " + "  ".join("-" * ancho for ancho in anchos))
    for fila in filas:
        print("  " + "  ".join(
            valor.ljust(anchos[i]) for i, valor in enumerate(fila)
        ))


# ---------------------------------------------------------------------------
# Utilidades HTTP y Docker
# ---------------------------------------------------------------------------
def http(metodo, ruta, token=None, cuerpo=None, esperado=(200, 201)):
    datos = json.dumps(cuerpo).encode("utf-8") if cuerpo is not None else None
    solicitud = urllib.request.Request(
        BASE + ruta, data=datos, method=metodo
    )
    solicitud.add_header("Content-Type", "application/json")
    if token:
        solicitud.add_header("Authorization", "Bearer " + token)
    try:
        with urllib.request.urlopen(solicitud) as respuesta:
            estado = respuesta.status
            texto = respuesta.read().decode("utf-8")
    except urllib.error.HTTPError as error:
        estado = error.code
        texto = error.read().decode("utf-8")
    contenido = json.loads(texto) if texto else None
    if estado not in esperado:
        raise RuntimeError(
            f"{metodo} {ruta} devolvió {estado}: {contenido}"
        )
    return contenido


def ejecutar(comando, **opciones) -> None:
    print(color("  $ " + " ".join(comando), Color.GRIS), flush=True)
    subprocess.run(comando, check=True, **opciones)


def ejecutar_sql(consulta: str) -> str:
    resultado = subprocess.run(
        [
            "docker", "exec", "-i", DB, "sh", "-c",
            'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" -tA',
        ],
        input=consulta,
        text=True,
        capture_output=True,
        check=True,
    )
    return resultado.stdout.strip()


def esperar_api(limite: int = 120) -> None:
    inicio = time.time()
    print("  Esperando la API ", end="", flush=True)
    while time.time() - inicio < limite:
        try:
            with urllib.request.urlopen(BASE + "/", timeout=2) as respuesta:
                if respuesta.status == 200:
                    print(" lista.", flush=True)
                    return
        except Exception:
            pass
        print(".", end="", flush=True)
        time.sleep(1)
    raise RuntimeError("La API no respondió a tiempo.")


def iniciar_servidor(reiniciar: bool) -> None:
    paso("PASO 1 · Encendiendo el servidor")
    ejecutar(["docker", "--version"], stdout=subprocess.DEVNULL)
    if reiniciar:
        aviso("Se eliminará el volumen de PostgreSQL para partir del seed limpio.")
        ejecutar(["docker", "compose", "down", "-v"])
    else:
        aviso("Se conserva la base actual (usa --reset para empezar de cero).")
    ejecutar(["docker", "compose", "up", "-d", "--build"])
    esperar_api()
    salud = http("GET", "/")
    dato("API", BASE)
    dato("Web", BASE + salud["web"])
    dato("Swagger", BASE + "/docs")
    print("  Módulos: " + ", ".join(salud["modules"]), flush=True)


def ejecutar_pruebas() -> None:
    paso("PASO 2 · Pruebas automáticas")
    subprocess.run(
        ["docker", "cp", "tests", f"{APP}:/app/tests"],
        check=True, stdout=subprocess.DEVNULL,
    )
    subprocess.run(
        ["docker", "cp", "sql", f"{APP}:/app/sql"],
        check=True, stdout=subprocess.DEVNULL,
    )
    ejecutar(["docker", "exec", APP, "python", "-m", "pytest", "-q", "/app/tests"])
    dato("Resultado", "suite completa sin fallos")


# ---------------------------------------------------------------------------
# Formatos
# ---------------------------------------------------------------------------
def dinero(valor) -> str:
    return f"{Decimal(str(valor)):.2f} oro"


def duracion(segundos) -> str:
    total = max(0, int(segundos or 0))
    horas, resto = divmod(total, 3600)
    minutos, segundos = divmod(resto, 60)
    return f"{horas:02d}:{minutos:02d}:{segundos:02d}"


def billetera(token) -> dict:
    return http("GET", "/users/me/wallet", token)


def mostrar_billetera(nombre: str, token) -> None:
    datos = billetera(token)
    dato(
        f"Billetera de {nombre}",
        f"disponible {dinero(datos['oro'])} | "
        f"retenido en pujas {dinero(datos['oro_retenido'])} | "
        f"total {dinero(datos['oro_total'])}",
    )


def inventario_cantidad(token, id_item: int) -> int:
    for fila in http("GET", "/users/me/inventory", token):
        if fila["id_item"] == id_item:
            return fila["cantidad"]
    return 0


def buscar_correo(token, texto: str, estado: str = "pendiente"):
    correos = http("GET", "/users/me/mail", token)
    for correo in sorted(
        correos, key=lambda c: c["id_correo"], reverse=True
    ):
        if texto in correo["asunto"] and (
            estado is None or correo["estado"] == estado
        ):
            return correo
    return None


def mostrar_subastas(titulo: str = "Qué está en venta") -> list:
    subastas = http("GET", "/auctions/")
    items = {
        i["id_item"]: i["nombre"]
        for i in http("GET", "/inventory/items")
    }
    print(f"\n  {color(titulo, Color.NEGRITA)}", flush=True)
    if not subastas:
        print("  (no hay subastas activas)", flush=True)
        return subastas
    tabla(
        ("ID", "Ítem", "Vendedor", "Salida", "Puja actual",
         "Compra ya", "Tiempo restante", "Estado"),
        [
            (
                s["id_subasta"],
                items.get(s["id_item"], s["id_item"]),
                s["id_vendedor"],
                dinero(s["precio_salida"]),
                dinero(s["puja_actual"]),
                dinero(s["precio_compra_directa"])
                if s["precio_compra_directa"] else "—",
                duracion(s["tiempo_restante"]),
                s["estado"],
            )
            for s in subastas
        ],
    )
    return subastas


# ---------------------------------------------------------------------------
# Flujos
# ---------------------------------------------------------------------------
def sesiones():
    paso("PASO 3 · Cuentas y sesiones")
    luis = http(
        "POST", "/auth/sessions",
        cuerpo={"email": "luis@example.com", "password": "Test1234"},
    )
    aracely = http(
        "POST", "/auth/sessions",
        cuerpo={"email": "aracely@example.com", "password": "Test1234"},
    )
    dato(
        "Luis",
        f"personaje {luis['personaje']['nombre']} "
        f"(id {luis['personaje']['id_personaje']}) con "
        f"{dinero(luis['personaje']['oro'])}",
    )
    dato(
        "Aracely",
        f"personaje {aracely['personaje']['nombre']} "
        f"(id {aracely['personaje']['id_personaje']}) con "
        f"{dinero(aracely['personaje']['oro'])}",
    )

    sufijo = time.time_ns() % 1_000_000
    postor = http(
        "POST", "/auth/register",
        cuerpo={
            "nombre": "Postor",
            "email": f"postor{sufijo}@example.com",
            "password": "Test1234",
            "personaje": f"Postor{sufijo}",
            "nivel": 1,
            "clase": "Aventurero",
        },
        esperado=(201,),
    )
    dato(
        "Postor de prueba",
        f"personaje {postor['personaje']['nombre']} "
        f"(id {postor['personaje']['id_personaje']}) con "
        f"{dinero(postor['personaje']['oro'])}",
    )
    pausa()
    return luis, aracely, postor


def catalogo():
    paso("PASO 4 · Ítems disponibles en el catálogo")
    items = http("GET", "/inventory/items")
    tabla(
        ("ID", "Nombre", "Rareza", "Nivel", "Precio base"),
        [
            (
                i["id_item"], i["nombre"], i["rareza"],
                i["nivel_requerido"], dinero(i["precio_base"]),
            )
            for i in items
        ],
    )
    dato("Total de ítems", len(items))
    pausa()
    return items


def venta_y_tiempo(items):
    paso("PASO 5 · Qué está en venta, tiempo restante y cuenta atrás")
    subastas = mostrar_subastas("Subastas activas del seed")
    if not subastas:
        raise RuntimeError(
            "No hay subastas activas. Ejecuta con --reset para partir del seed."
        )
    semilla = max(subastas, key=lambda s: s["id_subasta"])
    dato(
        "Subasta semilla",
        f"id {semilla['id_subasta']} | ítem {semilla['id_item']} | "
        f"cierra en {duracion(semilla['tiempo_restante'])} | "
        f"fecha fin {semilla['fecha_fin']}",
    )
    print("\n  Observando el paso del tiempo durante 3 segundos...", flush=True)
    pausa(3.0)
    actual = http("GET", f"/auctions/{semilla['id_subasta']}")
    dato(
        "Tiempo restante tras 3 segundos",
        f"{duracion(actual['tiempo_restante'])} "
        f"(antes {duracion(semilla['tiempo_restante'])})",
    )
    pausa()
    return semilla


def validaciones(semilla, luis, aracely, postor):
    paso("PASO 6 · Validaciones de las reglas de negocio")
    sid = semilla["id_subasta"]

    error = http(
        "POST", f"/auctions/{sid}/bids", luis["access_token"],
        {"monto": 200}, esperado=(400,),
    )
    dato("El vendedor no puede pujar en su propia subasta", error["detail"])

    error = http(
        "POST", f"/auctions/{sid}/bids", aracely["access_token"],
        {"monto": 100}, esperado=(400,),
    )
    dato("Puja por debajo del mínimo", error["detail"])

    error = http(
        "POST", f"/auctions/{sid}/bids", postor["access_token"],
        {"monto": 5000}, esperado=(400,),
    )
    dato("Puja sin oro suficiente", error["detail"])
    pausa()


def publicar_venta(luis, items):
    paso("PASO 7 · Venta: Luis publica un ítem")
    tela = next(i for i in items if i["nombre"] == "Tela de lino")
    antes = inventario_cantidad(luis["access_token"], tela["id_item"])
    mostrar_billetera("Luis antes de publicar", luis["access_token"])
    subasta = http(
        "POST", "/auctions/", luis["access_token"],
        cuerpo={
            "id_item": tela["id_item"],
            "precio_salida": 10,
            "precio_compra_directa": 25,
            "duracion_horas": 24,
            "cantidad": 1,
        },
        esperado=(201,),
    )
    despues = inventario_cantidad(luis["access_token"], tela["id_item"])
    dato(
        "Subasta publicada",
        f"id {subasta['id_subasta']} | {tela['nombre']} | "
        f"salida {dinero(subasta['precio_salida'])} | "
        f"compra directa {dinero(subasta['precio_compra_directa'])} | "
        f"cierra en {duracion(subasta['tiempo_restante'])}",
    )
    dato("Inventario de Luis", f"{tela['nombre']}: {antes} → {despues}")
    mostrar_billetera("Luis tras pagar el depósito del 5 %", luis["access_token"])
    pausa()
    return subasta


def pujas_y_compra(subasta, luis, aracely, postor):
    paso("PASO 8 · Pujas, reembolso al ser superado y compra directa")
    sid = subasta["id_subasta"]

    puja = http(
        "POST", f"/auctions/{sid}/bids", aracely["access_token"],
        {"monto": 10.01}, esperado=(201,),
    )
    dato(
        "Aracely puja",
        f"{dinero(puja['monto'])} | estado {puja['estado']}",
    )
    mostrar_billetera("Aracely después de pujar", aracely["access_token"])

    puja = http(
        "POST", f"/auctions/{sid}/bids", postor["access_token"],
        {"monto": 15}, esperado=(201,),
    )
    dato(
        "El Postor supera la puja",
        f"{dinero(puja['monto'])} | estado {puja['estado']}",
    )
    mostrar_billetera("Aracely reembolsada", aracely["access_token"])
    mostrar_billetera("Postor con oro retenido", postor["access_token"])

    compra = http(
        "POST", f"/auctions/{sid}/buy", postor["access_token"], {},
    )
    dato(
        "Compra directa",
        f"{dinero(compra['monto'])} | estado {compra['estado']}",
    )
    mostrar_billetera("Postor tras la compra", postor["access_token"])

    pago = buscar_correo(luis["access_token"], "Pago de subasta")
    item = buscar_correo(postor["access_token"], "Compra directa")
    dato(
        "Correo al vendedor",
        f"{pago['asunto']} | oro {dinero(pago['oro'])}",
    )
    dato(
        "Correo al comprador",
        f"{item['asunto']} | ítem {item['item_nombre']}",
    )

    http(
        "POST", f"/users/me/mail/{pago['id_correo']}/claim",
        luis["access_token"],
    )
    dato("Luis cobra el pago", "correo marcado como cobrado")
    http(
        "POST", f"/users/me/mail/{item['id_correo']}/claim",
        postor["access_token"],
    )
    dato("El Postor cobra el ítem", f"{item['item_nombre']} en su inventario")
    mostrar_billetera("Luis con el pago acreditado", luis["access_token"])
    dato(
        "Inventario del Postor",
        f"{item['item_nombre']}: "
        f"{inventario_cantidad(postor['access_token'], item['id_item'])}",
    )

    error = http(
        "POST", f"/users/me/mail/{pago['id_correo']}/claim",
        luis["access_token"], esperado=(400,),
    )
    dato("No se puede cobrar dos veces el mismo correo", error["detail"])
    pausa()
    return item


def cancelacion(items, luis, aracely):
    paso("PASO 9 · Cancelación: reembolso y devolución del ítem")
    tela = next(i for i in items if i["nombre"] == "Tela de lino")
    antes = inventario_cantidad(luis["access_token"], tela["id_item"])
    subasta = http(
        "POST", "/auctions/", luis["access_token"],
        cuerpo={
            "id_item": tela["id_item"],
            "precio_salida": 10,
            "precio_compra_directa": 25,
            "duracion_horas": 8,
            "cantidad": 1,
        },
        esperado=(201,),
    )
    sid = subasta["id_subasta"]
    durante = inventario_cantidad(luis["access_token"], tela["id_item"])
    dato(
        "Subasta a cancelar",
        f"id {sid} | {tela['nombre']} | inventario {antes} → {durante}",
    )

    puja = http(
        "POST", f"/auctions/{sid}/bids", aracely["access_token"],
        {"monto": 10.01}, esperado=(201,),
    )
    dato("Aracely puja", dinero(puja["monto"]))
    mostrar_billetera("Aracely con la puja retenida", aracely["access_token"])

    cancelada = http(
        "POST", f"/auctions/{sid}/cancel", luis["access_token"], {},
    )
    despues = inventario_cantidad(luis["access_token"], tela["id_item"])
    dato("Subasta cancelada", f"estado {cancelada['estado']}")
    dato("Ítem devuelto a Luis", f"inventario {durante} → {despues}")
    mostrar_billetera("Aracely con el reembolso", aracely["access_token"])
    pausa()


def expiracion(items, luis):
    paso("PASO 10 · Expiración por tiempo y devolución por correo")
    tela = next(i for i in items if i["nombre"] == "Tela de lino")
    subasta = http(
        "POST", "/auctions/", luis["access_token"],
        cuerpo={
            "id_item": tela["id_item"],
            "precio_salida": 10,
            "duracion_horas": 2,
            "cantidad": 1,
        },
        esperado=(201,),
    )
    sid = subasta["id_subasta"]
    dato(
        "Subasta publicada",
        f"id {sid} | duración 2 h | "
        f"tiempo restante {duracion(subasta['tiempo_restante'])}",
    )
    aviso("Para no esperar 2 horas, la demo adelanta la fecha fin con SQL.")

    ejecutar_sql(
        f"UPDATE subasta SET fecha_fin = now() - interval '1 minute' "
        f"WHERE id_subasta = {sid};"
    )
    vencida = http("GET", f"/auctions/{sid}")
    dato(
        "Tiempo restante ya vencido",
        f"{duracion(vencida['tiempo_restante'])} | "
        f"fecha fin {vencida['fecha_fin']}",
    )

    http("POST", f"/auctions/{sid}/close")
    cerrada = http("GET", f"/auctions/{sid}")
    dato("Cierre por expiración", f"estado {cerrada['estado']}")

    correo = buscar_correo(luis["access_token"], "Subasta expirada")
    dato(
        "Correo de devolución",
        f"{correo['asunto']} | ítem {correo['item_nombre']}",
    )
    http(
        "POST", f"/users/me/mail/{correo['id_correo']}/claim",
        luis["access_token"],
    )
    dato(
        "Ítem recuperado",
        f"{tela['nombre']}: "
        f"{inventario_cantidad(luis['access_token'], tela['id_item'])}",
    )
    pausa()


def resumen(luis, aracely):
    paso("PASO 11 · Estado final")
    mostrar_subastas("Subastas activas al terminar")
    publicaciones = http("GET", "/users/me/auctions", luis["access_token"])
    estados = sorted({p["estado"] for p in publicaciones})
    dato("Actividades de Luis", ", ".join(estados))
    pujas = http("GET", "/users/me/bids", aracely["access_token"])
    dato("Pujas registradas por Aracely", len(pujas))
    mostrar_billetera("Luis al final", luis["access_token"])
    mostrar_billetera("Aracely al final", aracely["access_token"])

    print()
    print(color("=" * 72, Color.VERDE))
    print(color(" DEMOSTRACIÓN COMPLETA TERMINADA", Color.NEGRITA + Color.VERDE))
    print(color("=" * 72, Color.VERDE))
    for linea in (
        "Servidor encendido y health check OK",
        "Pruebas automáticas ejecutadas",
        "Catálogo de ítems y subastas activas mostrados",
        "Tiempo restante observado en tiempo real",
        "Venta publicada con depósito del 5 %",
        "Pujas, reembolso al superado y compra directa",
        "Correo del vendedor y del comprador cobrados",
        "Cancelación con reembolso y devolución del ítem",
        "Expiración por tiempo y devolución por correo",
        "Errores de reglas de negocio verificados",
    ):
        print(f"  {color('✔', Color.VERDE)} {linea}")
    print()
    print(f"  Web:     {BASE}/ui/")
    print(f"  Swagger: {BASE}/docs")
    print()


# ---------------------------------------------------------------------------
# Programa principal
# ---------------------------------------------------------------------------
RAPIDO = False


def main() -> None:
    global RAPIDO
    parser = argparse.ArgumentParser(
        description="Demostración completa de SubastaWOW por terminal."
    )
    parser.add_argument(
        "--reset", action="store_true",
        help="elimina el volumen de PostgreSQL y parte del seed limpio",
    )
    parser.add_argument(
        "--rapido", action="store_true",
        help="no hace pausas de demostración",
    )
    opciones = parser.parse_args()
    RAPIDO = opciones.rapido

    print(color("=" * 72, Color.CIAN))
    print(color(
        " SUBASTAWOW · DEMOSTRACIÓN COMPLETA DESDE LA TERMINAL",
        Color.NEGRITA + Color.CIAN,
    ))
    print(color("=" * 72, Color.CIAN))
    print(
        " Subasta, puja, compra, ítems, correo, tiempo restante, "
        "expiración y cancelación."
    )
    print(" Todo se ejecuta contra la API real y se muestra en vivo.")

    try:
        iniciar_servidor(opciones.reset)
        ejecutar_pruebas()
        luis, aracely, postor = sesiones()
        items = catalogo()
        semilla = venta_y_tiempo(items)
        validaciones(semilla, luis, aracely, postor)
        subasta = publicar_venta(luis, items)
        pujas_y_compra(subasta, luis, aracely, postor)
        cancelacion(items, luis, aracely)
        expiracion(items, luis)
        resumen(luis, aracely)
    except KeyboardInterrupt:
        print("\nDemostración interrumpida por el usuario.")
        raise SystemExit(130)
    except Exception as error:
        print(color(f"\nERROR: {error}", Color.ROJO))
        print("Sugerencia: ejecuta con --reset para partir de una base limpia.")
        raise SystemExit(1)


if __name__ == "__main__":
    main()
