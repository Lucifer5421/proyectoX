namespace SubastaYa.Api.DTOs.Salida;

/// <summary>Una subasta en la que el personaje ofertó, con su resultado.</summary>
public class MiParticipacionResponse
{
    public int SubastaId { get; set; }
    public string NombreItem { get; set; } = null!;
    public string Estado { get; set; } = null!;

    public decimal MiOfertaMaxima { get; set; }
    public decimal PrecioActual { get; set; }
    public DateTime FechaFin { get; set; }

    /// <summary>Liderando, Superado, Ganada o No ganada.</summary>
    public string Resultado { get; set; } = null!;
}
