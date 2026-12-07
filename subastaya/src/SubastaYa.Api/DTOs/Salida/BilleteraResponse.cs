namespace SubastaYa.Api.DTOs.Salida;

/// <summary>
/// Resumen del oro del personaje autenticado. El oro comprometido es la suma de
/// sus pujas activas: en la base no existe una columna de saldo retenido, porque
/// la puja se descuenta del oro del personaje en el momento de ofertar.
/// </summary>
public class BilleteraResponse
{
    public int IdPersonaje { get; set; }
    public string NombrePersonaje { get; set; } = null!;

    /// <summary>Oro disponible para ofertar o publicar.</summary>
    public decimal Oro { get; set; }

    /// <summary>Oro comprometido en pujas activas (ya descontado de <see cref="Oro"/>).</summary>
    public decimal OroComprometido { get; set; }

    /// <summary>Oro disponible más el comprometido.</summary>
    public decimal OroTotal => Oro + OroComprometido;
}
