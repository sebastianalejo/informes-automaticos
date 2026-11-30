using Microsoft.AspNetCore.Mvc;
using IpNoticias.Web.Models;
using IpNoticias.Web.Services;

namespace IpNoticias.Web.Controllers;

public sealed class DestinatariosController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<DestinatariosController> _logger;

    public DestinatariosController(IApiClient apiClient, ILogger<DestinatariosController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Create(Guid grupoId, CancellationToken cancellationToken)
    {
        if (grupoId == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var grupo = await _apiClient.ObtenerGrupoAsync(grupoId, cancellationToken);
            return grupo is null ? NotFound() : View(new DestinatarioFormViewModel { GrupoId = grupoId });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo validar el grupo {GrupoId}.", grupoId);
            TempData["ErrorMessage"] = "No fue posible conectar con la API.";
            return RedirectToAction("Index", "Empresas");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DestinatarioFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var destinatario = await _apiClient.CrearDestinatarioAsync(model.GrupoId, new CrearDestinatarioDto(model.Nombre, model.Email), cancellationToken);
            TempData["SuccessMessage"] = $"El destinatario «{destinatario.Nombre}» se registró correctamente.";
            return RedirectToAction("Details", "Grupos", new { id = model.GrupoId });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo crear el destinatario para el grupo {GrupoId}.", model.GrupoId);
            ModelState.AddModelError(string.Empty, exception is ApiException apiException ? apiException.Message : "No fue posible guardar el destinatario.");
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Delete(Guid id, Guid grupoId, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty || grupoId == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var destinatarios = await _apiClient.ObtenerDestinatariosAsync(grupoId, cancellationToken);
            var destinatario = destinatarios.FirstOrDefault(item => item.Id == id);
            var grupo = await _apiClient.ObtenerGrupoAsync(grupoId, cancellationToken);
            return destinatario is null || grupo is null
                ? NotFound()
                : View(new DestinatarioDeleteViewModel { Destinatario = destinatario, Grupo = grupo });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar el destinatario {DestinatarioId}.", id);
            TempData["ErrorMessage"] = "No fue posible cargar el destinatario.";
            return RedirectToAction("Details", "Grupos", new { id = grupoId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id, Guid grupoId, CancellationToken cancellationToken)
    {
        try
        {
            await _apiClient.EliminarDestinatarioAsync(id, cancellationToken);
            TempData["SuccessMessage"] = "El destinatario se eliminó correctamente.";
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo eliminar el destinatario {DestinatarioId}.", id);
            TempData["ErrorMessage"] = exception is ApiException apiException ? apiException.Message : "No fue posible eliminar el destinatario.";
        }

        return RedirectToAction("Details", "Grupos", new { id = grupoId });
    }
}
