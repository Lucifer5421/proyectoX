using SubastaYa.Api.DTOs.Salida;

namespace SubastaYa.Api.Servicios;

public interface IServicioDePujas
{
    /// <summary>
    /// Registra una puja del personaje sobre la subasta. Descuenta el oro del postor,
    /// reembolsa al líder anterior y aplica la regla anti-sniping en una sola
    /// transacción con bloqueo FOR UPDATE.
    /// Lanza RecursoNoEncontradoException (404), AccionProhibidaException (403),
    /// ReglaDeNegocioException (422) o ConflictoDeConcurrenciaException (409).
    /// </summary>
    Task<PujaRegistradaResponse> RegistrarPujaAsync(int idSubasta, int idComprador, decimal monto);

    Task<IReadOnlyList<PujaResponse>> ObtenerHistorialAsync(int idSubasta);
}
