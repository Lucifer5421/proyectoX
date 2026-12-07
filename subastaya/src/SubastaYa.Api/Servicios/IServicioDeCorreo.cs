using SubastaYa.Api.DTOs.Salida;

namespace SubastaYa.Api.Servicios;

public interface IServicioDeCorreo
{
    Task<IReadOnlyList<CorreoResponse>> ObtenerAsync(int idPersonaje);

    /// <summary>
    /// Entrega el ítem y/o el oro del correo al personaje. Lanza
    /// RecursoNoEncontradoException si el correo no existe o no es suyo y
    /// ReglaDeNegocioException si ya fue cobrado o devuelto.
    /// </summary>
    Task<CorreoResponse> CobrarAsync(int idPersonaje, int idCorreo);
}
