using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SubastaYa.Domain;
using SubastaYa.Domain.Entidades;
using SubastaYa.Domain.Enums;
using SubastaYa.Infrastructure.Persistencia;

namespace SubastaYa.Infrastructure.Seed;

/// <summary>
/// Datos de demostración alineados al modelo lógico 2.1. No usa <c>HasData</c> porque
/// las fechas de las subastas se calculan relativas al arranque. Es idempotente: si ya
/// hay jugadores, no toca nada.
/// </summary>
public static class DatosSemilla
{
    private const string PasswordDePrueba = "Test1234";

    public static void AplicarDatosSemilla(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (contexto.Jugadores.Any())
        {
            return;
        }

        var ahora = Tiempo.Ahora();
        var hash = BCrypt.Net.BCrypt.HashPassword(PasswordDePrueba, 11);

        // ---------- Catálogo de ítems ----------
        var espada = new Item
        {
            Nombre = "Espada de fuego",
            Rareza = Rareza.Raro,
            NivelRequerido = 10,
            PrecioBase = 500m
        };

        var pocion = new Item
        {
            Nombre = "Poción de maná",
            Rareza = Rareza.Comun,
            NivelRequerido = 1,
            PrecioBase = 50m
        };

        var tela = new Item
        {
            Nombre = "Tela de lino",
            Rareza = Rareza.Comun,
            NivelRequerido = 1,
            PrecioBase = 20m
        };

        var coraza = new Item
        {
            Nombre = "Coraza de placas",
            Rareza = Rareza.Epica,
            NivelRequerido = 40,
            PrecioBase = 2500m
        };

        var cetro = new Item
        {
            Nombre = "Cetro arcano",
            Rareza = Rareza.Legendaria,
            NivelRequerido = 60,
            PrecioBase = 8000m
        };

        contexto.Items.AddRange(espada, pocion, tela, coraza, cetro);
        contexto.SaveChanges();

        // ---------- Jugadores, personajes y credenciales ----------
        // El oro que se carga ya descuenta los depósitos y el escrow de las subastas de
        // ejemplo, para que el saldo de la semilla sea consistente con las reglas.
        var luis = new Jugador
        {
            Nombre = "Luis",
            Email = "luis@example.com",
            FechaRegistro = ahora.AddDays(-7),
            Credencial = new AuthCredencial
            {
                PasswordHash = hash,
                FechaActualizacion = ahora
            },
            Personajes =
            {
                new Personaje
                {
                    Nombre = "Luis",
                    Nivel = 60,
                    Clase = "Guerrero",
                    Oro = 9947.50m
                }
            }
        };

        var aracely = new Jugador
        {
            Nombre = "Aracely",
            Email = "aracely@example.com",
            FechaRegistro = ahora.AddDays(-6),
            Credencial = new AuthCredencial
            {
                PasswordHash = hash,
                FechaActualizacion = ahora
            },
            Personajes =
            {
                new Personaje
                {
                    Nombre = "Aracely",
                    Nivel = 60,
                    Clase = "Maga",
                    Oro = 3795m
                }
            }
        };

        contexto.Jugadores.AddRange(luis, aracely);
        contexto.SaveChanges();

        var luisPj = luis.Personajes.First();
        var aracelyPj = aracely.Personajes.First();

        // ---------- Inventarios ----------
        contexto.Inventarios.AddRange(
            new Inventario { IdPersonaje = luisPj.IdPersonaje, IdItem = espada.IdItem, Cantidad = 1 },
            new Inventario { IdPersonaje = luisPj.IdPersonaje, IdItem = tela.IdItem, Cantidad = 10 },
            new Inventario { IdPersonaje = luisPj.IdPersonaje, IdItem = pocion.IdItem, Cantidad = 4 },
            new Inventario { IdPersonaje = aracelyPj.IdPersonaje, IdItem = tela.IdItem, Cantidad = 10 },
            new Inventario { IdPersonaje = aracelyPj.IdPersonaje, IdItem = pocion.IdItem, Cantidad = 5 },
            new Inventario { IdPersonaje = aracelyPj.IdPersonaje, IdItem = coraza.IdItem, Cantidad = 1 },
            new Inventario { IdPersonaje = aracelyPj.IdPersonaje, IdItem = cetro.IdItem, Cantidad = 1 });

        // ---------- Subastas ----------
        var subastaEspada = new Subasta
        {
            IdVendedor = luisPj.IdPersonaje,
            IdItem = espada.IdItem,
            Cantidad = 1,
            PrecioSalida = 1000m,
            PrecioCompraDirecta = 2500m,
            DuracionHoras = 24,
            Estado = EstadoSubasta.Activa,
            FechaInicio = ahora.AddHours(-1),
            FechaFin = ahora.AddHours(23),
            Deposito = new Deposito { Monto = 50m, Pagado = true, Fecha = ahora.AddHours(-1) }
        };

        var subastaTela = new Subasta
        {
            IdVendedor = aracelyPj.IdPersonaje,
            IdItem = tela.IdItem,
            Cantidad = 5,
            PrecioSalida = 100m,
            PrecioCompraDirecta = null,
            DuracionHoras = 8,
            Estado = EstadoSubasta.Activa,
            FechaInicio = ahora.AddMinutes(-30),
            FechaFin = ahora.AddHours(7.5),
            Deposito = new Deposito { Monto = 5m, Pagado = true, Fecha = ahora.AddMinutes(-30) }
        };

        // Vencida sin pujas: al arrancar, el worker la pasa a expirada y genera el correo
        // de devolución del ítem.
        var subastaPocion = new Subasta
        {
            IdVendedor = luisPj.IdPersonaje,
            IdItem = pocion.IdItem,
            Cantidad = 1,
            PrecioSalida = 50m,
            PrecioCompraDirecta = null,
            DuracionHoras = 2,
            Estado = EstadoSubasta.Activa,
            FechaInicio = ahora.AddHours(-2),
            FechaFin = ahora.AddMinutes(-10),
            Deposito = new Deposito { Monto = 2.50m, Pagado = true, Fecha = ahora.AddHours(-2) }
        };

        contexto.Subastas.AddRange(subastaEspada, subastaTela, subastaPocion);
        contexto.SaveChanges();

        // ---------- Puja de ejemplo ----------
        // Aracely lidera la subasta de la espada. Su oro ya tiene descontado el escrow
        // de 1200: al ser superada, se le devuelve automáticamente.
        contexto.Pujas.Add(new Puja
        {
            IdSubasta = subastaEspada.IdSubasta,
            IdComprador = aracelyPj.IdPersonaje,
            Monto = 1200m,
            Estado = EstadoPuja.Activa,
            Fecha = ahora.AddMinutes(-40)
        });

        contexto.SaveChanges();
    }
}
