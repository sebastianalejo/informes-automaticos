using IpNoticias.Web.Services;

namespace IpNoticias.Web.Models;

public sealed class DashboardViewModel
{
    public DashboardDto? Datos { get; init; }
    public DateTime? ActualizadoEn { get; init; }
    public bool ApiDisponible => Datos is not null;
}
