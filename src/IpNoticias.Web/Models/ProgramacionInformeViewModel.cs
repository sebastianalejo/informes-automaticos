using System.ComponentModel.DataAnnotations;
using IpNoticias.Web.Services;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace IpNoticias.Web.Models;

public sealed class ProgramacionInformeViewModel
{
    [BindNever]
    [ValidateNever]
    public InformeDto Informe { get; set; } = null!;

    [Required(ErrorMessage = "Indica la hora de ejecución.")]
    [RegularExpression(@"^(?:[01][0-9]|2[0-3]):[0-5][0-9]$", ErrorMessage = "Ingresa una hora válida en formato HH:mm.")]
    [Display(Name = "Hora de ejecución")]
    public string? Hora { get; set; }

    [Range(1, 31, ErrorMessage = "El día del mes debe estar entre 1 y 31.")]
    [Display(Name = "Día del mes")]
    public int? DiaDelMes { get; set; }
}
