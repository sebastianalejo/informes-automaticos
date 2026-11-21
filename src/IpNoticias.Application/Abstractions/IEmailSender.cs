namespace IpNoticias.Application.Abstractions;

public sealed record ArchivoAdjunto(string Nombre, string MimeType, byte[] Contenido);

public sealed record CorreoSalida(
    string Asunto,
    string Html,
    IReadOnlyList<string> Destinatarios,
    IReadOnlyList<ArchivoAdjunto> Adjuntos);

public interface IEmailSender
{
    Task EnviarAsync(CorreoSalida correo, CancellationToken cancellationToken = default);
}
