using Dapper;
using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Models;

namespace IpNoticias.Infrastructure.Persistencia.Repositorios;

public sealed class ServicioRepository : IServicioRepository
{
    private readonly ISqliteConnectionFactory _factory;

    public ServicioRepository(ISqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task RegistrarLatidoAsync(
        string nombre,
        string? detalle,
        DateTime utc,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await connection.ExecuteAsync(
            """
            INSERT INTO CO_MA_SERVICIO (Nombre, UltimaSenalUtc, Detalle)
            VALUES (@Nombre, @UltimaSenalUtc, @Detalle)
            ON CONFLICT (Nombre) DO UPDATE SET
                UltimaSenalUtc = excluded.UltimaSenalUtc,
                Detalle = excluded.Detalle;
            """,
            new
            {
                Nombre = nombre,
                UltimaSenalUtc = Db.Iso(utc),
                Detalle = detalle
            });
    }

    public async Task<ServicioLatido?> ObtenerLatidoAsync(
        string nombre,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<ServicioRow>(
            """
            SELECT Nombre, UltimaSenalUtc, Detalle
            FROM CO_MA_SERVICIO
            WHERE Nombre = @Nombre;
            """,
            new { Nombre = nombre });

        return row is null
            ? null
            : new ServicioLatido(row.Nombre, Db.ParseIso(row.UltimaSenalUtc), row.Detalle);
    }

    private sealed class ServicioRow
    {
        public string Nombre { get; set; } = string.Empty;
        public string UltimaSenalUtc { get; set; } = string.Empty;
        public string? Detalle { get; set; }
    }
}
