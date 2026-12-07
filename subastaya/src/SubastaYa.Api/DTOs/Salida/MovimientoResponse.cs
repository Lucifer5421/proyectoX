namespace SubastaYa.Api.DTOs.Salida;

/// <summary>
/// Movimiento de oro reconstruido desde las tablas del módulo finance. El modelo
/// 2.1 no tiene un libro contable: depósitos, comisiones y transacciones alcanzan
/// para explicar los movimientos reales de una subasta.
/// </summary>
public class MovimientoResponse
{
    public string Id { get; set; } = null!;

    /// <summary>deposito, comision, compra o venta.</summary>
    public string Tipo { get; set; } = null!;

    /// <summary>Positivo si entra oro, negativo si sale.</summary>
    public decimal Monto { get; set; }

    public string Descripcion { get; set; } = null!;
    public DateTime Fecha { get; set; }
    public int SubastaId { get; set; }
    public string NombreItem { get; set; } = null!;
}
