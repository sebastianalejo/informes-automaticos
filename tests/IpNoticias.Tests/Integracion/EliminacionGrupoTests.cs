using FluentAssertions;
using IpNoticias.Application.Abstractions;
using IpNoticias.Domain.Entities;
using IpNoticias.Infrastructure;
using IpNoticias.Infrastructure.Persistencia;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace IpNoticias.Tests.Integracion;

public sealed class EliminacionGrupoTests
{
    [Fact]
    public async Task Elimina_grupo_sin_destinatarios_y_conserva_la_empresa()
    {
        await ConBaseTemporalAsync(async scope =>
        {
            var empresas = scope.ServiceProvider.GetRequiredService<IEmpresaRepository>();
            var grupos = scope.ServiceProvider.GetRequiredService<IGrupoRepository>();
            var empresa = CrearEmpresa();
            var grupo = CrearGrupo(empresa.Id);
            await empresas.CrearAsync(empresa);
            await grupos.CrearAsync(grupo);

            var resultado = await grupos.EliminarAsync(grupo.Id);

            resultado.Should().BeTrue();
            (await grupos.ObtenerPorIdAsync(grupo.Id)).Should().BeNull();
            (await empresas.ObtenerPorIdAsync(empresa.Id)).Should().NotBeNull();
        });
    }

    [Fact]
    public async Task No_elimina_grupo_con_destinatarios_asociados()
    {
        await ConBaseTemporalAsync(async scope =>
        {
            var empresas = scope.ServiceProvider.GetRequiredService<IEmpresaRepository>();
            var grupos = scope.ServiceProvider.GetRequiredService<IGrupoRepository>();
            var empresa = CrearEmpresa();
            var grupo = CrearGrupo(empresa.Id);
            var destinatario = CrearDestinatario(grupo.Id);
            await empresas.CrearAsync(empresa);
            await grupos.CrearAsync(grupo);
            await grupos.CrearDestinatarioAsync(destinatario);

            var resultado = await grupos.EliminarAsync(grupo.Id);

            resultado.Should().BeFalse();
            (await grupos.ObtenerPorIdAsync(grupo.Id)).Should().NotBeNull();
            (await grupos.ObtenerDestinatarioAsync(destinatario.Id)).Should().NotBeNull();
            (await empresas.ObtenerPorIdAsync(empresa.Id)).Should().NotBeNull();
        });
    }

    [Fact]
    public async Task Devuelve_falso_para_grupo_inexistente()
    {
        await ConBaseTemporalAsync(async scope =>
        {
            var grupos = scope.ServiceProvider.GetRequiredService<IGrupoRepository>();

            var resultado = await grupos.EliminarAsync(Guid.NewGuid());

            resultado.Should().BeFalse();
        });
    }

    [Fact]
    public async Task Conserva_destinatarios_cuando_la_eliminacion_esta_bloqueada()
    {
        await ConBaseTemporalAsync(async scope =>
        {
            var empresas = scope.ServiceProvider.GetRequiredService<IEmpresaRepository>();
            var grupos = scope.ServiceProvider.GetRequiredService<IGrupoRepository>();
            var empresa = CrearEmpresa();
            var grupo = CrearGrupo(empresa.Id);
            var destinatario = CrearDestinatario(grupo.Id);
            await empresas.CrearAsync(empresa);
            await grupos.CrearAsync(grupo);
            await grupos.CrearDestinatarioAsync(destinatario);

            (await grupos.EliminarAsync(grupo.Id)).Should().BeFalse();

            var destinatarios = await grupos.ObtenerDestinatariosAsync(grupo.Id);
            destinatarios.Should().ContainSingle(item => item.Id == destinatario.Id);
        });
    }

    [Fact]
    public async Task Permite_eliminar_la_empresa_despues_de_eliminar_su_grupo()
    {
        await ConBaseTemporalAsync(async scope =>
        {
            var empresas = scope.ServiceProvider.GetRequiredService<IEmpresaRepository>();
            var grupos = scope.ServiceProvider.GetRequiredService<IGrupoRepository>();
            var empresa = CrearEmpresa();
            var grupo = CrearGrupo(empresa.Id);
            await empresas.CrearAsync(empresa);
            await grupos.CrearAsync(grupo);

            (await grupos.EliminarAsync(grupo.Id)).Should().BeTrue();
            (await empresas.EliminarAsync(empresa.Id)).Should().BeTrue();
            (await empresas.ObtenerPorIdAsync(empresa.Id)).Should().BeNull();
        });
    }

    private static Empresa CrearEmpresa() => new()
    {
        Id = Guid.NewGuid(),
        Nombre = $"Empresa de prueba {Guid.NewGuid():N}",
        CreadoEn = DateTime.UtcNow
    };

    private static GrupoContacto CrearGrupo(Guid empresaId) => new()
    {
        Id = Guid.NewGuid(),
        EmpresaId = empresaId,
        Nombre = $"Grupo de prueba {Guid.NewGuid():N}",
        CreadoEn = DateTime.UtcNow
    };

    private static Destinatario CrearDestinatario(Guid grupoId) => new()
    {
        Id = Guid.NewGuid(),
        GrupoId = grupoId,
        Nombre = "Destinatario protegido",
        Email = "protegido@ipnoticias.test"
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
