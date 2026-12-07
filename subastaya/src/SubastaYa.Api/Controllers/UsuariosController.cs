using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubastaYa.Api.DTOs.Entrada;
using SubastaYa.Api.DTOs.Salida;
using SubastaYa.Api.Servicios;

namespace SubastaYa.Api.Controllers;

[ApiController]
[Route("api/v1/users")]
public class UsuariosController : ControllerBase
{
    private readonly IServicioDeUsuarios _servicio;

    public UsuariosController(IServicioDeUsuarios servicio)
    {
        _servicio = servicio;
    }

    /// <summary>Registra un jugador, su primer personaje y su credencial.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registrar([FromBody] RegistroRequest solicitud)
        => StatusCode(StatusCodes.Status201Created, await _servicio.RegistrarAsync(solicitud));

    /// <summary>Datos del jugador y del personaje con el que opera la sesión.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerActual()
        => Ok(await _servicio.ObtenerActualAsync(UsuarioActual.ObtenerIdJugador(User)));

    /// <summary>Subastas en las que el personaje hizo al menos una puja.</summary>
    [HttpGet("me/bids")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<MiParticipacionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<MiParticipacionResponse>>> ObtenerParticipaciones()
        => Ok(await _servicio.ObtenerParticipacionesAsync(
            UsuarioActual.ObtenerIdPersonaje(User)));
}
