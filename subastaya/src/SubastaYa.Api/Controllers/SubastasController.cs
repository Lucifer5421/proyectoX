using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubastaYa.Api.DTOs.Entrada;
using SubastaYa.Api.DTOs.Salida;
using SubastaYa.Api.Servicios;

namespace SubastaYa.Api.Controllers;

[ApiController]
[Route("api/v1/auctions")]
public class SubastasController : ControllerBase
{
    private readonly IServicioDeSubastas _servicio;

    public SubastasController(IServicioDeSubastas servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginaResponse<SubastaTarjetaResponse>>> ObtenerCatalogo(
        [FromQuery] FiltroSubastasRequest filtro)
        => Ok(await _servicio.ObtenerCatalogoAsync(filtro));

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubastaDetalleResponse>> ObtenerPorId(int id)
        => Ok(await _servicio.ObtenerDetalleAsync(id));

    [Authorize]
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SubastaDetalleResponse>> Publicar(
        PublicarSubastaRequest request)
    {
        var subasta = await _servicio.PublicarAsync(
            request, UsuarioActual.ObtenerIdPersonaje(User));

        return CreatedAtAction(nameof(ObtenerPorId), new { id = subasta.Id }, subasta);
    }

    [Authorize]
    [HttpGet("~/api/v1/users/me/auctions")]
    [ProducesResponseType(typeof(IReadOnlyList<MiPublicacionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<MiPublicacionResponse>>> ObtenerMisPublicaciones()
        => Ok(await _servicio.ObtenerMisPublicacionesAsync(
            UsuarioActual.ObtenerIdPersonaje(User)));

    /// <summary>Compra directa: cierra la subasta y entrega el ítem por correo.</summary>
    [Authorize]
    [HttpPost("{id:int}/buy")]
    [ProducesResponseType(typeof(SubastaDetalleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SubastaDetalleResponse>> Comprar(int id)
        => Ok(await _servicio.ComprarAsync(id, UsuarioActual.ObtenerIdPersonaje(User)));

    /// <summary>Cancela una subasta activa; reembolsa pujas y devuelve el ítem.</summary>
    [Authorize]
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(SubastaDetalleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SubastaDetalleResponse>> Cancelar(int id)
        => Ok(await _servicio.CancelarAsync(id, UsuarioActual.ObtenerIdPersonaje(User)));
}
