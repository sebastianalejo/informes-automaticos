using FluentAssertions;
using IpNoticias.Application.Servicios;
using IpNoticias.Domain.Enums;

namespace IpNoticias.Tests.Application;

public sealed class CalculadoraTests
{
    private static readonly TimeZoneInfo Zona = ObtenerZona();

    [Fact]
    public void Programacion_diaria_usa_el_mismo_dia_si_la_hora_no_paso()
    {
        var ahoraUtc = new DateTime(2026, 11, 21, 12, 0, 0, DateTimeKind.Utc); // 07:00 en Lima
        var proxima = CalculadoraProgramacion.CalcularProxima(
            Periodicidad.Diario,
            new TimeOnly(8, 0),
            null,
            ahoraUtc,
            Zona);

        proxima.Should().Be(new DateTime(2026, 11, 21, 13, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Programacion_diaria_pasa_al_dia_siguiente_si_la_hora_ya_paso()
    {
        var ahoraUtc = new DateTime(2026, 11, 21, 18, 0, 0, DateTimeKind.Utc); // 13:00 en Lima
        var proxima = CalculadoraProgramacion.CalcularProxima(
            Periodicidad.Diario,
            new TimeOnly(8, 0),
            null,
            ahoraUtc,
            Zona);

        proxima.Should().Be(new DateTime(2026, 11, 22, 13, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Programacion_mensual_pasa_al_mes_siguiente()
    {
        var ahoraUtc = new DateTime(2026, 11, 21, 12, 0, 0, DateTimeKind.Utc);
        var proxima = CalculadoraProgramacion.CalcularProxima(
            Periodicidad.Mensual,
            new TimeOnly(9, 0),
            1,
            ahoraUtc,
            Zona);

        proxima.Should().Be(new DateTime(2026, 12, 1, 14, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Periodo_diario_es_el_dia_anterior_completo()
    {
        var ahoraUtc = new DateTime(2026, 11, 21, 17, 9, 0, DateTimeKind.Utc);
        var (desde, hasta) = CalculadoraPeriodos.Para(Periodicidad.Diario, ahoraUtc, Zona);

        desde.Should().Be(new DateTime(2026, 11, 20, 5, 0, 0, DateTimeKind.Utc));
        hasta.Should().Be(new DateTime(2026, 11, 21, 5, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Periodo_mensual_es_el_mes_anterior_completo()
    {
        var ahoraUtc = new DateTime(2026, 11, 21, 17, 9, 0, DateTimeKind.Utc);
        var (desde, hasta) = CalculadoraPeriodos.Para(Periodicidad.Mensual, ahoraUtc, Zona);

        desde.Should().Be(new DateTime(2026, 10, 1, 5, 0, 0, DateTimeKind.Utc));
        hasta.Should().Be(new DateTime(2026, 11, 1, 5, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Periodo_manual_valida_el_orden_de_las_fechas()
    {
        var ahora = DateTime.UtcNow;
        var accion = () => CalculadoraPeriodos.Manual(ahora, ahora, ahora.AddHours(-1));

        accion.Should().Throw<ArgumentException>();
    }

    private static TimeZoneInfo ObtenerZona()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Lima");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
        }
    }
}
