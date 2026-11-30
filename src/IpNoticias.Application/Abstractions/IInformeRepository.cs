using IpNoticias.Application.Models;
using IpNoticias.Domain.Entities;

namespace IpNoticias.Application.Abstractions;

public interface IInformeRepository
{
    Task<IReadOnlyList<InformeResumen>> ObtenerResumenesAsync(CancellationToken cancellationToken = default);

    Task<Informe?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<int> ContarAsync(CancellationToken cancellationToken = default);

    Task CrearAsync(Informe informe, CancellationToken cancellationToken = default);

    Task ActualizarAsync(Informe informe, CancellationToken cancellationToken = default);
}
