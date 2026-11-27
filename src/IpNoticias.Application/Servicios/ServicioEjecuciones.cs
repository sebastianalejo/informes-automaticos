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

    public Task AprobarAsync(Guid id, CancellationToken cancellationToken = default) =>
        CambiarAsync(id, (ejecucion, ahora) => ejecucion.Aprobar(ahora), cancellationToken);

    public Task ReintentarAsync(Guid id, CancellationToken cancellationToken = default) =>
        CambiarAsync(id, (ejecucion, ahora) => ejecucion.Reintentar(ahora), cancellationToken);

    public Task RegenerarAsync(Guid id, CancellationToken cancellationToken = default) =>
        CambiarAsync(id, (ejecucion, ahora) => ejecucion.Regenerar(ahora), cancellationToken);

    public Task CancelarAsync(Guid id, CancellationToken cancellationToken = default) =>
        CambiarAsync(id, (ejecucion, ahora) => ejecucion.Cancelar(ahora), cancellationToken);

    private async Task CambiarAsync(
        Guid id,
        Action<Ejecucion, DateTime> cambiarEstado,
        CancellationToken cancellationToken)
    {
        var ejecucion = await _ejecuciones.ObtenerPorIdAsync(id, cancellationToken)
            ?? throw new EntidadNoEncontradaException("ejecución", id);
        var estadoAnterior = ejecucion.Estado;
        var actualizadoEnAnterior = ejecucion.ActualizadoEn;
        cambiarEstado(ejecucion, _clock.UtcNow);

        if (!await _ejecuciones.ActualizarSiVigenteAsync(ejecucion, estadoAnterior, actualizadoEnAnterior, cancellationToken))
        {
            throw new InvalidOperationException("La ejecución cambió durante la operación. Revisa su estado actual.");
        }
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
