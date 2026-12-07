using SubastaYa.Api.DTOs.Entrada;
using SubastaYa.Api.DTOs.Salida;

namespace SubastaYa.Api.Servicios;

public interface IServicioDeSubastas
{
    Task<PaginaResponse<SubastaTarjetaResponse>> ObtenerCatalogoAsync(FiltroSubastasRequest filtro);

    Task<SubastaDetalleResponse> PublicarAsync(PublicarSubastaRequest request, int idVendedor);

    Task<SubastaDetalleResponse> ObtenerDetalleAsync(int id);

    Task<IReadOnlyList<MiPublicacionResponse>> ObtenerMisPublicacionesAsync(int idVendedor);

    /// <summary>
    /// Compra directa: cierra la subasta, reembolsa las pujas activas y entrega el
    /// ítem al comprador por correo.
    /// </summary>
    Task<SubastaDetalleResponse> ComprarAsync(int idSubasta, int idComprador);

    /// <summary>
    /// Cancelación por el vendedor: reembolsa las pujas y le devuelve el ítem a su
    /// inventario. El depósito no se reembolsa.
    /// </summary>
    Task<SubastaDetalleResponse> CancelarAsync(int idSubasta, int idVendedor);

    /// <summary>
    /// Cierra una subasta vencida. La llama el worker; es idempotente y revalida el
    /// estado dentro de la transacción con un bloqueo FOR UPDATE.
    /// </summary>
    Task CerrarVencidaAsync(int idSubasta);
}
