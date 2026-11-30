using System.Text.Json.Serialization;

namespace IpNoticias.Web.Services;

public sealed record EmpresaDto(Guid Id, string Nombre, bool Activa, DateTime CreadoEn);
public sealed record GrupoDto(Guid Id, Guid EmpresaId, string Nombre, bool Activo, DateTime CreadoEn);
public sealed record DestinatarioDto(Guid Id, Guid GrupoId, string Nombre, string Email, bool Activo);

public sealed record CrearEmpresaDto(string? Nombre);
public sealed record CrearGrupoDto(string? Nombre);
public sealed record CrearDestinatarioDto(string? Nombre, string? Email);

public sealed class ProblemDetailsDto
{
    public string? Title { get; set; }
    public string? Detail { get; set; }
    public Dictionary<string, string[]>? Errors { get; set; }
    public string? Mensaje { get; set; }
}
