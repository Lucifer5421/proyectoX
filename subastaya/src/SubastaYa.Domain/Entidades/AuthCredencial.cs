namespace SubastaYa.Domain.Entidades;

/// <summary>
/// Tabla técnica de autenticación. No forma parte del modelo lógico 2.1: el modelo
/// no guarda contraseñas y el login de la app las necesita. Vive aparte para no
/// agregar columnas a <c>jugador</c>.
/// </summary>
public class AuthCredencial
{
    public int IdCredencial { get; set; }
    public int IdJugador { get; set; }
    public string PasswordHash { get; set; } = null!;
    public DateTime FechaActualizacion { get; set; }

    public Jugador Jugador { get; set; } = null!;
}
