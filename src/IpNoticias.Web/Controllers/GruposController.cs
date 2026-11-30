using Microsoft.AspNetCore.Mvc;
using IpNoticias.Web.Models;
using IpNoticias.Web.Services;

namespace IpNoticias.Web.Controllers;

public sealed class GruposController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<GruposController> _logger;

    public GruposController(IApiClient apiClient, ILogger<GruposController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Create(Guid empresaId)
    {
        if (empresaId == Guid.Empty)
        {
            return NotFound();
        }

        return View(new GrupoFormViewModel { EmpresaId = empresaId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(GrupoFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var grupo = await _apiClient.CrearGrupoAsync(model.EmpresaId, new CrearGrupoDto(model.Nombre), cancellationToken);
            TempData["SuccessMessage"] = $"El grupo «{grupo.Nombre}» se registró correctamente.";
            return RedirectToAction("Details", "Empresas", new { id = model.EmpresaId });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo crear el grupo para la empresa {EmpresaId}.", model.EmpresaId);
            ModelState.AddModelError(string.Empty, exception is ApiException apiException ? apiException.Message : "No fue posible guardar el grupo.");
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
            var grupo = await _apiClient.ObtenerGrupoAsync(id, cancellationToken);
            if (grupo is null)
            {
                return NotFound();
            }

            var empresa = await _apiClient.ObtenerEmpresaAsync(grupo.EmpresaId, cancellationToken);
            var destinatarios = await _apiClient.ObtenerDestinatariosAsync(id, cancellationToken);
            return View(new GrupoDetalleViewModel { Grupo = grupo, Empresa = empresa, Destinatarios = destinatarios });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar el grupo {GrupoId}.", id);
            TempData["ErrorMessage"] = "No fue posible cargar el detalle del grupo.";
            return RedirectToAction("Index", "Empresas");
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
            var grupo = await _apiClient.ObtenerGrupoAsync(id, cancellationToken);
            if (grupo is null)
            {
                return NotFound();
            }

            var empresa = await _apiClient.ObtenerEmpresaAsync(grupo.EmpresaId, cancellationToken);
            if (empresa is null)
            {
                return NotFound();
            }

            var destinatarios = await _apiClient.ObtenerDestinatariosAsync(id, cancellationToken);
            return View(new GrupoDeleteViewModel
            {
                Grupo = grupo,
                Empresa = empresa,
                DestinatariosCount = destinatarios.Count
            });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar la confirmación de eliminación para el grupo {GrupoId}.", id);
            TempData["ErrorMessage"] = "No fue posible cargar el grupo para eliminarlo.";
            return RedirectToAction("Index", "Empresas");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id, Guid empresaId, CancellationToken cancellationToken)
    {
        try
        {
            await _apiClient.EliminarGrupoAsync(id, cancellationToken);
            TempData["SuccessMessage"] = "El grupo se eliminó correctamente.";
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo eliminar el grupo {GrupoId}.", id);
            TempData["ErrorMessage"] = exception is ApiException apiException
                ? apiException.Message
                : "No fue posible eliminar el grupo.";
        }

        return RedirectToAction("Details", "Empresas", new { id = empresaId });
    }
}
