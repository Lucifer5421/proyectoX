namespace SubastaYa.Api.DTOs.Salida;

public class PujaResponse
{
    public int Id { get; set; }
    public decimal Monto { get; set; }
    public DateTime Fecha { get; set; }
    public string NombreComprador { get; set; } = null!;
    public string Estado { get; set; } = null!;
}
