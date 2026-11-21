using Dapper;
using IpNoticias.Application.Abstractions;
using IpNoticias.Domain.Entities;

namespace IpNoticias.Infrastructure.Persistencia.Repositorios;

public sealed class PlantillaRepository : IPlantillaRepository
{
    private readonly ISqliteConnectionFactory _factory;

    public PlantillaRepository(ISqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<IReadOnlyList<Plantilla>> ObtenerTodasAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var rows = await connection.QueryAsync<PlantillaRow>(
            """
            SELECT Id, Nombre, Version, Html, Activa, CreadoEn
            FROM CO_MA_PLANTILLA
            ORDER BY Nombre, Version DESC;
            """);
        return rows.Select(Map).ToList();
    }

    public async Task<Plantilla?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<PlantillaRow>(
            """
            SELECT Id, Nombre, Version, Html, Activa, CreadoEn
            FROM CO_MA_PLANTILLA
            WHERE Id = @Id;
            """,
            new { Id = id.ToString("D") });
        return row is null ? null : Map(row);
    }

    public async Task CrearAsync(Plantilla plantilla, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await connection.ExecuteAsync(
            """
            INSERT INTO CO_MA_PLANTILLA (Id, Nombre, Version, Html, Activa, CreadoEn)
            VALUES (@Id, @Nombre, @Version, @Html, @Activa, @CreadoEn);
            """,
            new
            {
                Id = plantilla.Id.ToString("D"),
                plantilla.Nombre,
                plantilla.Version,
                plantilla.Html,
                Activa = plantilla.Activa ? 1 : 0,
                CreadoEn = Db.Iso(plantilla.CreadoEn)
            });
    }

    public async Task<int> ObtenerSiguienteVersionAsync(string nombre, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>(
            "SELECT COALESCE(MAX(Version), 0) + 1 FROM CO_MA_PLANTILLA WHERE Nombre = @Nombre;",
            new { Nombre = nombre });
    }

    private static Plantilla Map(PlantillaRow row) => new()
    {
        Id = Guid.Parse(row.Id),
        Nombre = row.Nombre,
        Version = row.Version,
        Html = row.Html,
        Activa = row.Activa != 0,
        CreadoEn = Db.ParseIso(row.CreadoEn)
    };

    private sealed class PlantillaRow
    {
        public string Id { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int Version { get; set; }
        public string Html { get; set; } = string.Empty;
        public int Activa { get; set; }
        public string CreadoEn { get; set; } = string.Empty;
    }
}
