namespace IpNoticias.Application.Models;

public static class EstadosServicio
{
    public const string EnLinea = "EnLinea";
    public const string SinSenal = "SinSenal";
}

public sealed record EstadoServicio(
    string Nombre,
    string Estado,
    DateTime? UltimaSenalUtc,
    int? SegundosSinSenal,
    string? Detalle);

public sealed record EstadoServicios(
    EstadoServicio Api,
    EstadoServicio Worker,
    DateTime GeneradoEnUtc);
