using SubastaYa.Domain.Enums;

namespace SubastaYa.Domain.Entidades;

/// <summary>Correo del personaje: entrega de ítems o de oro tras una subasta.</summary>
public class Correo
{
    public int IdCorreo { get; set; }
    public int IdDestinatario { get; set; }
    public int? IdItem { get; set; }
    public int Cantidad { get; set; }
    public decimal Oro { get; set; }
    public string Asunto { get; set; } = null!;
    public EstadoCorreo Estado { get; set; } = EstadoCorreo.Pendiente;
    public DateTime Fecha { get; set; }

    public Personaje Destinatario { get; set; } = null!;
    public Item? Item { get; set; }
}
