using Microsoft.EntityFrameworkCore;
using SubastaYa.Api.DTOs.Salida;
using SubastaYa.Domain;
using SubastaYa.Domain.Entidades;
using SubastaYa.Domain.Enums;
using SubastaYa.Domain.Excepciones;
using SubastaYa.Infrastructure.Persistencia;

namespace SubastaYa.Api.Servicios;

/// <summary>
/// Correo del personaje. Un correo puede traer un ítem (compra o devolución) o solo
/// oro (liquidación al vendedor). En el correo del comprador <c>oro</c> es el importe
/// pagado y es informativo: el ítem es lo que se entrega. Por eso el oro solo se
/// acredita cuando el correo no tiene ítem.
/// </summary>
public class ServicioDeCorreo : IServicioDeCorreo
{
    private readonly AppDbContext _contexto;

    public ServicioDeCorreo(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<CorreoResponse>> ObtenerAsync(int idPersonaje)
    {
        var correos = await _contexto.Correos
            .AsNoTracking()
            .Include(c => c.Item)
            .Where(c => c.IdDestinatario == idPersonaje)
            .OrderByDescending(c => c.Fecha)
            .ThenByDescending(c => c.IdCorreo)
            .ToListAsync();

        return correos.Select(Respuesta).ToList();
    }

    public async Task<CorreoResponse> CobrarAsync(int idPersonaje, int idCorreo)
    {
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();

        var personaje = await ConsultasBloqueadas.PersonajeAsync(_contexto, idPersonaje)
            ?? throw new RecursoNoEncontradoException("El personaje no existe.");

        var correo = await ConsultasBloqueadas.CorreoAsync(_contexto, idCorreo)
            ?? throw new RecursoNoEncontradoException("El correo no existe.");

        if (correo.IdDestinatario != idPersonaje)
        {
            throw new RecursoNoEncontradoException("El correo no existe.");
        }

        if (correo.Estado is not (EstadoCorreo.Pendiente or EstadoCorreo.Leido))
        {
            throw new ReglaDeNegocioException("Este correo ya fue cobrado o devuelto.");
        }

        if (correo.IdItem is int idItem)
        {
            var inventario = await _contexto.Inventarios
                .FirstOrDefaultAsync(i => i.IdPersonaje == idPersonaje && i.IdItem == idItem);

            if (inventario is null)
            {
                _contexto.Inventarios.Add(new Inventario
                {
                    IdPersonaje = idPersonaje,
                    IdItem = idItem,
                    Cantidad = correo.Cantidad
                });
            }
            else
            {
                inventario.Cantidad += correo.Cantidad;
            }
        }
        else if (correo.Oro > 0m)
        {
            personaje.Oro += correo.Oro;
        }

        correo.Estado = EstadoCorreo.Cobrado;

        await _contexto.SaveChangesAsync();

        // El correo se leyó con FOR UPDATE, que no trae navegaciones. Se carga el ítem
        // para que la respuesta muestre su nombre igual que el listado.
        if (correo.IdItem is not null)
        {
            await _contexto.Entry(correo).Reference(c => c.Item).LoadAsync();
        }

        await transaccion.CommitAsync();

        return Respuesta(correo);
    }

    private static CorreoResponse Respuesta(Correo correo) => new()
    {
        Id = correo.IdCorreo,
        Asunto = correo.Asunto,
        IdItem = correo.IdItem,
        NombreItem = correo.Item?.Nombre,
        Cantidad = correo.Cantidad,
        Oro = correo.Oro,
        Estado = correo.Estado.ToString().ToLowerInvariant(),
        Fecha = Tiempo.ComoUtc(correo.Fecha)
    };
}
