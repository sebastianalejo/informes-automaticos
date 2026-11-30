using Dapper;
using IpNoticias.Application.Abstractions;
using IpNoticias.Domain.Entities;

namespace IpNoticias.Infrastructure.Persistencia.Repositorios;

public sealed class EmpresaRepository : IEmpresaRepository
{
    private readonly ISqliteConnectionFactory _factory;

    public EmpresaRepository(ISqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<IReadOnlyList<Empresa>> ObtenerTodasAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var rows = await connection.QueryAsync<EmpresaRow>(
            "SELECT Id, Nombre, Activa, CreadoEn FROM CO_MA_EMPRESA ORDER BY Nombre;");
        return rows.Select(Map).ToList();
    }

    public async Task<Empresa?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<EmpresaRow>(
            "SELECT Id, Nombre, Activa, CreadoEn FROM CO_MA_EMPRESA WHERE Id = @Id;",
            new { Id = id.ToString("D") });
        return row is null ? null : Map(row);
    }

    public async Task<int> ContarAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM CO_MA_EMPRESA;");
    }

    public async Task CrearAsync(Empresa empresa, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        await connection.ExecuteAsync(
            """
            INSERT INTO CO_MA_EMPRESA (Id, Nombre, Activa, CreadoEn)
            VALUES (@Id, @Nombre, @Activa, @CreadoEn);
            """,
            new
            {
                Id = empresa.Id.ToString("D"),
                empresa.Nombre,
                Activa = empresa.Activa ? 1 : 0,
                CreadoEn = Db.Iso(empresa.CreadoEn)
            });
    }

    public async Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.AbrirAsync(cancellationToken);
        var filasAfectadas = await connection.ExecuteAsync(
            """
            DELETE FROM CO_MA_EMPRESA
            WHERE Id = @Id
              AND NOT EXISTS (
                  SELECT 1
                  FROM CO_MA_GRUPO_CONTACTO
                  WHERE EmpresaId = @Id);
            """,
            new { Id = id.ToString("D") });

        return filasAfectadas > 0;
    }

    private static Empresa Map(EmpresaRow row) => new()
    {
        Id = Guid.Parse(row.Id),
        Nombre = row.Nombre,
        Activa = row.Activa != 0,
        CreadoEn = Db.ParseIso(row.CreadoEn)
    };

    private sealed class EmpresaRow
    {
        public string Id { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int Activa { get; set; }
        public string CreadoEn { get; set; } = string.Empty;
    }
}
