using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubastaYa.Api.DTOs.Salida;
using SubastaYa.Api.Servicios;

namespace SubastaYa.Api.Controllers;

[ApiController]
[Route("api/v1/users/me/mail")]
[Authorize]
public class CorreosController : ControllerBase
{
    private readonly IServicioDeCorreo _servicio;

    public CorreosController(IServicioDeCorreo servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CorreoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<CorreoResponse>>> Obtener()
        => Ok(await _servicio.ObtenerAsync(UsuarioActual.ObtenerIdPersonaje(User)));

    /// <summary>Retira el ítem o el oro del correo.</summary>
    [HttpPost("{id:int}/claim")]
    [ProducesResponseType(typeof(CorreoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<CorreoResponse>> Cobrar(int id)
        => Ok(await _servicio.CobrarAsync(UsuarioActual.ObtenerIdPersonaje(User), id));
}
