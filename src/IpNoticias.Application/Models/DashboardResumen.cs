namespace IpNoticias.Application.Models;

public sealed record DashboardResumen(
    int Empresas,
    int Informes,
    TotalesEjecuciones Totales,
    IReadOnlyList<EjecucionResumen> Recientes,
    IReadOnlyList<EjecucionResumen> Listado,
    EstadoServicios Servicios,
    DateTime GeneradoEnUtc);
