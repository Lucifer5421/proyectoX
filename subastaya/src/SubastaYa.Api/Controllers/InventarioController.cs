using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubastaYa.Api.DTOs.Salida;
using SubastaYa.Api.Servicios;

namespace SubastaYa.Api.Controllers;

[ApiController]
[Route("api/v1/users/me/inventory")]
[Authorize]
public class InventarioController : ControllerBase
{
    private readonly IServicioDeInventario _servicio;

    public InventarioController(IServicioDeInventario servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<InventarioResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<InventarioResponse>>> Obtener()
        => Ok(await _servicio.ObtenerAsync(UsuarioActual.ObtenerIdPersonaje(User)));
}
