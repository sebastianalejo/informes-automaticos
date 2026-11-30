using IpNoticias.Application.Abstractions;
using IpNoticias.Infrastructure.Configuracion;
using System.Net.Mail;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;
using MailKitSmtpClient = MailKit.Net.Smtp.SmtpClient;

namespace IpNoticias.Infrastructure.Correo;

/// <summary>
/// Envía los informes por SMTP (Gmail con contraseña de aplicación).
/// </summary>
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly OpcionesSmtp _opciones;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(
        OpcionesSmtp opciones,
        ILogger<SmtpEmailSender> logger)
    {
        _opciones = opciones;
        _logger = logger;
    }

    public async Task EnviarAsync(CorreoSalida correo, CancellationToken cancellationToken = default)
    {
        if (_opciones.GuardarEnDisco)
        {
            throw new InvalidOperationException(
                "El envío SMTP está deshabilitado porque Smtp:GuardarEnDisco está activado. " +
                "Desactive esta opción para enviar por SMTP.");
        }

        if (!_opciones.TieneCredenciales)
        {
            throw new InvalidOperationException(
                "La configuración SMTP está incompleta. Configure Smtp:User, Smtp:Password y Smtp:FromEmail.");
        }

        ValidarDestinatarios(correo.Destinatarios);
        var mensaje = ConstruirMensaje(correo);

        using var cliente = new MailKitSmtpClient { Timeout = 30000 };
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

    private static void ValidarDestinatarios(IEnumerable<string> destinatarios)
    {
        foreach (var destinatario in destinatarios.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var direccion = new MailAddress(destinatario.Trim());
                if (!string.Equals(direccion.Address, destinatario.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    throw new FormatException();
                }
            }
            catch (FormatException)
            {
                throw new FormatException($"La dirección de correo no es válida: '{destinatario}'.");
            }
        }
    }
}
