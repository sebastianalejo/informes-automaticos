namespace IpNoticias.Domain.Entities;

public class EjecucionDestinatario
{
    public Guid Id { get; set; }
    public Guid EjecucionId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool Enviado { get; set; }
    public string? Error { get; set; }
    public DateTime? EnviadoEn { get; set; }
}
