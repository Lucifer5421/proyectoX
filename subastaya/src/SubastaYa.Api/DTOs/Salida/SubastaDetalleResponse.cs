namespace SubastaYa.Api.DTOs.Salida;

public class SubastaDetalleResponse
{
    public int Id { get; set; }
    public string NombreItem { get; set; } = null!;
    public string Rareza { get; set; } = null!;
    public string RarezaNombre { get; set; } = null!;
    public int NivelRequerido { get; set; }
    public decimal PrecioBaseItem { get; set; }
    public int Cantidad { get; set; }

    public string NombreVendedor { get; set; } = null!;

    public decimal PrecioSalida { get; set; }
    public decimal PrecioCompraDirecta { get; set; }
    public decimal PrecioActual { get; set; }
    public decimal Deposito { get; set; }
    public decimal? Comision { get; set; }

    public int CantidadOfertas { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Estado { get; set; } = null!;
    public int TiempoRestanteSegundos { get; set; }

    public int? IdGanadorActual { get; set; }
    public string? NombreGanadorActual { get; set; }

    public bool TieneCompraDirecta => PrecioCompraDirecta > 0;
}
