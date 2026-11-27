using IpNoticias.Web.Services;

namespace IpNoticias.Web.Models;

public sealed class DashboardViewModel
{
    public DashboardDto Dashboard { get; init; } = DashboardDto.CrearVacio();

    public string Categoria { get; init; } = "todos";

    public string ApiBaseUrl { get; init; } = "http://localhost:5080/";

    public static DashboardViewModel Vacio(string categoria, string apiBaseUrl) => new()
    {
        Dashboard = DashboardDto.CrearVacio(),
        Categoria = categoria,
        ApiBaseUrl = apiBaseUrl
    };
}
