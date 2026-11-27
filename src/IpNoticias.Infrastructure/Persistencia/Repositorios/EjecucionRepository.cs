using System.Text;
using Dapper;
using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Models;
using IpNoticias.Domain.Entities;
using IpNoticias.Domain.Enums;

namespace IpNoticias.Infrastructure.Persistencia.Repositorios;

public sealed class EjecucionRepository : IEjecucionRepository
{
    private const string SelectResumenes = """
        SELECT ej.Id,
               ej.InformeId,
               i.Nombre AS Informe,
               i.EmpresaId,
               e.Nombre AS Empresa,
               ej.PeriodoDesde,
               ej.PeriodoHasta,
               ej.Estado,
               ej.Origen,
               ej.Intentos,
               ej.MaxIntentos,
               ej.UltimoError,
               ej.CreadoEn,
               ej.EnviadoEn,
               CASE WHEN ej.PdfPath IS NOT NULL AND ej.ExcelPath IS NOT NULL AND ej.HtmlPath IS NOT NULL
                    THEN 1 ELSE 0 END AS TieneDocumentos
        FROM CO_RE_EJECUCION ej
        JOIN CO_RE_INFORME i ON i.Id = ej.InformeId
        JOIN CO_MA_EMPRESA e ON e.Id = i.EmpresaId
        WHERE 1 = 1
        """;

    private readonly ISqliteConnectionFactory _factory;

    public EjecucionRepository(ISqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<Ejecucion?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<EjecucionRow>(
            """
            SELECT Id, InformeId, PeriodoDesde, PeriodoHasta, Estado, Origen, Intentos, MaxIntentos,
                   UltimoError, HtmlPath, PdfPath, ExcelPath, CreadoEn, ActualizadoEn,
                   EnviadoEn, AprobadoEn, ProximoIntentoEn
            FROM CO_RE_EJECUCION
            WHERE Id = @Id;
            """,
            new { Id = id.ToString("D") });
        return row is null ? null : Map(row);
    }

    public async Task<Ejecucion?> ObtenerPorInformeYPeriodoAsync(
        Guid informeId,
        DateTime periodoDesde,
        DateTime periodoHasta,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<EjecucionRow>(
            """
            SELECT Id, InformeId, PeriodoDesde, PeriodoHasta, Estado, Origen, Intentos, MaxIntentos,
                   UltimoError, HtmlPath, PdfPath, ExcelPath, CreadoEn, ActualizadoEn,
                   EnviadoEn, AprobadoEn, ProximoIntentoEn
            FROM CO_RE_EJECUCION
            WHERE InformeId = @InformeId AND PeriodoDesde = @Desde AND PeriodoHasta = @Hasta
            LIMIT 1;
            """,
            new
            {
                InformeId = informeId.ToString("D"),
                Desde = Db.Iso(periodoDesde),
                Hasta = Db.Iso(periodoHasta)
            });
        return row is null ? null : Map(row);
    }

    public async Task<Ejecucion?> ObtenerSiguientePendienteAsync(DateTime ahoraUtc, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<EjecucionRow>(
            """
            SELECT Id, InformeId, PeriodoDesde, PeriodoHasta, Estado, Origen, Intentos, MaxIntentos,
                   UltimoError, HtmlPath, PdfPath, ExcelPath, CreadoEn, ActualizadoEn,
                   EnviadoEn, AprobadoEn, ProximoIntentoEn
            FROM CO_RE_EJECUCION
            WHERE Estado IN (@EnCola, @PendienteEnvio)
              AND (ProximoIntentoEn IS NULL OR ProximoIntentoEn <= @Ahora)
            ORDER BY CreadoEn
            LIMIT 1;
            """,
            new
            {
                EnCola = (int)EstadoEjecucion.EnCola,
                PendienteEnvio = (int)EstadoEjecucion.PendienteEnvio,
                Ahora = Db.Iso(ahoraUtc)
            });
        return row is null ? null : Map(row);
    }

    public async Task<IReadOnlyList<EjecucionResumen>> ObtenerResumenesAsync(
        EstadoEjecucion? estado,
        Guid? informeId,
        Guid? empresaId,
        int limite,
        CancellationToken cancellationToken = default,
        long desplazamiento = 0)
    {
        var sql = new StringBuilder(SelectResumenes);

        var parametros = new DynamicParameters();

        if (estado.HasValue)
        {
            sql.Append(" AND ej.Estado = @Estado");
            parametros.Add("Estado", (int)estado.Value);
        }

        if (informeId.HasValue)
        {
            sql.Append(" AND ej.InformeId = @InformeId");
            parametros.Add("InformeId", informeId.Value.ToString("D"));
        }

        if (empresaId.HasValue)
        {
            sql.Append(" AND i.EmpresaId = @EmpresaId");
            parametros.Add("EmpresaId", empresaId.Value.ToString("D"));
        }

        sql.Append(" ORDER BY ej.CreadoEn DESC, ej.Id DESC LIMIT @Limite OFFSET @Desplazamiento;");
        parametros.Add("Limite", Math.Clamp(limite, 1, 500));
        parametros.Add("Desplazamiento", Math.Max(0, desplazamiento));

        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var rows = await connection.QueryAsync<EjecucionResumenRow>(sql.ToString(), parametros);

        return rows.Select(MapResumen).ToList();
    }

    public async Task<TotalesEjecuciones> ObtenerTotalesAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var row = await connection.QuerySingleAsync<TotalesRow>(
            """
            SELECT COUNT(*) AS Total,
                   COALESCE(SUM(CASE WHEN Estado IN (0, 1, 2, 3, 4, 8) THEN 1 ELSE 0 END), 0) AS Pendientes,
                   COALESCE(SUM(CASE WHEN Estado = 5 THEN 1 ELSE 0 END), 0) AS Enviados,
                   COALESCE(SUM(CASE WHEN Estado = 6 THEN 1 ELSE 0 END), 0) AS Fallidos,
                   COALESCE(SUM(CASE WHEN Estado = 7 THEN 1 ELSE 0 END), 0) AS Cancelados
            FROM CO_RE_EJECUCION;
            """);

        return new TotalesEjecuciones(
            row.Total,
            row.Pendientes,
            row.Enviados,
            row.Fallidos,
            row.Cancelados);
    }

    public async Task<IReadOnlyList<EjecucionResumen>> ObtenerPorCategoriaAsync(
        CategoriaEjecucion categoria,
        int limite,
        CancellationToken cancellationToken = default)
    {
        var filtro = categoria switch
        {
            CategoriaEjecucion.Pendientes => " AND ej.Estado IN (0, 1, 2, 3, 4, 8)",
            CategoriaEjecucion.Enviados => " AND ej.Estado = 5",
            CategoriaEjecucion.Fallidos => " AND ej.Estado = 6",
            CategoriaEjecucion.Cancelados => " AND ej.Estado = 7",
            _ => string.Empty
        };

        var sql = $"{SelectResumenes}{filtro} ORDER BY ej.CreadoEn DESC LIMIT @Limite;";

        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var rows = await connection.QueryAsync<EjecucionResumenRow>(
            sql,
            new { Limite = Math.Clamp(limite, 1, 500) });

        return rows.Select(MapResumen).ToList();
    }

    public async Task CrearAsync(Ejecucion ejecucion, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await connection.ExecuteAsync(
            """
            INSERT INTO CO_RE_EJECUCION
                (Id, InformeId, PeriodoDesde, PeriodoHasta, Estado, Origen, Intentos, MaxIntentos,
                 UltimoError, HtmlPath, PdfPath, ExcelPath, CreadoEn, ActualizadoEn,
                 EnviadoEn, AprobadoEn, ProximoIntentoEn)
            VALUES
                (@Id, @InformeId, @PeriodoDesde, @PeriodoHasta, @Estado, @Origen, @Intentos, @MaxIntentos,
                 @UltimoError, @HtmlPath, @PdfPath, @ExcelPath, @CreadoEn, @ActualizadoEn,
                 @EnviadoEn, @AprobadoEn, @ProximoIntentoEn);
            """,
            Parametros(ejecucion));
    }

    public async Task<bool> ActualizarSiVigenteAsync(
        Ejecucion ejecucion,
        EstadoEjecucion estadoAnterior,
        DateTime actualizadoEnAnterior,
        CancellationToken cancellationToken = default,
        IReadOnlyList<EjecucionDestinatario>? destinatariosEnviados = null)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await using var transaction = destinatariosEnviados is null
            ? null
            : await connection.BeginTransactionAsync(cancellationToken);
        var parametros = new DynamicParameters(Parametros(ejecucion));
        parametros.Add("EstadoAnterior", (int)estadoAnterior);
        parametros.Add("ActualizadoEnAnterior", Db.Iso(actualizadoEnAnterior));
        var filas = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE CO_RE_EJECUCION
               SET PeriodoDesde = @PeriodoDesde,
                   PeriodoHasta = @PeriodoHasta,
                   Estado = @Estado,
                   Origen = @Origen,
                   Intentos = @Intentos,
                   MaxIntentos = @MaxIntentos,
                   UltimoError = @UltimoError,
                   HtmlPath = @HtmlPath,
                   PdfPath = @PdfPath,
                   ExcelPath = @ExcelPath,
                   ActualizadoEn = @ActualizadoEn,
                   EnviadoEn = @EnviadoEn,
                   AprobadoEn = @AprobadoEn,
                   ProximoIntentoEn = @ProximoIntentoEn
             WHERE Id = @Id AND Estado = @EstadoAnterior AND ActualizadoEn = @ActualizadoEnAnterior;
            """,
            parametros,
            transaction,
            cancellationToken: cancellationToken));
        if (filas == 0)
        {
            return false;
        }

        if (transaction is not null)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE CO_RE_EJECUCION_DESTINATARIO
                   SET Enviado = @Enviado,
                       Error = @Error,
                       EnviadoEn = @EnviadoEn
                 WHERE Id = @Id;
                """,
                destinatariosEnviados!.Select(Parametros),
                transaction,
                cancellationToken: cancellationToken));
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }

    public async Task<IReadOnlyList<EjecucionDestinatario>> ObtenerDestinatariosAsync(
        Guid ejecucionId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var rows = await connection.QueryAsync<DestinatarioRow>(
            """
            SELECT Id, EjecucionId, Nombre, Email, Enviado, Error, EnviadoEn
            FROM CO_RE_EJECUCION_DESTINATARIO
            WHERE EjecucionId = @EjecucionId
            ORDER BY Nombre;
            """,
            new { EjecucionId = ejecucionId.ToString("D") });

        return rows.Select(row => new EjecucionDestinatario
        {
            Id = Guid.Parse(row.Id),
            EjecucionId = Guid.Parse(row.EjecucionId),
            Nombre = row.Nombre,
            Email = row.Email,
            Enviado = row.Enviado != 0,
            Error = row.Error,
            EnviadoEn = Db.ParseIsoOpcional(row.EnviadoEn)
        }).ToList();
    }

    public async Task ReemplazarDestinatariosAsync(
        Guid ejecucionId,
        IReadOnlyList<EjecucionDestinatario> destinatarios,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await connection.ExecuteAsync(
            "DELETE FROM CO_RE_EJECUCION_DESTINATARIO WHERE EjecucionId = @EjecucionId;",
            new { EjecucionId = ejecucionId.ToString("D") },
            transaction);

        foreach (var destinatario in destinatarios)
        {
            await connection.ExecuteAsync(
                """
                INSERT INTO CO_RE_EJECUCION_DESTINATARIO
                    (Id, EjecucionId, Nombre, Email, Enviado, Error, EnviadoEn)
                VALUES
                    (@Id, @EjecucionId, @Nombre, @Email, @Enviado, @Error, @EnviadoEn);
                """,
                Parametros(destinatario),
                transaction);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<int> RecuperarInterrumpidasAsync(DateTime ahoraUtc, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        return await connection.ExecuteAsync(
            """
            UPDATE CO_RE_EJECUCION
               SET Estado = CASE WHEN Estado = @Enviando THEN @Error ELSE @EnCola END,
                   ProximoIntentoEn = CASE WHEN Estado = @Enviando THEN NULL ELSE @Ahora END,
                   ActualizadoEn = @Ahora,
                   UltimoError = CASE WHEN Estado = @Enviando
                                      THEN 'El envío se interrumpió. Comprueba la entrega antes de reintentar.'
                                      ELSE 'Procesamiento interrumpido por un reinicio del worker. Se reencola automáticamente.'
                                 END
             WHERE Estado IN (@GenerandoPdf, @Enviando);
            """,
            new
            {
                EnCola = (int)EstadoEjecucion.EnCola,
                GenerandoPdf = (int)EstadoEjecucion.GenerandoPdf,
                Enviando = (int)EstadoEjecucion.Enviando,
                Error = (int)EstadoEjecucion.Error,
                Ahora = Db.Iso(ahoraUtc)
            });
    }

    private static object Parametros(Ejecucion ejecucion) => new
    {
        Id = ejecucion.Id.ToString("D"),
        InformeId = ejecucion.InformeId.ToString("D"),
        PeriodoDesde = Db.Iso(ejecucion.PeriodoDesde),
        PeriodoHasta = Db.Iso(ejecucion.PeriodoHasta),
        Estado = (int)ejecucion.Estado,
        Origen = (int)ejecucion.Origen,
        ejecucion.Intentos,
        ejecucion.MaxIntentos,
        ejecucion.UltimoError,
        ejecucion.HtmlPath,
        ejecucion.PdfPath,
        ejecucion.ExcelPath,
        CreadoEn = Db.Iso(ejecucion.CreadoEn),
        ActualizadoEn = Db.Iso(ejecucion.ActualizadoEn),
        EnviadoEn = Db.Iso(ejecucion.EnviadoEn),
        AprobadoEn = Db.Iso(ejecucion.AprobadoEn),
        ProximoIntentoEn = Db.Iso(ejecucion.ProximoIntentoEn)
    };

    private static object Parametros(EjecucionDestinatario destinatario) => new
    {
        Id = destinatario.Id.ToString("D"),
        EjecucionId = destinatario.EjecucionId.ToString("D"),
        destinatario.Nombre,
        destinatario.Email,
        Enviado = destinatario.Enviado ? 1 : 0,
        destinatario.Error,
        EnviadoEn = Db.Iso(destinatario.EnviadoEn)
    };

    private static Ejecucion Map(EjecucionRow row) => new()
    {
        Id = Guid.Parse(row.Id),
        InformeId = Guid.Parse(row.InformeId),
        PeriodoDesde = Db.ParseIso(row.PeriodoDesde),
        PeriodoHasta = Db.ParseIso(row.PeriodoHasta),
        Estado = (EstadoEjecucion)row.Estado,
        Origen = (OrigenEjecucion)row.Origen,
        Intentos = row.Intentos,
        MaxIntentos = row.MaxIntentos,
        UltimoError = row.UltimoError,
        HtmlPath = row.HtmlPath,
        PdfPath = row.PdfPath,
        ExcelPath = row.ExcelPath,
        CreadoEn = Db.ParseIso(row.CreadoEn),
        ActualizadoEn = Db.ParseIso(row.ActualizadoEn),
        EnviadoEn = Db.ParseIsoOpcional(row.EnviadoEn),
        AprobadoEn = Db.ParseIsoOpcional(row.AprobadoEn),
        ProximoIntentoEn = Db.ParseIsoOpcional(row.ProximoIntentoEn)
    };

    private static EjecucionResumen MapResumen(EjecucionResumenRow row) => new(
        Guid.Parse(row.Id),
        Guid.Parse(row.InformeId),
        row.Informe,
        Guid.Parse(row.EmpresaId),
        row.Empresa,
        Db.ParseIso(row.PeriodoDesde),
        Db.ParseIso(row.PeriodoHasta),
        (EstadoEjecucion)row.Estado,
        (OrigenEjecucion)row.Origen,
        row.Intentos,
        row.MaxIntentos,
        row.UltimoError,
        Db.ParseIso(row.CreadoEn),
        Db.ParseIsoOpcional(row.EnviadoEn),
        row.TieneDocumentos != 0);

    private sealed class EjecucionRow
    {
        public string Id { get; set; } = string.Empty;
        public string InformeId { get; set; } = string.Empty;
        public string PeriodoDesde { get; set; } = string.Empty;
        public string PeriodoHasta { get; set; } = string.Empty;
        public int Estado { get; set; }
        public int Origen { get; set; }
        public int Intentos { get; set; }
        public int MaxIntentos { get; set; }
        public string? UltimoError { get; set; }
        public string? HtmlPath { get; set; }
        public string? PdfPath { get; set; }
        public string? ExcelPath { get; set; }
        public string CreadoEn { get; set; } = string.Empty;
        public string ActualizadoEn { get; set; } = string.Empty;
        public string? EnviadoEn { get; set; }
        public string? AprobadoEn { get; set; }
        public string? ProximoIntentoEn { get; set; }
    }

    private sealed class EjecucionResumenRow
    {
        public string Id { get; set; } = string.Empty;
        public string InformeId { get; set; } = string.Empty;
        public string Informe { get; set; } = string.Empty;
        public string EmpresaId { get; set; } = string.Empty;
        public string Empresa { get; set; } = string.Empty;
        public string PeriodoDesde { get; set; } = string.Empty;
        public string PeriodoHasta { get; set; } = string.Empty;
        public int Estado { get; set; }
        public int Origen { get; set; }
        public int Intentos { get; set; }
        public int MaxIntentos { get; set; }
        public string? UltimoError { get; set; }
        public string CreadoEn { get; set; } = string.Empty;
        public string? EnviadoEn { get; set; }
        public int TieneDocumentos { get; set; }
    }

    private sealed class TotalesRow
    {
        public int Total { get; set; }
        public int Pendientes { get; set; }
        public int Enviados { get; set; }
        public int Fallidos { get; set; }
        public int Cancelados { get; set; }
    }

    private sealed class DestinatarioRow
    {
        public string Id { get; set; } = string.Empty;
        public string EjecucionId { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int Enviado { get; set; }
        public string? Error { get; set; }
        public string? EnviadoEn { get; set; }
    }
}
