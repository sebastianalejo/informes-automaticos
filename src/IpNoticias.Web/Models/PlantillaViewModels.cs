using System.ComponentModel.DataAnnotations;

namespace IpNoticias.Web.Models;

public sealed record PlantillaResumen(
    Guid Id, string Nombre, string Descripcion, int Version, bool Activa, DateTime CreadoEn, DateTime ActualizadoEn);

public sealed record PlantillaDetalle(
    Guid Id, Guid ClavePlantilla, string Nombre, string Descripcion, int Version, string Html,
    bool Activa, DateTime CreadoEn, DateTime ActualizadoEn);

public sealed class PlantillaFormModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150, ErrorMessage = "El nombre no puede superar 150 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    public string Descripcion { get; set; } = string.Empty;

    [Required(ErrorMessage = "El contenido HTML es obligatorio.")]
    public string Html { get; set; } = string.Empty;

    public bool EsNueva => !Id.HasValue;
}
