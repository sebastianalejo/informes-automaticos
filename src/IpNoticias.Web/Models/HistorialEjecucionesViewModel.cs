using IpNoticias.Web.Services;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace IpNoticias.Web.Models;

public sealed class HistorialEjecucionesViewModel
{
    public Guid? InformeId { get; init; }
    public string? Estado { get; init; }
    public int Pagina { get; init; } = 1;
    public bool HaySiguiente { get; init; }
    public IReadOnlyList<SelectListItem> Informes { get; init; } = [];
    public IReadOnlyList<EjecucionResumenDto> Ejecuciones { get; init; } = [];
}
