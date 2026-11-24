using IpNoticias.Domain.Entities;

namespace IpNoticias.Application.Abstractions;

public interface IGrupoRepository
{
    Task<IReadOnlyList<GrupoContacto>> ObtenerPorEmpresaAsync(Guid empresaId, CancellationToken cancellationToken = default);

    Task<GrupoContacto?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task CrearAsync(GrupoContacto grupo, CancellationToken cancellationToken = default);

    Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Destinatario>> ObtenerDestinatariosAsync(Guid grupoId, CancellationToken cancellationToken = default);

    Task<Destinatario?> ObtenerDestinatarioAsync(Guid id, CancellationToken cancellationToken = default);

    Task CrearDestinatarioAsync(Destinatario destinatario, CancellationToken cancellationToken = default);

    Task EliminarDestinatarioAsync(Guid id, CancellationToken cancellationToken = default);
}
