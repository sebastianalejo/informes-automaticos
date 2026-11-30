using IpNoticias.Web.Services;

namespace IpNoticias.Web.Models;

public sealed class EjecucionListadoViewModel
{
    public IReadOnlyList<EjecucionDto> Ejecuciones { get; init; } = [];
    public string? Estado { get; init; }
    public Guid? InformeId { get; init; }
}

public sealed class EjecucionDetalleViewModel
{
    public required EjecucionDetalleDto Detalle { get; init; }
}