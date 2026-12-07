using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubastaYa.Api.DTOs.Entrada;
using SubastaYa.Api.DTOs.Salida;
using SubastaYa.Api.Servicios;

namespace SubastaYa.Api.Controllers;

[ApiController]
[Route("api/v1/wallets")]
[Authorize]
public class BilleterasController : ControllerBase
{
    private readonly IServicioDeBilleteras _servicio;

    public BilleterasController(IServicioDeBilleteras servicio)
    {
        _servicio = servicio;
    }

    /// <summary>Oro disponible y comprometido del personaje autenticado.</summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(BilleteraResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BilleteraResponse>> ObtenerActual()
        => Ok(await _servicio.ObtenerAsync(UsuarioActual.ObtenerIdPersonaje(User)));

    /// <summary>
    /// Recarga simulada de oro. El oro real llega por correo al vender o al cobrar.
    /// Existe para probar el flujo sin depender de AzerothCore.
    /// </summary>
    [HttpPost("me/deposits")]
    [ProducesResponseType(typeof(BilleteraResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BilleteraResponse>> Depositar(
        [FromBody] RecargarOroRequest solicitud)
    {
        var billetera = await _servicio.RecargarAsync(
            UsuarioActual.ObtenerIdPersonaje(User), solicitud.Monto);

        return CreatedAtAction(nameof(ObtenerActual), billetera);
    }

    /// <summary>Movimientos reconstruidos desde depósitos, comisiones y transacciones.</summary>
    [HttpGet("me/entries")]
    [ProducesResponseType(typeof(PaginaResponse<MovimientoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PaginaResponse<MovimientoResponse>>> ObtenerMovimientos(
        [FromQuery] PaginacionRequest paginacion)
        => Ok(await _servicio.ObtenerMovimientosAsync(
            UsuarioActual.ObtenerIdPersonaje(User), paginacion));
}
