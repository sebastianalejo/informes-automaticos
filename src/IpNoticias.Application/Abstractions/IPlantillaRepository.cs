using IpNoticias.Domain.Entities;

namespace IpNoticias.Application.Abstractions;

public interface IPlantillaRepository
{
    Task<IReadOnlyList<Plantilla>> ObtenerTodasAsync(CancellationToken cancellationToken = default);

    Task<Plantilla?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task CrearAsync(Plantilla plantilla, CancellationToken cancellationToken = default);

    Task<int> ObtenerSiguienteVersionAsync(string nombre, CancellationToken cancellationToken = default);
}
