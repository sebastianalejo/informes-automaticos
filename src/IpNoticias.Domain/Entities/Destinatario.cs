namespace IpNoticias.Domain.Entities;

public class Destinatario
{
    public Guid Id { get; set; }
    public Guid GrupoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
}
