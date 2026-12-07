using SubastaYa.Domain.Enums;

namespace SubastaYa.Domain.Entidades;

public class Puja
{
    public int IdPuja { get; set; }
    public int IdSubasta { get; set; }
    public int IdComprador { get; set; }
    public decimal Monto { get; set; }
    public EstadoPuja Estado { get; set; } = EstadoPuja.Activa;
    public DateTime Fecha { get; set; }

    public Subasta Subasta { get; set; } = null!;
    public Personaje Comprador { get; set; } = null!;
}
