using IpNoticias.Domain.Enums;

namespace IpNoticias.Application.Models;

public sealed record DashboardResumen(
    int TotalInformes,
    int InformesActivos,
    int EjecucionesPendientes,
    int EjecucionesEnviadas,
    int EjecucionesConErrores,
    IReadOnlyList<ActividadEjecucion> ActividadReciente);

public sealed record ActividadEjecucion(
    Guid Id,
    string Informe,
    string Empresa,
    string Grupo,
    EstadoEjecucion Estado,
    DateTime FechaActividad);
