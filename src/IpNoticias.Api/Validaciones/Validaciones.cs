using System.Globalization;
using System.Net.Mail;
using IpNoticias.Domain.Enums;

namespace IpNoticias.Api.Validaciones;

public static class Validador
{
    public static bool EsNombreValido(string? nombre, out string valor)
    {
        valor = (nombre ?? string.Empty).Trim();
        return valor.Length is > 0 and <= 150;
    }

    public static bool EsEmailValido(string? email, out string valor)
    {
        valor = (email ?? string.Empty).Trim();
        return valor.Length > 0 && MailAddress.TryCreate(valor, out _);
    }

    public static bool TryPeriodicidad(string? valor, out Periodicidad periodicidad)
        => Enum.TryParse(valor, ignoreCase: true, out periodicidad) && Enum.IsDefined(periodicidad);

    public static bool TryHora(string? valor, out TimeOnly hora)
        => TimeOnly.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.None, out hora);

    public static bool EsDiaDelMesValido(Periodicidad periodicidad, int? dia)
        => periodicidad != Periodicidad.Mensual || dia is null or (>= 1 and <= 31);

    public static void EscribirHora(TimeOnly hora, out string texto)
        => texto = hora.ToString("HH:mm", CultureInfo.InvariantCulture);
}
