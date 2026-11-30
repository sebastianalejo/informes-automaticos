using IpNoticias.Application.Models;

namespace IpNoticias.Application.Abstractions;

public interface IServicioRepository
{
    Task RegistrarLatidoAsync(
        string nombre,
        string? detalle,
        DateTime utc,
        CancellationToken cancellationToken = default);

    Task<ServicioLatido?> ObtenerLatidoAsync(
        string nombre,
        CancellationToken cancellationToken = default);
}
