using SubastaYa.Domain;
using SubastaYa.Domain.Entidades;
using SubastaYa.Domain.Enums;
using SubastaYa.Infrastructure.Configuraciones;

namespace SubastaYa.Api.Servicios;

/// <summary>
/// Cálculos de presentación compartidos por catálogo, detalle, pujas y worker.
/// El modelo 2.1 no guarda la puja actual en la subasta: se deduce de la puja
/// de mayor monto, que es la única fuente de verdad.
/// </summary>
public static class SubastaCalculos
{
    public static Puja? MejorPuja(Subasta subasta) =>
        subasta.Pujas
            .OrderByDescending(p => p.Monto)
            .ThenByDescending(p => p.IdPuja)
            .FirstOrDefault();

    public static decimal PrecioActual(Subasta subasta) =>
        subasta.Transaccion?.Monto
        ?? MejorPuja(subasta)?.Monto
        ?? subasta.PrecioSalida;

    public static decimal MontoMinimo(Subasta subasta) =>
        PrecioActual(subasta) + ReglasSubasta.IncrementoMinimo;

    public static int? IdGanadorActual(Subasta subasta) =>
        subasta.Transaccion?.IdComprador
        ?? MejorPuja(subasta)?.IdComprador;

    public static string? NombreGanadorActual(Subasta subasta) =>
        subasta.Transaccion?.Comprador?.Nombre
        ?? MejorPuja(subasta)?.Comprador?.Nombre;

    public static int TiempoRestanteSegundos(Subasta subasta, DateTime ahora) =>
        subasta.Estado == EstadoSubasta.Activa && subasta.FechaFin > ahora
            ? (int)Math.Ceiling((subasta.FechaFin - ahora).TotalSeconds)
            : 0;

    public static string Estado(EstadoSubasta estado) =>
        estado.ToString().ToLowerInvariant();

    public static string Estado(EstadoPuja estado) =>
        estado.ToString().ToLowerInvariant();

    public static string Rareza(Rareza rareza) =>
        ConversionesDeEnum.RarezaA(rareza);

    public static string RarezaNombre(Rareza rareza) =>
        ConversionesDeEnum.NombreVisible(rareza);

    public static DateTime Fecha(DateTime fecha) => Tiempo.ComoUtc(fecha);
}
