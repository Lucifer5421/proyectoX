namespace SubastaYa.Domain;

/// <summary>
/// Constantes y cálculos de las reglas de negocio del modelo 2.1. Viven en el
/// dominio para que la API y el worker usen exactamente los mismos números.
/// </summary>
public static class ReglasSubasta
{
    /// <summary>Duraciones permitidas por el CHECK de <c>subasta.duracion_horas</c>.</summary>
    public static readonly int[] DuracionesPermitidas = { 2, 8, 24 };

    /// <summary>Porcentaje del precio de salida que se cobra como depósito.</summary>
    public const decimal PorcentajeDeposito = 5m;

    /// <summary>Porcentaje del monto final que se cobra como comisión.</summary>
    public const decimal PorcentajeComision = 5m;

    /// <summary>Incremento mínimo entre una puja y la anterior (1 cobre).</summary>
    public const decimal IncrementoMinimo = 0.01m;

    /// <summary>Oro con el que arranca un personaje recién registrado.</summary>
    public const decimal OroInicial = 1000m;

    public static decimal CalcularDeposito(decimal precioSalida) =>
        Redondear(precioSalida * PorcentajeDeposito / 100m);

    public static decimal CalcularComision(decimal monto) =>
        Redondear(monto * PorcentajeComision / 100m);

    public static decimal Redondear(decimal monto) =>
        decimal.Round(monto, 2, MidpointRounding.AwayFromZero);
}
