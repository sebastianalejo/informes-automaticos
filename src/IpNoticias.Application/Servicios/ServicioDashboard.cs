using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Models;

namespace IpNoticias.Application.Servicios;

/// <summary>Compone los datos del dashboard: totales, ejecuciones y estado de servicios.</summary>
public sealed class ServicioDashboard
{
    private readonly IEmpresaRepository _empresas;
    private readonly IInformeRepository _informes;
    private readonly IEjecucionRepository _ejecuciones;
    private readonly ServicioMonitoreo _monitoreo;
    private readonly IClock _clock;

    public ServicioDashboard(
        IEmpresaRepository empresas,
        IInformeRepository informes,
        IEjecucionRepository ejecuciones,
        ServicioMonitoreo monitoreo,
        IClock clock)
    {
        _empresas = empresas;
        _informes = informes;
        _ejecuciones = ejecuciones;
        _monitoreo = monitoreo;
        _clock = clock;
    }

    public async Task<DashboardResumen> ObtenerAsync(
        CategoriaEjecucion categoria,
        int limite,
        CancellationToken cancellationToken = default)
    {
        limite = Math.Clamp(limite, 1, 100);

        var empresas = await _empresas.ContarAsync(cancellationToken);
        var informes = await _informes.ContarAsync(cancellationToken);
        var totales = await _ejecuciones.ObtenerTotalesAsync(cancellationToken);
        var recientes = await _ejecuciones.ObtenerResumenesAsync(null, null, null, 10, cancellationToken);
        var listado = await _ejecuciones.ObtenerPorCategoriaAsync(categoria, limite, cancellationToken);
        var servicios = await _monitoreo.ObtenerEstadoAsync(cancellationToken);

        return new DashboardResumen(
            empresas,
            informes,
            totales,
            recientes,
            listado,
            servicios,
            _clock.UtcNow);
    }
}
