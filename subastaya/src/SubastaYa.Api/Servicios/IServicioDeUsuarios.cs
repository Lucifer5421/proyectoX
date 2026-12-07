using SubastaYa.Api.DTOs.Entrada;
using SubastaYa.Api.DTOs.Salida;

namespace SubastaYa.Api.Servicios;

public interface IServicioDeUsuarios
{
    /// <summary>
    /// Da de alta un jugador, su primer personaje y su credencial. Lanza
    /// RecursoDuplicadoException si el email o el nombre del personaje ya existen.
    /// </summary>
    Task<UsuarioResponse> RegistrarAsync(RegistroRequest solicitud);

    /// <summary>Lanza RecursoNoEncontradoException si el jugador no existe.</summary>
    Task<UsuarioResponse> ObtenerActualAsync(int idJugador);

    /// <summary>Subastas en las que el personaje hizo al menos una puja.</summary>
    Task<IReadOnlyList<MiParticipacionResponse>> ObtenerParticipacionesAsync(int idPersonaje);
}
