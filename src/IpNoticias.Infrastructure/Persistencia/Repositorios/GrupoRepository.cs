using Dapper;
using IpNoticias.Application.Abstractions;
using IpNoticias.Domain.Entities;

namespace IpNoticias.Infrastructure.Persistencia.Repositorios;

public sealed class GrupoRepository : IGrupoRepository
{
    private readonly ISqliteConnectionFactory _factory;

    public GrupoRepository(ISqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<IReadOnlyList<GrupoContacto>> ObtenerPorEmpresaAsync(
        Guid empresaId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var rows = await connection.QueryAsync<GrupoRow>(
            """
            SELECT Id, EmpresaId, Nombre, Activo, CreadoEn
            FROM CO_MA_GRUPO_CONTACTO
            WHERE EmpresaId = @EmpresaId
            ORDER BY Nombre;
            """,
            new { EmpresaId = empresaId.ToString("D") });
        return rows.Select(Map).ToList();
    }

    public async Task<GrupoContacto?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<GrupoRow>(
            """
            SELECT Id, EmpresaId, Nombre, Activo, CreadoEn
            FROM CO_MA_GRUPO_CONTACTO
            WHERE Id = @Id;
            """,
            new { Id = id.ToString("D") });
        return row is null ? null : Map(row);
    }

    public async Task CrearAsync(GrupoContacto grupo, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await connection.ExecuteAsync(
            """
            INSERT INTO CO_MA_GRUPO_CONTACTO (Id, EmpresaId, Nombre, Activo, CreadoEn)
            VALUES (@Id, @EmpresaId, @Nombre, @Activo, @CreadoEn);
            """,
            new
            {
                Id = grupo.Id.ToString("D"),
                EmpresaId = grupo.EmpresaId.ToString("D"),
                grupo.Nombre,
                Activo = grupo.Activo ? 1 : 0,
                CreadoEn = Db.Iso(grupo.CreadoEn)
            });
    }

    public async Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var filasAfectadas = await connection.ExecuteAsync(
            """
            DELETE FROM CO_MA_GRUPO_CONTACTO
            WHERE Id = @Id
              AND NOT EXISTS (
                  SELECT 1
                  FROM CO_MA_DESTINATARIO
                  WHERE GrupoId = @Id);
            """,
            new { Id = id.ToString("D") });

        return filasAfectadas > 0;
    }

    public async Task<IReadOnlyList<Destinatario>> ObtenerDestinatariosAsync(
        Guid grupoId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var rows = await connection.QueryAsync<DestinatarioRow>(
            """
            SELECT Id, GrupoId, Nombre, Email, Activo
            FROM CO_MA_DESTINATARIO
            WHERE GrupoId = @GrupoId
            ORDER BY Nombre;
            """,
            new { GrupoId = grupoId.ToString("D") });
        return rows.Select(MapDestinatario).ToList();
    }

    public async Task<Destinatario?> ObtenerDestinatarioAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<DestinatarioRow>(
            """
            SELECT Id, GrupoId, Nombre, Email, Activo
            FROM CO_MA_DESTINATARIO
            WHERE Id = @Id;
            """,
            new { Id = id.ToString("D") });
        return row is null ? null : MapDestinatario(row);
    }

    public async Task CrearDestinatarioAsync(Destinatario destinatario, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await connection.ExecuteAsync(
            """
            INSERT INTO CO_MA_DESTINATARIO (Id, GrupoId, Nombre, Email, Activo)
            VALUES (@Id, @GrupoId, @Nombre, @Email, @Activo);
            """,
            new
            {
                Id = destinatario.Id.ToString("D"),
                GrupoId = destinatario.GrupoId.ToString("D"),
                destinatario.Nombre,
                destinatario.Email,
                Activo = destinatario.Activo ? 1 : 0
            });
    }

    public async Task EliminarDestinatarioAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await connection.ExecuteAsync(
            "DELETE FROM CO_MA_DESTINATARIO WHERE Id = @Id;",
            new { Id = id.ToString("D") });
    }

    private static GrupoContacto Map(GrupoRow row) => new()
    {
        Id = Guid.Parse(row.Id),
        EmpresaId = Guid.Parse(row.EmpresaId),
        Nombre = row.Nombre,
        Activo = row.Activo != 0,
        CreadoEn = Db.ParseIso(row.CreadoEn)
    };

    private static Destinatario MapDestinatario(DestinatarioRow row) => new()
    {
        Id = Guid.Parse(row.Id),
        GrupoId = Guid.Parse(row.GrupoId),
        Nombre = row.Nombre,
        Email = row.Email,
        Activo = row.Activo != 0
    };

    private sealed class GrupoRow
    {
        public string Id { get; set; } = string.Empty;
        public string EmpresaId { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int Activo { get; set; }
        public string CreadoEn { get; set; } = string.Empty;
    }

    private sealed class DestinatarioRow
    {
        public string Id { get; set; } = string.Empty;
        public string GrupoId { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int Activo { get; set; }
    }
}
