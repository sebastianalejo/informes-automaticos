using Dapper;
using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Models;
using IpNoticias.Domain.Entities;
using IpNoticias.Domain.Enums;

namespace IpNoticias.Infrastructure.Persistencia.Repositorios;

public sealed class InformeRepository : IInformeRepository
{
    private readonly ISqliteConnectionFactory _factory;

    public InformeRepository(ISqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<IReadOnlyList<InformeResumen>> ObtenerResumenesAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var rows = await connection.QueryAsync<InformeResumenRow>(
            """
            SELECT i.Id,
                   i.Nombre,
                   i.EmpresaId,
                   e.Nombre AS Empresa,
                   i.PlantillaId,
                   p.Nombre AS Plantilla,
                   i.GrupoId,
                   g.Nombre AS Grupo,
                   i.Periodicidad,
                   i.RequiereRevision,
                   i.Activo,
                   pr.ProximaEjecucionUtc,
                   (SELECT ej.Estado
                      FROM CO_RE_EJECUCION ej
                     WHERE ej.InformeId = i.Id
                     ORDER BY ej.CreadoEn DESC
                     LIMIT 1) AS UltimoEstado,
                   (SELECT ej.CreadoEn
                      FROM CO_RE_EJECUCION ej
                     WHERE ej.InformeId = i.Id
                     ORDER BY ej.CreadoEn DESC
                     LIMIT 1) AS UltimaEjecucionUtc
            FROM CO_RE_INFORME i
            JOIN CO_MA_EMPRESA e ON e.Id = i.EmpresaId
            JOIN CO_MA_PLANTILLA p ON p.Id = i.PlantillaId
            JOIN CO_MA_GRUPO_CONTACTO g ON g.Id = i.GrupoId
            LEFT JOIN CO_RE_PROGRAMACION pr ON pr.InformeId = i.Id
            ORDER BY e.Nombre, i.Nombre;
            """);

        return rows.Select(MapResumen).ToList();
    }

    public async Task<Informe?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<InformeRow>(
            """
            SELECT Id, EmpresaId, Nombre, PlantillaId, GrupoId, Periodicidad,
                   RequiereRevision, Activo, CreadoEn, ActualizadoEn
            FROM CO_RE_INFORME
            WHERE Id = @Id;
            """,
            new { Id = id.ToString("D") });
        return row is null ? null : Map(row);
    }

    public async Task<int> ContarAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM CO_RE_INFORME;");
    }

    public async Task CrearAsync(Informe informe, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await connection.ExecuteAsync(
            """
            INSERT INTO CO_RE_INFORME
                (Id, EmpresaId, Nombre, PlantillaId, GrupoId, Periodicidad,
                 RequiereRevision, Activo, CreadoEn, ActualizadoEn)
            VALUES
                (@Id, @EmpresaId, @Nombre, @PlantillaId, @GrupoId, @Periodicidad,
                 @RequiereRevision, @Activo, @CreadoEn, @ActualizadoEn);
            """,
            new
            {
                Id = informe.Id.ToString("D"),
                EmpresaId = informe.EmpresaId.ToString("D"),
                informe.Nombre,
                PlantillaId = informe.PlantillaId.ToString("D"),
                GrupoId = informe.GrupoId.ToString("D"),
                Periodicidad = (int)informe.Periodicidad,
                RequiereRevision = informe.RequiereRevision ? 1 : 0,
                Activo = informe.Activo ? 1 : 0,
                CreadoEn = Db.Iso(informe.CreadoEn),
                ActualizadoEn = Db.Iso(informe.ActualizadoEn)
            });
    }

    public async Task ActualizarAsync(Informe informe, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await connection.ExecuteAsync(
            """
            UPDATE CO_RE_INFORME
               SET EmpresaId = @EmpresaId,
                   Nombre = @Nombre,
                   PlantillaId = @PlantillaId,
                   GrupoId = @GrupoId,
                   Periodicidad = @Periodicidad,
                   RequiereRevision = @RequiereRevision,
                   Activo = @Activo,
                   ActualizadoEn = @ActualizadoEn
             WHERE Id = @Id;
            """,
            new
            {
                Id = informe.Id.ToString("D"),
                EmpresaId = informe.EmpresaId.ToString("D"),
                informe.Nombre,
                PlantillaId = informe.PlantillaId.ToString("D"),
                GrupoId = informe.GrupoId.ToString("D"),
                Periodicidad = (int)informe.Periodicidad,
                RequiereRevision = informe.RequiereRevision ? 1 : 0,
                Activo = informe.Activo ? 1 : 0,
                ActualizadoEn = Db.Iso(informe.ActualizadoEn)
            });
    }

    private static Informe Map(InformeRow row) => new()
    {
        Id = Guid.Parse(row.Id),
        EmpresaId = Guid.Parse(row.EmpresaId),
        Nombre = row.Nombre,
        PlantillaId = Guid.Parse(row.PlantillaId),
        GrupoId = Guid.Parse(row.GrupoId),
        Periodicidad = (Periodicidad)row.Periodicidad,
        RequiereRevision = row.RequiereRevision != 0,
        Activo = row.Activo != 0,
        CreadoEn = Db.ParseIso(row.CreadoEn),
        ActualizadoEn = Db.ParseIsoOpcional(row.ActualizadoEn)
    };

    private static InformeResumen MapResumen(InformeResumenRow row) => new(
        Guid.Parse(row.Id),
        row.Nombre,
        Guid.Parse(row.EmpresaId),
        row.Empresa,
        Guid.Parse(row.PlantillaId),
        row.Plantilla,
        Guid.Parse(row.GrupoId),
        row.Grupo,
        (Periodicidad)row.Periodicidad,
        row.RequiereRevision != 0,
        row.Activo != 0,
        Db.ParseIsoOpcional(row.ProximaEjecucionUtc),
        row.UltimoEstado is null ? null : (EstadoEjecucion)row.UltimoEstado.Value,
        Db.ParseIsoOpcional(row.UltimaEjecucionUtc));

    private sealed class InformeRow
    {
        public string Id { get; set; } = string.Empty;
        public string EmpresaId { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string PlantillaId { get; set; } = string.Empty;
        public string GrupoId { get; set; } = string.Empty;
        public int Periodicidad { get; set; }
        public int RequiereRevision { get; set; }
        public int Activo { get; set; }
        public string CreadoEn { get; set; } = string.Empty;
        public string? ActualizadoEn { get; set; }
    }

    private sealed class InformeResumenRow
    {
        public string Id { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string EmpresaId { get; set; } = string.Empty;
        public string Empresa { get; set; } = string.Empty;
        public string PlantillaId { get; set; } = string.Empty;
        public string Plantilla { get; set; } = string.Empty;
        public string GrupoId { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public int Periodicidad { get; set; }
        public int RequiereRevision { get; set; }
        public int Activo { get; set; }
        public string? ProximaEjecucionUtc { get; set; }
        public int? UltimoEstado { get; set; }
        public string? UltimaEjecucionUtc { get; set; }
    }
}
