using System.Text;
using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using IpNoticias.Infrastructure.Configuracion;

namespace IpNoticias.Infrastructure.Persistencia;

/// <summary>Crea el esquema SQLite y carga los datos de demostración.</summary>
public sealed class InicializadorDatos
{
    private const string RecursoSchema = "IpNoticias.Infrastructure.Schema.schema.sql";
    private const string ClaveSeed = "seed_v1";

    private readonly ISqliteConnectionFactory _factory;
    private readonly RutasApp _rutas;
    private readonly OpcionesSeed _opcionesSeed;
    private readonly TimeZoneInfo _zona;
    private readonly ILogger<InicializadorDatos> _logger;

    public InicializadorDatos(
        ISqliteConnectionFactory factory,
        RutasApp rutas,
        OpcionesSeed opcionesSeed,
        TimeZoneInfo zona,
        ILogger<InicializadorDatos> logger)
    {
        _factory = factory;
        _rutas = rutas;
        _opcionesSeed = opcionesSeed;
        _zona = zona;
        _logger = logger;
    }

    public async Task InicializarAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_rutas.Root);

        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await connection.ExecuteAsync(LeerSchema());
        await ActualizarEsquemaPlantillasAsync(connection);

        _logger.LogInformation("Base de datos SQLite: {Ruta}", _rutas.DatabasePath);
        _logger.LogInformation("Almacenamiento de informes: {Ruta}", _rutas.StorageRoot);

        if (!_opcionesSeed.Habilitado)
        {
            return;
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var insertado = await connection.ExecuteAsync(
            $"INSERT OR IGNORE INTO CO_MA_META (Clave, Valor) VALUES ('{ClaveSeed}', '1');",
            transaction: transaction);

        if (insertado == 1)
        {
            await DatosSemilla.SembrarAsync(
                connection,
                transaction,
                ObtenerEmailDestino(),
                _zona,
                cancellationToken);
            _logger.LogInformation("Datos de demostración cargados (empresas, informes y menciones).");
        }

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Borra todos los datos y vuelve a sembrarlos. Se usa en la demo para reiniciar el escenario.</summary>
    public async Task ReiniciarAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        const string borrado = """
            DELETE FROM CO_RE_EJECUCION_DESTINATARIO;
            DELETE FROM CO_RE_EJECUCION;
            DELETE FROM CO_RE_PROGRAMACION;
            DELETE FROM CO_RE_INFORME;
            DELETE FROM CO_MA_MENCION;
            DELETE FROM CO_MA_DESTINATARIO;
            DELETE FROM CO_MA_GRUPO_CONTACTO;
            DELETE FROM CO_MA_PLANTILLA;
            DELETE FROM CO_MA_EMPRESA;
            DELETE FROM CO_MA_SERVICIO;
            DELETE FROM CO_MA_META;
            """;

        await connection.ExecuteAsync(borrado, transaction: transaction);
        await connection.ExecuteAsync(
            $"INSERT INTO CO_MA_META (Clave, Valor) VALUES ('{ClaveSeed}', '1');",
            transaction: transaction);

        await DatosSemilla.SembrarAsync(
            connection,
            transaction,
            ObtenerEmailDestino(),
            _zona,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        _logger.LogInformation("Datos de demostración reiniciados.");
    }

    private string ObtenerEmailDestino()
        => string.IsNullOrWhiteSpace(_opcionesSeed.EmailDestino)
            ? "demo@ipnoticias.test"
            : _opcionesSeed.EmailDestino.Trim();

    private static string LeerSchema()
    {
        var assembly = typeof(InicializadorDatos).Assembly;
        using var stream = assembly.GetManifestResourceStream(RecursoSchema)
            ?? throw new InvalidOperationException($"No se encontró el recurso embebido '{RecursoSchema}'.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private static async Task ActualizarEsquemaPlantillasAsync(Microsoft.Data.Sqlite.SqliteConnection connection)
    {
        var columnas = (await connection.QueryAsync<ColumnaSchema>("PRAGMA table_info(CO_MA_PLANTILLA);"))
            .Select(c => c.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!columnas.Contains("ClavePlantilla"))
            await connection.ExecuteAsync("ALTER TABLE CO_MA_PLANTILLA ADD COLUMN ClavePlantilla TEXT;");
        if (!columnas.Contains("Descripcion"))
            await connection.ExecuteAsync("ALTER TABLE CO_MA_PLANTILLA ADD COLUMN Descripcion TEXT NOT NULL DEFAULT '';");
        if (!columnas.Contains("ActualizadoEn"))
            await connection.ExecuteAsync("ALTER TABLE CO_MA_PLANTILLA ADD COLUMN ActualizadoEn TEXT;");

        await connection.ExecuteAsync("""
            UPDATE CO_MA_PLANTILLA
            SET ClavePlantilla = COALESCE(ClavePlantilla, Id),
                ActualizadoEn = COALESCE(ActualizadoEn, CreadoEn),
                Descripcion = COALESCE(Descripcion, '');
            """);
        await connection.ExecuteAsync(
            "CREATE INDEX IF NOT EXISTS IX_PLANTILLA_CLAVE ON CO_MA_PLANTILLA (ClavePlantilla, Version);");
    }

    private sealed class ColumnaSchema
    {
        public string Name { get; set; } = string.Empty;
    }
}
