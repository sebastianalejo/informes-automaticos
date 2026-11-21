using System.Text;
using FluentAssertions;
using IpNoticias.Application;
using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Models;
using IpNoticias.Application.Servicios;
using IpNoticias.Domain.Enums;
using IpNoticias.Infrastructure;
using IpNoticias.Infrastructure.Persistencia;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace IpNoticias.Tests.Integracion;

public sealed class FlujoCompletoTests
{
    [Fact]
    public async Task Genera_envia_y_aprueba_informes_de_punta_a_punta()
    {
        var root = Path.Combine(Path.GetTempPath(), "IpNoticiasTests", Guid.NewGuid().ToString("N"));
        ServiceProvider? provider = null;

        try
        {
            var configuracion = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Datos:Root"] = root,
                    ["Seed:Habilitado"] = "true",
                    ["Seed:EmailDestino"] = "pruebas@ipnoticias.test",
                    ["Procesamiento:MaxIntentos"] = "3",
                    ["Procesamiento:IntervaloSegundos"] = "1",
                    ["ZonaHoraria"] = "America/Lima"
                })
                .Build();

            var email = new EmailFalso();
            var servicios = new ServiceCollection();
            servicios.AddLogging(opciones => opciones.SetMinimumLevel(LogLevel.Warning));
            servicios.AgregarInfraestructura(configuracion);
            servicios.AgregarAplicacion();
            servicios.AddSingleton<IEmailSender>(email);

            provider = servicios.BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();

            var inicializador = scope.ServiceProvider.GetRequiredService<InicializadorDatos>();
            await inicializador.InicializarAsync();

            var informes = await scope.ServiceProvider
                .GetRequiredService<IInformeRepository>()
                .ObtenerResumenesAsync();

            informes.Should().HaveCount(3);

            var diario = informes.Single(i =>
                i.Periodicidad == Periodicidad.Diario &&
                i.Empresa.StartsWith("Grupo Andino", StringComparison.Ordinal));
            var mensual = informes.Single(i => i.RequiereRevision);

            var ejecuciones = scope.ServiceProvider.GetRequiredService<ServicioEjecuciones>();
            var procesador = scope.ServiceProvider.GetRequiredService<ProcesadorEjecucion>();
            var repositorioEjecuciones = scope.ServiceProvider.GetRequiredService<IEjecucionRepository>();
            var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();

            var ejecucionDiariaId = await ejecuciones.EjecutarAhoraAsync(diario.Id, null, null);
            var resultadoDiario = await procesador.ProcesarAsync(ejecucionDiariaId);

            resultadoDiario.Resultado.Should().Be(ResultadoProcesamiento.Enviado);
            email.Correos.Should().ContainSingle();
            email.Correos[0].Destinatarios.Should().ContainSingle()
                .Which.Should().Be("pruebas@ipnoticias.test");
            email.Correos[0].Adjuntos.Should().HaveCount(2);
            email.Correos[0].Html.Should().Contain("Grupo Andino");

            var destinatariosDiarios = await repositorioEjecuciones
                .ObtenerDestinatariosAsync(ejecucionDiariaId);
            destinatariosDiarios.Should().HaveCount(3);
            destinatariosDiarios.Should().OnlyContain(d => d.Enviado);

            var diaria = await repositorioEjecuciones.ObtenerPorIdAsync(ejecucionDiariaId);
            diaria.Should().NotBeNull();
            diaria!.Estado.Should().Be(EstadoEjecucion.Enviado);
            diaria.TieneDocumentos.Should().BeTrue();
            storage.Existe(diaria.PdfPath!).Should().BeTrue();
            storage.Existe(diaria.ExcelPath!).Should().BeTrue();
            storage.Existe(diaria.HtmlPath!).Should().BeTrue();

            var pdf = await storage.LeerAsync(diaria.PdfPath!);
            pdf.Should().NotBeNull();
            Encoding.ASCII.GetString(pdf!, 0, 4).Should().Be("%PDF");

            var ejecucionMensualId = await ejecuciones.EjecutarAhoraAsync(mensual.Id, null, null);
            var generacionMensual = await procesador.ProcesarAsync(ejecucionMensualId);

            generacionMensual.Resultado.Should().Be(ResultadoProcesamiento.PendienteRevision);
            email.Correos.Should().ContainSingle();

            var mensualPendiente = await repositorioEjecuciones.ObtenerPorIdAsync(ejecucionMensualId);
            mensualPendiente!.Estado.Should().Be(EstadoEjecucion.PendienteRevision);
            mensualPendiente.EnviadoEn.Should().BeNull();

            await ejecuciones.AprobarAsync(ejecucionMensualId);
            var envioMensual = await procesador.ProcesarAsync(ejecucionMensualId);

            envioMensual.Resultado.Should().Be(ResultadoProcesamiento.Enviado);
            email.Correos.Should().HaveCount(2);
            email.Correos[1].Destinatarios.Should().ContainSingle()
                .Which.Should().Be("pruebas@ipnoticias.test");

            var destinatariosMensuales = await repositorioEjecuciones
                .ObtenerDestinatariosAsync(ejecucionMensualId);
            destinatariosMensuales.Should().HaveCount(2);
            destinatariosMensuales.Should().OnlyContain(d => d.Enviado);

            var mensualEnviada = await repositorioEjecuciones.ObtenerPorIdAsync(ejecucionMensualId);
            mensualEnviada!.Estado.Should().Be(EstadoEjecucion.Enviado);
            mensualEnviada.EnviadoEn.Should().NotBeNull();
        }
        finally
        {
            if (provider is not null)
            {
                await provider.DisposeAsync();
            }

            SqliteConnection.ClearAllPools();
            EliminarDirectorio(root);
        }
    }

    private static void EliminarDirectorio(string ruta)
    {
        if (!Directory.Exists(ruta))
        {
            return;
        }

        for (var intento = 0; intento < 5; intento++)
        {
            try
            {
                Directory.Delete(ruta, recursive: true);
                return;
            }
            catch (IOException)
            {
                Thread.Sleep(200);
            }
            catch (UnauthorizedAccessException)
            {
                Thread.Sleep(200);
            }
        }
    }

    private sealed class EmailFalso : IEmailSender
    {
        public List<CorreoSalida> Correos { get; } = [];

        public Task EnviarAsync(CorreoSalida correo, CancellationToken cancellationToken = default)
        {
            Correos.Add(correo);
            return Task.CompletedTask;
        }
    }
}
