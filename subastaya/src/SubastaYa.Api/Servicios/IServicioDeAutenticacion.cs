using SubastaYa.Api.DTOs.Entrada;
using SubastaYa.Api.DTOs.Salida;

namespace SubastaYa.Api.Servicios;

public interface IServicioDeAutenticacion
{
    /// <summary>
    /// Valida las credenciales y devuelve la sesión con su token. Devuelve null si el
    /// email no existe o la contraseña no coincide, sin revelar cuál de los dos falló.
    /// </summary>
    Task<SesionResponse?> IniciarSesionAsync(LoginRequest solicitud);
}
