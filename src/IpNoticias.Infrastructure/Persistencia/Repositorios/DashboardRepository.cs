using Dapper;
using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Models;
using IpNoticias.Domain.Enums;

namespace IpNoticias.Infrastructure.Persistencia.Repositorios;

public sealed class DashboardRepository : IDashboardRepository
{
    private readonly ISqliteConnectionFactory _factory;

    public DashboardRepository(ISqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<DashboardResumen> ObtenerResumenAsync(int limiteActividad = 10, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var conteo = await connection.QuerySingleAsync<ConteoRow>(
            """
            SELECT
                (SELECT COUNT(*) FROM CO_RE_INFORME) AS TotalInformes,
                (SELECT COUNT(*) FROM CO_RE_INFORME WHERE Activo = 1) AS InformesActivos,
                (SELECT COUNT(*) FROM CO_RE_EJECUCION
                 WHERE Estado IN (@Programado, @EnCola, @GenerandoPdf, @PendienteRevision, @PendienteEnvio)) AS EjecucionesPendientes,
                (SELECT COUNT(*) FROM CO_RE_EJECUCION WHERE Estado = @Enviado) AS EjecucionesEnviadas,
                (SELECT COUNT(*) FROM CO_RE_EJECUCION WHERE Estado = @Error) AS EjecucionesConErrores;
            """,
            new
            {
                Programado = (int)EstadoEjecucion.Programado,
                EnCola = (int)EstadoEjecucion.EnCola,
                GenerandoPdf = (int)EstadoEjecucion.GenerandoPdf,
                PendienteRevision = (int)EstadoEjecucion.PendienteRevision,
                PendienteEnvio = (int)EstadoEjecucion.PendienteEnvio,
                Enviado = (int)EstadoEjecucion.Enviado,
                Error = (int)EstadoEjecucion.Error
            });

        var actividades = await connection.QueryAsync<ActividadRow>(
            """
            SELECT ej.Id, i.Nombre AS Informe, e.Nombre AS Empresa, g.Nombre AS Grupo,
                   ej.Estado, ej.ActualizadoEn AS FechaActividad
            FROM CO_RE_EJECUCION ej
            JOIN CO_RE_INFORME i ON i.Id = ej.InformeId
            JOIN CO_MA_EMPRESA e ON e.Id = i.EmpresaId
            JOIN CO_MA_GRUPO_CONTACTO g ON g.Id = i.GrupoId
            ORDER BY ej.ActualizadoEn DESC, ej.CreadoEn DESC
            LIMIT @Limite;
            """,
            new { Limite = Math.Clamp(limiteActividad, 1, 50) });

        return new DashboardResumen(
            conteo.TotalInformes,
            conteo.InformesActivos,
            conteo.EjecucionesPendientes,
            conteo.EjecucionesEnviadas,
            conteo.EjecucionesConErrores,
            actividades.Select(row => new ActividadEjecucion(
                Guid.Parse(row.Id), row.Informe, row.Empresa, row.Grupo,
                (EstadoEjecucion)row.Estado, Db.ParseIso(row.FechaActividad))).ToList());
    }

    private sealed class ConteoRow
    {
        public int TotalInformes { get; init; }
        public int InformesActivos { get; init; }
        public int EjecucionesPendientes { get; init; }
        public int EjecucionesEnviadas { get; init; }
        public int EjecucionesConErrores { get; init; }
    }

    private sealed class ActividadRow
    {
        public string Id { get; init; } = string.Empty;
        public string Informe { get; init; } = string.Empty;
        public string Empresa { get; init; } = string.Empty;
        public string Grupo { get; init; } = string.Empty;
        public int Estado { get; init; }
        public string FechaActividad { get; init; } = string.Empty;
    }
}
