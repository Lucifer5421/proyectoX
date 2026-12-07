namespace SubastaYa.Api.DTOs.Salida;

public class ItemResponse
{
    public int Id { get; set; }
    public string Nombre { get; set; } = null!;
    public string Rareza { get; set; } = null!;
    public string RarezaNombre { get; set; } = null!;
    public int NivelRequerido { get; set; }
    public decimal PrecioBase { get; set; }
}
