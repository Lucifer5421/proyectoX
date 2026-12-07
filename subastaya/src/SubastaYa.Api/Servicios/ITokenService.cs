using SubastaYa.Domain.Entidades;

namespace SubastaYa.Api.Servicios;

public interface ITokenService
{
    /// <summary>
    /// Emite el token del jugador autenticado. El claim <c>sub</c> lleva el
    /// id_jugador y el claim <c>personaje</c> el id_personaje con el que opera.
    /// </summary>
    (string Token, DateTime ExpiraEn) GenerarToken(Jugador jugador, Personaje personaje);
}
