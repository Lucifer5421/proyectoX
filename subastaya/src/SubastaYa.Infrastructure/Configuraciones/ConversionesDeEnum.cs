using SubastaYa.Domain.Enums;

namespace SubastaYa.Infrastructure.Configuraciones;

/// <summary>
/// Traducciones entre los enums de C# y los valores de texto que exigen los CHECK
/// del modelo 2.1. Centralizadas para que la base y la app no se desincronicen.
/// </summary>
public static class ConversionesDeEnum
{
    public static string EstadoSubastaA(EstadoSubasta valor) =>
        valor.ToString().ToLowerInvariant();

    public static EstadoSubasta EstadoSubastaDe(string valor) =>
        Enum.Parse<EstadoSubasta>(valor, ignoreCase: true);

    public static string EstadoPujaA(EstadoPuja valor) =>
        valor.ToString().ToLowerInvariant();

    public static EstadoPuja EstadoPujaDe(string valor) =>
        Enum.Parse<EstadoPuja>(valor, ignoreCase: true);

    public static string EstadoCorreoA(EstadoCorreo valor) =>
        valor.ToString().ToLowerInvariant();

    public static EstadoCorreo EstadoCorreoDe(string valor) =>
        Enum.Parse<EstadoCorreo>(valor, ignoreCase: true);

    public static string TipoTransaccionA(TipoTransaccion valor) => valor switch
    {
        TipoTransaccion.PujaGanadora => "puja_ganadora",
        TipoTransaccion.CompraDirecta => "compra_directa",
        _ => throw new ArgumentOutOfRangeException(nameof(valor), valor, null)
    };

    public static TipoTransaccion TipoTransaccionDe(string valor) => valor switch
    {
        "puja_ganadora" => TipoTransaccion.PujaGanadora,
        "compra_directa" => TipoTransaccion.CompraDirecta,
        _ => throw new ArgumentOutOfRangeException(nameof(valor), valor, null)
    };

    public static string RarezaA(Rareza valor) => valor switch
    {
        Rareza.Comun => "comun",
        Rareza.PocoComun => "poco_comun",
        Rareza.Raro => "raro",
        Rareza.Epica => "epica",
        Rareza.Legendaria => "legendaria",
        _ => throw new ArgumentOutOfRangeException(nameof(valor), valor, null)
    };

    public static Rareza RarezaDe(string valor) => valor switch
    {
        "comun" => Rareza.Comun,
        "poco_comun" => Rareza.PocoComun,
        "raro" => Rareza.Raro,
        "epica" => Rareza.Epica,
        "legendaria" => Rareza.Legendaria,
        _ => Rareza.Comun
    };

    public static string NombreVisible(Rareza valor) => valor switch
    {
        Rareza.Comun => "Común",
        Rareza.PocoComun => "Poco común",
        Rareza.Raro => "Raro",
        Rareza.Epica => "Épica",
        Rareza.Legendaria => "Legendaria",
        _ => valor.ToString()
    };
}
