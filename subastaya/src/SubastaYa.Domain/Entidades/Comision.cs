namespace SubastaYa.Domain.Entidades;

/// <summary>Comisión que cobra la casa al cerrar la venta. Relación 1:1 con la subasta.</summary>
public class Comision
{
    public int IdComision { get; set; }
    public int IdSubasta { get; set; }
    public decimal Porcentaje { get; set; }
    public decimal Monto { get; set; }
    public DateTime Fecha { get; set; }

    public Subasta Subasta { get; set; } = null!;
}
