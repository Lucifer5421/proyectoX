namespace SubastaYa.Domain.Entidades;

/// <summary>
/// Cuenta de la casa de subastas. El oro y la actividad viven en el personaje.
/// </summary>
public class Jugador
{
    public int IdJugador { get; set; }
    public string Nombre { get; set; } = null!;
    public string Email { get; set; } = null!;
    public DateTime FechaRegistro { get; set; }

    /// <summary>Columna técnica de integración con AzerothCore; puede ser nula.</summary>
    public int? WowAccountId { get; set; }

    public AuthCredencial? Credencial { get; set; }
    public ICollection<Personaje> Personajes { get; set; } = new List<Personaje>();
}
