using System.Globalization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SubastaYa.Api.Configuracion;
using SubastaYa.Api.DTOs.Salida;
using SubastaYa.Api.Hubs;
using SubastaYa.Domain;
using SubastaYa.Domain.Entidades;
using SubastaYa.Domain.Enums;
using SubastaYa.Domain.Excepciones;
using SubastaYa.Infrastructure.Persistencia;

namespace SubastaYa.Api.Servicios;

/// <summary>
/// Pujas con el modelo 2.1. El oro del postor se descuenta en el momento de ofertar
/// (escrow) y se devuelve al postor anterior cuando lo superan. Toda la operación se
/// serializa bloqueando la fila de la subasta con <c>SELECT ... FOR UPDATE</c>: el
/// modelo no tiene columna de versión.
/// </summary>
public class ServicioDePujas : IServicioDePujas
{
    private readonly AppDbContext _contexto;
    private readonly OpcionesAntiSniping _antiSniping;
    private readonly IHubContext<SubastaHub> _hub;
    private readonly ILogger<ServicioDePujas> _logger;

    public ServicioDePujas(
        AppDbContext contexto,
        IOptions<OpcionesAntiSniping> antiSniping,
        IHubContext<SubastaHub> hub,
        ILogger<ServicioDePujas> logger)
    {
        _contexto = contexto;
        _antiSniping = antiSniping.Value;
        _hub = hub;
        _logger = logger;
    }

    public async Task<PujaRegistradaResponse> RegistrarPujaAsync(
        int idSubasta, int idComprador, decimal monto)
    {
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();

        var subasta = await ConsultasBloqueadas.SubastaAsync(_contexto, idSubasta)
            ?? throw new RecursoNoEncontradoException("La subasta no existe.");

        if (subasta.IdVendedor == idComprador)
        {
            throw new AccionProhibidaException("No podés pujar en tu propia subasta.");
        }

        if (subasta.Estado != EstadoSubasta.Activa)
        {
            throw new ReglaDeNegocioException("La subasta no está activa.");
        }

        var ahora = Tiempo.Ahora();

        if (subasta.FechaFin <= ahora)
        {
            throw new ReglaDeNegocioException("La subasta ya venció.");
        }

        var pujas = await _contexto.Pujas
            .Where(p => p.IdSubasta == idSubasta)
            .ToListAsync();

        var mejor = Mejor(pujas);

        if (mejor?.IdComprador == idComprador)
        {
            throw new ReglaDeNegocioException("Ya sos el líder de esta subasta.");
        }

        var precioActual = mejor?.Monto ?? subasta.PrecioSalida;
        var montoMinimo = precioActual + ReglasSubasta.IncrementoMinimo;

        if (monto < montoMinimo)
        {
            throw new ReglaDeNegocioException(
                $"La oferta debe ser de al menos {FormatearPesos(montoMinimo)}.");
        }

        var idsABloquear = new List<int> { idComprador };
        if (mejor is not null)
        {
            idsABloquear.Add(mejor.IdComprador);
        }

        var personajes = await BloquearPersonajesAsync(idsABloquear);
        var comprador = personajes[idComprador];

        if (comprador.Oro < monto)
        {
            throw new ReglaDeNegocioException(
                $"Oro insuficiente. Disponible: {FormatearPesos(comprador.Oro)}.");
        }

        // El líder anterior recupera su escrow en el mismo instante en que el nuevo
        // postor lo entrega: nunca hay dos retenciones por la misma subasta.
        if (mejor is not null)
        {
            mejor.Estado = EstadoPuja.Superada;
            personajes[mejor.IdComprador].Oro += mejor.Monto;
        }

        comprador.Oro -= monto;

        var puja = new Puja
        {
            IdSubasta = idSubasta,
            IdComprador = idComprador,
            Monto = monto,
            Estado = EstadoPuja.Activa,
            Fecha = ahora
        };
        _contexto.Pujas.Add(puja);

        var tiempoExtendido =
            (subasta.FechaFin - ahora).TotalSeconds <= _antiSniping.UmbralSegundos;
        if (tiempoExtendido)
        {
            subasta.FechaFin = subasta.FechaFin.AddMinutes(_antiSniping.ExtensionMinutos);
        }

        await _contexto.SaveChangesAsync();
        await transaccion.CommitAsync();

        var respuesta = new PujaRegistradaResponse
        {
            Id = puja.IdPuja,
            Monto = puja.Monto,
            Fecha = Tiempo.ComoUtc(puja.Fecha),
            NombreComprador = comprador.Nombre,
            Estado = SubastaCalculos.Estado(EstadoPuja.Activa),
            FechaFin = Tiempo.ComoUtc(subasta.FechaFin),
            PrecioActual = monto,
            MontoMinimo = monto + ReglasSubasta.IncrementoMinimo,
            TiempoExtendido = tiempoExtendido
        };

        await AvisarAsync(idSubasta, "NuevaPuja", respuesta);
        return respuesta;
    }

    public async Task<IReadOnlyList<PujaResponse>> ObtenerHistorialAsync(int idSubasta)
    {
        var existe = await _contexto.Subastas
            .AsNoTracking()
            .AnyAsync(s => s.IdSubasta == idSubasta);

        if (!existe)
        {
            throw new RecursoNoEncontradoException("La subasta no existe.");
        }

        var pujas = await _contexto.Pujas
            .AsNoTracking()
            .Include(p => p.Comprador)
            .Where(p => p.IdSubasta == idSubasta)
            .OrderByDescending(p => p.Fecha)
            .ThenByDescending(p => p.IdPuja)
            .ToListAsync();

        return pujas.Select(p => new PujaResponse
        {
            Id = p.IdPuja,
            Monto = p.Monto,
            Fecha = Tiempo.ComoUtc(p.Fecha),
            NombreComprador = p.Comprador.Nombre,
            Estado = SubastaCalculos.Estado(p.Estado)
        }).ToList();
    }

    private static Puja? Mejor(IEnumerable<Puja> pujas) =>
        pujas
            .OrderByDescending(p => p.Monto)
            .ThenByDescending(p => p.IdPuja)
            .FirstOrDefault();

    private async Task<Dictionary<int, Personaje>> BloquearPersonajesAsync(
        IEnumerable<int> ids)
    {
        var personajes = new Dictionary<int, Personaje>();

        foreach (var id in ids.Distinct().OrderBy(id => id))
        {
            personajes[id] = await ConsultasBloqueadas.PersonajeAsync(_contexto, id)
                ?? throw new RecursoNoEncontradoException("El personaje no existe.");
        }

        return personajes;
    }

    private static string FormatearPesos(decimal monto) =>
        monto.ToString("C", CultureInfo.GetCultureInfo("es-AR"));

    private async Task AvisarAsync(int idSubasta, string evento, object? datos = null)
    {
        try
        {
            var grupo = _hub.Clients.Group(SubastaHub.NombreDeGrupo(idSubasta));
            if (datos is null)
            {
                await grupo.SendAsync(evento);
            }
            else
            {
                await grupo.SendAsync(evento, datos);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "No se pudo avisar {Evento} de la subasta {SubastaId}.", evento, idSubasta);
        }
    }
}
