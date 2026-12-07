using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SubastaYa.Api.DTOs.Entrada;
using SubastaYa.Api.DTOs.Salida;
using SubastaYa.Api.Hubs;
using SubastaYa.Domain;
using SubastaYa.Domain.Entidades;
using SubastaYa.Domain.Enums;
using SubastaYa.Domain.Excepciones;
using SubastaYa.Infrastructure.Persistencia;

namespace SubastaYa.Api.Servicios;

/// <summary>
/// Ciclo de vida de una subasta sobre las tablas del modelo 2.1: publicación con
/// retención del ítem y depósito del 5%, cierre con ganador, expiración con devolución,
/// compra directa y cancelación. Los cierres bloquean la fila de la subasta con
/// <c>FOR UPDATE</c> para que dos procesos no liquiden la misma venta.
/// </summary>
public class ServicioDeSubastas : IServicioDeSubastas
{
    private readonly AppDbContext _contexto;
    private readonly IHubContext<SubastaHub> _hub;
    private readonly ILogger<ServicioDeSubastas> _logger;

    public ServicioDeSubastas(
        AppDbContext contexto,
        IHubContext<SubastaHub> hub,
        ILogger<ServicioDeSubastas> logger)
    {
        _contexto = contexto;
        _hub = hub;
        _logger = logger;
    }

    public async Task<PaginaResponse<SubastaTarjetaResponse>> ObtenerCatalogoAsync(
        FiltroSubastasRequest filtro)
    {
        var consulta = ConstruirConsulta(filtro);

        var total = await consulta.CountAsync();

        var subastas = await consulta
            .Skip((filtro.Pagina - 1) * filtro.Tamano)
            .Take(filtro.Tamano)
            .Include(s => s.Item)
            .Include(s => s.Vendedor)
            .Include(s => s.Pujas)
                .ThenInclude(p => p.Comprador)
            .Include(s => s.Transaccion)
                .ThenInclude(t => t!.Comprador)
            .ToListAsync();

        var ahora = Tiempo.Ahora();
        var items = subastas.Select(s => Tarjeta(s, ahora)).ToList();

        return PaginaResponse.Crear(items, filtro.Pagina, filtro.Tamano, total);
    }

    private IQueryable<Subasta> ConstruirConsulta(FiltroSubastasRequest filtro)
    {
        var consulta = _contexto.Subastas
            .AsNoTracking()
            .AsQueryable();

        if (filtro.Estado.HasValue)
        {
            consulta = consulta.Where(s => s.Estado == filtro.Estado.Value);
        }

        if (filtro.Rareza.HasValue)
        {
            consulta = consulta.Where(s => s.Item.Rareza == filtro.Rareza.Value);
        }

        if (filtro.IdVendedor.HasValue)
        {
            consulta = consulta.Where(s => s.IdVendedor == filtro.IdVendedor.Value);
        }

        if (filtro.IdComprador.HasValue)
        {
            consulta = consulta.Where(s =>
                s.Pujas.Any(p => p.IdComprador == filtro.IdComprador.Value));
        }

        if (filtro.Usable == true && filtro.IdPersonaje.HasValue)
        {
            var idPersonaje = filtro.IdPersonaje.Value;
            consulta = consulta.Where(s =>
                s.Item.NivelRequerido <= _contexto.Personajes
                    .Where(p => p.IdPersonaje == idPersonaje)
                    .Select(p => p.Nivel)
                    .FirstOrDefault());
        }

        if (filtro.PrecioMin.HasValue)
        {
            consulta = consulta.Where(s =>
                (s.Pujas.Max(p => (decimal?)p.Monto) ?? s.PrecioSalida) >= filtro.PrecioMin.Value);
        }

        if (filtro.PrecioMax.HasValue)
        {
            consulta = consulta.Where(s =>
                (s.Pujas.Max(p => (decimal?)p.Monto) ?? s.PrecioSalida) <= filtro.PrecioMax.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
        {
            var texto = filtro.Busqueda.Trim();
            consulta = consulta.Where(s => EF.Functions.ILike(s.Item.Nombre, $"%{texto}%"));
        }

        return filtro.Orden switch
        {
            "precio_asc" => consulta
                .OrderBy(s => s.Pujas.Max(p => (decimal?)p.Monto) ?? s.PrecioSalida)
                .ThenBy(s => s.FechaFin),
            "precio_desc" => consulta
                .OrderByDescending(s => s.Pujas.Max(p => (decimal?)p.Monto) ?? s.PrecioSalida)
                .ThenBy(s => s.FechaFin),
            "rareza" => consulta
                .OrderBy(s => s.Item.Rareza)
                .ThenBy(s => s.Item.Nombre),
            "nivel" => consulta
                .OrderBy(s => s.Item.NivelRequerido)
                .ThenBy(s => s.Item.Nombre),
            "tiempo" => consulta
                .OrderBy(s => s.Estado == EstadoSubasta.Activa ? 0 : 1)
                .ThenBy(s => s.FechaFin),
            "vendedor" => consulta
                .OrderBy(s => s.Vendedor.Nombre)
                .ThenBy(s => s.FechaFin),
            "reciente" => consulta.OrderByDescending(s => s.FechaInicio),
            _ => consulta
                .OrderBy(s => s.Estado == EstadoSubasta.Activa ? 0 : 1)
                .ThenBy(s => s.FechaFin)
        };
    }

    public async Task<SubastaDetalleResponse> PublicarAsync(
        PublicarSubastaRequest request, int idVendedor)
    {
        if (!ReglasSubasta.DuracionesPermitidas.Contains(request.DuracionHoras))
        {
            throw new ReglaDeNegocioException(
                "La duración solo puede ser de 2, 8 o 24 horas.");
        }

        await using var transaccion = await _contexto.Database.BeginTransactionAsync();

        var vendedor = await ConsultasBloqueadas.PersonajeAsync(_contexto, idVendedor)
            ?? throw new RecursoNoEncontradoException("El personaje no existe.");

        var itemExiste = await _contexto.Items
            .AsNoTracking()
            .AnyAsync(i => i.IdItem == request.IdItem);

        if (!itemExiste)
        {
            throw new ReglaDeNegocioException("El ítem no existe.");
        }

        // El ítem se retiene mientras la subasta está activa: sale del inventario al
        // publicar y vuelve por correo o inventario si la subasta no se vende.
        var existencias = await _contexto.Inventarios
            .FromSqlInterpolated(
                $"SELECT * FROM inventario WHERE id_personaje = {idVendedor} AND id_item = {request.IdItem} FOR UPDATE")
            .ToListAsync();

        var inventario = existencias.FirstOrDefault();

        if (inventario is null || inventario.Cantidad < request.Cantidad)
        {
            throw new ReglaDeNegocioException(
                "No tenés esa cantidad del ítem en tu inventario.");
        }

        var depositoMonto = ReglasSubasta.CalcularDeposito(request.PrecioSalida);

        if (vendedor.Oro < depositoMonto)
        {
            throw new ReglaDeNegocioException(
                $"Oro insuficiente para el depósito del 5% ({depositoMonto:0.00}).");
        }

        vendedor.Oro -= depositoMonto;
        inventario.Cantidad -= request.Cantidad;

        if (inventario.Cantidad == 0)
        {
            _contexto.Inventarios.Remove(inventario);
        }

        var ahora = Tiempo.Ahora();

        var subasta = new Subasta
        {
            IdVendedor = idVendedor,
            IdItem = request.IdItem,
            Cantidad = request.Cantidad,
            PrecioSalida = request.PrecioSalida,
            PrecioCompraDirecta = request.PrecioCompraDirecta,
            DuracionHoras = request.DuracionHoras,
            Estado = EstadoSubasta.Activa,
            FechaInicio = ahora,
            FechaFin = ahora.AddHours(request.DuracionHoras),
            Deposito = new Deposito
            {
                Monto = depositoMonto,
                Pagado = true,
                Fecha = ahora
            }
        };

        _contexto.Subastas.Add(subasta);
        await _contexto.SaveChangesAsync();
        await transaccion.CommitAsync();

        return await ObtenerDetalleAsync(subasta.IdSubasta);
    }

    public async Task<SubastaDetalleResponse> ObtenerDetalleAsync(int id)
    {
        var subasta = await _contexto.Subastas
            .AsNoTracking()
            .Include(s => s.Item)
            .Include(s => s.Vendedor)
            .Include(s => s.Pujas)
                .ThenInclude(p => p.Comprador)
            .Include(s => s.Transaccion)
                .ThenInclude(t => t!.Comprador)
            .Include(s => s.Deposito)
            .Include(s => s.Comision)
            .FirstOrDefaultAsync(s => s.IdSubasta == id)
            ?? throw new RecursoNoEncontradoException("La subasta no existe.");

        return Detalle(subasta);
    }

    public async Task<IReadOnlyList<MiPublicacionResponse>> ObtenerMisPublicacionesAsync(
        int idVendedor)
    {
        var subastas = await _contexto.Subastas
            .AsNoTracking()
            .Include(s => s.Item)
            .Include(s => s.Pujas)
                .ThenInclude(p => p.Comprador)
            .Include(s => s.Transaccion)
                .ThenInclude(t => t!.Comprador)
            .Include(s => s.Comision)
            .Include(s => s.Deposito)
            .Where(s => s.IdVendedor == idVendedor)
            .OrderByDescending(s => s.FechaInicio)
            .ToListAsync();

        var ahora = Tiempo.Ahora();

        return subastas.Select(s =>
        {
            var mejor = SubastaCalculos.MejorPuja(s);
            var comision = s.Comision?.Monto ?? 0m;

            return new MiPublicacionResponse
            {
                Id = s.IdSubasta,
                NombreItem = s.Item.Nombre,
                Estado = SubastaCalculos.Estado(s.Estado),
                PrecioActual = SubastaCalculos.PrecioActual(s),
                CantidadOfertas = s.Pujas.Count,
                FechaFin = Tiempo.ComoUtc(s.FechaFin),
                Recaudado = s.Transaccion is null
                    ? 0m
                    : s.Transaccion.Monto - comision,
                Comision = comision,
                Deposito = s.Deposito?.Monto ?? 0m,
                EstadoAdjudicacion = EstadoAdjudicacion(s, ahora),
                NombreGanador = s.Transaccion?.Comprador?.Nombre
                    ?? (s.Estado == EstadoSubasta.Vendida ? mejor?.Comprador?.Nombre : null)
            };
        }).ToList();
    }

    private static string EstadoAdjudicacion(Subasta subasta, DateTime ahora) =>
        subasta.Estado switch
        {
            EstadoSubasta.Vendida => "Vendida",
            EstadoSubasta.Expirada => "Expirada",
            EstadoSubasta.Cancelada => "Cancelada",
            _ => subasta.FechaFin <= ahora ? "Cerrando" : "En curso"
        };

    public async Task<SubastaDetalleResponse> ComprarAsync(int idSubasta, int idComprador)
    {
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();

        var subasta = await ConsultasBloqueadas.SubastaAsync(_contexto, idSubasta)
            ?? throw new RecursoNoEncontradoException("La subasta no existe.");

        if (subasta.Estado != EstadoSubasta.Activa)
        {
            throw new ReglaDeNegocioException("La subasta no está activa.");
        }

        var ahora = Tiempo.Ahora();

        if (subasta.FechaFin <= ahora)
        {
            throw new ReglaDeNegocioException("La subasta ya venció.");
        }

        if (subasta.PrecioCompraDirecta is not decimal precio)
        {
            throw new ReglaDeNegocioException("Esta subasta no tiene compra directa.");
        }

        if (subasta.IdVendedor == idComprador)
        {
            throw new AccionProhibidaException("No podés comprar tu propia subasta.");
        }

        var pujas = await _contexto.Pujas
            .Where(p => p.IdSubasta == idSubasta)
            .ToListAsync();

        var activas = pujas.Where(p => p.Estado == EstadoPuja.Activa).ToList();

        var idsABloquear = activas.Select(p => p.IdComprador)
            .Append(idComprador)
            .Append(subasta.IdVendedor);

        var personajes = await BloquearPersonajesAsync(idsABloquear);
        var comprador = personajes[idComprador];

        if (comprador.Oro < precio)
        {
            throw new ReglaDeNegocioException(
                $"Oro insuficiente. La compra directa cuesta {precio:0.00}.");
        }

        // Las pujas activas se reembolsan y quedan superadas: la compra directa
        // reemplaza la competencia por tiempo.
        foreach (var puja in activas)
        {
            puja.Estado = EstadoPuja.Superada;
            personajes[puja.IdComprador].Oro += puja.Monto;
        }

        comprador.Oro -= precio;
        subasta.Estado = EstadoSubasta.Vendida;

        var comisionMonto = ReglasSubasta.CalcularComision(precio);

        // El vendedor cobra por correo (un correo con oro y sin ítem), no de forma
        // directa: así el retiro queda registrado y se puede reclamar cuando quiera.
        var item = await _contexto.Items
            .AsNoTracking()
            .FirstAsync(i => i.IdItem == subasta.IdItem);

        _contexto.Comisiones.Add(new Comision
        {
            IdSubasta = idSubasta,
            Porcentaje = ReglasSubasta.PorcentajeComision,
            Monto = comisionMonto,
            Fecha = ahora
        });

        _contexto.Transacciones.Add(new Transaccion
        {
            IdSubasta = idSubasta,
            IdComprador = idComprador,
            Monto = precio,
            Tipo = TipoTransaccion.CompraDirecta,
            Fecha = ahora
        });

        _contexto.Correos.Add(new Correo
        {
            IdDestinatario = idComprador,
            IdItem = subasta.IdItem,
            Cantidad = subasta.Cantidad,
            Oro = precio,
            Asunto = $"Compraste {item.Nombre} por {precio:0.00}",
            Estado = EstadoCorreo.Pendiente,
            Fecha = ahora
        });

        _contexto.Correos.Add(new Correo
        {
            IdDestinatario = subasta.IdVendedor,
            IdItem = null,
            Cantidad = 0,
            Oro = precio - comisionMonto,
            Asunto = $"Vendiste {item.Nombre} por {precio:0.00} (comisión {comisionMonto:0.00})",
            Estado = EstadoCorreo.Pendiente,
            Fecha = ahora
        });

        await _contexto.SaveChangesAsync();
        await transaccion.CommitAsync();

        await AvisarAsync(idSubasta, "SubastaFinalizada");
        return await ObtenerDetalleAsync(idSubasta);
    }

    public async Task<SubastaDetalleResponse> CancelarAsync(int idSubasta, int idVendedor)
    {
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();

        var subasta = await ConsultasBloqueadas.SubastaAsync(_contexto, idSubasta)
            ?? throw new RecursoNoEncontradoException("La subasta no existe.");

        if (subasta.IdVendedor != idVendedor)
        {
            throw new AccionProhibidaException("Solo el vendedor puede cancelar esta subasta.");
        }

        if (subasta.Estado != EstadoSubasta.Activa)
        {
            throw new ReglaDeNegocioException("La subasta no está activa.");
        }

        var ahora = Tiempo.Ahora();

        if (subasta.FechaFin <= ahora)
        {
            throw new ReglaDeNegocioException("La subasta ya venció; esperá el cierre.");
        }

        var pujas = await _contexto.Pujas
            .Where(p => p.IdSubasta == idSubasta)
            .ToListAsync();

        var activas = pujas.Where(p => p.Estado == EstadoPuja.Activa).ToList();

        var idsABloquear = activas.Select(p => p.IdComprador).Append(idVendedor);
        var personajes = await BloquearPersonajesAsync(idsABloquear);

        foreach (var puja in activas)
        {
            puja.Estado = EstadoPuja.Superada;
            personajes[puja.IdComprador].Oro += puja.Monto;
        }

        await AgregarAlInventarioAsync(idVendedor, subasta.IdItem, subasta.Cantidad);

        subasta.Estado = EstadoSubasta.Cancelada;

        await _contexto.SaveChangesAsync();
        await transaccion.CommitAsync();

        await AvisarAsync(idSubasta, "SubastaCancelada");
        return await ObtenerDetalleAsync(idSubasta);
    }

    public async Task CerrarVencidaAsync(int idSubasta)
    {
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();

        var subasta = await ConsultasBloqueadas.SubastaAsync(_contexto, idSubasta);

        if (subasta is null ||
            subasta.Estado != EstadoSubasta.Activa ||
            subasta.FechaFin > Tiempo.Ahora())
        {
            return;
        }

        var ahora = Tiempo.Ahora();

        var pujas = await _contexto.Pujas
            .Where(p => p.IdSubasta == idSubasta)
            .ToListAsync();

        var mejor = pujas
            .OrderByDescending(p => p.Monto)
            .ThenByDescending(p => p.IdPuja)
            .FirstOrDefault();

        var item = await _contexto.Items
            .AsNoTracking()
            .FirstAsync(i => i.IdItem == subasta.IdItem);

        if (mejor is null)
        {
            // Sin pujas: el ítem vuelve al vendedor por correo y el depósito no se
            // devuelve, porque la publicación ocupó el servicio de la casa.
            subasta.Estado = EstadoSubasta.Expirada;

            _contexto.Correos.Add(new Correo
            {
                IdDestinatario = subasta.IdVendedor,
                IdItem = subasta.IdItem,
                Cantidad = subasta.Cantidad,
                Oro = 0m,
                Asunto = $"Subasta expirada: devolución de {item.Nombre}",
                Estado = EstadoCorreo.Pendiente,
                Fecha = ahora
            });

            await _contexto.SaveChangesAsync();
            await transaccion.CommitAsync();

            await AvisarAsync(idSubasta, "SubastaFinalizada");
            return;
        }

        var activas = pujas.Where(p => p.Estado == EstadoPuja.Activa).ToList();

        var idsABloquear = activas.Select(p => p.IdComprador)
            .Append(subasta.IdVendedor);

        var personajes = await BloquearPersonajesAsync(idsABloquear);

        foreach (var puja in activas)
        {
            if (puja.IdPuja == mejor.IdPuja)
            {
                puja.Estado = EstadoPuja.Ganadora;
            }
            else
            {
                puja.Estado = EstadoPuja.Superada;
                personajes[puja.IdComprador].Oro += puja.Monto;
            }
        }

        var monto = mejor.Monto;
        var comisionMonto = ReglasSubasta.CalcularComision(monto);

        // El comprador ya pagó al ofertar: su oro se descontó en la puja y no se toca
        // acá. El vendedor recibe el monto menos la comisión por correo.
        subasta.Estado = EstadoSubasta.Vendida;

        _contexto.Comisiones.Add(new Comision
        {
            IdSubasta = idSubasta,
            Porcentaje = ReglasSubasta.PorcentajeComision,
            Monto = comisionMonto,
            Fecha = ahora
        });

        _contexto.Transacciones.Add(new Transaccion
        {
            IdSubasta = idSubasta,
            IdComprador = mejor.IdComprador,
            Monto = monto,
            Tipo = TipoTransaccion.PujaGanadora,
            Fecha = ahora
        });

        _contexto.Correos.Add(new Correo
        {
            IdDestinatario = mejor.IdComprador,
            IdItem = subasta.IdItem,
            Cantidad = subasta.Cantidad,
            Oro = monto,
            Asunto = $"Ganaste {item.Nombre} por {monto:0.00}",
            Estado = EstadoCorreo.Pendiente,
            Fecha = ahora
        });

        _contexto.Correos.Add(new Correo
        {
            IdDestinatario = subasta.IdVendedor,
            IdItem = null,
            Cantidad = 0,
            Oro = monto - comisionMonto,
            Asunto = $"Vendiste {item.Nombre} por {monto:0.00} (comisión {comisionMonto:0.00})",
            Estado = EstadoCorreo.Pendiente,
            Fecha = ahora
        });

        await _contexto.SaveChangesAsync();
        await transaccion.CommitAsync();

        await AvisarAsync(idSubasta, "SubastaFinalizada");
    }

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

    private async Task AgregarAlInventarioAsync(int idPersonaje, int idItem, int cantidad)
    {
        var inventario = await _contexto.Inventarios
            .FirstOrDefaultAsync(i => i.IdPersonaje == idPersonaje && i.IdItem == idItem);

        if (inventario is null)
        {
            _contexto.Inventarios.Add(new Inventario
            {
                IdPersonaje = idPersonaje,
                IdItem = idItem,
                Cantidad = cantidad
            });
        }
        else
        {
            inventario.Cantidad += cantidad;
        }
    }

    private static SubastaTarjetaResponse Tarjeta(Subasta subasta, DateTime ahora) => new()
    {
        Id = subasta.IdSubasta,
        NombreItem = subasta.Item.Nombre,
        Rareza = SubastaCalculos.Rareza(subasta.Item.Rareza),
        RarezaNombre = SubastaCalculos.RarezaNombre(subasta.Item.Rareza),
        NivelRequerido = subasta.Item.NivelRequerido,
        Cantidad = subasta.Cantidad,
        NombreVendedor = subasta.Vendedor.Nombre,
        PrecioSalida = subasta.PrecioSalida,
        PrecioActual = SubastaCalculos.PrecioActual(subasta),
        PrecioCompraDirecta = subasta.PrecioCompraDirecta,
        CantidadOfertas = subasta.Pujas.Count,
        FechaInicio = Tiempo.ComoUtc(subasta.FechaInicio),
        FechaFin = Tiempo.ComoUtc(subasta.FechaFin),
        Estado = SubastaCalculos.Estado(subasta.Estado),
        TiempoRestanteSegundos = SubastaCalculos.TiempoRestanteSegundos(subasta, ahora),
        IdGanadorActual = SubastaCalculos.IdGanadorActual(subasta),
        NombreGanadorActual = SubastaCalculos.NombreGanadorActual(subasta)
    };

    private static SubastaDetalleResponse Detalle(Subasta subasta) => new()
    {
        Id = subasta.IdSubasta,
        NombreItem = subasta.Item.Nombre,
        Rareza = SubastaCalculos.Rareza(subasta.Item.Rareza),
        RarezaNombre = SubastaCalculos.RarezaNombre(subasta.Item.Rareza),
        NivelRequerido = subasta.Item.NivelRequerido,
        PrecioBaseItem = subasta.Item.PrecioBase,
        Cantidad = subasta.Cantidad,
        NombreVendedor = subasta.Vendedor.Nombre,
        PrecioSalida = subasta.PrecioSalida,
        PrecioCompraDirecta = subasta.PrecioCompraDirecta ?? 0m,
        PrecioActual = SubastaCalculos.PrecioActual(subasta),
        Deposito = subasta.Deposito?.Monto ?? 0m,
        Comision = subasta.Comision?.Monto,
        CantidadOfertas = subasta.Pujas.Count,
        FechaInicio = Tiempo.ComoUtc(subasta.FechaInicio),
        FechaFin = Tiempo.ComoUtc(subasta.FechaFin),
        Estado = SubastaCalculos.Estado(subasta.Estado),
        TiempoRestanteSegundos =
            SubastaCalculos.TiempoRestanteSegundos(subasta, Tiempo.Ahora()),
        IdGanadorActual = SubastaCalculos.IdGanadorActual(subasta),
        NombreGanadorActual = SubastaCalculos.NombreGanadorActual(subasta)
    };

    private async Task AvisarAsync(int idSubasta, string evento)
    {
        try
        {
            await _hub.Clients.Group(SubastaHub.NombreDeGrupo(idSubasta))
                .SendAsync(evento);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "No se pudo avisar {Evento} de la subasta {SubastaId}.", evento, idSubasta);
        }
    }
}
