using FluentAssertions;
using IpNoticias.Infrastructure.Configuracion;
using IpNoticias.Infrastructure.Correo;
using Microsoft.Extensions.Logging.Abstractions;

namespace IpNoticias.Tests.Infrastructure;

public sealed class SmtpEmailSenderTests
{
    [Fact]
    public async Task Sin_credenciales_falla_sin_generar_archivos_eml()
    {
        var opciones = new OpcionesSmtp
        {
            User = string.Empty,
            Password = string.Empty,
            FromEmail = string.Empty
        };
        var sender = new SmtpEmailSender(opciones, NullLogger<SmtpEmailSender>.Instance);
        var archivosAntes = ObtenerArchivosEml();

        var accion = () => sender.EnviarAsync(CorreoDePrueba());

        var excepcion = await accion.Should().ThrowAsync<InvalidOperationException>();
        excepcion.Which.Message.Should().Contain("configuración SMTP está incompleta");
        ObtenerArchivosEml().Should().BeEquivalentTo(archivosAntes);
    }

    [Fact]
    public async Task GuardarEnDisco_no_simula_ni_crea_eml()
    {
        var opciones = new OpcionesSmtp
        {
            User = "usuario@example.test",
            Password = "no-es-un-secreto-real",
            FromEmail = "usuario@example.test",
            GuardarEnDisco = true
        };
        var sender = new SmtpEmailSender(opciones, NullLogger<SmtpEmailSender>.Instance);

        var accion = () => sender.EnviarAsync(CorreoDePrueba());

        var excepcion = await accion.Should().ThrowAsync<InvalidOperationException>();
        excepcion.Which.Message.Should().Contain("GuardarEnDisco");
    }

    [Fact]
    public async Task Destinatario_invalido_falla_antes_de_intentar_conectar()
    {
        var opciones = new OpcionesSmtp
        {
            Host = "127.0.0.1",
            Port = 1,
            User = "usuario@example.test",
            Password = "no-es-un-secreto-real",
            FromEmail = "usuario@example.test"
        };
        var sender = new SmtpEmailSender(opciones, NullLogger<SmtpEmailSender>.Instance);

        var accion = () => sender.EnviarAsync(CorreoDePrueba("correo-no-valido"));

        var excepcion = await accion.Should().ThrowAsync<FormatException>();
        excepcion.Which.Message.Should().Contain("correo-no-valido");
    }

    private static IpNoticias.Application.Abstractions.CorreoSalida CorreoDePrueba(
        string destinatario = "destino@example.test")
        => new(
            "Informe de prueba",
            "<p>Contenido</p>",
            [destinatario],
            []);

    private static IReadOnlyCollection<string> ObtenerArchivosEml()
        => Directory.GetFiles(AppContext.BaseDirectory, "*.eml", SearchOption.AllDirectories);
}
