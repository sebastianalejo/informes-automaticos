using IpNoticias.Application.Abstractions;
using IpNoticias.Infrastructure.Archivos;
using IpNoticias.Infrastructure.Persistencia;
using Microsoft.Extensions.Configuration;

namespace IpNoticias.Api.Endpoints;

public static class DemoEndpoints
{
    public static IEndpointRouteBuilder MapDemoEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/demo").WithTags("Demo");

        group.MapGet("/estado", async (
            IEmpresaRepository empresas,
            IInformeRepository informes,
            IEjecucionRepository ejecuciones,
            IMencionRepository menciones,
            CancellationToken ct) =>
        {
            var listaEmpresas = await empresas.ObtenerTodasAsync(ct);
            var listaInformes = await informes.ObtenerResumenesAsync(ct);
            var listaEjecuciones = await ejecuciones.ObtenerResumenesAsync(null, null, null, 500, ct);
            var totalMenciones = await menciones.ContarAsync(ct);

            return Results.Ok(new
            {
                empresas = listaEmpresas.Count,
                informes = listaInformes.Count,
                ejecuciones = listaEjecuciones.Count,
                menciones = totalMenciones,
                enviadas = listaEjecuciones.Count(e => e.Estado == Domain.Enums.EstadoEjecucion.Enviado),
                pendientes = listaEjecuciones.Count(e =>
                    e.Estado is Domain.Enums.EstadoEjecucion.EnCola
                        or Domain.Enums.EstadoEjecucion.GenerandoPdf
                        or Domain.Enums.EstadoEjecucion.PendienteRevision
                        or Domain.Enums.EstadoEjecucion.PendienteEnvio
                        or Domain.Enums.EstadoEjecucion.Enviando)
            });
        });

        group.MapPost("/reiniciar", async (
            IConfiguration configuration,
            InicializadorDatos inicializador,
            IFileStorage storage,
            Infrastructure.Configuracion.RutasApp rutas,
            CancellationToken ct) =>
        {
            if (!configuration.GetValue<bool>("Demo:Habilitado"))
            {
                return Results.NotFound(new { mensaje = "El módulo de demo está deshabilitado." });
            }

            await storage.LimpiarAsync(ct);

            if (Directory.Exists(rutas.OutboxRoot))
            {
                foreach (var archivo in Directory.EnumerateFiles(rutas.OutboxRoot, "*.eml"))
                {
                    File.Delete(archivo);
                }
            }

            await inicializador.ReiniciarAsync(ct);

            return Results.Ok(new
            {
                mensaje = "Datos de demostración y archivos reiniciados.",
                seedEmail = configuration["Seed:EmailDestino"]
            });
        });

        return app;
    }
}

