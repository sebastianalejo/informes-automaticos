using IpNoticias.Domain.Enums;

namespace IpNoticias.Application.Models;

public sealed record InformeResumen(
    Guid Id,
    string Nombre,
    Guid EmpresaId,
    string Empresa,
    Guid PlantillaId,
    string Plantilla,
    Guid GrupoId,
    string Grupo,
    Periodicidad Periodicidad,
    bool RequiereRevision,
    bool Activo,
    DateTime? ProximaEjecucionUtc,
    EstadoEjecucion? UltimoEstado,
    DateTime? UltimaEjecucionUtc);
