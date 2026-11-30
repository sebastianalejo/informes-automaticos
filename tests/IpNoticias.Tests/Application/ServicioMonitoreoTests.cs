using FluentAssertions;
using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Configuracion;
using IpNoticias.Application.Models;
using IpNoticias.Application.Servicios;

namespace IpNoticias.Tests.Application;

public sealed class ServicioMonitoreoTests
{
    private static readonly DateTime Ahora = new(2026, 11, 27, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Sin_latido_el_worker_aparece_sin_senal()
    {
        var servicio = CrearServicio(latido: null);

        var estado = await servicio.ObtenerEstadoAsync();

        estado.Api.Estado.Should().Be(EstadosServicio.EnLinea);
        estado.Worker.Estado.Should().Be(EstadosServicio.SinSenal);
        estado.Worker.UltimaSenalUtc.Should().BeNull();
        estado.Worker.Detalle.Should().Be("Sin latido registrado");
    }

    [Fact]
    public async Task Un_latido_reciente_mantiene_al_worker_en_linea()
    {
        var servicio = CrearServicio(new ServicioLatido("worker", Ahora.AddSeconds(-10), "Worker activo"));

        var estado = await servicio.ObtenerEstadoAsync();

        estado.Worker.Estado.Should().Be(EstadosServicio.EnLinea);
        estado.Worker.SegundosSinSenal.Should().Be(10);
    }

    [Fact]
    public async Task Un_latido_vencido_marca_al_worker_sin_senal()
    {
        var servicio = CrearServicio(new ServicioLatido("worker", Ahora.AddSeconds(-40), "Worker activo"));

        var estado = await servicio.ObtenerEstadoAsync();

        estado.Worker.Estado.Should().Be(EstadosServicio.SinSenal);
        estado.Worker.SegundosSinSenal.Should().Be(40);
    }

    [Fact]
    public async Task El_umbral_exacto_se_considera_en_linea()
    {
        var servicio = CrearServicio(new ServicioLatido("worker", Ahora.AddSeconds(-30), "Worker activo"));

        var estado = await servicio.ObtenerEstadoAsync();

        estado.Worker.Estado.Should().Be(EstadosServicio.EnLinea);
    }

    private static ServicioMonitoreo CrearServicio(ServicioLatido? latido)
        => new(
            new ServicioRepositoryFalso(latido),
            new RelojFijo(Ahora),
            new OpcionesMonitoreo { UmbralWorkerSegundos = 30 });

    private sealed class ServicioRepositoryFalso : IServicioRepository
    {
        private readonly ServicioLatido? _latido;

        public ServicioRepositoryFalso(ServicioLatido? latido)
        {
            _latido = latido;
        }

        public Task RegistrarLatidoAsync(
            string nombre,
            string? detalle,
            DateTime utc,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<ServicioLatido?> ObtenerLatidoAsync(
            string nombre,
            CancellationToken cancellationToken = default)
            => Task.FromResult(_latido);
    }

    private sealed class RelojFijo : IClock
    {
        public RelojFijo(DateTime utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTime UtcNow { get; }
    }
}
