namespace SubastaYa.Api.DTOs.Salida;

/// <summary>
/// Respuesta a quien acaba de ofertar. Incluye el estado en que quedó la subasta
/// para que la pantalla se actualice sin esperar la notificación en vivo.
/// </summary>
public class PujaRegistradaResponse : PujaResponse
{
    public DateTime FechaFin { get; set; }
    public decimal PrecioActual { get; set; }
    public decimal MontoMinimo { get; set; }
    public bool TiempoExtendido { get; set; }
}
