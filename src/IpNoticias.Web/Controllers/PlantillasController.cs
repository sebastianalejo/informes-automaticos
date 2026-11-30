using IpNoticias.Web.Models;
using IpNoticias.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace IpNoticias.Web.Controllers;

public sealed class PlantillasController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<PlantillasController> _logger;

    public PlantillasController(IApiClient apiClient, ILogger<PlantillasController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try
        {
            var plantillas = await _apiClient.ObtenerPlantillasAsync(cancellationToken);
            return View(plantillas.Select(MapResumen).ToList());
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar el listado de plantillas.");
            TempData["ErrorMessage"] = exception is ApiException apiException
                ? apiException.Message
                : "No fue posible conectar con la API para consultar las plantillas.";
            return View(Array.Empty<PlantillaResumen>());
        }
    }

    [HttpGet]
    public IActionResult Crear() => View("Editar", new PlantillaFormModel
    {
        Html = PlantillaEjemplo.Html
    });

    [HttpGet]
    public async Task<IActionResult> Editar(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var plantilla = await _apiClient.ObtenerPlantillaAsync(id, cancellationToken);
            if (plantilla is null)
                return NotFound();

            return View(new PlantillaFormModel
            {
                Id = plantilla.Id,
                Nombre = plantilla.Nombre,
                Descripcion = plantilla.Descripcion,
                Html = plantilla.Html
            });
        }
        catch (ApiException exception) when (exception.StatusCode == StatusCodes.Status404NotFound)
        {
            return NotFound();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar la plantilla {PlantillaId}.", id);
            TempData["ErrorMessage"] = exception is ApiException apiException
                ? apiException.Message
                : "No fue posible conectar con la API para consultar la plantilla.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(PlantillaFormModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View("Editar", model);

        try
        {
            if (model.EsNueva)
            {
                await _apiClient.CrearPlantillaAsync(new CrearPlantillaDto(
                    model.Nombre, model.Descripcion, model.Html), cancellationToken);
            }
            else
            {
                await _apiClient.ActualizarPlantillaAsync(model.Id!.Value, new ActualizarPlantillaDto(
                    model.Nombre, model.Descripcion, model.Html), cancellationToken);
            }

            return RedirectToAction(nameof(Index));
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo guardar la plantilla {PlantillaId}.", model.Id);
            ModelState.AddModelError(string.Empty, exception is ApiException apiException
                ? apiException.Message
                : "No fue posible conectar con la API para guardar la plantilla.");
            return View("Editar", model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _apiClient.EliminarPlantillaAsync(id, cancellationToken);
            TempData["SuccessMessage"] = "La plantilla y su historial de versiones se eliminaron correctamente.";
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo eliminar la plantilla {PlantillaId}.", id);
            TempData["ErrorMessage"] = exception is ApiException apiException
                ? apiException.Message
                : "No fue posible conectar con la API para eliminar la plantilla.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Historial(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var plantilla = await _apiClient.ObtenerPlantillaAsync(id, cancellationToken);
            if (plantilla is null)
                return NotFound();

            var versiones = await _apiClient.ObtenerVersionesPlantillaAsync(id, cancellationToken);
            return View((MapDetalle(plantilla), versiones.Select(MapDetalle).ToList()));
        }
        catch (ApiException exception) when (exception.StatusCode == StatusCodes.Status404NotFound)
        {
            return NotFound();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar el historial de la plantilla {PlantillaId}.", id);
            TempData["ErrorMessage"] = exception is ApiException apiException
                ? apiException.Message
                : "No fue posible conectar con la API para consultar el historial.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public IActionResult Error() => View("Error");

    private static PlantillaResumen MapResumen(PlantillaDto plantilla) => new(
        plantilla.Id,
        plantilla.Nombre,
        plantilla.Descripcion,
        plantilla.Version,
        plantilla.Activa,
        plantilla.CreadoEn,
        plantilla.ActualizadoEn);

    private static PlantillaDetalle MapDetalle(PlantillaDetalleDto plantilla) => new(
        plantilla.Id,
        plantilla.ClavePlantilla,
        plantilla.Nombre,
        plantilla.Descripcion,
        plantilla.Version,
        plantilla.Html,
        plantilla.Activa,
        plantilla.CreadoEn,
        plantilla.ActualizadoEn);
}
