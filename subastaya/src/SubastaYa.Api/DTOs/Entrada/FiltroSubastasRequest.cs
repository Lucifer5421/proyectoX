using SubastaYa.Domain.Enums;

namespace SubastaYa.Api.DTOs.Entrada;

/// <summary>
/// Filtros del catálogo. Los nombres siguen la guía funcional del repositorio:
/// búsqueda por nombre de ítem, vendedor, comprador, objetos utilizables y orden.
/// </summary>
public class FiltroSubastasRequest : PaginacionRequest
{
    public EstadoSubasta? Estado { get; set; }
    public Rareza? Rareza { get; set; }
    public int? IdVendedor { get; set; }
    public int? IdComprador { get; set; }

    /// <summary>Personaje con el que se comparan los requisitos de nivel.</summary>
    public int? IdPersonaje { get; set; }

    /// <summary>Solo objetos que el personaje indicado puede usar.</summary>
    public bool? Usable { get; set; }

    public decimal? PrecioMin { get; set; }
    public decimal? PrecioMax { get; set; }

    /// <summary>precio_asc, precio_desc, rareza, nivel, tiempo, vendedor o reciente.</summary>
    public string? Orden { get; set; }

    public string? Busqueda { get; set; }
}
