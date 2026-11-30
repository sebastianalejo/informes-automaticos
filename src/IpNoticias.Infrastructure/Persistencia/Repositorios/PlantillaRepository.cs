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
            SELECT p.Id, p.ClavePlantilla, p.Nombre, p.Descripcion, p.Version, p.Html, p.Activa,
                   p.CreadoEn, p.ActualizadoEn
            FROM CO_MA_PLANTILLA p
            INNER JOIN (
                SELECT ClavePlantilla, MAX(Version) AS Version
                FROM CO_MA_PLANTILLA
                GROUP BY ClavePlantilla
            ) actual ON actual.ClavePlantilla = p.ClavePlantilla AND actual.Version = p.Version
            ORDER BY p.Nombre;
            """);
        return rows.Select(Map).ToList();
    }

    public async Task<Plantilla?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<PlantillaRow>(
            """
            SELECT Id, ClavePlantilla, Nombre, Descripcion, Version, Html, Activa, CreadoEn, ActualizadoEn
            FROM CO_MA_PLANTILLA
            WHERE Id = @Id;
            """,
            new { Id = id.ToString("D") });
        return row is null ? null : Map(row);
    }

    public async Task<IReadOnlyList<Plantilla>> ObtenerVersionesAsync(
        Guid clavePlantilla,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var rows = await connection.QueryAsync<PlantillaRow>(
            """
            SELECT Id, ClavePlantilla, Nombre, Descripcion, Version, Html, Activa, CreadoEn, ActualizadoEn
            FROM CO_MA_PLANTILLA
            WHERE ClavePlantilla = @ClavePlantilla
            ORDER BY Version DESC;
            """,
            new { ClavePlantilla = clavePlantilla.ToString("D") });
        return rows.Select(Map).ToList();
    }

    public async Task CrearAsync(Plantilla plantilla, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await connection.ExecuteAsync(
            """
            INSERT INTO CO_MA_PLANTILLA
                (Id, ClavePlantilla, Nombre, Descripcion, Version, Html, Activa, CreadoEn, ActualizadoEn)
            VALUES (@Id, @ClavePlantilla, @Nombre, @Descripcion, @Version, @Html, @Activa, @CreadoEn, @ActualizadoEn);
            """,
            new
            {
                Id = plantilla.Id.ToString("D"),
                ClavePlantilla = plantilla.ClavePlantilla.ToString("D"),
                plantilla.Nombre,
                plantilla.Descripcion,
                plantilla.Version,
                plantilla.Html,
                Activa = plantilla.Activa ? 1 : 0,
                CreadoEn = Db.Iso(plantilla.CreadoEn),
                ActualizadoEn = Db.Iso(plantilla.ActualizadoEn)
            });
    }

    public async Task EliminarAsync(Guid clavePlantilla, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var dependencias = await connection.ExecuteScalarAsync<int>(
            """
            SELECT COUNT(*)
            FROM CO_RE_INFORME i
            INNER JOIN CO_MA_PLANTILLA p ON p.Id = i.PlantillaId
            WHERE p.ClavePlantilla = @ClavePlantilla;
            """,
            new { ClavePlantilla = clavePlantilla.ToString("D") },
            transaction);

        if (dependencias > 0)
        {
            throw new InvalidOperationException(
                $"No se puede eliminar la plantilla porque está siendo utilizada por {dependencias} informe(s). " +
                "Desasocia primero esos informes y vuelve a intentarlo.");
        }

        await connection.ExecuteAsync(
            "DELETE FROM CO_MA_PLANTILLA WHERE ClavePlantilla = @ClavePlantilla;",
            new { ClavePlantilla = clavePlantilla.ToString("D") },
            transaction);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<int> ObtenerSiguienteVersionAsync(Guid clavePlantilla, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>(
            "SELECT COALESCE(MAX(Version), 0) + 1 FROM CO_MA_PLANTILLA WHERE ClavePlantilla = @ClavePlantilla;",
            new { ClavePlantilla = clavePlantilla.ToString("D") });
    }

    public async Task ActualizarMetadatosAsync(Plantilla plantilla, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await connection.ExecuteAsync(
            """
            UPDATE CO_MA_PLANTILLA
            SET Nombre = @Nombre, Descripcion = @Descripcion, Activa = @Activa, ActualizadoEn = @ActualizadoEn
            WHERE Id = @Id;
            """,
            new
            {
                Id = plantilla.Id.ToString("D"),
                plantilla.Nombre,
                plantilla.Descripcion,
                Activa = plantilla.Activa ? 1 : 0,
                ActualizadoEn = Db.Iso(plantilla.ActualizadoEn)
            });
    }

    private static Plantilla Map(PlantillaRow row) => new()
    {
        Id = Guid.Parse(row.Id),
        ClavePlantilla = Guid.Parse(row.ClavePlantilla),
        Nombre = row.Nombre,
        Descripcion = row.Descripcion,
        Version = row.Version,
        Html = row.Html,
        Activa = row.Activa != 0,
        CreadoEn = Db.ParseIso(row.CreadoEn)
        ,ActualizadoEn = Db.ParseIso(row.ActualizadoEn)
    };

    private sealed class PlantillaRow
    {
        public string Id { get; set; } = string.Empty;
        public string ClavePlantilla { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public int Version { get; set; }
        public string Html { get; set; } = string.Empty;
        public int Activa { get; set; }
        public string CreadoEn { get; set; } = string.Empty;
        public string ActualizadoEn { get; set; } = string.Empty;
    }
}
