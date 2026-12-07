namespace SubastaYa.Domain.Entidades;

/// <summary>
/// Personaje del jugador. Es el dueño del oro, del inventario, de las subastas,
/// de las pujas, de las compras y del correo.
/// </summary>
public class Personaje
{
    public int IdPersonaje { get; set; }
    public int IdJugador { get; set; }
    public string Nombre { get; set; } = null!;
    public int Nivel { get; set; } = 1;
    public string? Clase { get; set; }
    public decimal Oro { get; set; }

    /// <summary>GUID del personaje en acore_characters.characters; puede ser nulo.</summary>
    public int? WowGuid { get; set; }

    public Jugador Jugador { get; set; } = null!;
    public ICollection<Inventario> Inventario { get; set; } = new List<Inventario>();
    public ICollection<Subasta> Subastas { get; set; } = new List<Subasta>();
    public ICollection<Puja> Pujas { get; set; } = new List<Puja>();
    public ICollection<Transaccion> Compras { get; set; } = new List<Transaccion>();
    public ICollection<Correo> Correos { get; set; } = new List<Correo>();
}
