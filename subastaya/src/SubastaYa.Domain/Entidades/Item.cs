using SubastaYa.Domain.Enums;

namespace SubastaYa.Domain.Entidades;

/// <summary>Catálogo de ítems subastables.</summary>
public class Item
{
    public int IdItem { get; set; }
    public string Nombre { get; set; } = null!;
    public Rareza Rareza { get; set; } = Rareza.Comun;
    public int NivelRequerido { get; set; } = 1;
    public decimal PrecioBase { get; set; }

    /// <summary>entry de acore_world.item_template; puede ser nulo.</summary>
    public int? WowEntry { get; set; }

    public ICollection<Inventario> Inventarios { get; set; } = new List<Inventario>();
    public ICollection<Subasta> Subastas { get; set; } = new List<Subasta>();
    public ICollection<Correo> Correos { get; set; } = new List<Correo>();
}
