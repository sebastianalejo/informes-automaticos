using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace IpNoticias.Web.Models;

public sealed class InformeFormViewModel
{
    [Required(ErrorMessage = "Escribe el nombre del informe.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Selecciona una empresa.")]
    [Display(Name = "Empresa")]
    public Guid? EmpresaId { get; set; }

    [Required(ErrorMessage = "Selecciona un grupo de contacto.")]
    [Display(Name = "Grupo de contacto")]
    public Guid? GrupoId { get; set; }

    [Required(ErrorMessage = "Selecciona una plantilla.")]
    [Display(Name = "Plantilla")]
    public Guid? PlantillaId { get; set; }

    [Required(ErrorMessage = "Selecciona la periodicidad.")]
    [RegularExpression("^(Diario|Mensual)$", ErrorMessage = "Selecciona Diario o Mensual.")]
    public string Periodicidad { get; set; } = "Diario";

    [Display(Name = "Requiere revisión antes del envío")]
    public bool RequiereRevision { get; set; }

    public bool Activo { get; set; } = true;

    [BindNever]
    public IReadOnlyList<SelectListItem> Empresas { get; set; } = [];

    [BindNever]
    public IReadOnlyList<SelectListItem> Grupos { get; set; } = [];

    [BindNever]
    public IReadOnlyList<SelectListItem> Plantillas { get; set; } = [];
}
