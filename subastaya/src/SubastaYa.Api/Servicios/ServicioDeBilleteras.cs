using Microsoft.EntityFrameworkCore;
using SubastaYa.Api.DTOs.Entrada;
using SubastaYa.Api.DTOs.Salida;
using SubastaYa.Domain;
using SubastaYa.Domain.Enums;
using SubastaYa.Domain.Excepciones;
using SubastaYa.Infrastructure.Persistencia;

namespace SubastaYa.Api.Servicios;

/// <summary>
/// El oro vive en <c>personaje.oro</c>. No hay una tabla de saldos: una puja se
/// descuenta al ofertar y se devuelve al ser superada, así que el oro comprometido se
/// reconstruye sumando las pujas activas del personaje.
/// </summary>
public class ServicioDeBilleteras : IServicioDeBilleteras
{
    private readonly AppDbContext _contexto;

    public ServicioDeBilleteras(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<BilleteraResponse> ObtenerAsync(int idPersonaje)
    {
        var personaje = await _contexto.Personajes
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.IdPersonaje == idPersonaje)
            ?? throw new RecursoNoEncontradoException("El personaje no existe.");

        var comprometido = await _contexto.Pujas
            .AsNoTracking()
            .Where(p => p.IdComprador == idPersonaje && p.Estado == EstadoPuja.Activa)
            .SumAsync(p => (decimal?)p.Monto) ?? 0m;

        return new BilleteraResponse
        {
            IdPersonaje = personaje.IdPersonaje,
            NombrePersonaje = personaje.Nombre,
            Oro = personaje.Oro,
            OroComprometido = comprometido
        };
    }

    public async Task<BilleteraResponse> RecargarAsync(int idPersonaje, decimal monto)
    {
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();

        var personaje = await ConsultasBloqueadas.PersonajeAsync(_contexto, idPersonaje)
            ?? throw new RecursoNoEncontradoException("El personaje no existe.");

        personaje.Oro += monto;
        await _contexto.SaveChangesAsync();
        await transaccion.CommitAsync();

        return await ObtenerAsync(idPersonaje);
    }

    public async Task<PaginaResponse<MovimientoResponse>> ObtenerMovimientosAsync(
        int idPersonaje, PaginacionRequest paginacion)
    {
        var depositos = await _contexto.Depositos
            .AsNoTracking()
            .Where(d => d.Subasta.IdVendedor == idPersonaje)
            .Select(d => new
            {
                d.IdSubasta,
                d.Monto,
                d.Fecha,
                Item = d.Subasta.Item.Nombre
            })
            .ToListAsync();

        var comisiones = await _contexto.Comisiones
            .AsNoTracking()
            .Where(c => c.Subasta.IdVendedor == idPersonaje)
            .Select(c => new
            {
                c.IdSubasta,
                c.Monto,
                c.Fecha,
                Item = c.Subasta.Item.Nombre
            })
            .ToListAsync();

        var ventas = await _contexto.Transacciones
            .AsNoTracking()
            .Where(t => t.Subasta.IdVendedor == idPersonaje)
            .Select(t => new
            {
                t.IdTransaccion,
                t.IdSubasta,
                t.Monto,
                t.Fecha,
                Item = t.Subasta.Item.Nombre
            })
            .ToListAsync();

        var compras = await _contexto.Transacciones
            .AsNoTracking()
            .Where(t => t.IdComprador == idPersonaje)
            .Select(t => new
            {
                t.IdTransaccion,
                t.IdSubasta,
                t.Monto,
                t.Fecha,
                Item = t.Subasta.Item.Nombre
            })
            .ToListAsync();

        var movimientos = new List<MovimientoResponse>();

        movimientos.AddRange(depositos.Select(d => new MovimientoResponse
        {
            Id = $"deposito-{d.IdSubasta}",
            Tipo = "deposito",
            Monto = -d.Monto,
            Descripcion = "Depósito de publicación (5%)",
            Fecha = Tiempo.ComoUtc(d.Fecha),
            SubastaId = d.IdSubasta,
            NombreItem = d.Item
        }));

        movimientos.AddRange(comisiones.Select(c => new MovimientoResponse
        {
            Id = $"comision-{c.IdSubasta}",
            Tipo = "comision",
            Monto = -c.Monto,
            Descripcion = "Comisión de la casa (5%)",
            Fecha = Tiempo.ComoUtc(c.Fecha),
            SubastaId = c.IdSubasta,
            NombreItem = c.Item
        }));

        movimientos.AddRange(ventas.Select(t => new MovimientoResponse
        {
            Id = $"venta-{t.IdTransaccion}",
            Tipo = "venta",
            Monto = t.Monto,
            Descripcion = "Cobro por subasta vendida",
            Fecha = Tiempo.ComoUtc(t.Fecha),
            SubastaId = t.IdSubasta,
            NombreItem = t.Item
        }));

        movimientos.AddRange(compras.Select(t => new MovimientoResponse
        {
            Id = $"compra-{t.IdTransaccion}",
            Tipo = "compra",
            Monto = -t.Monto,
            Descripcion = "Pago de compra directa o subasta ganada",
            Fecha = Tiempo.ComoUtc(t.Fecha),
            SubastaId = t.IdSubasta,
            NombreItem = t.Item
        }));

        var ordenados = movimientos
            .OrderByDescending(m => m.Fecha)
            .ToList();

        return PaginaResponse.Crear(
            ordenados
                .Skip((paginacion.Pagina - 1) * paginacion.Tamano)
                .Take(paginacion.Tamano)
                .ToList(),
            paginacion.Pagina,
            paginacion.Tamano,
            ordenados.Count);
    }
}
