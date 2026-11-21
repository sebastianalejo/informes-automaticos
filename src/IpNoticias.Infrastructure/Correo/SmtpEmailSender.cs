using IpNoticias.Application.Abstractions;
using IpNoticias.Infrastructure.Configuracion;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace IpNoticias.Infrastructure.Correo;

/// <summary>
/// Envía los informes por SMTP (Gmail con contraseña de aplicación).
/// Si no hay credenciales configuradas, guarda el correo como .eml para probar el flujo sin enviar.
/// </summary>
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly OpcionesSmtp _opciones;
    private readonly RutasApp _rutas;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(
        OpcionesSmtp opciones,
        RutasApp rutas,
        ILogger<SmtpEmailSender> logger)
    {
        _opciones = opciones;
        _rutas = rutas;
        _logger = logger;
    }

    public async Task EnviarAsync(CorreoSalida correo, CancellationToken cancellationToken = default)
    {
        var mensaje = ConstruirMensaje(correo);

        if (_opciones.GuardarEnDisco || !_opciones.TieneCredenciales)
        {
            Directory.CreateDirectory(_rutas.OutboxRoot);
            var archivo = Path.Combine(
                _rutas.OutboxRoot,
                $"correo_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}.eml");

            await using var stream = File.Create(archivo);
            await mensaje.WriteToAsync(stream, cancellationToken);

            _logger.LogWarning(
                "SMTP en modo simulación: el correo '{Asunto}' se guardó en {Archivo}. " +
                "Configure Smtp:User, Smtp:Password y Smtp:FromEmail para enviar por Gmail.",
                correo.Asunto,
                archivo);
            return;
        }

        using var cliente = new SmtpClient { Timeout = 30000 };
        var seguridad = _opciones.UseStartTls
            ? SecureSocketOptions.StartTls
            : SecureSocketOptions.None;

        await cliente.ConnectAsync(_opciones.Host, _opciones.Port, seguridad, cancellationToken);
        await cliente.AuthenticateAsync(_opciones.User, _opciones.Password, cancellationToken);
        await cliente.SendAsync(mensaje, cancellationToken);
        await cliente.DisconnectAsync(quit: true, cancellationToken);

        _logger.LogInformation(
            "Correo '{Asunto}' enviado a {Destinatarios} destinatario(s) vía {Host}:{Puerto}.",
            correo.Asunto,
            correo.Destinatarios.Count,
            _opciones.Host,
            _opciones.Port);
    }

    private MimeMessage ConstruirMensaje(CorreoSalida correo)
    {
        var mensaje = new MimeMessage();
        var fromEmail = string.IsNullOrWhiteSpace(_opciones.FromEmail)
            ? "cores@ipnoticias.local"
            : _opciones.FromEmail;
        var fromName = string.IsNullOrWhiteSpace(_opciones.FromName)
            ? "CORES · IP Noticias"
            : _opciones.FromName;

        mensaje.From.Add(new MailboxAddress(fromName, fromEmail));
        mensaje.To.Add(new MailboxAddress(fromName, fromEmail));

        foreach (var destinatario in correo.Destinatarios.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            mensaje.Bcc.Add(MailboxAddress.Parse(destinatario));
        }

        mensaje.Subject = correo.Asunto;

        var builder = new BodyBuilder { HtmlBody = correo.Html };
        foreach (var adjunto in correo.Adjuntos)
        {
            builder.Attachments.Add(
                adjunto.Nombre,
                adjunto.Contenido,
                ContentType.Parse(adjunto.MimeType));
        }

        mensaje.Body = builder.ToMessageBody();
        return mensaje;
    }
}
