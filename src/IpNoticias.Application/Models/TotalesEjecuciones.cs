namespace IpNoticias.Application.Models;

public sealed record TotalesEjecuciones(
    int Total,
    int Pendientes,
    int Enviados,
    int Fallidos,
    int Cancelados);
