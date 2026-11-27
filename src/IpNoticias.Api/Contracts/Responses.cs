namespace IpNoticias.Api.Contracts;

public sealed record EmpresaResponse(Guid Id, string Nombre, bool Activa, DateTime CreadoEn);

public sealed record GrupoResponse(Guid Id, Guid EmpresaId, string Nombre, bool Activo, DateTime CreadoEn);

public sealed record DestinatarioResponse(Guid Id, Guid GrupoId, string Nombre, string Email, bool Activo);

public sealed record PlantillaResponse(Guid Id, string Nombre, int Version, bool Activa, DateTime CreadoEn);

public sealed record PlantillaDetalleResponse(
    Guid Id,
    string Nombre,
    int Version,
    string Html,
    bool Activa,
    DateTime CreadoEn);

public sealed record ProgramacionResponse(
    string Hora,
    int? DiaDelMes,
    DateTime ProximaEjecucionUtc,
    bool Activa,
    DateTimeOffset? ProximaEjecucionLocal = null);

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
    ProgramacionResponse? Programacion,
    string? ZonaHoraria = null);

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

public sealed record DestinatarioEjecucionResponse(
    Guid Id,
    string Nombre,
    string Email,
    bool Enviado,
    string? Error,
    DateTime? EnviadoEn);

public sealed record EjecucionDetalleResponse(
    EjecucionResponse Ejecucion,
    IReadOnlyList<DestinatarioEjecucionResponse> Destinatarios,
    ArchivosEjecucionResponse? Archivos = null);

public sealed record ArchivosEjecucionResponse(bool Pdf, bool Excel, bool Html);
