using IpNoticias.Api.Contracts;
using IpNoticias.Api.Mapeo;
using IpNoticias.Api.Validaciones;
using IpNoticias.Application.Abstractions;
using IpNoticias.Domain.Entities;

namespace IpNoticias.Api.Endpoints;

public static class GruposEndpoints
{
    public static IEndpointRouteBuilder MapGruposEndpoints(this IEndpointRouteBuilder app)
    {
        var grupos = app.MapGroup("/api/grupos").WithTags("Grupos de contacto");

        app.MapPost("/api/empresas/{empresaId:guid}/grupos", async (
            Guid empresaId,
            CrearGrupoRequest request,
            IGrupoRepository repositorio,
            IEmpresaRepository empresas,
            IClock clock,
            CancellationToken ct) =>
        {
            var empresa = await empresas.ObtenerPorIdAsync(empresaId, ct);
            if (empresa is null)
            {
                return Results.NotFound(new { mensaje = $"No existe la empresa {empresaId}." });
            }

            if (!Validador.EsNombreValido(request.Nombre, out var nombre))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["nombre"] = ["El nombre del grupo es obligatorio."]
                });
            }

            var grupo = new GrupoContacto
            {
                Id = Guid.NewGuid(),
                EmpresaId = empresaId,
                Nombre = nombre,
                Activo = true,
                CreadoEn = clock.UtcNow
            };

            await repositorio.CrearAsync(grupo, ct);
            return Results.Created($"/api/grupos/{grupo.Id}", Mapeador.ToResponse(grupo));
        }).WithTags("Grupos de contacto");

        grupos.MapGet("/{id:guid}", async (Guid id, IGrupoRepository repositorio, CancellationToken ct) =>
        {
            var grupo = await repositorio.ObtenerPorIdAsync(id, ct);
            return grupo is null
                ? Results.NotFound(new { mensaje = $"No existe el grupo {id}." })
                : Results.Ok(Mapeador.ToResponse(grupo));
        });

        grupos.MapDelete("/{id:guid}", async (
            Guid id,
            IGrupoRepository repositorio,
            CancellationToken ct) =>
        {
            var grupo = await repositorio.ObtenerPorIdAsync(id, ct);
            if (grupo is null)
            {
                return Results.NotFound(new { mensaje = $"No existe el grupo {id}." });
            }

            var destinatarios = await repositorio.ObtenerDestinatariosAsync(id, ct);
            if (destinatarios.Count > 0)
            {
                return Results.Conflict(new
                {
                    mensaje = "No se puede eliminar el grupo porque tiene destinatarios asociados. Elimina primero sus destinatarios."
                });
            }

            var eliminado = await repositorio.EliminarAsync(id, ct);
            if (eliminado)
            {
                return Results.NoContent();
            }

            var destinatariosTrasComprobacion = await repositorio.ObtenerDestinatariosAsync(id, ct);
            return destinatariosTrasComprobacion.Count > 0
                ? Results.Conflict(new
                {
                    mensaje = "No se puede eliminar el grupo porque tiene destinatarios asociados. Elimina primero sus destinatarios."
                })
                : Results.NotFound(new { mensaje = $"No existe el grupo {id}." });
        });

        grupos.MapGet("/{id:guid}/destinatarios", async (
            Guid id,
            IGrupoRepository repositorio,
            CancellationToken ct) =>
        {
            var grupo = await repositorio.ObtenerPorIdAsync(id, ct);
            if (grupo is null)
            {
                return Results.NotFound(new { mensaje = $"No existe el grupo {id}." });
            }

            var lista = await repositorio.ObtenerDestinatariosAsync(id, ct);
            return Results.Ok(lista.Select(Mapeador.ToResponse).ToList());
        });

        grupos.MapPost("/{id:guid}/destinatarios", async (
            Guid id,
            CrearDestinatarioRequest request,
            IGrupoRepository repositorio,
            CancellationToken ct) =>
        {
            var grupo = await repositorio.ObtenerPorIdAsync(id, ct);
            if (grupo is null)
            {
                return Results.NotFound(new { mensaje = $"No existe el grupo {id}." });
            }

            var errores = new Dictionary<string, string[]>();

            if (!Validador.EsNombreValido(request.Nombre, out var nombre))
            {
                errores["nombre"] = ["El nombre del destinatario es obligatorio."];
            }

            if (!Validador.EsEmailValido(request.Email, out var email))
            {
                errores["email"] = ["El correo electrónico no es válido."];
            }

            if (errores.Count > 0)
            {
                return Results.ValidationProblem(errores);
            }

            var destinatario = new Destinatario
            {
                Id = Guid.NewGuid(),
                GrupoId = id,
                Nombre = nombre,
                Email = email,
                Activo = true
            };

            await repositorio.CrearDestinatarioAsync(destinatario, ct);
            return Results.Created($"/api/grupos/{id}/destinatarios", Mapeador.ToResponse(destinatario));
        });

        app.MapDelete("/api/destinatarios/{id:guid}", async (
            Guid id,
            IGrupoRepository repositorio,
            CancellationToken ct) =>
        {
            var destinatario = await repositorio.ObtenerDestinatarioAsync(id, ct);
            if (destinatario is null)
            {
                return Results.NotFound(new { mensaje = $"No existe el destinatario {id}." });
            }

            await repositorio.EliminarDestinatarioAsync(id, ct);
            return Results.NoContent();
        }).WithTags("Grupos de contacto");

        return app;
    }
}


