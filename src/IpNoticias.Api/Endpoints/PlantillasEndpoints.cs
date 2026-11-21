using IpNoticias.Api.Contracts;
using IpNoticias.Api.Mapeo;
using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Servicios;

namespace IpNoticias.Api.Endpoints;

public static class PlantillasEndpoints
{
    public static IEndpointRouteBuilder MapPlantillasEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/plantillas").WithTags("Plantillas");

        group.MapGet("/", async (IPlantillaRepository repositorio, CancellationToken ct) =>
        {
            var plantillas = await repositorio.ObtenerTodasAsync(ct);
            return Results.Ok(plantillas.Select(Mapeador.ToResumen).ToList());
        });

        group.MapGet("/{id:guid}", async (Guid id, IPlantillaRepository repositorio, CancellationToken ct) =>
        {
            var plantilla = await repositorio.ObtenerPorIdAsync(id, ct);
            return plantilla is null
                ? Results.NotFound(new { mensaje = $"No existe la plantilla {id}." })
                : Results.Ok(Mapeador.ToDetalle(plantilla));
        });

        group.MapPost("/{id:guid}/versiones", async (
            Guid id,
            NuevaVersionPlantillaRequest request,
            ServicioInformes servicio,
            IPlantillaRepository repositorio,
            CancellationToken ct) =>
        {
            var basePlantilla = await repositorio.ObtenerPorIdAsync(id, ct);
            if (basePlantilla is null)
            {
                return Results.NotFound(new { mensaje = $"No existe la plantilla {id}." });
            }

            if (string.IsNullOrWhiteSpace(request.Html))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["html"] = ["El HTML de la plantilla es obligatorio."]
                });
            }

            var nuevaId = await servicio.CrearVersionPlantillaAsync(
                id,
                request.Nombre,
                request.Html,
                request.ActualizarInformes,
                ct);

            var nueva = await repositorio.ObtenerPorIdAsync(nuevaId, ct);
            return nueva is null
                ? Results.Problem("No se pudo recuperar la nueva versión de la plantilla.", statusCode: 500)
                : Results.Created($"/api/plantillas/{nuevaId}", Mapeador.ToDetalle(nueva));
        });

        return app;
    }
}

