using IpNoticias.Application.Models;
using IpNoticias.Domain.Entities;
using IpNoticias.Domain.Enums;

namespace IpNoticias.Application.Abstractions;

public interface IEjecucionRepository
{
    Task<Ejecucion?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Ejecucion?> ObtenerPorInformeYPeriodoAsync(
        Guid informeId,
        DateTime periodoDesde,
        DateTime periodoHasta,
        CancellationToken cancellationToken = default);

    Task<Ejecucion?> ObtenerSiguientePendienteAsync(DateTime ahoraUtc, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EjecucionResumen>> ObtenerResumenesAsync(
        EstadoEjecucion? estado,
        Guid? informeId,
        Guid? empresaId,
        int limite,
        CancellationToken cancellationToken = default,
        long desplazamiento = 0);

    Task<TotalesEjecuciones> ObtenerTotalesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EjecucionResumen>> ObtenerPorCategoriaAsync(
        CategoriaEjecucion categoria,
        int limite,
        CancellationToken cancellationToken = default);

    Task CrearAsync(Ejecucion ejecucion, CancellationToken cancellationToken = default);

    Task<bool> ActualizarSiVigenteAsync(
        Ejecucion ejecucion,
        EstadoEjecucion estadoAnterior,
        DateTime actualizadoEnAnterior,
        CancellationToken cancellationToken = default,
        IReadOnlyList<EjecucionDestinatario>? destinatariosEnviados = null);

    Task<IReadOnlyList<EjecucionDestinatario>> ObtenerDestinatariosAsync(Guid ejecucionId, CancellationToken cancellationToken = default);

    Task ReemplazarDestinatariosAsync(
        Guid ejecucionId,
        IReadOnlyList<EjecucionDestinatario> destinatarios,
        CancellationToken cancellationToken = default);

    Task<int> RecuperarInterrumpidasAsync(DateTime ahoraUtc, CancellationToken cancellationToken = default);
}
