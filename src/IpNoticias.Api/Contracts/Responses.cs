namespace IpNoticias.Api.Contracts;

public sealed record EmpresaResponse(Guid Id, string Nombre, bool Activa, DateTime CreadoEn);

public sealed record GrupoResponse(Guid Id, Guid EmpresaId, string Nombre, bool Activo, DateTime CreadoEn);

public sealed record DestinatarioResponse(Guid Id, Guid GrupoId, string Nombre, string Email, bool Activo);

public sealed record PlantillaResponse(
    Guid Id, string Nombre, string Descripcion, int Version, bool Activa, DateTime CreadoEn, DateTime ActualizadoEn);

public sealed record PlantillaDetalleResponse(
    Guid Id,
    Guid ClavePlantilla,
    string Nombre,
    string Descripcion,
    int Version,
    string Html,
    bool Activa,
    DateTime CreadoEn,
    DateTime ActualizadoEn);

public sealed record ProgramacionResponse(
    string Hora,
    int? DiaDelMes,
    DateTime ProximaEjecucionUtc,
    bool Activa);

public sealed record InformeResponse(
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
    DateTime? ProximaEjecucionUtc,
    string? UltimoEstado,
    DateTime? UltimaEjecucionUtc,
    ProgramacionResponse? Programacion);

public sealed record EjecucionResponse(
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

public sealed record DashboardResponse(
    int TotalInformes,
    int InformesActivos,
    int EjecucionesPendientes,
    int EjecucionesEnviadas,
    int EjecucionesConErrores,
    IReadOnlyList<ActividadEjecucionResponse> ActividadReciente);

public sealed record ActividadEjecucionResponse(
    Guid Id,
    string Informe,
    string Empresa,
    string Grupo,
    string Estado,
    DateTime FechaActividad);

public sealed record DestinatarioEjecucionResponse(
    Guid Id,
    string Nombre,
    string Email,
    bool Enviado,
    string? Error,
    DateTime? EnviadoEn);

public sealed record EjecucionDetalleResponse(
    EjecucionResponse Ejecucion,
    IReadOnlyList<DestinatarioEjecucionResponse> Destinatarios);
