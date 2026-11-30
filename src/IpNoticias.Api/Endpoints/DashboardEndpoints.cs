using IpNoticias.Api.Mapeo;
using IpNoticias.Application.Models;
using IpNoticias.Application.Servicios;

namespace IpNoticias.Api.Endpoints;

public static class DashboardEndpoints
{
    public static IEndpointRouteBuilder MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/dashboard", async (
            string? categoria,
            int? limite,
            ServicioDashboard servicio,
            CancellationToken ct) =>
        {
            if (!TryParseCategoria(categoria, out var categoriaEjecucion))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["categoria"] = ["Categoría inválida. Use todos, pendientes, enviados, fallidos o cancelados."]
                });
            }

            var resumen = await servicio.ObtenerAsync(categoriaEjecucion, limite ?? 20, ct);
            return Results.Ok(Mapeador.ToResponse(resumen));
        }).WithTags("Dashboard");

        app.MapGet("/api/monitoreo/servicios", async (
            ServicioMonitoreo monitoreo,
            CancellationToken ct) =>
        {
            var estado = await monitoreo.ObtenerEstadoAsync(ct);
            return Results.Ok(Mapeador.ToResponse(estado));
        }).WithTags("Monitoreo");

        return app;
    }

    private static bool TryParseCategoria(string? valor, out CategoriaEjecucion categoria)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            categoria = CategoriaEjecucion.Todos;
            return true;
        }

        return Enum.TryParse(valor, ignoreCase: true, out categoria) && Enum.IsDefined(categoria);
    }
}
