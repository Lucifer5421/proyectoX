using SubastaYa.Api.DTOs.Entrada;
using SubastaYa.Api.DTOs.Salida;

namespace SubastaYa.Api.Servicios;

public interface IServicioDeBilleteras
{
    Task<BilleteraResponse> ObtenerAsync(int idPersonaje);

    /// <summary>Recarga simulada de oro para probar el flujo sin AzerothCore.</summary>
    Task<BilleteraResponse> RecargarAsync(int idPersonaje, decimal monto);

    Task<PaginaResponse<MovimientoResponse>> ObtenerMovimientosAsync(
        int idPersonaje, PaginacionRequest paginacion);
}
