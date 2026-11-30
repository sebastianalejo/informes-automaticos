using IpNoticias.Web.Models;
using IpNoticias.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace IpNoticias.Web.Controllers;

public sealed class EjecucionesController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<EjecucionesController> _logger;

    public EjecucionesController(IApiClient apiClient, ILogger<EjecucionesController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? estado, Guid? informeId, CancellationToken cancellationToken)
    {
        try
        {
            return View(new EjecucionListadoViewModel
            {
                Ejecuciones = await _apiClient.ObtenerEjecucionesAsync(estado, informeId, limite: 100, cancellationToken: cancellationToken),
                Estado = estado,
                InformeId = informeId
            });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar el historial de ejecuciones.");
            TempData["ErrorMessage"] = exception is ApiException apiException ? apiException.Message : "No fue posible conectar con la API para consultar las ejecuciones.";
            return View(new EjecucionListadoViewModel { Estado = estado, InformeId = informeId });
        }
    }

    [HttpGet]
    public Task<IActionResult> DescargarPdf(Guid id, CancellationToken cancellationToken) =>
        DescargarArchivoAsync(id, _apiClient.DescargarEjecucionPdfAsync, "PDF", cancellationToken);

    [HttpGet]
    public Task<IActionResult> DescargarExcel(Guid id, CancellationToken cancellationToken) =>
        DescargarArchivoAsync(id, _apiClient.DescargarEjecucionExcelAsync, "Excel", cancellationToken);

    [HttpGet]
    public Task<IActionResult> DescargarHtml(Guid id, CancellationToken cancellationToken) =>
        DescargarArchivoAsync(id, _apiClient.DescargarEjecucionHtmlAsync, "HTML", cancellationToken);

    [HttpGet]
    public async Task<IActionResult> Detalles(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var detalle = await _apiClient.ObtenerEjecucionAsync(id, cancellationToken);
            return detalle is null ? NotFound() : View(new EjecucionDetalleViewModel { Detalle = detalle });
        }
        catch (ApiException exception) when (exception.StatusCode == StatusCodes.Status404NotFound)
        {
            return NotFound();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar la ejecución {EjecucionId}.", id);
            TempData["ErrorMessage"] = "No fue posible cargar el detalle de la ejecución.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Aprobar(Guid id, CancellationToken cancellationToken) => EjecutarAccionAsync(id, _apiClient.AprobarEjecucionAsync, "aprobar", cancellationToken);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reintentar(Guid id, CancellationToken cancellationToken) => EjecutarAccionAsync(id, _apiClient.ReintentarEjecucionAsync, "reintentar", cancellationToken);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Regenerar(Guid id, CancellationToken cancellationToken) => EjecutarAccionAsync(id, _apiClient.RegenerarEjecucionAsync, "regenerar", cancellationToken);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Cancelar(Guid id, CancellationToken cancellationToken) => EjecutarAccionAsync(id, _apiClient.CancelarEjecucionAsync, "cancelar", cancellationToken);

    private async Task<IActionResult> EjecutarAccionAsync(Guid id, Func<Guid, CancellationToken, Task> accion, string nombre, CancellationToken cancellationToken)
    {
        try
        {
            await accion(id, cancellationToken);
            TempData["SuccessMessage"] = $"La ejecución se pudo {nombre} correctamente.";
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo {Accion} la ejecución {EjecucionId}.", nombre, id);
            TempData["ErrorMessage"] = exception is ApiException apiException ? apiException.Message : $"No fue posible {nombre} la ejecución.";
        }

        return RedirectToAction(nameof(Detalles), new { id });
    }

    private async Task<IActionResult> DescargarArchivoAsync(
        Guid id,
        Func<Guid, CancellationToken, Task<ApiFileDownload>> descarga,
        string formato,
        CancellationToken cancellationToken)
    {
        try
        {
            var archivo = await descarga(id, cancellationToken);
            return File(archivo.Content, archivo.ContentType, archivo.FileName);
        }
        catch (ApiException exception) when (exception.StatusCode == StatusCodes.Status404NotFound)
        {
            TempData["ErrorMessage"] = $"No se encontró el archivo {formato} solicitado.";
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo descargar el archivo {Formato} de la ejecución {EjecucionId}.", formato, id);
            TempData["ErrorMessage"] = $"No fue posible descargar el archivo {formato}.";
        }

        return RedirectToAction(nameof(Detalles), new { id });
    }
}