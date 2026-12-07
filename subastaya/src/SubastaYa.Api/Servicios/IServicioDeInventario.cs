using SubastaYa.Api.DTOs.Salida;

namespace SubastaYa.Api.Servicios;

public interface IServicioDeInventario
{
    Task<IReadOnlyList<InventarioResponse>> ObtenerAsync(int idPersonaje);
}
