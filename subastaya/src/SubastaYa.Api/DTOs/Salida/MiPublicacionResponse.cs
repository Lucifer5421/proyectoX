namespace SubastaYa.Api.DTOs.Salida;

/// <summary>Una subasta vista por su vendedor: cuánto recaudó y cómo terminó.</summary>
public class MiPublicacionResponse
{
    public int Id { get; set; }
    public string NombreItem { get; set; } = null!;
    public string Estado { get; set; } = null!;
    public decimal PrecioActual { get; set; }
    public int CantidadOfertas { get; set; }
    public DateTime FechaFin { get; set; }

    /// <summary>Monto neto que recibe el vendedor (precio final menos comisión).</summary>
    public decimal Recaudado { get; set; }

    public decimal Comision { get; set; }
    public decimal Deposito { get; set; }
    public string EstadoAdjudicacion { get; set; } = null!;
    public string? NombreGanador { get; set; }
}
