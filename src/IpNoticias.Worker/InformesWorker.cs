using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Configuracion;
using IpNoticias.Application.Servicios;
using IpNoticias.Infrastructure.Configuracion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace IpNoticias.Worker;

/// <summary>
/// Worker de informes: revisa las programaciones vencidas, encola ejecuciones y las procesa
/// (extracción, generación HTML/PDF/Excel, revisión y envío) aplicando reintentos.
/// </summary>
public sealed class InformesWorker : BackgroundService
{
    private static readonly TimeSpan IntervaloRevisionProgramaciones = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly OpcionesProcesamiento _opciones;
    private readonly RutasApp _rutas;
    private readonly OpcionesSmtp _smtp;
    private readonly ILogger<InformesWorker> _logger;

    public InformesWorker(
        IServiceScopeFactory scopeFactory,
        OpcionesProcesamiento opciones,
        RutasApp rutas,
        OpcionesSmtp smtp,
        ILogger<InformesWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _opciones = opciones;
        _rutas = rutas;
        _smtp = smtp;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalo = TimeSpan.FromSeconds(Math.Max(1, _opciones.IntervaloSegundos));
        var maximoPorTick = Math.Max(1, _opciones.MaxEjecucionesPorTick);

        _logger.LogInformation(
            "Worker de informes iniciado. Revisión cada {Intervalo}s, hasta {Maximo} ejecuciones por ciclo, {Intentos} intentos por ejecución.",
            intervalo.TotalSeconds,
            maximoPorTick,
            _opciones.MaxIntentos);
        _logger.LogInformation("Datos locales: {Ruta}", _rutas.Root);

        if (!_smtp.TieneCredenciales || _smtp.GuardarEnDisco)
        {
            _logger.LogWarning(
                "SMTP en modo simulación. Los correos se guardarán en {Outbox}. " +
                "Configure Smtp:User, Smtp:Password y Smtp:FromEmail para enviar por Gmail.",
                _rutas.OutboxRoot);
        }

        await RecuperarInterrumpidasAsync(stoppingToken);

        var ultimaRevision = DateTime.MinValue;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var ahora = DateTime.UtcNow;

                if (ahora - ultimaRevision >= IntervaloRevisionProgramaciones)
                {
                    await using var scope = _scopeFactory.CreateAsyncScope();
                    var programador = scope.ServiceProvider.GetRequiredService<ProgramadorInformes>();
                    var creadas = await programador.GenerarEjecucionesVencidasAsync(stoppingToken);
                    ultimaRevision = ahora;

                    if (creadas > 0)
                    {
                        _logger.LogInformation("Se encolaron {Cantidad} informe(s) programado(s).", creadas);
                    }
                }

                var procesadas = 0;
                while (procesadas < maximoPorTick && !stoppingToken.IsCancellationRequested)
                {
                    await using var scope = _scopeFactory.CreateAsyncScope();
                    var repositorio = scope.ServiceProvider.GetRequiredService<IEjecucionRepository>();
                    var pendiente = await repositorio.ObtenerSiguientePendienteAsync(DateTime.UtcNow, stoppingToken);

                    if (pendiente is null)
                    {
                        break;
                    }

                    var procesador = scope.ServiceProvider.GetRequiredService<ProcesadorEjecucion>();
                    var resultado = await procesador.ProcesarAsync(pendiente.Id, stoppingToken);
                    procesadas++;

                    _logger.LogInformation(
                        "Ejecución {Ejecucion}: {Resultado}. {Mensaje}",
                        pendiente.Id,
                        resultado.Resultado,
                        resultado.Mensaje);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en el ciclo del worker. Se reintentará en el próximo ciclo.");
            }

            try
            {
                await Task.Delay(intervalo, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Worker de informes detenido.");
    }

    private async Task RecuperarInterrumpidasAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<IEjecucionRepository>();
        var recuperadas = await repositorio.RecuperarInterrumpidasAsync(DateTime.UtcNow, cancellationToken);

        if (recuperadas > 0)
        {
            _logger.LogWarning(
                "Se reencolaron {Cantidad} ejecución(es) que quedaron en GENERANDO_PDF por un reinicio.",
                recuperadas);
        }
    }
}
