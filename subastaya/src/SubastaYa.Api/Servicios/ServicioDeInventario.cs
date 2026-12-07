using Microsoft.EntityFrameworkCore;
using SubastaYa.Api.DTOs.Salida;
using SubastaYa.Infrastructure.Persistencia;

namespace SubastaYa.Api.Servicios;

public class ServicioDeInventario : IServicioDeInventario
{
    private readonly AppDbContext _contexto;

    public ServicioDeInventario(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<InventarioResponse>> ObtenerAsync(int idPersonaje)
    {
        var existencias = await _contexto.Inventarios
            .AsNoTracking()
            .Include(i => i.Item)
            .Where(i => i.IdPersonaje == idPersonaje && i.Cantidad > 0)
            .OrderBy(i => i.Item.Rareza)
            .ThenBy(i => i.Item.Nombre)
            .ToListAsync();

        return existencias.Select(i => new InventarioResponse
        {
            IdItem = i.IdItem,
            Nombre = i.Item.Nombre,
            Rareza = SubastaCalculos.Rareza(i.Item.Rareza),
            RarezaNombre = SubastaCalculos.RarezaNombre(i.Item.Rareza),
            NivelRequerido = i.Item.NivelRequerido,
            PrecioBase = i.Item.PrecioBase,
            Cantidad = i.Cantidad
        }).ToList();
    }
}
