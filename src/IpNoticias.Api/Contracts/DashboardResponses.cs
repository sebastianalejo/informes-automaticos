namespace IpNoticias.Api.Contracts;

public sealed record TotalesEjecucionesResponse(
    int Total,
    int Pendientes,
    int Enviados,
    int Fallidos,
    int Cancelados);

public sealed record EstadoServicioResponse(
    string Nombre,
    string Estado,
    DateTime? UltimaSenalUtc,
    int? SegundosSinSenal,
    string? Detalle);

public sealed record EstadoServiciosResponse(
    EstadoServicioResponse Api,
    EstadoServicioResponse Worker,
    DateTime GeneradoEnUtc);

public sealed record DashboardResponse(
    int Empresas,
    int Informes,
    TotalesEjecucionesResponse Totales,
    IReadOnlyList<EjecucionResponse> Recientes,
    IReadOnlyList<EjecucionResponse> Listado,
    EstadoServiciosResponse Servicios,
    DateTime GeneradoEnUtc);
