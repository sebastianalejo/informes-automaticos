using System.Globalization;
using Dapper;
using IpNoticias.Application.Abstractions;
using IpNoticias.Domain.Entities;

namespace IpNoticias.Infrastructure.Persistencia.Repositorios;

public sealed class ProgramacionRepository : IProgramacionRepository
{
    private const string FormatoHora = "HH:mm:ss";
    private readonly ISqliteConnectionFactory _factory;

    public ProgramacionRepository(ISqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<Programacion?> ObtenerPorInformeAsync(Guid informeId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<ProgramacionRow>(
            """
            SELECT Id, InformeId, HoraLocal, DiaDelMes, ProximaEjecucionUtc, Activa, ActualizadoEn
            FROM CO_RE_PROGRAMACION
            WHERE InformeId = @InformeId;
            """,
            new { InformeId = informeId.ToString("D") });
        return row is null ? null : Map(row);
    }

    public async Task<IReadOnlyList<Programacion>> ObtenerVencidasAsync(DateTime ahoraUtc, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var rows = await connection.QueryAsync<ProgramacionRow>(
            """
            SELECT Id, InformeId, HoraLocal, DiaDelMes, ProximaEjecucionUtc, Activa, ActualizadoEn
            FROM CO_RE_PROGRAMACION
            WHERE Activa = 1 AND ProximaEjecucionUtc <= @Ahora
            ORDER BY ProximaEjecucionUtc;
            """,
            new { Ahora = Db.Iso(ahoraUtc) });
        return rows.Select(Map).ToList();
    }

    public async Task CrearOActualizarAsync(Programacion programacion, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await connection.ExecuteAsync(
            """
            INSERT INTO CO_RE_PROGRAMACION
                (Id, InformeId, HoraLocal, DiaDelMes, ProximaEjecucionUtc, Activa, ActualizadoEn)
            VALUES
                (@Id, @InformeId, @HoraLocal, @DiaDelMes, @ProximaEjecucionUtc, @Activa, @ActualizadoEn)
            ON CONFLICT (InformeId) DO UPDATE SET
                HoraLocal = excluded.HoraLocal,
                DiaDelMes = excluded.DiaDelMes,
                ProximaEjecucionUtc = excluded.ProximaEjecucionUtc,
                Activa = excluded.Activa,
                ActualizadoEn = excluded.ActualizadoEn;
            """,
            new
            {
                Id = programacion.Id.ToString("D"),
                InformeId = programacion.InformeId.ToString("D"),
                HoraLocal = programacion.HoraLocal.ToString(FormatoHora, CultureInfo.InvariantCulture),
                programacion.DiaDelMes,
                ProximaEjecucionUtc = Db.Iso(programacion.ProximaEjecucionUtc),
                Activa = programacion.Activa ? 1 : 0,
                ActualizadoEn = Db.Iso(programacion.ActualizadoEn)
            });
    }

    public async Task ActualizarAsync(Programacion programacion, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await connection.ExecuteAsync(
            """
            UPDATE CO_RE_PROGRAMACION
               SET HoraLocal = @HoraLocal,
                   DiaDelMes = @DiaDelMes,
                   ProximaEjecucionUtc = @ProximaEjecucionUtc,
                   Activa = @Activa,
                   ActualizadoEn = @ActualizadoEn
             WHERE Id = @Id;
            """,
            new
            {
                Id = programacion.Id.ToString("D"),
                HoraLocal = programacion.HoraLocal.ToString(FormatoHora, CultureInfo.InvariantCulture),
                programacion.DiaDelMes,
                ProximaEjecucionUtc = Db.Iso(programacion.ProximaEjecucionUtc),
                Activa = programacion.Activa ? 1 : 0,
                ActualizadoEn = Db.Iso(programacion.ActualizadoEn)
            });
    }

    private static Programacion Map(ProgramacionRow row) => new()
    {
        Id = Guid.Parse(row.Id),
        InformeId = Guid.Parse(row.InformeId),
        HoraLocal = TimeOnly.ParseExact(row.HoraLocal, FormatoHora, CultureInfo.InvariantCulture),
        DiaDelMes = row.DiaDelMes,
        ProximaEjecucionUtc = Db.ParseIso(row.ProximaEjecucionUtc),
        Activa = row.Activa != 0,
        ActualizadoEn = Db.ParseIso(row.ActualizadoEn)
    };

    private sealed class ProgramacionRow
    {
        public string Id { get; set; } = string.Empty;
        public string InformeId { get; set; } = string.Empty;
        public string HoraLocal { get; set; } = string.Empty;
        public int? DiaDelMes { get; set; }
        public string ProximaEjecucionUtc { get; set; } = string.Empty;
        public int Activa { get; set; }
        public string ActualizadoEn { get; set; } = string.Empty;
    }
}
