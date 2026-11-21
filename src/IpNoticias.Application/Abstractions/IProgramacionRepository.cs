using IpNoticias.Domain.Entities;

namespace IpNoticias.Application.Abstractions;

public interface IProgramacionRepository
{
    Task<Programacion?> ObtenerPorInformeAsync(Guid informeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Programacion>> ObtenerVencidasAsync(DateTime ahoraUtc, CancellationToken cancellationToken = default);

    Task CrearOActualizarAsync(Programacion programacion, CancellationToken cancellationToken = default);

    Task ActualizarAsync(Programacion programacion, CancellationToken cancellationToken = default);
}
