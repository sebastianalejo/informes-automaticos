using IpNoticias.Domain.Enums;

namespace IpNoticias.Application.Servicios;

public static class CalculadoraPeriodos
{
    /// <summary>
    /// Periodo que cubre una ejecución programada: el día anterior completo (diario)
    /// o el mes anterior completo (mensual), calculado en la zona horaria del negocio.
    /// </summary>
    public static (DateTime DesdeUtc, DateTime HastaUtc) Para(
        Periodicidad periodicidad,
        DateTime ahoraUtc,
        TimeZoneInfo zona)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(ahoraUtc, zona);
        var hastaLocal = periodicidad == Periodicidad.Diario
            ? local.Date
            : new DateTime(local.Year, local.Month, 1);
        var desdeLocal = periodicidad == Periodicidad.Diario
            ? hastaLocal.AddDays(-1)
            : hastaLocal.AddMonths(-1);

        return (CalculadoraProgramacion.AUtc(desdeLocal, zona), CalculadoraProgramacion.AUtc(hastaLocal, zona));
    }

    public static (DateTime DesdeUtc, DateTime HastaUtc) Manual(
        DateTime ahoraUtc,
        DateTime? desdeUtc,
        DateTime? hastaUtc)
    {
        var hasta = hastaUtc ?? ahoraUtc;
        var desde = desdeUtc ?? hasta.AddDays(-1);

        if (desde >= hasta)
        {
            throw new ArgumentException("La fecha inicial debe ser anterior a la fecha final.");
        }

        return (desde, hasta);
    }
}
