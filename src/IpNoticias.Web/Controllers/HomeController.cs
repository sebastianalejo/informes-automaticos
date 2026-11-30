using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using IpNoticias.Web.Models;
using IpNoticias.Web.Services;

namespace IpNoticias.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IApiClient _apiClient;

    public HomeController(ILogger<HomeController> logger, IApiClient apiClient)
    {
        _logger = logger;
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try
        {
            return View(new DashboardViewModel
            {
                Datos = await _apiClient.ObtenerDashboardAsync(cancellationToken),
                ActualizadoEn = DateTime.Now
            });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar el Dashboard.");
            TempData["ErrorMessage"] = exception is ApiException apiException
                ? apiException.Message
                : "No fue posible conectar con la API para consultar el Dashboard.";
            return View(new DashboardViewModel());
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
}
