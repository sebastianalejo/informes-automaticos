namespace IpNoticias.Domain.Entities;

public class Plantilla
{
    public Guid Id { get; set; }
    public Guid ClavePlantilla { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int Version { get; set; } = 1;
    public string Html { get; set; } = string.Empty;
    public bool Activa { get; set; } = true;
    public DateTime CreadoEn { get; set; }
    public DateTime ActualizadoEn { get; set; }
}
