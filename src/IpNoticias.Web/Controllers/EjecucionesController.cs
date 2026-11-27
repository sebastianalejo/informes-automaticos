using System.Net;
using System.Text.Json;
using IpNoticias.Web.Models;
using IpNoticias.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace IpNoticias.Web.Controllers;

public sealed class EjecucionesController(
    IApiClient apiClient,
    ILogger<EjecucionesController> logger) : Controller
{
    private const int TamanoPagina = 25;

    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] Guid? informeId, [FromQuery] string? estado, [FromQuery] int pagina = 1,
        CancellationToken cancellationToken = default)
    {
        estado = string.IsNullOrWhiteSpace(estado) ? null : estado.Trim();
        if (!ModelState.IsValid || (estado is not null && !EstadoEjecucionVista.Etiquetas.ContainsKey(estado)))
        {
            return BadRequest("Los filtros del historial no son válidos.");
        }

        pagina = Math.Max(1, pagina);
        var desplazamiento = (pagina - 1L) * TamanoPagina;

        try
        {
            var informesTask = apiClient.ObtenerInformesAsync(cancellationToken);
            var ejecucionesTask = apiClient.ObtenerEjecucionesAsync(
                informeId, estado, TamanoPagina + 1, desplazamiento, cancellationToken);
            await Task.WhenAll(informesTask, ejecucionesTask);

            var informes = await informesTask;
            var ejecuciones = await ejecucionesTask;
            return View(new HistorialEjecucionesViewModel
            {
                InformeId = informeId,
                Estado = estado,
                Pagina = pagina,
                HaySiguiente = ejecuciones.Count > TamanoPagina && pagina < int.MaxValue,
                Informes = informes.Select(informe => new SelectListItem(
                    $"{informe.Nombre} ({informe.Empresa})", informe.Id.ToString())).ToList(),
                Ejecuciones = ejecuciones.Take(TamanoPagina).ToList()
            });
        }
        catch (Exception exception) when (EsErrorDeApi(exception, cancellationToken))
        {
            logger.LogWarning(exception, "No se pudo cargar el historial de ejecuciones.");
            ViewData["LoadError"] = "No se pudo cargar el historial. Intenta recargar la página.";
            return View(new HistorialEjecucionesViewModel { InformeId = informeId, Estado = estado, Pagina = pagina });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var ejecucion = await apiClient.ObtenerEjecucionAsync(id, cancellationToken);
            return ejecucion is null ? NotFound() : View(ejecucion);
        }
        catch (Exception exception) when (EsErrorDeApi(exception, cancellationToken))
        {
            logger.LogWarning(exception, "No se pudo cargar la ejecución {EjecucionId}.", id);
            TempData["ErrorMessage"] = "No se pudo abrir el detalle de la ejecución.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Aprobar([FromRoute] Guid id, CancellationToken cancellationToken) =>
        AplicarAsync(id, apiClient.AprobarEjecucionAsync, "Ejecución aprobada para envío.", cancellationToken);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Cancelar([FromRoute] Guid id, CancellationToken cancellationToken) =>
        AplicarAsync(id, apiClient.CancelarEjecucionAsync, "Ejecución cancelada.", cancellationToken);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reintentar([FromRoute] Guid id, CancellationToken cancellationToken) =>
        AplicarAsync(id, apiClient.ReintentarEjecucionAsync, "La ejecución volvió a la cola.", cancellationToken);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Regenerar([FromRoute] Guid id, CancellationToken cancellationToken) =>
        AplicarAsync(id, apiClient.RegenerarEjecucionAsync, "La ejecución volvió a la cola para generar sus archivos.", cancellationToken);

    [HttpGet]
    public Task<IActionResult> Pdf([FromRoute] Guid id, CancellationToken cancellationToken) =>
        EntregarArchivoAsync(id, "pdf", "application/pdf", "pdf", cancellationToken);

    [HttpGet]
    public Task<IActionResult> Excel([FromRoute] Guid id, CancellationToken cancellationToken) =>
        EntregarArchivoAsync(id, "excel", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "xlsx", cancellationToken);

    [HttpGet]
    public Task<IActionResult> Html([FromRoute] Guid id, CancellationToken cancellationToken) =>
        EntregarArchivoAsync(id, "html", "text/html; charset=utf-8", "html", cancellationToken);

    private async Task<IActionResult> EntregarArchivoAsync(
        Guid id, string formato, string tipoContenido, string extension, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "no-store";

        try
        {
            var archivo = await apiClient.ObtenerArchivoAsync(id, formato, cancellationToken);
            Response.Headers["X-Content-Type-Options"] = "nosniff";

            if (formato == "html")
            {
                Response.Headers.ContentDisposition = "inline";
                Response.Headers.ContentSecurityPolicy =
                    "sandbox; default-src 'none'; style-src 'unsafe-inline'; img-src data:; frame-ancestors 'none'";
                Response.Headers["Referrer-Policy"] = "no-referrer";
                return File(archivo.Contenido, tipoContenido);
            }

            var nombre = string.IsNullOrWhiteSpace(archivo.NombreDescarga) ? $"informe_{id:N}.{extension}" : archivo.NombreDescarga;
            return File(archivo.Contenido, tipoContenido, nombre);
        }
        catch (ApiException exception) when (exception.StatusCode == (int)HttpStatusCode.NotFound)
        {
            return NotFound(exception.Message);
        }
        catch (Exception exception) when (EsErrorDeApi(exception, cancellationToken))
        {
            logger.LogWarning(exception, "No se pudo abrir el archivo {Formato} de la ejecución {EjecucionId}.", formato, id);
            return StatusCode(StatusCodes.Status502BadGateway, "No se pudo obtener el archivo. Intenta abrirlo de nuevo.");
        }
    }

    private async Task<IActionResult> AplicarAsync(
        Guid id,
        Func<Guid, CancellationToken, Task> operacion,
        string confirmacion,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            await operacion(id, cancellationToken);
            TempData["SuccessMessage"] = confirmacion;
        }
        catch (ApiException exception) when (exception.StatusCode == (int)HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (Exception exception) when (EsErrorDeApi(exception, cancellationToken))
        {
            logger.LogWarning(exception, "No se pudo completar la acción sobre la ejecución {EjecucionId}.", id);
            TempData["ErrorMessage"] = exception is ApiException { StatusCode: < 500 } error
                ? error.Message
                : "No se pudo confirmar el cambio. Revisa el estado de la ejecución.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private static bool EsErrorDeApi(Exception exception, CancellationToken cancellationToken) =>
        exception is ApiException or HttpRequestException or JsonException
        || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);
}
