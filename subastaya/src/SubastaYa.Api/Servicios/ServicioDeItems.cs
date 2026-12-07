using Microsoft.EntityFrameworkCore;
using SubastaYa.Api.DTOs.Salida;
using SubastaYa.Infrastructure.Persistencia;

namespace SubastaYa.Api.Servicios;

public class ServicioDeItems : IServicioDeItems
{
    private readonly AppDbContext _contexto;

    public ServicioDeItems(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<ItemResponse>> ObtenerTodosAsync()
    {
        var items = await _contexto.Items
            .AsNoTracking()
            .OrderBy(i => i.Rareza)
            .ThenBy(i => i.Nombre)
            .ToListAsync();

        return items.Select(i => new ItemResponse
        {
            Id = i.IdItem,
            Nombre = i.Nombre,
            Rareza = SubastaCalculos.Rareza(i.Rareza),
            RarezaNombre = SubastaCalculos.RarezaNombre(i.Rareza),
            NivelRequerido = i.NivelRequerido,
            PrecioBase = i.PrecioBase
        }).ToList();
    }
}
