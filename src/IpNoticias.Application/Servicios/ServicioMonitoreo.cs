using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Configuracion;
using IpNoticias.Application.Models;

namespace IpNoticias.Application.Servicios;

/// <summary>
/// Calcula el estado de la API y del worker. El worker se considera en línea
/// mientras su último latido esté dentro del umbral configurado.
/// </summary>
public sealed class ServicioMonitoreo
{
    private readonly IServicioRepository _servicios;
    private readonly IClock _clock;
    private readonly OpcionesMonitoreo _opciones;

    public ServicioMonitoreo(
        IServicioRepository servicios,
        IClock clock,
        OpcionesMonitoreo opciones)
    {
        _servicios = servicios;
        _clock = clock;
        _opciones = opciones;
    }

    public async Task<EstadoServicios> ObtenerEstadoAsync(CancellationToken cancellationToken = default)
    {
        var ahora = _clock.UtcNow;
        var api = new EstadoServicio(
            "api",
            EstadosServicio.EnLinea,
            ahora,
            0,
            "API respondiendo");

        var latido = await _servicios.ObtenerLatidoAsync("worker", cancellationToken);
        EstadoServicio worker;

        if (latido is null)
        {
            worker = new EstadoServicio(
                "worker",
                EstadosServicio.SinSenal,
                null,
                null,
                "Sin latido registrado");
        }
        else
        {
            var segundos = (int)Math.Max(0, Math.Round((ahora - latido.UltimaSenalUtc).TotalSeconds));
            var estado = segundos <= Math.Max(1, _opciones.UmbralWorkerSegundos)
                ? EstadosServicio.EnLinea
                : EstadosServicio.SinSenal;

            worker = new EstadoServicio(
                "worker",
                estado,
                latido.UltimaSenalUtc,
                segundos,
                latido.Detalle);
        }

        return new EstadoServicios(api, worker, ahora);
    }
}
