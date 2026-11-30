using System.ComponentModel.DataAnnotations;
using IpNoticias.Web.Services;

namespace IpNoticias.Web.Models;

public sealed class EmpresaListadoViewModel
{
    public IReadOnlyList<EmpresaDto> Empresas { get; init; } = [];
}

public sealed class EmpresaDetalleViewModel
{
    public required EmpresaDto Empresa { get; init; }
    public IReadOnlyList<GrupoDto> Grupos { get; init; } = [];
}

public sealed class EmpresaFormViewModel
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150, ErrorMessage = "El nombre no puede superar los 150 caracteres.")]
    [Display(Name = "Nombre de la empresa")]
    public string Nombre { get; set; } = string.Empty;
}

public sealed class EmpresaDeleteViewModel
{
    public required EmpresaDto Empresa { get; init; }
    public int GruposCount { get; init; }
}

public sealed class GrupoFormViewModel
{
    public Guid EmpresaId { get; set; }

    [Required(ErrorMessage = "El nombre del grupo es obligatorio.")]
    [StringLength(150, ErrorMessage = "El nombre no puede superar los 150 caracteres.")]
    [Display(Name = "Nombre del grupo")]
    public string Nombre { get; set; } = string.Empty;
}

public sealed class GrupoDetalleViewModel
{
    public required GrupoDto Grupo { get; init; }
    public EmpresaDto? Empresa { get; init; }
    public IReadOnlyList<DestinatarioDto> Destinatarios { get; init; } = [];
}

public sealed class GrupoDeleteViewModel
{
    public required GrupoDto Grupo { get; init; }
    public required EmpresaDto Empresa { get; init; }
    public int DestinatariosCount { get; init; }
}
