using Microsoft.EntityFrameworkCore;
using SubastaYa.Api.DTOs.Entrada;
using SubastaYa.Api.DTOs.Salida;
using SubastaYa.Infrastructure.Persistencia;

namespace SubastaYa.Api.Servicios;

public class ServicioDeAutenticacion : IServicioDeAutenticacion
{
    // Hash de descarte: se verifica aunque el email no exista para que el tiempo de
    // respuesta no revele qué cuentas están registradas.
    private static readonly string HashDeDescarte =
        BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString());

    private readonly AppDbContext _contexto;
    private readonly IServicioDePasswords _passwords;
    private readonly ITokenService _tokens;

    public ServicioDeAutenticacion(
        AppDbContext contexto,
        IServicioDePasswords passwords,
        ITokenService tokens)
    {
        _contexto = contexto;
        _passwords = passwords;
        _tokens = tokens;
    }

    public async Task<SesionResponse?> IniciarSesionAsync(LoginRequest solicitud)
    {
        var email = solicitud.Email.Trim().ToLowerInvariant();

        var jugador = await _contexto.Jugadores
            .AsNoTracking()
            .Include(j => j.Credencial)
            .Include(j => j.Personajes)
            .FirstOrDefaultAsync(j => j.Email == email);

        var passwordValida = _passwords.Verificar(
            solicitud.Password,
            jugador?.Credencial?.PasswordHash ?? HashDeDescarte);

        var personaje = jugador?.Personajes
            .OrderBy(p => p.IdPersonaje)
            .FirstOrDefault();

        if (jugador is null || personaje is null || !passwordValida)
        {
            return null;
        }

        var (token, expiraEn) = _tokens.GenerarToken(jugador, personaje);

        return new SesionResponse
        {
            Token = token,
            ExpiraEn = expiraEn,
            Usuario = UsuarioResponse.Desde(jugador, personaje)
        };
    }
}
