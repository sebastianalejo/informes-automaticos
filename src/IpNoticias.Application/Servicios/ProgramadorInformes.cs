using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Configuracion;
using IpNoticias.Application.Servicios;
using IpNoticias.Domain.Entities;
using IpNoticias.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace IpNoticias.Application.Servicios;

/// <summary>
/// Revisa las programaciones vencidas y crea las ejecuciones en estado EN_COLA.
/// Es el paso "Programar ejecución → Encolar informe" del BPMN.
/// </summary>
public sealed class ProgramadorInformes
{
    private readonly IProgramacionRepository _programaciones;
    private readonly IInformeRepository _informes;
    private readonly IEjecucionRepository _ejecuciones;
    private readonly IClock _clock;
    private readonly TimeZoneInfo _zona;
    private readonly OpcionesProcesamiento _opciones;
    private readonly ILogger<ProgramadorInformes> _logger;

    public ProgramadorInformes(
        IProgramacionRepository programaciones,
        IInformeRepository informes,
        IEjecucionRepository ejecuciones,
        IClock clock,
        TimeZoneInfo zona,
        OpcionesProcesamiento opciones,
        ILogger<ProgramadorInformes> logger)
    {
        _programaciones = programaciones;
        _informes = informes;
        _ejecuciones = ejecuciones;
        _clock = clock;
        _zona = zona;
        _opciones = opciones;
        _logger = logger;
    }

    public async Task<int> GenerarEjecucionesVencidasAsync(CancellationToken cancellationToken = default)
    {
        var ahora = _clock.UtcNow;
        var vencidas = await _programaciones.ObtenerVencidasAsync(ahora, cancellationToken);
        var creadas = 0;

        foreach (var programacion in vencidas)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var informe = await _informes.ObtenerPorIdAsync(programacion.InformeId, cancellationToken);
            if (informe is null)
            {
                programacion.Activa = false;
                programacion.ActualizadoEn = ahora;
                await _programaciones.ActualizarAsync(programacion, cancellationToken);
                continue;
            }

            if (informe.Activo)
            {
                var (desde, hasta) = CalculadoraPeriodos.Para(informe.Periodicidad, ahora, _zona);
                var existente = await _ejecuciones.ObtenerPorInformeYPeriodoAsync(informe.Id, desde, hasta, cancellationToken);

                if (existente is null)
                {
                    var ejecucion = new Ejecucion
                    {
                        Id = Guid.NewGuid(),
                        InformeId = informe.Id,
                        PeriodoDesde = desde,
                        PeriodoHasta = hasta,
                        Origen = OrigenEjecucion.Programada,
                        MaxIntentos = _opciones.MaxIntentos,
                        CreadoEn = ahora,
                        ActualizadoEn = ahora
                    };
                    ejecucion.Encolar(ahora);
                    await _ejecuciones.CrearAsync(ejecucion, cancellationToken);
                    creadas++;

                    _logger.LogInformation(
                        "Informe {Informe} encolado ({Ejecucion}) para el periodo {Desde:u} - {Hasta:u}.",
                        informe.Nombre,
                        ejecucion.Id,
                        desde,
                        hasta);
                }
            }

            programacion.ProximaEjecucionUtc = CalculadoraProgramacion.CalcularProxima(
                informe.Periodicidad,
                programacion.HoraLocal,
                programacion.DiaDelMes,
                ahora,
                _zona);
            programacion.ActualizadoEn = ahora;
            await _programaciones.ActualizarAsync(programacion, cancellationToken);
        }

        return creadas;
    }
}
