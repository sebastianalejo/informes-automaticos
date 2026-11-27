using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Configuracion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace IpNoticias.Worker;

/// <summary>
/// Registra el latido del worker cada pocos segundos. Es independiente del procesamiento
/// para que el dashboard pueda distinguir un worker ocupado de uno detenido.
/// </summary>
public sealed class LatidoWorkerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly OpcionesMonitoreo _opciones;
    private readonly ILogger<LatidoWorkerService> _logger;

    public LatidoWorkerService(
        IServiceScopeFactory scopeFactory,
        OpcionesMonitoreo opciones,
        ILogger<LatidoWorkerService> logger)
    {
        _scopeFactory = scopeFactory;
        _opciones = opciones;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalo = TimeSpan.FromSeconds(Math.Max(5, _opciones.IntervaloLatidoSegundos));
        using var timer = new PeriodicTimer(intervalo);

        do
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var repositorio = scope.ServiceProvider.GetRequiredService<IServicioRepository>();
                var reloj = scope.ServiceProvider.GetRequiredService<IClock>();
                await repositorio.RegistrarLatidoAsync(
                    "worker",
                    "Worker activo",
                    reloj.UtcNow,
                    stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo registrar el latido del worker.");
            }
        }
        while (await EsperarAsync(timer, stoppingToken));
    }

    private static async Task<bool> EsperarAsync(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
