using System.Net;
using IpNoticias.Web.Models;
using IpNoticias.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace IpNoticias.Web.Controllers;

public sealed class InformesController(
    IApiClient apiClient,
    ILogger<InformesController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try
        {
            return View(await apiClient.ObtenerInformesAsync(cancellationToken));
        }
        catch (Exception exception) when (EsErrorDeApi(exception, cancellationToken))
        {
            logger.LogWarning(exception, "No se pudo cargar el listado de informes.");
            ViewData["LoadError"] = "No se pudieron cargar los informes. Intenta recargar la página.";
            return View(Array.Empty<InformeDto>());
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var informe = await apiClient.ObtenerInformeAsync(id, cancellationToken);
            return informe is null ? NotFound() : View(informe);
        }
        catch (Exception exception) when (EsErrorDeApi(exception, cancellationToken))
        {
            logger.LogWarning(exception, "No se pudo cargar el informe {InformeId}.", id);
            TempData["ErrorMessage"] = "No se pudo cargar el informe. Intenta abrirlo de nuevo.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new InformeFormViewModel();
        await CargarOpcionesAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Create(InformeFormViewModel model, CancellationToken cancellationToken) =>
        GuardarAsync(model, id: null, cancellationToken);

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        InformeDto? informe;
        try
        {
            informe = await apiClient.ObtenerInformeAsync(id, cancellationToken);
        }
        catch (Exception exception) when (EsErrorDeApi(exception, cancellationToken))
        {
            logger.LogWarning(exception, "No se pudo cargar el informe {InformeId} para editarlo.", id);
            TempData["ErrorMessage"] = "No se pudo abrir el informe para editarlo.";
            return RedirectToAction(nameof(Index));
        }

        if (informe is null)
        {
            return NotFound();
        }

        var model = new InformeFormViewModel
        {
            Nombre = informe.Nombre,
            EmpresaId = informe.EmpresaId,
            GrupoId = informe.GrupoId,
            PlantillaId = informe.PlantillaId,
            Periodicidad = informe.Periodicidad,
            RequiereRevision = informe.RequiereRevision,
            Activo = informe.Activo
        };
        await CargarOpcionesAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] Guid id, InformeFormViewModel model, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return NotFound();
        }

        return await GuardarAsync(model, id, cancellationToken);
    }

    [HttpGet]
    public Task<IActionResult> Programar([FromRoute] Guid id, CancellationToken cancellationToken) =>
        GestionarProgramacionAsync(id, formulario: null, cancellationToken);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Programar(
        [FromRoute] Guid id,
        ProgramacionInformeViewModel formulario,
        CancellationToken cancellationToken) =>
        GestionarProgramacionAsync(id, formulario, cancellationToken);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ejecutar([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var ejecucion = await apiClient.EjecutarInformeAsync(id, cancellationToken);
            TempData["SuccessMessage"] = "Solicitud de ejecución recibida.";
            return RedirectToAction(nameof(EjecucionesController.Details), "Ejecuciones", new { id = ejecucion.Id });
        }
        catch (ApiException exception) when (exception.StatusCode == (int)HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (Exception exception) when (EsErrorDeApi(exception, cancellationToken))
        {
            logger.LogWarning(exception, "No se pudo confirmar la ejecución del informe {InformeId}.", id);
            TempData["ErrorMessage"] = exception is ApiException { StatusCode: < 500 } error
                ? error.Message
                : "No se pudo confirmar la ejecución. Revisa el historial de ejecuciones del informe.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Grupos(Guid empresaId, CancellationToken cancellationToken)
    {
        if (empresaId == Guid.Empty)
        {
            return BadRequest();
        }

        try
        {
            var grupos = await apiClient.ObtenerGruposPorEmpresaAsync(empresaId, cancellationToken);
            return Json(grupos.Select(grupo => new { grupo.Id, grupo.Nombre }));
        }
        catch (Exception exception) when (EsErrorDeApi(exception, cancellationToken))
        {
            logger.LogWarning(exception, "No se pudieron cargar los grupos de la empresa {EmpresaId}.", empresaId);
            return StatusCode(StatusCodes.Status502BadGateway);
        }
    }

    private async Task<IActionResult> GestionarProgramacionAsync(
        Guid id,
        ProgramacionInformeViewModel? formulario,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return NotFound();
        }

        InformeDto? informe;
        try
        {
            informe = await apiClient.ObtenerInformeAsync(id, cancellationToken);
        }
        catch (Exception exception) when (EsErrorDeApi(exception, cancellationToken))
        {
            logger.LogWarning(exception, "No se pudo cargar la programación del informe {InformeId}.", id);
            TempData["ErrorMessage"] = "No se pudo abrir la programación del informe.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (informe is null)
        {
            return NotFound();
        }

        if (formulario is null)
        {
            formulario = new ProgramacionInformeViewModel
            {
                Hora = informe.Programacion?.Hora,
                DiaDelMes = informe.Programacion?.DiaDelMes
            };
        }
        else if (ModelState.IsValid)
        {
            try
            {
                var diaDelMes = informe.Periodicidad == "Mensual" ? formulario.DiaDelMes : null;
                await apiClient.ProgramarInformeAsync(id, new ProgramarInformeDto(formulario.Hora!, diaDelMes), cancellationToken);
                TempData["SuccessMessage"] = "Se guardó la programación del informe.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (ApiException exception) when (exception.StatusCode == (int)HttpStatusCode.NotFound)
            {
                return NotFound();
            }
            catch (Exception exception) when (EsErrorDeApi(exception, cancellationToken))
            {
                logger.LogWarning(exception, "No se pudo guardar la programación del informe {InformeId}.", id);
                ModelState.AddModelError(string.Empty, exception is ApiException { StatusCode: < 500 } error
                    ? error.Message
                    : "No se pudo confirmar el guardado. Consulta el detalle del informe antes de intentarlo de nuevo.");
            }
        }

        formulario.Informe = informe;
        return View(nameof(Programar), formulario);
    }

    private async Task<IActionResult> GuardarAsync(
        InformeFormViewModel model,
        Guid? id,
        CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var request = new GuardarInformeDto(
                model.EmpresaId!.Value,
                model.Nombre.Trim(),
                model.PlantillaId!.Value,
                model.GrupoId!.Value,
                model.Periodicidad,
                model.RequiereRevision,
                model.Activo);

            try
            {
                if (id is { } informeId)
                {
                    await apiClient.ActualizarInformeAsync(informeId, request, cancellationToken);
                    TempData["SuccessMessage"] = "Se guardaron los cambios del informe.";
                }
                else
                {
                    var informe = await apiClient.CrearInformeAsync(request, cancellationToken);
                    id = informe.Id;
                    TempData["SuccessMessage"] = "Se creó el informe.";
                }

                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception exception) when (EsErrorDeApi(exception, cancellationToken))
            {
                logger.LogWarning(exception, "No se pudo guardar el informe {InformeId}.", id);
                ModelState.AddModelError(string.Empty, exception is ApiException { StatusCode: < 500 } error
                    ? error.Message
                    : "No se pudo guardar el informe. Consulta el listado antes de volver a intentarlo.");
            }
        }

        await CargarOpcionesAsync(model, cancellationToken);
        return View(model);
    }

    private async Task CargarOpcionesAsync(InformeFormViewModel model, CancellationToken cancellationToken)
    {
        try
        {
            var empresasTask = apiClient.ObtenerEmpresasAsync(cancellationToken);
            var plantillasTask = apiClient.ObtenerPlantillasAsync(cancellationToken);
            await Task.WhenAll(empresasTask, plantillasTask);

            var empresas = await empresasTask;
            model.Empresas = empresas
                .Select(empresa => new SelectListItem(empresa.Nombre, empresa.Id.ToString()))
                .ToList();
            model.Plantillas = (await plantillasTask)
                .Select(plantilla => new SelectListItem(
                    $"{plantilla.Nombre} (v{plantilla.Version})", plantilla.Id.ToString()))
                .ToList();

            if (model.EmpresaId is { } empresaId && empresas.Any(empresa => empresa.Id == empresaId))
            {
                var grupos = await apiClient.ObtenerGruposPorEmpresaAsync(empresaId, cancellationToken);
                model.Grupos = grupos
                    .Select(grupo => new SelectListItem(grupo.Nombre, grupo.Id.ToString()))
                    .ToList();
            }
        }
        catch (Exception exception) when (EsErrorDeApi(exception, cancellationToken))
        {
            logger.LogWarning(exception, "No se pudieron cargar las opciones del formulario de informes.");
            ViewData["LoadError"] = "No se pudieron cargar las opciones del informe. Intenta recargar la página.";
        }
    }

    private static bool EsErrorDeApi(Exception exception, CancellationToken cancellationToken) =>
        exception is ApiException or HttpRequestException or System.Text.Json.JsonException
        || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);
}
