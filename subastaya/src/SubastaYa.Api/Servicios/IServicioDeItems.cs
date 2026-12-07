using SubastaYa.Api.DTOs.Salida;

namespace SubastaYa.Api.Servicios;

public interface IServicioDeItems
{
    Task<IReadOnlyList<ItemResponse>> ObtenerTodosAsync();
}
