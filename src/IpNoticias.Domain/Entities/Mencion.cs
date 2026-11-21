using IpNoticias.Domain.Enums;

namespace IpNoticias.Domain.Entities;

public class Mencion
{
    public long Id { get; set; }
    public Guid EmpresaId { get; set; }
    public string Fuente { get; set; } = string.Empty;
    public string Autor { get; set; } = string.Empty;
    public string Texto { get; set; } = string.Empty;
    public Sentimiento Sentimiento { get; set; }
    public string Topico { get; set; } = string.Empty;
    public long Alcance { get; set; }
    public DateTime Fecha { get; set; }
}
