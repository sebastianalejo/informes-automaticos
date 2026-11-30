using IpNoticias.Api.Contracts;
using IpNoticias.Application.Abstractions;

namespace IpNoticias.Api.Endpoints;

public static class DashboardEndpoints
{
    public static IEndpointRouteBuilder MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/dashboard", async (IDashboardRepository repositorio, CancellationToken ct) =>
        {
            var resumen = await repositorio.ObtenerResumenAsync(cancellationToken: ct);
            return Results.Ok(new DashboardResponse(
                resumen.TotalInformes,
                resumen.InformesActivos,
                resumen.EjecucionesPendientes,
                resumen.EjecucionesEnviadas,
                resumen.EjecucionesConErrores,
                resumen.ActividadReciente.Select(actividad => new ActividadEjecucionResponse(
                    actividad.Id,
                    actividad.Informe,
                    actividad.Empresa,
                    actividad.Grupo,
                    actividad.Estado.ToString(),
                    actividad.FechaActividad)).ToList()));
        }).WithTags("Dashboard");

        return app;
    }
}
