using Microsoft.AspNetCore.Mvc;
using SubastaYa.Api.DTOs.Salida;
using SubastaYa.Api.Servicios;

namespace SubastaYa.Api.Controllers;

[ApiController]
[Route("api/v1/items")]
public class ItemsController : ControllerBase
{
    private readonly IServicioDeItems _servicio;

    public ItemsController(IServicioDeItems servicio)
    {
        _servicio = servicio;
    }

    /// <summary>Catálogo de ítems con su rareza y precio base de referencia.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ItemResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ItemResponse>>> ObtenerTodos()
        => Ok(await _servicio.ObtenerTodosAsync());
}
