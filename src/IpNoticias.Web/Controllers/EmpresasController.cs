using Microsoft.AspNetCore.Mvc;
using IpNoticias.Web.Models;
using IpNoticias.Web.Services;

namespace IpNoticias.Web.Controllers;

public sealed class EmpresasController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<EmpresasController> _logger;

    public EmpresasController(IApiClient apiClient, ILogger<EmpresasController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try
        {
            return View(new EmpresaListadoViewModel
            {
                Empresas = await _apiClient.ObtenerEmpresasAsync(cancellationToken)
            });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar el listado de empresas.");
            ViewData["LoadError"] = "No fue posible conectar con la API. Comprueba que el backend esté ejecutándose.";
            return View(new EmpresaListadoViewModel());
        }
    }

    [HttpGet]
    public IActionResult Create() => View(new EmpresaFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EmpresaFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var empresa = await _apiClient.CrearEmpresaAsync(new CrearEmpresaDto(model.Nombre), cancellationToken);
            TempData["SuccessMessage"] = $"La empresa «{empresa.Nombre}» se registró correctamente.";
            return RedirectToAction(nameof(Details), new { id = empresa.Id });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo crear la empresa.");
            ModelState.AddModelError(string.Empty, exception is ApiException apiException ? apiException.Message : "No fue posible guardar la empresa.");
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var empresa = await _apiClient.ObtenerEmpresaAsync(id, cancellationToken);
            if (empresa is null)
            {
                return NotFound();
            }

            return View(new EmpresaDetalleViewModel
            {
                Empresa = empresa,
                Grupos = await _apiClient.ObtenerGruposPorEmpresaAsync(id, cancellationToken)
            });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar la empresa {EmpresaId}.", id);
            TempData["ErrorMessage"] = "No fue posible cargar el detalle de la empresa.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var empresa = await _apiClient.ObtenerEmpresaAsync(id, cancellationToken);
            if (empresa is null)
            {
                return NotFound();
            }

            var grupos = await _apiClient.ObtenerGruposPorEmpresaAsync(id, cancellationToken);
            return View(new EmpresaDeleteViewModel
            {
                Empresa = empresa,
                GruposCount = grupos.Count
            });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar la confirmación de eliminación para la empresa {EmpresaId}.", id);
            TempData["ErrorMessage"] = "No fue posible cargar la empresa para eliminarla.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _apiClient.EliminarEmpresaAsync(id, cancellationToken);
            TempData["SuccessMessage"] = "La empresa se eliminó correctamente.";
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo eliminar la empresa {EmpresaId}.", id);
            TempData["ErrorMessage"] = exception is ApiException apiException
                ? apiException.Message
                : "No fue posible eliminar la empresa.";
        }

        return RedirectToAction(nameof(Index));
    }
}
