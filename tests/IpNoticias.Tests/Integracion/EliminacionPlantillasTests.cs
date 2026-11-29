using FluentAssertions;
using IpNoticias.Application;
using IpNoticias.Application.Abstractions;
using IpNoticias.Domain.Entities;
using IpNoticias.Infrastructure;
using IpNoticias.Infrastructure.Persistencia;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace IpNoticias.Tests.Integracion;

public sealed class EliminacionPlantillasTests
{
    [Fact]
    public async Task Elimina_la_plantilla_y_todas_sus_versiones_si_no_tiene_dependencias()
    {
        var root = Path.Combine(Path.GetTempPath(), "IpNoticiasTests", Guid.NewGuid().ToString("N"));
        ServiceProvider? provider = null;

        try
        {
            provider = CrearProvider(root, seedHabilitado: false);
            await using var scope = provider.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<InicializadorDatos>().InicializarAsync();
            var repositorio = scope.ServiceProvider.GetRequiredService<IPlantillaRepository>();
            var clave = Guid.NewGuid();
            var ahora = DateTime.UtcNow;

            await repositorio.CrearAsync(CrearVersion(clave, clave, 1, ahora));
            await repositorio.CrearAsync(CrearVersion(Guid.NewGuid(), clave, 2, ahora.AddMinutes(1)));

            await repositorio.EliminarAsync(clave);

            (await repositorio.ObtenerVersionesAsync(clave)).Should().BeEmpty();
        }
        finally
        {
            if (provider is not null)
                await provider.DisposeAsync();
            SqliteConnection.ClearAllPools();
            EliminarDirectorio(root);
        }
    }

    [Fact]
    public async Task Rechaza_eliminar_una_plantilla_usada_por_un_informe()
    {
        var root = Path.Combine(Path.GetTempPath(), "IpNoticiasTests", Guid.NewGuid().ToString("N"));
        ServiceProvider? provider = null;

        try
        {
            provider = CrearProvider(root, seedHabilitado: true);
            await using var scope = provider.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<InicializadorDatos>().InicializarAsync();
            var plantillas = await scope.ServiceProvider.GetRequiredService<IPlantillaRepository>().ObtenerTodasAsync();
            plantillas.Should().ContainSingle();
            var plantilla = plantillas.Single();
            var repositorio = scope.ServiceProvider.GetRequiredService<IPlantillaRepository>();

            var excepcion = await Assert.ThrowsAsync<InvalidOperationException>(
                () => repositorio.EliminarAsync(plantilla.ClavePlantilla));

            excepcion.Message.Should().Contain("informe");
            (await repositorio.ObtenerVersionesAsync(plantilla.ClavePlantilla)).Should().NotBeEmpty();
        }
        finally
        {
            if (provider is not null)
                await provider.DisposeAsync();
            SqliteConnection.ClearAllPools();
            EliminarDirectorio(root);
        }
    }

    private static Plantilla CrearVersion(Guid id, Guid clave, int version, DateTime creadoEn) => new()
    {
        Id = id,
        ClavePlantilla = clave,
        Nombre = "Plantilla de prueba",
        Descripcion = "Prueba de eliminación",
        Version = version,
        Html = $"<p>Versión {version}</p>",
        Activa = true,
        CreadoEn = creadoEn,
        ActualizadoEn = creadoEn
    };

    private static ServiceProvider CrearProvider(string root, bool seedHabilitado)
    {
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Datos:Root"] = root,
                ["Seed:Habilitado"] = seedHabilitado.ToString(),
                ["Seed:EmailDestino"] = "pruebas@ipnoticias.test",
                ["ZonaHoraria"] = "America/Lima"
            })
            .Build();
        var servicios = new ServiceCollection();
        servicios.AddLogging(opciones => opciones.SetMinimumLevel(LogLevel.Warning));
        servicios.AgregarInfraestructura(configuracion);
        servicios.AgregarAplicacion();
        return servicios.BuildServiceProvider();
    }

    private static void EliminarDirectorio(string ruta)
    {
        if (Directory.Exists(ruta))
            Directory.Delete(ruta, recursive: true);
    }
}
