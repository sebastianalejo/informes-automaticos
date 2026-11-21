using IpNoticias.Domain.Enums;

namespace IpNoticias.Application.Servicios;

public static class CalculadoraProgramacion
{
    /// <summary>Calcula la próxima ejecución (en UTC) para una hora local y periodicidad dadas.</summary>
    public static DateTime CalcularProxima(
        Periodicidad periodicidad,
        TimeOnly horaLocal,
        int? diaDelMes,
        DateTime desdeUtc,
        TimeZoneInfo zona)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(desdeUtc, zona);
        DateTime candidato;

        if (periodicidad == Periodicidad.Diario)
        {
            candidato = local.Date.Add(horaLocal.ToTimeSpan());
            if (candidato <= local)
            {
                candidato = candidato.AddDays(1);
            }
        }
        else
        {
            var dia = Math.Clamp(diaDelMes ?? 1, 1, DateTime.DaysInMonth(local.Year, local.Month));
            candidato = new DateTime(local.Year, local.Month, dia).Add(horaLocal.ToTimeSpan());

            if (candidato <= local)
            {
                var siguienteMes = new DateTime(local.Year, local.Month, 1).AddMonths(1);
                dia = Math.Clamp(diaDelMes ?? 1, 1, DateTime.DaysInMonth(siguienteMes.Year, siguienteMes.Month));
                candidato = new DateTime(siguienteMes.Year, siguienteMes.Month, dia).Add(horaLocal.ToTimeSpan());
            }
        }

        return AUtc(candidato, zona);
    }

    public static DateTime AUtc(DateTime fechaLocal, TimeZoneInfo zona)
    {
        fechaLocal = DateTime.SpecifyKind(fechaLocal, DateTimeKind.Unspecified);

        if (zona.IsInvalidTime(fechaLocal))
        {
            fechaLocal = fechaLocal.AddHours(1);
        }

        if (zona.IsAmbiguousTime(fechaLocal))
        {
            var offset = zona.GetAmbiguousTimeOffsets(fechaLocal).Max();
            return DateTime.SpecifyKind(fechaLocal - offset, DateTimeKind.Utc);
        }

        return TimeZoneInfo.ConvertTimeToUtc(fechaLocal, zona);
    }
}
