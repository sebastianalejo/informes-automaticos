using System.Net.Http.Json;
using IpNoticias.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace IpNoticias.Web.Controllers;

public sealed class PlantillasController : Controller
{
    private readonly IHttpClientFactory _httpClientFactory;

    public PlantillasController(IHttpClientFactory httpClientFactory) => _httpClientFactory = httpClientFactory;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("Api");
        var plantillas = await client.GetFromJsonAsync<List<PlantillaResumen>>("/api/plantillas/", cancellationToken) ?? [];
        return View(plantillas);
    }

    [HttpGet]
    public IActionResult Crear() => View("Editar", new PlantillaFormModel
    {
        Html = PlantillaEjemplo.Html
    });

    [HttpGet]
    public async Task<IActionResult> Editar(Guid id, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("Api");
        var plantilla = await client.GetFromJsonAsync<PlantillaDetalle>($"/api/plantillas/{id}", cancellationToken);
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(PlantillaFormModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View("Editar", model);

        var client = _httpClientFactory.CreateClient("Api");
        HttpResponseMessage response;
        if (model.EsNueva)
        {
            response = await client.PostAsJsonAsync("/api/plantillas/", new
            {
                nombre = model.Nombre,
                descripcion = model.Descripcion,
                html = model.Html
            }, cancellationToken);
        }
        else
        {
            response = await client.PutAsJsonAsync($"/api/plantillas/{model.Id}", new
            {
                nombre = model.Nombre,
                descripcion = model.Descripcion,
                html = model.Html
            }, cancellationToken);
        }

        if (!response.IsSuccessStatusCode)
        {
            ModelState.AddModelError(string.Empty, "No se pudo guardar la plantilla.");
            return View("Editar", model);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("Api");
            using var response = await client.DeleteAsync($"/api/plantillas/{id}", cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                TempData["Exito"] = "La plantilla y su historial de versiones se eliminaron correctamente.";
            }
            else
            {
                var problema = await response.Content.ReadFromJsonAsync<ProblemaApi>(cancellationToken: cancellationToken);
                TempData["Error"] = problema?.Detail
                    ?? "No se pudo eliminar la plantilla. Comprueba sus dependencias e inténtalo de nuevo.";
            }
        }
        catch (HttpRequestException)
        {
            TempData["Error"] = "No se pudo conectar con la API para eliminar la plantilla.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Historial(Guid id, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("Api");
        var plantilla = await client.GetFromJsonAsync<PlantillaDetalle>($"/api/plantillas/{id}", cancellationToken);
        if (plantilla is null)
            return NotFound();

        var versiones = await client.GetFromJsonAsync<List<PlantillaDetalle>>(
            $"/api/plantillas/{id}/versiones", cancellationToken) ?? [];
        return View((plantilla, versiones));
    }

    [HttpGet]
    public IActionResult Error() => View("Error");

    private sealed record ProblemaApi(string? Detail);
}
