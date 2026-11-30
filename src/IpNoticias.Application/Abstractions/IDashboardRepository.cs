using IpNoticias.Application.Models;

namespace IpNoticias.Application.Abstractions;

public interface IDashboardRepository
{
    Task<DashboardResumen> ObtenerResumenAsync(int limiteActividad = 10, CancellationToken cancellationToken = default);
}
