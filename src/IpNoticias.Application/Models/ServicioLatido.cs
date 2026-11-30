namespace IpNoticias.Application.Models;

public sealed record ServicioLatido(
    string Nombre,
    DateTime UltimaSenalUtc,
    string? Detalle);
