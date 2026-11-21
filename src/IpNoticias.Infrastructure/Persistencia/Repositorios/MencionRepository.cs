using Dapper;
using IpNoticias.Application.Abstractions;
using IpNoticias.Domain.Entities;
using IpNoticias.Domain.Enums;

namespace IpNoticias.Infrastructure.Persistencia.Repositorios;

public sealed class MencionRepository : IMencionRepository
{
    private readonly ISqliteConnectionFactory _factory;

    public MencionRepository(ISqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<IReadOnlyList<Mencion>> ObtenerPorEmpresaYPeriodoAsync(
        Guid empresaId,
        DateTime desdeUtc,
        DateTime hastaUtc,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var rows = await connection.QueryAsync<MencionRow>(
            """
            SELECT Id, EmpresaId, Fuente, Autor, Texto, Sentimiento, Topico, Alcance, Fecha
            FROM CO_MA_MENCION
            WHERE EmpresaId = @EmpresaId AND Fecha >= @Desde AND Fecha < @Hasta
            ORDER BY Fecha DESC;
            """,
            new
            {
                EmpresaId = empresaId.ToString("D"),
                Desde = Db.Iso(desdeUtc),
                Hasta = Db.Iso(hastaUtc)
            });

        return rows.Select(row => new Mencion
        {
            Id = row.Id,
            EmpresaId = Guid.Parse(row.EmpresaId),
            Fuente = row.Fuente,
            Autor = row.Autor,
            Texto = row.Texto,
            Sentimiento = (Sentimiento)row.Sentimiento,
            Topico = row.Topico,
            Alcance = row.Alcance,
            Fecha = Db.ParseIso(row.Fecha)
        }).ToList();
    }

    public async Task<int> ContarAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM CO_MA_MENCION;");
    }

    private sealed class MencionRow
    {
        public long Id { get; set; }
        public string EmpresaId { get; set; } = string.Empty;
        public string Fuente { get; set; } = string.Empty;
        public string Autor { get; set; } = string.Empty;
        public string Texto { get; set; } = string.Empty;
        public int Sentimiento { get; set; }
        public string Topico { get; set; } = string.Empty;
        public long Alcance { get; set; }
        public string Fecha { get; set; } = string.Empty;
    }
}
