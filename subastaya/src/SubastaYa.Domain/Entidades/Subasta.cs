using SubastaYa.Domain.Enums;

namespace SubastaYa.Domain.Entidades;

public class Subasta
{
    public int IdSubasta { get; set; }
    public int IdVendedor { get; set; }
    public int IdItem { get; set; }
    public int Cantidad { get; set; } = 1;
    public decimal PrecioSalida { get; set; }
    public decimal? PrecioCompraDirecta { get; set; }
    public int DuracionHoras { get; set; } = 24;
    public EstadoSubasta Estado { get; set; } = EstadoSubasta.Activa;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }

    public Personaje Vendedor { get; set; } = null!;
    public Item Item { get; set; } = null!;
    public ICollection<Puja> Pujas { get; set; } = new List<Puja>();
    public Deposito? Deposito { get; set; }
    public Comision? Comision { get; set; }
    public Transaccion? Transaccion { get; set; }
}
