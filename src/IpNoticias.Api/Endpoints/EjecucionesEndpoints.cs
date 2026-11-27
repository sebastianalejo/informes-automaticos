using IpNoticias.Api.Contracts;
using IpNoticias.Api.Mapeo;
using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Servicios;
using IpNoticias.Domain.Enums;

namespace IpNoticias.Api.Endpoints;

public static class EjecucionesEndpoints
{
    public static IEndpointRouteBuilder MapEjecucionesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/ejecuciones").WithTags("Ejecuciones");

        group.MapGet("/", async (
            string? estado,
            Guid? informeId,
            Guid? empresaId,
            int? limite,
            long? desplazamiento,
            IEjecucionRepository repositorio,
            CancellationToken ct) =>
        {
            EstadoEjecucion? filtro = null;
            if (!string.IsNullOrWhiteSpace(estado))
            {
                if (!Enum.TryParse<EstadoEjecucion>(estado, ignoreCase: true, out var parseado) ||
                    !Enum.IsDefined(parseado))
                {
                    return Results.ValidationProblem(new Dictionary<string, string[]>
                    {
                    ["estado"] = ["Estado inválido. Use Programado, EnCola, GenerandoPdf, PendienteRevision, PendienteEnvio, Enviando, Enviado, Error o Cancelado."]
                    });
                }

                filtro = parseado;
            }

            var ejecuciones = await repositorio.ObtenerResumenesAsync(
                filtro,
                informeId,
                empresaId,
                limite ?? 50,
                ct,
                desplazamiento ?? 0);

            return Results.Ok(ejecuciones.Select(Mapeador.ToResponse).ToList());
        });

        group.MapGet("/{id:guid}", async (
            Guid id,
            IEjecucionRepository ejecuciones,
            IInformeRepository informes,
            IEmpresaRepository empresas,
            IFileStorage archivos,
            CancellationToken ct) =>
        {
            var ejecucion = await ejecuciones.ObtenerPorIdAsync(id, ct);
            if (ejecucion is null)
            {
                return Results.NotFound(new { mensaje = $"No existe la ejecución {id}." });
            }

            var informe = await informes.ObtenerPorIdAsync(ejecucion.InformeId, ct);
            var empresa = informe is null
                ? null
                : await empresas.ObtenerPorIdAsync(informe.EmpresaId, ct);

            if (informe is null || empresa is null)
            {
                return Results.Problem("La ejecución referencia un informe o empresa inexistente.", statusCode: 500);
            }

            var destinatarios = await ejecuciones.ObtenerDestinatariosAsync(id, ct);
            return Results.Ok(new EjecucionDetalleResponse(
                Mapeador.ToResponse(ejecucion, informe, empresa),
                destinatarios.Select(Mapeador.ToResponse).ToList(),
                new ArchivosEjecucionResponse(
                    ExisteArchivo(archivos, ejecucion.PdfPath),
                    ExisteArchivo(archivos, ejecucion.ExcelPath),
                    ExisteArchivo(archivos, ejecucion.HtmlPath))));
        });

        group.MapPost("/{id:guid}/aprobar", async (
            Guid id,
            ServicioEjecuciones servicio,
            CancellationToken ct) =>
        {
            await servicio.AprobarAsync(id, ct);
            return Results.Accepted($"/api/ejecuciones/{id}", new { id, mensaje = "Ejecución aprobada y encolada para envío." });
        });

        group.MapPost("/{id:guid}/reintentar", async (
            Guid id,
            ServicioEjecuciones servicio,
            CancellationToken ct) =>
        {
            await servicio.ReintentarAsync(id, ct);
            return Results.Accepted($"/api/ejecuciones/{id}", new { id, mensaje = "Ejecución reencolada." });
        });

        group.MapPost("/{id:guid}/regenerar", async (
            Guid id,
            ServicioEjecuciones servicio,
            CancellationToken ct) =>
        {
            await servicio.RegenerarAsync(id, ct);
            return Results.Accepted($"/api/ejecuciones/{id}", new { id, mensaje = "Ejecución reencolada para regenerar los documentos." });
        });

        group.MapPost("/{id:guid}/cancelar", async (
            Guid id,
            ServicioEjecuciones servicio,
            CancellationToken ct) =>
        {
            await servicio.CancelarAsync(id, ct);
            return Results.Ok(new { id, mensaje = "Ejecución cancelada." });
        });

        group.MapGet("/{id:guid}/pdf", async (
            Guid id,
            IEjecucionRepository repositorio,
            IFileStorage storage,
            CancellationToken ct) => await DescargarAsync(id, "pdf", repositorio, storage, ct));

        group.MapGet("/{id:guid}/excel", async (
            Guid id,
            IEjecucionRepository repositorio,
            IFileStorage storage,
            CancellationToken ct) => await DescargarAsync(id, "excel", repositorio, storage, ct));

        group.MapGet("/{id:guid}/html", async (
            Guid id,
            IEjecucionRepository repositorio,
            IFileStorage storage,
            CancellationToken ct) => await DescargarAsync(id, "html", repositorio, storage, ct));

        return app;
    }

    private static bool ExisteArchivo(IFileStorage archivos, string? ruta) =>
        !string.IsNullOrWhiteSpace(ruta) && archivos.Existe(ruta);

    private static async Task<IResult> DescargarAsync(
        Guid id,
        string tipo,
        IEjecucionRepository repositorio,
        IFileStorage storage,
        CancellationToken cancellationToken)
    {
        var ejecucion = await repositorio.ObtenerPorIdAsync(id, cancellationToken);
        if (ejecucion is null)
        {
            return Results.NotFound(new { mensaje = $"No existe la ejecución {id}." });
        }

        var (ruta, extension, contentType) = tipo switch
        {
            "pdf" => (ejecucion.PdfPath, ".pdf", "application/pdf"),
            "excel" => (
                ejecucion.ExcelPath,
                ".xlsx",
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"),
            "html" => (ejecucion.HtmlPath, ".html", "text/html; charset=utf-8"),
            _ => (null, string.Empty, "application/octet-stream")
        };

        if (string.IsNullOrWhiteSpace(ruta))
        {
            return Results.NotFound(new { mensaje = $"La ejecución todavía no tiene un archivo {tipo}." });
        }

        var contenido = await storage.LeerAsync(ruta, cancellationToken);
        if (contenido is null)
        {
            return Results.NotFound(new { mensaje = $"No se encontró el archivo {tipo} en el almacenamiento." });
        }

        var nombre = $"informe_{ejecucion.PeriodoHasta:yyyyMMdd}_{ejecucion.Id.ToString("N")[..8]}{extension}";
        return Results.File(contenido, contentType, nombre);
    }
}

