namespace SubastaYa.Api.DTOs.Salida;

/// <summary>Cuerpo del 409 cuando otra puja se registró primero.</summary>
public class ConflictoPujaResponse
{
    public string Mensaje { get; set; } = null!;
    public decimal PrecioActual { get; set; }
    public decimal MontoMinimo { get; set; }
    public DateTime FechaFin { get; set; }
}
