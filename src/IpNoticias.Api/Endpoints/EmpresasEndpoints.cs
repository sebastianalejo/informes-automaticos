using IpNoticias.Api.Contracts;
using IpNoticias.Api.Mapeo;
using IpNoticias.Api.Validaciones;
using IpNoticias.Application.Abstractions;
using IpNoticias.Domain.Entities;

namespace IpNoticias.Api.Endpoints;

public static class EmpresasEndpoints
{
    public static IEndpointRouteBuilder MapEmpresasEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/empresas").WithTags("Empresas");

        group.MapGet("/", async (IEmpresaRepository repositorio, CancellationToken ct) =>
        {
            var empresas = await repositorio.ObtenerTodasAsync(ct);
            return Results.Ok(empresas.Select(Mapeador.ToResponse).ToList());
        });

        group.MapGet("/{id:guid}", async (Guid id, IEmpresaRepository repositorio, CancellationToken ct) =>
        {
            var empresa = await repositorio.ObtenerPorIdAsync(id, ct);
            return empresa is null
                ? Results.NotFound(new { mensaje = $"No existe la empresa {id}." })
                : Results.Ok(Mapeador.ToResponse(empresa));
        });

        group.MapDelete("/{id:guid}", async (
            Guid id,
            IEmpresaRepository empresas,
            IGrupoRepository grupos,
            CancellationToken ct) =>
        {
            var empresa = await empresas.ObtenerPorIdAsync(id, ct);
            if (empresa is null)
            {
                return Results.NotFound(new { mensaje = $"No existe la empresa {id}." });
            }

            var gruposAsociados = await grupos.ObtenerPorEmpresaAsync(id, ct);
            if (gruposAsociados.Count > 0)
            {
                return Results.Conflict(new
                {
                    mensaje = "No se puede eliminar la empresa porque tiene grupos de contacto asociados. Gestiona primero esos grupos."
                });
            }

            var eliminada = await empresas.EliminarAsync(id, ct);
            if (eliminada)
            {
                return Results.NoContent();
            }

            var gruposTrasComprobacion = await grupos.ObtenerPorEmpresaAsync(id, ct);
            return gruposTrasComprobacion.Count > 0
                ? Results.Conflict(new
                {
                    mensaje = "No se puede eliminar la empresa porque tiene grupos de contacto asociados. Gestiona primero esos grupos."
                })
                : Results.NotFound(new { mensaje = $"No existe la empresa {id}." });
        });

        group.MapPost("/", async (
            CrearEmpresaRequest request,
            IEmpresaRepository repositorio,
            IClock clock,
            CancellationToken ct) =>
        {
            if (!Validador.EsNombreValido(request.Nombre, out var nombre))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["nombre"] = ["El nombre es obligatorio y debe tener hasta 150 caracteres."]
                });
            }

            var empresa = new Empresa
            {
                Id = Guid.NewGuid(),
                Nombre = nombre,
                Activa = true,
                CreadoEn = clock.UtcNow
            };

            await repositorio.CrearAsync(empresa, ct);
            return Results.Created($"/api/empresas/{empresa.Id}", Mapeador.ToResponse(empresa));
        });

        group.MapGet("/{id:guid}/grupos", async (
            Guid id,
            IGrupoRepository grupos,
            IEmpresaRepository empresas,
            CancellationToken ct) =>
        {
            var empresa = await empresas.ObtenerPorIdAsync(id, ct);
            if (empresa is null)
            {
                return Results.NotFound(new { mensaje = $"No existe la empresa {id}." });
            }

            var lista = await grupos.ObtenerPorEmpresaAsync(id, ct);
            return Results.Ok(lista.Select(Mapeador.ToResponse).ToList());
        });

        return app;
    }
}


