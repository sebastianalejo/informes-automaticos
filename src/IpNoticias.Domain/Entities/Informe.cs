using IpNoticias.Domain.Enums;

namespace IpNoticias.Domain.Entities;

public class Informe
{
    public Guid Id { get; set; }
    public Guid EmpresaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public Guid PlantillaId { get; set; }
    public Guid GrupoId { get; set; }
    public Periodicidad Periodicidad { get; set; }
    public bool RequiereRevision { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}
