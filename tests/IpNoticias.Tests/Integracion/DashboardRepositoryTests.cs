using FluentAssertions;
using IpNoticias.Application;
using IpNoticias.Application.Abstractions;
using IpNoticias.Infrastructure;
using IpNoticias.Infrastructure.Persistencia;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace IpNoticias.Tests.Integracion;

public sealed class DashboardRepositoryTests
{
    [Fact]
    public async Task Obtiene_los_totales_del_dashboard_sin_limitar_el_conteo()
    {
        var root = Path.Combine(Path.GetTempPath(), "IpNoticiasTests", Guid.NewGuid().ToString("N"));
        ServiceProvider? provider = null;
        AsyncServiceScope? scope = null;
        try
        {
            var configuracion = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Datos:Root"] = root,
                    ["Seed:Habilitado"] = "true",
                    ["Seed:EmailDestino"] = "pruebas@ipnoticias.test"
                })
                .Build();
            var servicios = new ServiceCollection();
            servicios.AddLogging(opciones => opciones.SetMinimumLevel(LogLevel.Warning));
            servicios.AgregarInfraestructura(configuracion);
            servicios.AgregarAplicacion();
            provider = servicios.BuildServiceProvider();
            scope = provider.CreateAsyncScope();
            await scope.Value.ServiceProvider.GetRequiredService<InicializadorDatos>().InicializarAsync();

            var resumen = await scope.Value.ServiceProvider.GetRequiredService<IDashboardRepository>().ObtenerResumenAsync();

            resumen.TotalInformes.Should().Be(3);
            resumen.InformesActivos.Should().BeInRange(0, resumen.TotalInformes);
            resumen.EjecucionesPendientes.Should().Be(0);
            resumen.EjecucionesEnviadas.Should().Be(0);
            resumen.EjecucionesConErrores.Should().Be(0);
            resumen.ActividadReciente.Should().BeEmpty();
        }
        finally
        {
            if (scope is not null) await scope.Value.DisposeAsync();
            if (provider is not null) await provider.DisposeAsync();
            try
            {
                if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }
}
