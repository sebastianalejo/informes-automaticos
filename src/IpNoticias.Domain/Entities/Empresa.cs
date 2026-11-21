namespace IpNoticias.Domain.Entities;

public class Empresa
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activa { get; set; } = true;
    public DateTime CreadoEn { get; set; }
}
