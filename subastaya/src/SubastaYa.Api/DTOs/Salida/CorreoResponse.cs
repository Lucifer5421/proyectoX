namespace SubastaYa.Api.DTOs.Salida;

public class CorreoResponse
{
    public int Id { get; set; }
    public string Asunto { get; set; } = null!;
    public int? IdItem { get; set; }
    public string? NombreItem { get; set; }
    public int Cantidad { get; set; }

    /// <summary>Importe de la operación. En el correo del comprador es informativo.</summary>
    public decimal Oro { get; set; }

    public string Estado { get; set; } = null!;
    public DateTime Fecha { get; set; }

    /// <summary>True si el correo todavía puede cobrarse.</summary>
    public bool SePuedeCobrar =>
        Estado is "pendiente" or "leido";
}
