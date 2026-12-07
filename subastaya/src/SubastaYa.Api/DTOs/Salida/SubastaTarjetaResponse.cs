namespace SubastaYa.Api.DTOs.Salida;

public class SubastaTarjetaResponse
{
    public int Id { get; set; }
    public string NombreItem { get; set; } = null!;
    public string Rareza { get; set; } = null!;
    public string RarezaNombre { get; set; } = null!;
    public int NivelRequerido { get; set; }
    public int Cantidad { get; set; }
    public string NombreVendedor { get; set; } = null!;

    public decimal PrecioSalida { get; set; }
    public decimal PrecioActual { get; set; }
    public decimal? PrecioCompraDirecta { get; set; }

    public int CantidadOfertas { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Estado { get; set; } = null!;

    /// <summary>Segundos que faltan para el cierre; 0 si ya venció.</summary>
    public int TiempoRestanteSegundos { get; set; }

    public int? IdGanadorActual { get; set; }
    public string? NombreGanadorActual { get; set; }
}
