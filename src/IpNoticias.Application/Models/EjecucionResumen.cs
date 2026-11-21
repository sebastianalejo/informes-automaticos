using IpNoticias.Domain.Enums;

namespace IpNoticias.Application.Models;

public sealed record EjecucionResumen(
    Guid Id,
    Guid InformeId,
    string Informe,
    Guid EmpresaId,
    string Empresa,
    DateTime PeriodoDesde,
    DateTime PeriodoHasta,
    EstadoEjecucion Estado,
    OrigenEjecucion Origen,
    int Intentos,
    int MaxIntentos,
    string? UltimoError,
    DateTime CreadoEn,
    DateTime? EnviadoEn,
    bool TieneDocumentos);
