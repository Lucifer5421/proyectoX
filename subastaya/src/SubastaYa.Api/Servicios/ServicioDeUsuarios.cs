using Microsoft.EntityFrameworkCore;
using SubastaYa.Api.DTOs.Entrada;
using SubastaYa.Api.DTOs.Salida;
using SubastaYa.Domain;
using SubastaYa.Domain.Entidades;
using SubastaYa.Domain.Enums;
using SubastaYa.Domain.Excepciones;
using SubastaYa.Infrastructure.Persistencia;

namespace SubastaYa.Api.Servicios;

public class ServicioDeUsuarios : IServicioDeUsuarios
{
    private readonly AppDbContext _contexto;
    private readonly IServicioDePasswords _passwords;

    public ServicioDeUsuarios(AppDbContext contexto, IServicioDePasswords passwords)
    {
        _contexto = contexto;
        _passwords = passwords;
    }

    public async Task<UsuarioResponse> RegistrarAsync(RegistroRequest solicitud)
    {
        var email = solicitud.Email.Trim().ToLowerInvariant();
        var nombrePersonaje = solicitud.NombrePersonaje.Trim();

        if (await _contexto.Jugadores.AnyAsync(j => j.Email == email))
        {
            throw new RecursoDuplicadoException("Ya existe una cuenta registrada con ese email.");
        }

        if (await _contexto.Personajes.AnyAsync(p => p.Nombre == nombrePersonaje))
        {
            throw new RecursoDuplicadoException("Ese nombre de personaje ya está en uso.");
        }

        await using var transaccion = await _contexto.Database.BeginTransactionAsync();

        var ahora = Tiempo.Ahora();

        var jugador = new Jugador
        {
            Nombre = solicitud.Nombre.Trim(),
            Email = email,
            FechaRegistro = ahora,
            Credencial = new AuthCredencial
            {
                PasswordHash = _passwords.Hashear(solicitud.Password),
                FechaActualizacion = ahora
            },
            Personajes =
            {
                new Personaje
                {
                    Nombre = nombrePersonaje,
                    Nivel = solicitud.Nivel,
                    Clase = string.IsNullOrWhiteSpace(solicitud.Clase)
                        ? null
                        : solicitud.Clase.Trim(),
                    Oro = ReglasSubasta.OroInicial
                }
            }
        };

        _contexto.Jugadores.Add(jugador);
        await _contexto.SaveChangesAsync();
        await transaccion.CommitAsync();

        return UsuarioResponse.Desde(jugador, jugador.Personajes.First());
    }

    public async Task<UsuarioResponse> ObtenerActualAsync(int idJugador)
    {
        var jugador = await _contexto.Jugadores
            .AsNoTracking()
            .Include(j => j.Personajes)
            .FirstOrDefaultAsync(j => j.IdJugador == idJugador)
            ?? throw new RecursoNoEncontradoException("El jugador no existe.");

        var personaje = jugador.Personajes
            .OrderBy(p => p.IdPersonaje)
            .FirstOrDefault()
            ?? throw new RecursoNoEncontradoException("El jugador no tiene personajes.");

        return UsuarioResponse.Desde(jugador, personaje);
    }

    public async Task<IReadOnlyList<MiParticipacionResponse>> ObtenerParticipacionesAsync(
        int idPersonaje)
    {
        var subastas = await _contexto.Subastas
            .AsNoTracking()
            .Include(s => s.Item)
            .Include(s => s.Pujas)
                .ThenInclude(p => p.Comprador)
            .Include(s => s.Transaccion)
            .Where(s => s.Pujas.Any(p => p.IdComprador == idPersonaje))
            .ToListAsync();

        var abiertas = subastas
            .Where(s => s.Estado == EstadoSubasta.Activa)
            .OrderBy(s => s.FechaFin);

        var cerradas = subastas
            .Where(s => s.Estado != EstadoSubasta.Activa)
            .OrderByDescending(s => s.FechaFin);

        return abiertas.Concat(cerradas)
            .Select(s =>
            {
                var mejor = SubastaCalculos.MejorPuja(s);
                var miOferta = s.Pujas
                    .Where(p => p.IdComprador == idPersonaje)
                    .Max(p => p.Monto);

                return new MiParticipacionResponse
                {
                    SubastaId = s.IdSubasta,
                    NombreItem = s.Item.Nombre,
                    Estado = SubastaCalculos.Estado(s.Estado),
                    MiOfertaMaxima = miOferta,
                    PrecioActual = s.Transaccion?.Monto ?? mejor?.Monto ?? s.PrecioSalida,
                    FechaFin = SubastaCalculos.Fecha(s.FechaFin),
                    Resultado = CalcularResultado(s, mejor, idPersonaje)
                };
            })
            .ToList();
    }

    private static string CalcularResultado(Subasta subasta, Puja? mejor, int idPersonaje)
    {
        if (subasta.Estado == EstadoSubasta.Vendida)
        {
            var idGanador = subasta.Transaccion?.IdComprador ?? mejor?.IdComprador;
            return idGanador == idPersonaje ? "Ganada" : "No ganada";
        }

        if (subasta.Estado != EstadoSubasta.Activa)
        {
            return "No ganada";
        }

        var lidera = subasta.Pujas.Any(
            p => p.IdComprador == idPersonaje && p.Estado == EstadoPuja.Activa);

        return lidera ? "Liderando" : "Superado";
    }
}
