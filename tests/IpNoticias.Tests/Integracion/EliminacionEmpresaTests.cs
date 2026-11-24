using FluentAssertions;
using IpNoticias.Application.Abstractions;
using IpNoticias.Domain.Entities;
using IpNoticias.Infrastructure;
using IpNoticias.Infrastructure.Persistencia;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Data.Sqlite;

namespace IpNoticias.Tests.Integracion;

public sealed class EliminacionEmpresaTests
{
    [Fact]
    public async Task Elimina_empresa_sin_grupos()
    {
        await ConBaseTemporalAsync(async scope =>
        {
            var empresas = scope.ServiceProvider.GetRequiredService<IEmpresaRepository>();
            var empresa = CrearEmpresa();
            await empresas.CrearAsync(empresa);

            var resultado = await empresas.EliminarAsync(empresa.Id);

            resultado.Should().BeTrue();
            (await empresas.ObtenerPorIdAsync(empresa.Id)).Should().BeNull();
        });
    }

    [Fact]
    public async Task No_elimina_empresa_con_grupos_asociados()
    {
        await ConBaseTemporalAsync(async scope =>
        {
            var empresas = scope.ServiceProvider.GetRequiredService<IEmpresaRepository>();
            var grupos = scope.ServiceProvider.GetRequiredService<IGrupoRepository>();
            var empresa = CrearEmpresa();
            var grupo = new GrupoContacto
            {
                Id = Guid.NewGuid(),
                EmpresaId = empresa.Id,
                Nombre = "Grupo protegido",
                CreadoEn = DateTime.UtcNow
            };
            await empresas.CrearAsync(empresa);
            await grupos.CrearAsync(grupo);

            var resultado = await empresas.EliminarAsync(empresa.Id);

            resultado.Should().BeFalse();
            (await empresas.ObtenerPorIdAsync(empresa.Id)).Should().NotBeNull();
            (await grupos.ObtenerPorIdAsync(grupo.Id)).Should().NotBeNull();
        });
    }

    [Fact]
    public async Task Devuelve_falso_para_empresa_inexistente()
    {
        await ConBaseTemporalAsync(async scope =>
        {
            var empresas = scope.ServiceProvider.GetRequiredService<IEmpresaRepository>();

            var resultado = await empresas.EliminarAsync(Guid.NewGuid());

            resultado.Should().BeFalse();
        });
    }

    [Fact]
    public async Task Conserva_grupos_y_destinatarios_cuando_la_empresa_no_puede_eliminarse()
    {
        await ConBaseTemporalAsync(async scope =>
        {
            var empresas = scope.ServiceProvider.GetRequiredService<IEmpresaRepository>();
            var grupos = scope.ServiceProvider.GetRequiredService<IGrupoRepository>();
            var empresa = CrearEmpresa();
            var grupo = new GrupoContacto
            {
                Id = Guid.NewGuid(),
                EmpresaId = empresa.Id,
                Nombre = "Grupo con destinatario",
                CreadoEn = DateTime.UtcNow
            };
            var destinatario = new Destinatario
            {
                Id = Guid.NewGuid(),
                GrupoId = grupo.Id,
                Nombre = "Destinatario protegido",
                Email = "protegido@ipnoticias.test"
            };
            await empresas.CrearAsync(empresa);
            await grupos.CrearAsync(grupo);
            await grupos.CrearDestinatarioAsync(destinatario);

            (await empresas.EliminarAsync(empresa.Id)).Should().BeFalse();

            (await empresas.ObtenerPorIdAsync(empresa.Id)).Should().NotBeNull();
            (await grupos.ObtenerPorIdAsync(grupo.Id)).Should().NotBeNull();
            (await grupos.ObtenerDestinatarioAsync(destinatario.Id)).Should().NotBeNull();
        });
    }

    private static Empresa CrearEmpresa() => new()
    {
        Id = Guid.NewGuid(),
        Nombre = $"Empresa de prueba {Guid.NewGuid():N}",
        CreadoEn = DateTime.UtcNow
    };

    private static async Task ConBaseTemporalAsync(Func<AsyncServiceScope, Task> prueba)
    {
        var root = Path.Combine(Path.GetTempPath(), "IpNoticiasTests", Guid.NewGuid().ToString("N"));
        await using var provider = CrearProveedor(root);
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<InicializadorDatos>().InicializarAsync();

        try
        {
            await prueba(scope);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            EliminarDirectorio(root);
        }
    }

    private static ServiceProvider CrearProveedor(string root)
    {
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Datos:Root"] = root,
                ["Seed:Habilitado"] = "false"
            })
            .Build();
        var servicios = new ServiceCollection();
        servicios.AddLogging(opciones => opciones.SetMinimumLevel(LogLevel.Warning));
        servicios.AgregarInfraestructura(configuracion);
        return servicios.BuildServiceProvider();
    }

    private static void EliminarDirectorio(string ruta)
    {
        if (Directory.Exists(ruta))
        {
            Directory.Delete(ruta, recursive: true);
        }
    }
}
