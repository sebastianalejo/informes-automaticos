using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Configuracion;
using IpNoticias.Application.Exceptions;
using IpNoticias.Domain.Entities;
using IpNoticias.Domain.Enums;

namespace IpNoticias.Application.Servicios;

public sealed class ServicioEjecuciones
{
    private readonly IEjecucionRepository _ejecuciones;
    private readonly IInformeRepository _informes;
    private readonly IClock _clock;
    private readonly TimeZoneInfo _zona;
    private readonly OpcionesProcesamiento _opciones;

    public ServicioEjecuciones(
        IEjecucionRepository ejecuciones,
        IInformeRepository informes,
        IClock clock,
        TimeZoneInfo zona,
        OpcionesProcesamiento opciones)
    {
        _ejecuciones = ejecuciones;
        _informes = informes;
        _clock = clock;
        _zona = zona;
        _opciones = opciones;
    }

    /// <summary>Crea una ejecución manual (botón "Ejecutar ahora") y la pone en cola.</summary>
    public async Task<Guid> EjecutarAhoraAsync(
        Guid informeId,
        DateTime? desdeUtc,
        DateTime? hastaUtc,
        CancellationToken cancellationToken = default)
    {
        var informe = await _informes.ObtenerPorIdAsync(informeId, cancellationToken)
            ?? throw new EntidadNoEncontradaException("informe", informeId);

        var ahora = _clock.UtcNow;
        var (desde, hasta) = desdeUtc is null && hastaUtc is null
            ? CalculadoraPeriodos.Para(informe.Periodicidad, ahora, _zona)
            : CalculadoraPeriodos.Manual(ahora, NormalizarUtc(desdeUtc), NormalizarUtc(hastaUtc));

        var existente = await _ejecuciones.ObtenerPorInformeYPeriodoAsync(informe.Id, desde, hasta, cancellationToken);
        if (existente is not null)
        {
            return existente.Id;
        }

        var ejecucion = new Ejecucion
        {
            Id = Guid.NewGuid(),
            InformeId = informe.Id,
            PeriodoDesde = desde,
            PeriodoHasta = hasta,
            Origen = OrigenEjecucion.Manual,
            MaxIntentos = _opciones.MaxIntentos,
            CreadoEn = ahora,
            ActualizadoEn = ahora
        };
        ejecucion.Encolar(ahora);

        await _ejecuciones.CrearAsync(ejecucion, cancellationToken);
        return ejecucion.Id;
    }

    public async Task AprobarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ejecucion = await ObtenerAsync(id, cancellationToken);
        ejecucion.Aprobar(_clock.UtcNow);
        await _ejecuciones.ActualizarAsync(ejecucion, cancellationToken);
    }

    public async Task ReintentarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ejecucion = await ObtenerAsync(id, cancellationToken);
        ejecucion.Reintentar(_clock.UtcNow);
        await _ejecuciones.ActualizarAsync(ejecucion, cancellationToken);
    }

    public async Task RegenerarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ejecucion = await ObtenerAsync(id, cancellationToken);
        ejecucion.Regenerar(_clock.UtcNow);
        await _ejecuciones.ActualizarAsync(ejecucion, cancellationToken);
    }

    public async Task CancelarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ejecucion = await ObtenerAsync(id, cancellationToken);
        ejecucion.Cancelar(_clock.UtcNow);
        await _ejecuciones.ActualizarAsync(ejecucion, cancellationToken);
    }

    private async Task<Ejecucion> ObtenerAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _ejecuciones.ObtenerPorIdAsync(id, cancellationToken)
            ?? throw new EntidadNoEncontradaException("ejecución", id);
    }

    private static DateTime? NormalizarUtc(DateTime? fecha)
    {
        if (fecha is null)
        {
            return null;
        }

        return fecha.Value.Kind switch
        {
            DateTimeKind.Utc => fecha.Value,
            DateTimeKind.Local => fecha.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(fecha.Value, DateTimeKind.Utc)
        };
    }
}
