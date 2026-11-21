using System.Globalization;
using System.Text;

namespace IpNoticias.Application.Utilidades;

public static class Slug
{
    public static string Crear(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return "sin-nombre";
        }

        var normalizado = texto.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalizado.Length);
        var guionAnterior = false;

        foreach (var caracter in normalizado)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caracter) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(caracter))
            {
                builder.Append(char.ToLowerInvariant(caracter));
                guionAnterior = false;
            }
            else if (!guionAnterior && builder.Length > 0)
            {
                builder.Append('-');
                guionAnterior = true;
            }
        }

        var resultado = builder.ToString().Trim('-');
        if (resultado.Length == 0)
        {
            return "sin-nombre";
        }

        return resultado.Length > 70 ? resultado[..70].TrimEnd('-') : resultado;
    }
}
