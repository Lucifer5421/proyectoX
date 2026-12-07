using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace SubastaYa.Api.Servicios;

/// <summary>
/// Lee los identificadores que TokenService firmó. El jugador identifica la cuenta;
/// el personaje es el dueño del oro, del inventario y de las operaciones.
/// </summary>
public static class UsuarioActual
{
    public static int ObtenerIdJugador(ClaimsPrincipal usuario) =>
        LeerEntero(usuario, JwtRegisteredClaimNames.Sub, "sub");

    public static int ObtenerIdPersonaje(ClaimsPrincipal usuario) =>
        LeerEntero(usuario, "personaje", "personaje");

    private static int LeerEntero(ClaimsPrincipal usuario, string claim, string nombre)
    {
        var valor = usuario.FindFirstValue(claim);

        return int.TryParse(valor, out var id)
            ? id
            : throw new InvalidOperationException(
                $"El token no trae un claim '{nombre}' numérico.");
    }
}
