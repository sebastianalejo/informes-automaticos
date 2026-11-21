using IpNoticias.Api.Contracts;
using IpNoticias.Api.Mapeo;
using IpNoticias.Api.Validaciones;
using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Models;
using IpNoticias.Application.Servicios;
using IpNoticias.Domain.Enums;

namespace IpNoticias.Api.Endpoints;

public static class InformesEndpoints
{
    public static IEndpointRouteBuilder MapInformesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/informes").WithTags("Informes");

        group.MapGet("/", async (IInformeRepository repositorio, CancellationToken ct) =>
        {
            var informes = await repositorio.ObtenerResumenesAsync(ct);
            return Results.Ok(informes.Select(i => Mapeador.ToResponse(i)).ToList());
        });

        group.MapGet("/{id:guid}", async (
            Guid id,
            IInformeRepository repositorio,
            IProgramacionRepository programaciones,
            CancellationToken ct) =>
        {
            var resumen = await BuscarAsync(repositorio, id, ct);
            if (resumen is null)
            {
                return Results.NotFound(new { mensaje = $"No existe el informe {id}." });
            }

            var programacion = await programaciones.ObtenerPorInformeAsync(id, ct);
            return Results.Ok(Mapeador.ToResponse(resumen, programacion));
        });

        group.MapPost("/", async (
            CrearInformeRequest request,
            ServicioInformes servicio,
            IInformeRepository repositorio,
            CancellationToken ct) =>
        {
            if (!Validador.TryPeriodicidad(request.Periodicidad, out var periodicidad))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["periodicidad"] = ["Use 'Diario' o 'Mensual'."]
                });
            }

            if (!Validador.EsDiaDelMesValido(periodicidad, request.DiaDelMes))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["diaDelMes"] = ["El día del mes debe estar entre 1 y 31."]
                });
            }

            TimeOnly? hora = null;
            if (!string.IsNullOrWhiteSpace(request.Hora))
            {
                if (!Validador.TryHora(request.Hora, out var horaParseada))
                {
                    return Results.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["hora"] = ["Use el formato HH:mm, por ejemplo 08:00."]
                    });
                }

                hora = horaParseada;
            }

            var id = await servicio.CrearAsync(
                request.EmpresaId,
                request.Nombre ?? string.Empty,
                request.PlantillaId,
                request.GrupoId,
                periodicidad,
                request.RequiereRevision,
                request.Activo,
                hora,
                request.DiaDelMes,
                ct);

            var resumen = await BuscarAsync(repositorio, id, ct);
            return resumen is null
                ? Results.Created($"/api/informes/{id}", new { id })
                : Results.Created($"/api/informes/{id}", Mapeador.ToResponse(resumen));
        });

        group.MapPut("/{id:guid}", async (
            Guid id,
            ActualizarInformeRequest request,
            ServicioInformes servicio,
            IInformeRepository repositorio,
            CancellationToken ct) =>
        {
            if (!Validador.TryPeriodicidad(request.Periodicidad, out var periodicidad))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["periodicidad"] = ["Use 'Diario' o 'Mensual'."]
                });
            }

            if (!Validador.EsDiaDelMesValido(periodicidad, request.DiaDelMes))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["diaDelMes"] = ["El día del mes debe estar entre 1 y 31."]
                });
            }

            TimeOnly? hora = null;
            if (!string.IsNullOrWhiteSpace(request.Hora))
            {
                if (!Validador.TryHora(request.Hora, out var horaParseada))
                {
                    return Results.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["hora"] = ["Use el formato HH:mm, por ejemplo 08:00."]
                    });
                }

                hora = horaParseada;
            }

            await servicio.ActualizarAsync(
                id,
                request.EmpresaId,
                request.Nombre ?? string.Empty,
                request.PlantillaId,
                request.GrupoId,
                periodicidad,
                request.RequiereRevision,
                request.Activo,
                hora,
                request.DiaDelMes,
                ct);

            var resumen = await BuscarAsync(repositorio, id, ct);
            return resumen is null
                ? Results.NoContent()
                : Results.Ok(Mapeador.ToResponse(resumen));
        });

        group.MapPost("/{id:guid}/programacion", async (
            Guid id,
            ProgramarRequest request,
            ServicioInformes servicio,
            IProgramacionRepository programaciones,
            CancellationToken ct) =>
        {
            if (!Validador.TryHora(request.Hora, out var hora))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["hora"] = ["Use el formato HH:mm, por ejemplo 08:00."]
                });
            }

            if (request.DiaDelMes is < 1 or > 31)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["diaDelMes"] = ["El día del mes debe estar entre 1 y 31."]
                });
            }

            await servicio.ProgramarAsync(id, hora, request.DiaDelMes, ct);
            var programacion = await programaciones.ObtenerPorInformeAsync(id, ct);

            return programacion is null
                ? Results.NoContent()
                : Results.Ok(new ProgramacionResponse(
                    programacion.HoraLocal.ToString("HH:mm"),
                    programacion.DiaDelMes,
                    programacion.ProximaEjecucionUtc,
                    programacion.Activa));
        });

        group.MapPost("/{id:guid}/ejecutar", async (
            Guid id,
            EjecutarAhoraRequest? request,
            ServicioEjecuciones servicio,
            CancellationToken ct) =>
        {
            var ejecucionId = await servicio.EjecutarAhoraAsync(
                id,
                request?.Desde,
                request?.Hasta,
                ct);

            return Results.Accepted(
                $"/api/ejecuciones/{ejecucionId}",
                new { id = ejecucionId, mensaje = "Ejecución creada y encolada." });
        });

        return app;
    }

    private static async Task<InformeResumen?> BuscarAsync(
        IInformeRepository repositorio,
        Guid id,
        CancellationToken cancellationToken)
    {
        var informes = await repositorio.ObtenerResumenesAsync(cancellationToken);
        return informes.FirstOrDefault(i => i.Id == id);
    }
}

