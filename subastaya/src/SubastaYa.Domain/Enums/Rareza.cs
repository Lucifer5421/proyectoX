namespace SubastaYa.Domain.Enums;

/// <summary>
/// Rarezas de <c>item.rareza</c>. El modelo no impone un CHECK, pero se fijan
/// estos valores para que la app y los datos del repo hablen el mismo idioma.
/// </summary>
public enum Rareza
{
    Comun,
    PocoComun,
    Raro,
    Epica,
    Legendaria
}
