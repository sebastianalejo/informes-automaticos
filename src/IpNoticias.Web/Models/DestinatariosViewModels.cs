using System.ComponentModel.DataAnnotations;
using IpNoticias.Web.Services;

namespace IpNoticias.Web.Models;

public sealed class DestinatarioFormViewModel
{
    public Guid GrupoId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150, ErrorMessage = "El nombre no puede superar los 150 caracteres.")]
    [Display(Name = "Nombre del destinatario")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "Introduce un correo electrónico válido.")]
    [StringLength(254, ErrorMessage = "El correo electrónico no puede superar los 254 caracteres.")]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;
}

public sealed class DestinatarioDeleteViewModel
{
    public required DestinatarioDto Destinatario { get; init; }
    public required GrupoDto Grupo { get; init; }
}
