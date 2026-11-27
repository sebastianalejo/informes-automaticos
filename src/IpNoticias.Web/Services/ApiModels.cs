using System.Text.Json.Serialization;

namespace IpNoticias.Web.Services;

public sealed record EmpresaDto(Guid Id, string Nombre, bool Activa, DateTime CreadoEn);
public sealed record GrupoDto(Guid Id, Guid EmpresaId, string Nombre, bool Activo, DateTime CreadoEn);
public sealed record DestinatarioDto(Guid Id, Guid GrupoId, string Nombre, string Email, bool Activo);

public sealed record CrearEmpresaDto(string? Nombre);
public sealed record CrearGrupoDto(string? Nombre);
public sealed record CrearDestinatarioDto(string? Nombre, string? Email);

public sealed record InformeDto(
    Guid Id,
    string Nombre,
    Guid EmpresaId,
    string Empresa,
    Guid PlantillaId,
    string Plantilla,
    Guid GrupoId,
    string Grupo,
    string Periodicidad,
    bool RequiereRevision,
    bool Activo,
    ProgramacionDto? Programacion,
    string? ZonaHoraria);

public sealed record ProgramacionDto(
    string Hora,
    int? DiaDelMes,
    DateTimeOffset ProximaEjecucionUtc,
    bool Activa,
    DateTimeOffset? ProximaEjecucionLocal);

public sealed record ProgramarInformeDto(string Hora, int? DiaDelMes);

public sealed record EjecucionSolicitadaDto(Guid Id);

public sealed record GuardarInformeDto(
    Guid EmpresaId,
    string Nombre,
    Guid PlantillaId,
    Guid GrupoId,
    string Periodicidad,
    bool RequiereRevision,
    bool Activo);

public sealed record InformeCreadoDto(Guid Id);

public sealed record PlantillaDto(Guid Id, string Nombre, int Version);

public sealed record TotalesEjecucionesDto(
    int Total,
    int Pendientes,
    int Enviados,
    int Fallidos,
    int Cancelados);

public sealed record EjecucionResumenDto(
    Guid Id,
    Guid InformeId,
    string Informe,
    Guid EmpresaId,
    string Empresa,
    DateTime PeriodoDesde,
    DateTime PeriodoHasta,
    string Estado,
    string Origen,
    int Intentos,
    int MaxIntentos,
    string? UltimoError,
    DateTime CreadoEn,
    DateTime? EnviadoEn,
    bool TieneDocumentos);

public sealed record EjecucionDetalleDto(
    EjecucionResumenDto Ejecucion,
    IReadOnlyList<DestinatarioEjecucionDto> Destinatarios,
    ArchivosEjecucionDto? Archivos = null);

public sealed record ArchivosEjecucionDto(bool Pdf, bool Excel, bool Html);

public sealed record ArchivoInformeDto(byte[] Contenido, string? NombreDescarga);

public sealed record DestinatarioEjecucionDto(
    string Nombre,
    string Email,
    bool Enviado,
    string? Error);

public sealed record EstadoServicioDto(
    string Nombre,
    string Estado,
    DateTime? UltimaSenalUtc,
    int? SegundosSinSenal,
    string? Detalle);

public sealed record EstadoServiciosDto(
    EstadoServicioDto Api,
    EstadoServicioDto Worker,
    DateTime GeneradoEnUtc);

public sealed record DashboardDto(
    int Empresas,
    int Informes,
    TotalesEjecucionesDto Totales,
    IReadOnlyList<EjecucionResumenDto> Recientes,
    IReadOnlyList<EjecucionResumenDto> Listado,
    EstadoServiciosDto Servicios,
    DateTime GeneradoEnUtc)
{
    public static DashboardDto CrearVacio() => new(
        0,
        0,
        new TotalesEjecucionesDto(0, 0, 0, 0, 0),
        Array.Empty<EjecucionResumenDto>(),
        Array.Empty<EjecucionResumenDto>(),
        new EstadoServiciosDto(
            new EstadoServicioDto("api", "SinSenal", null, null, "Sin datos"),
            new EstadoServicioDto("worker", "SinSenal", null, null, "Sin datos"),
            DateTime.UtcNow),
        DateTime.UtcNow);
}

public sealed class ProblemDetailsDto
{
    public string? Title { get; set; }
    public string? Detail { get; set; }
    public Dictionary<string, string[]>? Errors { get; set; }
    public string? Mensaje { get; set; }
}
