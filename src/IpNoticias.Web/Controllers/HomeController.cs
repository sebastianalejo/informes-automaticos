using System.Diagnostics;
using IpNoticias.Web.Configuration;
using IpNoticias.Web.Models;
using IpNoticias.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace IpNoticias.Web.Controllers;

public sealed class HomeController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly IOptions<ApiSettings> _apiSettings;
    private readonly ILogger<HomeController> _logger;

    public HomeController(
        IApiClient apiClient,
        IOptions<ApiSettings> apiSettings,
        ILogger<HomeController> logger)
    {
        _apiClient = apiClient;
        _apiSettings = apiSettings;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string categoria = "todos",
        CancellationToken cancellationToken = default)
    {
        var categoriaNormalizada = NormalizarCategoria(categoria);
        ViewData["Title"] = "Resumen";

        try
        {
            var dashboard = await _apiClient.ObtenerDashboardAsync(
                categoriaNormalizada,
                limite: 20,
                cancellationToken);

            return View(new DashboardViewModel
            {
                Dashboard = dashboard,
                Categoria = categoriaNormalizada,
                ApiBaseUrl = _apiSettings.Value.BaseUrl
            });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar el dashboard de monitoreo.");
            ViewData["LoadError"] = "No fue posible conectar con la API. Comprueba que el backend y el worker estén ejecutándose.";
            return View(DashboardViewModel.Vacio(categoriaNormalizada, _apiSettings.Value.BaseUrl));
        }
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    private static string NormalizarCategoria(string? categoria) => categoria?.Trim().ToLowerInvariant() switch
    {
        "pendientes" => "pendientes",
        "enviados" => "enviados",
        "fallidos" => "fallidos",
        "cancelados" => "cancelados",
        _ => "todos"
    };
}
