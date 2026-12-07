using SubastaYa.Domain;
using SubastaYa.Domain.Entidades;

namespace SubastaYa.Api.DTOs.Salida;

/// <summary>
/// Vista pública de una cuenta y del personaje con el que opera la sesión.
/// No expone el hash de la contraseña.
/// </summary>
public class UsuarioResponse
{
    public int IdJugador { get; set; }
    public string Email { get; set; } = null!;
    public string Nombre { get; set; } = null!;
    public DateTime FechaRegistro { get; set; }

    public int IdPersonaje { get; set; }
    public string NombrePersonaje { get; set; } = null!;
    public int Nivel { get; set; }
    public string? Clase { get; set; }
    public decimal Oro { get; set; }

    public static UsuarioResponse Desde(Jugador jugador, Personaje personaje) => new()
    {
        IdJugador = jugador.IdJugador,
        Email = jugador.Email,
        Nombre = jugador.Nombre,
        FechaRegistro = Tiempo.ComoUtc(jugador.FechaRegistro),
        IdPersonaje = personaje.IdPersonaje,
        NombrePersonaje = personaje.Nombre,
        Nivel = personaje.Nivel,
        Clase = personaje.Clase,
        Oro = personaje.Oro
    };
}
