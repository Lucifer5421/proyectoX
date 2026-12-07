using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SubastaYa.Api.Configuracion;
using SubastaYa.Api.Servicios;
using SubastaYa.Domain;
using SubastaYa.Domain.Enums;
using SubastaYa.Infrastructure.Persistencia;

namespace SubastaYa.Api.Workers;

/// <summary>
/// Cierra las subastas activas que ya vencieron. No mueve dinero directamente: delega
/// en <see cref="IServicioDeSubastas.CerrarVencidaAsync"/>, que revalida el estado con
/// <c>FOR UPDATE</c> y es idempotente. Cada subasta se procesa con su propio scope para
/// no arrastrar entidades entre cierres.
/// </summary>
public class AdjudicacionWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly OpcionesWorker _opciones;
    private readonly ILogger<AdjudicacionWorker> _logger;

    public AdjudicacionWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<OpcionesWorker> opciones,
        ILogger<AdjudicacionWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _opciones = opciones.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken cancelacion)
    {
        var segundos = Math.Max(1, _opciones.IntervaloSegundos);
        var intervalo = TimeSpan.FromSeconds(segundos);

        _logger.LogInformation(
            "Worker de adjudicación iniciado, revisando cada {Segundos} segundos.", segundos);

        while (!cancelacion.IsCancellationRequested)
        {
            try
            {
                await ProcesarCicloAsync(cancelacion);
            }
            catch (OperationCanceledException) when (cancelacion.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falló un ciclo del worker de adjudicación.");
            }

            try
            {
                await Task.Delay(intervalo, cancelacion);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Worker de adjudicación detenido.");
    }

    private async Task ProcesarCicloAsync(CancellationToken cancelacion)
    {
        using var scope = _scopeFactory.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var ahora = Tiempo.Ahora();

        var vencidas = await contexto.Subastas
            .AsNoTracking()
            .Where(s => s.Estado == EstadoSubasta.Activa && s.FechaFin <= ahora)
            .Select(s => s.IdSubasta)
            .ToListAsync(cancelacion);

        foreach (var id in vencidas)
        {
            // Un scope por subasta: el cierre abre su propia transacción y bloquea la
            // fila; un contexto acumulado entre cierres solo agrega riesgo de datos
            // viejos.
            using var scopeSubasta = _scopeFactory.CreateScope();
            var servicio = scopeSubasta.ServiceProvider
                .GetRequiredService<IServicioDeSubastas>();

            try
            {
                await servicio.CerrarVencidaAsync(id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "No se pudo cerrar la subasta vencida {SubastaId}; se reintenta en el próximo ciclo.",
                    id);
            }
        }
    }
}
