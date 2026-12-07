namespace SubastaYa.Domain.Entidades;

/// <summary>Existencias de un ítem en el inventario de un personaje.</summary>
public class Inventario
{
    public int IdInventario { get; set; }
    public int IdPersonaje { get; set; }
    public int IdItem { get; set; }
    public int Cantidad { get; set; }

    public Personaje Personaje { get; set; } = null!;
    public Item Item { get; set; } = null!;
}
