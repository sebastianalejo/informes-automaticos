namespace IpNoticias.Infrastructure.Configuracion;

public sealed class OpcionesSmtp
{
    public string Host { get; set; } = "smtp.gmail.com";

    public int Port { get; set; } = 587;

    public bool UseStartTls { get; set; } = true;

    public string User { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string FromEmail { get; set; } = string.Empty;

    public string FromName { get; set; } = "CORES · IP Noticias";

    /// <summary>Si es true (o faltan credenciales) el correo se guarda como .eml en la carpeta outbox.</summary>
    public bool GuardarEnDisco { get; set; }

    public bool TieneCredenciales =>
        !string.IsNullOrWhiteSpace(User) &&
        !string.IsNullOrWhiteSpace(Password) &&
        !string.IsNullOrWhiteSpace(FromEmail);
}
