using IpNoticias.Web.Models;
using IpNoticias.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace IpNoticias.Web.Controllers;

public sealed class InformesController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<InformesController> _logger;

    public InformesController(IApiClient apiClient, ILogger<InformesController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try
        {
            return View(new InformeListadoViewModel
            {
                Informes = await _apiClient.ObtenerInformesAsync(cancellationToken)
            });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar el listado de informes.");
            TempData["ErrorMessage"] = exception is ApiException apiException
                ? apiException.Message
                : "No fue posible conectar con la API para consultar los informes.";
            return View(new InformeListadoViewModel());
        }
    }

    [HttpGet]
    public async Task<IActionResult> Crear(CancellationToken cancellationToken)
    {
        try
        {
            return View("Editar", await CargarOpcionesAsync(new InformeFormViewModel(), cancellationToken));
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudieron cargar las opciones para crear un informe.");
            TempData["ErrorMessage"] = "No fue posible cargar los datos necesarios para crear el informe.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public async Task<IActionResult> Editar(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty) return NotFound();

        try
        {
            var informe = await _apiClient.ObtenerInformeAsync(id, cancellationToken);
            if (informe is null) return NotFound();

            var model = new InformeFormViewModel
            {
                Id = informe.Id,
                EmpresaId = informe.EmpresaId,
                Nombre = informe.Nombre,
                PlantillaId = informe.PlantillaId,
                GrupoId = informe.GrupoId,
                Periodicidad = informe.Periodicidad,
                RequiereRevision = informe.RequiereRevision,
                Activo = informe.Activo,
                Hora = informe.Programacion?.Hora,
                DiaDelMes = informe.Programacion?.DiaDelMes
            };
            return View(await CargarOpcionesAsync(model, cancellationToken));
        }
        catch (ApiException exception) when (exception.StatusCode == StatusCodes.Status404NotFound)
        {
            return NotFound();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar el informe {InformeId}.", id);
            TempData["ErrorMessage"] = "No fue posible cargar el informe.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public async Task<IActionResult> Detalles(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var informe = await _apiClient.ObtenerInformeAsync(id, cancellationToken);
            return informe is null ? NotFound() : View(new InformeDetalleViewModel { Informe = informe });
        }
        catch (ApiException exception) when (exception.StatusCode == StatusCodes.Status404NotFound)
        {
            return NotFound();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo cargar el detalle del informe {InformeId}.", id);
            TempData["ErrorMessage"] = "No fue posible cargar el detalle del informe.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public async Task<IActionResult> ObtenerGrupos(Guid empresaId, CancellationToken cancellationToken)
    {
        if (empresaId == Guid.Empty)
        {
            return BadRequest(new { mensaje = "La empresa es obligatoria." });
        }

        try
        {
            return Json(await _apiClient.ObtenerGruposPorEmpresaAsync(empresaId, cancellationToken));
        }
        catch (ApiException exception)
        {
            return StatusCode(exception.StatusCode, new { mensaje = exception.Message });
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudieron cargar los grupos de la empresa {EmpresaId}.", empresaId);
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { mensaje = "No fue posible consultar los grupos de la empresa." });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(InformeFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View("Editar", await CargarOpcionesAsync(model, cancellationToken));

        try
        {
            if (model.EsNuevo)
            {
                var id = await _apiClient.CrearInformeAsync(ToCrear(model), cancellationToken);
                TempData["SuccessMessage"] = "El informe se creó correctamente.";
                return RedirectToAction(nameof(Detalles), new { id });
            }

            await _apiClient.ActualizarInformeAsync(model.Id!.Value, ToActualizar(model), cancellationToken);
            TempData["SuccessMessage"] = "El informe se actualizó correctamente.";
            return RedirectToAction(nameof(Detalles), new { id = model.Id });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo guardar el informe {InformeId}.", model.Id);
            ModelState.AddModelError(string.Empty, exception is ApiException apiException
                ? apiException.Message
                : "No fue posible conectar con la API para guardar el informe.");
            return View("Editar", await CargarOpcionesAsync(model, cancellationToken));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Programar(Guid id, string? hora, int? diaDelMes, CancellationToken cancellationToken)
    {
        try
        {
            await _apiClient.ProgramarInformeAsync(id, new ProgramarInformeDto(hora, diaDelMes), cancellationToken);
            TempData["SuccessMessage"] = "La programación del informe se actualizó correctamente.";
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo programar el informe {InformeId}.", id);
            TempData["ErrorMessage"] = exception is ApiException apiException ? apiException.Message : "No fue posible programar el informe.";
        }

        return RedirectToAction(nameof(Detalles), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EjecutarAhora(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var ejecucionId = await _apiClient.EjecutarInformeAhoraAsync(id, cancellationToken: cancellationToken);
            TempData["SuccessMessage"] = $"La ejecución se creó y quedó encolada ({ejecucionId}).";
            return RedirectToAction("Detalles", "Ejecuciones", new { id = ejecucionId });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(exception, "No se pudo crear una ejecución manual para el informe {InformeId}.", id);
            TempData["ErrorMessage"] = exception is ApiException apiException ? apiException.Message : "No fue posible crear la ejecución manual.";
            return RedirectToAction(nameof(Detalles), new { id });
        }
    }

    private async Task<InformeFormViewModel> CargarOpcionesAsync(InformeFormViewModel model, CancellationToken cancellationToken)
    {
        model.Empresas = await _apiClient.ObtenerEmpresasAsync(cancellationToken);
        model.Plantillas = await _apiClient.ObtenerPlantillasAsync(cancellationToken);
        model.Grupos = model.EmpresaId == Guid.Empty ? [] : await _apiClient.ObtenerGruposPorEmpresaAsync(model.EmpresaId, cancellationToken);
        return model;
    }

    private static CrearInformeDto ToCrear(InformeFormViewModel model) => new(
        model.EmpresaId, model.Nombre, model.PlantillaId, model.GrupoId, model.Periodicidad,
        model.RequiereRevision, model.Activo, model.Hora, model.DiaDelMes);

    private static ActualizarInformeDto ToActualizar(InformeFormViewModel model) => new(
        model.EmpresaId, model.Nombre, model.PlantillaId, model.GrupoId, model.Periodicidad,
        model.RequiereRevision, model.Activo, model.Hora, model.DiaDelMes);
}