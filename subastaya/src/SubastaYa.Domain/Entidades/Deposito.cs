namespace SubastaYa.Domain.Entidades;

/// <summary>Garantía que paga el vendedor al publicar. Relación 1:1 con la subasta.</summary>
public class Deposito
{
    public int IdDeposito { get; set; }
    public int IdSubasta { get; set; }
    public decimal Monto { get; set; }
    public bool Pagado { get; set; }
    public DateTime Fecha { get; set; }

    public Subasta Subasta { get; set; } = null!;
}
