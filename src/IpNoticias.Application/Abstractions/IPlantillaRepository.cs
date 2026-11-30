using IpNoticias.Domain.Entities;

namespace IpNoticias.Application.Abstractions;

public interface IPlantillaRepository
{
    Task<IReadOnlyList<Plantilla>> ObtenerTodasAsync(CancellationToken cancellationToken = default);

    Task<Plantilla?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Plantilla>> ObtenerVersionesAsync(Guid clavePlantilla, CancellationToken cancellationToken = default);

    Task CrearAsync(Plantilla plantilla, CancellationToken cancellationToken = default);

    Task<int> ObtenerSiguienteVersionAsync(Guid clavePlantilla, CancellationToken cancellationToken = default);

    Task ActualizarMetadatosAsync(Plantilla plantilla, CancellationToken cancellationToken = default);

    Task EliminarAsync(Guid clavePlantilla, CancellationToken cancellationToken = default);
}
