using SubastaYa.Domain.Enums;

namespace SubastaYa.Domain.Entidades;

/// <summary>Venta concreta de una subasta. Relación 1:1 con la subasta.</summary>
public class Transaccion
{
    public int IdTransaccion { get; set; }
    public int IdSubasta { get; set; }
    public int IdComprador { get; set; }
    public decimal Monto { get; set; }
    public TipoTransaccion Tipo { get; set; }
    public DateTime Fecha { get; set; }

    public Subasta Subasta { get; set; } = null!;
    public Personaje Comprador { get; set; } = null!;
}
