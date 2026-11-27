using IpNoticias.Domain.Entities;

namespace IpNoticias.Application.Abstractions;

public interface IEmpresaRepository
{
    Task<IReadOnlyList<Empresa>> ObtenerTodasAsync(CancellationToken cancellationToken = default);

    Task<Empresa?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<int> ContarAsync(CancellationToken cancellationToken = default);

    Task CrearAsync(Empresa empresa, CancellationToken cancellationToken = default);

    Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken = default);
}
