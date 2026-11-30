using System.ComponentModel.DataAnnotations;
using IpNoticias.Web.Services;

namespace IpNoticias.Web.Models;

public sealed class InformeFormViewModel
{
    public Guid? Id { get; set; }
    [Required(ErrorMessage = "La empresa es obligatoria.")]
    public Guid EmpresaId { get; set; }
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150, ErrorMessage = "El nombre no puede superar 150 caracteres.")]
    public string Nombre { get; set; } = string.Empty;
    [Required(ErrorMessage = "La plantilla es obligatoria.")]
    public Guid PlantillaId { get; set; }
    [Required(ErrorMessage = "El grupo es obligatorio.")]
    public Guid GrupoId { get; set; }
    [Required(ErrorMessage = "La periodicidad es obligatoria.")]
    public string Periodicidad { get; set; } = "Diario";
    public bool RequiereRevision { get; set; }
    public bool Activo { get; set; } = true;
    [DataType(DataType.Time)]
    public string? Hora { get; set; }
    [Range(1, 31, ErrorMessage = "El día del mes debe estar entre 1 y 31.")]
    public int? DiaDelMes { get; set; }
    public bool EsNuevo => !Id.HasValue;
    public IReadOnlyList<EmpresaDto> Empresas { get; set; } = [];
    public IReadOnlyList<GrupoDto> Grupos { get; set; } = [];
    public IReadOnlyList<PlantillaDto> Plantillas { get; set; } = [];
}

public sealed class InformeListadoViewModel
{
    public IReadOnlyList<InformeDto> Informes { get; init; } = [];
}

public sealed class InformeDetalleViewModel
{
    public required InformeDetalleDto Informe { get; init; }
}