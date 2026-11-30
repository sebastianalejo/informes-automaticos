using System.Text.Json.Serialization;

namespace IpNoticias.Web.Services;

public sealed record EmpresaDto(Guid Id, string Nombre, bool Activa, DateTime CreadoEn);
public sealed record GrupoDto(Guid Id, Guid EmpresaId, string Nombre, bool Activo, DateTime CreadoEn);
public sealed record DestinatarioDto(Guid Id, Guid GrupoId, string Nombre, string Email, bool Activo);

public sealed record CrearEmpresaDto(string? Nombre);
public sealed record CrearGrupoDto(string? Nombre);
public sealed record CrearDestinatarioDto(string? Nombre, string? Email);
public sealed record PlantillaDto(
    Guid Id, string Nombre, string Descripcion, int Version, bool Activa, DateTime CreadoEn, DateTime ActualizadoEn);
public sealed record PlantillaDetalleDto(
    Guid Id, Guid ClavePlantilla, string Nombre, string Descripcion, int Version, string Html,
    bool Activa, DateTime CreadoEn, DateTime ActualizadoEn);
public sealed record CrearPlantillaDto(string? Nombre, string? Descripcion, string? Html);
public sealed record ActualizarPlantillaDto(string? Nombre, string? Descripcion, string? Html);
public sealed record CrearPlantillaResponse(Guid Id);

public sealed record ProgramacionDto(string Hora, int? DiaDelMes, DateTime ProximaEjecucionUtc, bool Activa);
public sealed record InformeDto(
    Guid Id, string Nombre, Guid EmpresaId, string Empresa, Guid PlantillaId, string Plantilla,
    Guid GrupoId, string Grupo, string Periodicidad, bool RequiereRevision, bool Activo,
    DateTime? ProximaEjecucionUtc, string? UltimoEstado, DateTime? UltimaEjecucionUtc, ProgramacionDto? Programacion);
public sealed record InformeDetalleDto(
    Guid Id, string Nombre, Guid EmpresaId, string Empresa, Guid PlantillaId, string Plantilla,
    Guid GrupoId, string Grupo, string Periodicidad, bool RequiereRevision, bool Activo,
    DateTime? ProximaEjecucionUtc, string? UltimoEstado, DateTime? UltimaEjecucionUtc, ProgramacionDto? Programacion);
public sealed record CrearInformeDto(
    Guid EmpresaId, string? Nombre, Guid PlantillaId, Guid GrupoId, string? Periodicidad,
    bool RequiereRevision, bool Activo = true, string? Hora = null, int? DiaDelMes = null);
public sealed record ActualizarInformeDto(
    Guid EmpresaId, string? Nombre, Guid PlantillaId, Guid GrupoId, string? Periodicidad,
    bool RequiereRevision, bool Activo, string? Hora = null, int? DiaDelMes = null);
public sealed record ProgramarInformeDto(string? Hora, int? DiaDelMes = null);
public sealed record EjecutarAhoraDto(DateTime? Desde = null, DateTime? Hasta = null);
public sealed record IdResponse(Guid Id, string? Mensaje);
public sealed record EjecucionDto(
    Guid Id, Guid InformeId, string Informe, Guid EmpresaId, string Empresa,
    DateTime PeriodoDesde, DateTime PeriodoHasta, string Estado, string Origen,
    int Intentos, int MaxIntentos, string? UltimoError, DateTime CreadoEn, DateTime? EnviadoEn, bool TieneDocumentos);
public sealed record DestinatarioEjecucionDto(Guid Id, string Nombre, string Email, bool Enviado, string? Error, DateTime? EnviadoEn);
public sealed record EjecucionDetalleDto(EjecucionDto Ejecucion, IReadOnlyList<DestinatarioEjecucionDto> Destinatarios);
public sealed record ApiFileDownload(byte[] Content, string ContentType, string FileName);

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
