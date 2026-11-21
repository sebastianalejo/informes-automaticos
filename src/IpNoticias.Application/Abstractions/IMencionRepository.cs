using IpNoticias.Domain.Entities;

namespace IpNoticias.Application.Abstractions;

public interface IMencionRepository
{
    Task<IReadOnlyList<Mencion>> ObtenerPorEmpresaYPeriodoAsync(
        Guid empresaId,
        DateTime desdeUtc,
        DateTime hastaUtc,
        CancellationToken cancellationToken = default);

    Task<int> ContarAsync(CancellationToken cancellationToken = default);
}
