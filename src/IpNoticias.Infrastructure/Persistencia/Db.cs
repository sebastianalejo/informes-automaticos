using System.Globalization;

namespace IpNoticias.Infrastructure.Persistencia;

internal static class Db
{
    private static readonly CultureInfo Invariante = CultureInfo.InvariantCulture;

    public static string Iso(DateTime fecha)
        => fecha.ToUniversalTime().ToString("O", Invariante);

    public static string? Iso(DateTime? fecha)
        => fecha?.ToUniversalTime().ToString("O", Invariante);

    public static DateTime ParseIso(string valor)
        => DateTime.Parse(valor, Invariante, DateTimeStyles.RoundtripKind).ToUniversalTime();

    public static DateTime? ParseIsoOpcional(string? valor)
        => string.IsNullOrWhiteSpace(valor)
            ? null
            : DateTime.Parse(valor, Invariante, DateTimeStyles.RoundtripKind).ToUniversalTime();
}
