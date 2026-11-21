using System.Globalization;
using IpNoticias.Application.Models;
using IpNoticias.Domain.Entities;
using IpNoticias.Domain.Enums;

namespace IpNoticias.Application.Servicios;

public sealed class ConstructorModeloReporte
{
    private static readonly CultureInfo Cultura = ObtenerCultura();
    private readonly TimeZoneInfo _zona;

    public ConstructorModeloReporte(TimeZoneInfo zona)
    {
        _zona = zona;
    }

    public ModeloReporte Construir(
        Informe informe,
        Empresa empresa,
        IReadOnlyList<Mencion> menciones,
        DateTime periodoDesdeUtc,
        DateTime periodoHastaUtc,
        DateTime ahoraUtc)
    {
        var localDesde = TimeZoneInfo.ConvertTimeFromUtc(periodoDesdeUtc, _zona);
        var localHasta = TimeZoneInfo.ConvertTimeFromUtc(periodoHastaUtc.AddTicks(-1), _zona);
        var localAhora = TimeZoneInfo.ConvertTimeFromUtc(ahoraUtc, _zona);

        var total = menciones.Count;
        var positivas = menciones.Count(m => m.Sentimiento == Sentimiento.Positivo);
        var neutras = menciones.Count(m => m.Sentimiento == Sentimiento.Neutro);
        var negativas = menciones.Count(m => m.Sentimiento == Sentimiento.Negativo);

        var fuentes = menciones
            .GroupBy(m => m.Fuente)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key)
            .Take(10)
            .Select(g => new ConteoItem
            {
                Nombre = g.Key,
                Total = g.Count(),
                Porcentaje = Porcentaje(g.Count(), total)
            })
            .ToList();

        var topicos = menciones
            .GroupBy(m => m.Topico)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key)
            .Take(6)
            .Select(g => new ConteoItem
            {
                Nombre = g.Key,
                Total = g.Count(),
                Porcentaje = Porcentaje(g.Count(), total)
            })
            .ToList();

        var todas = menciones
            .OrderByDescending(m => m.Fecha)
            .Select(Map)
            .ToList();

        var topMenciones = menciones
            .OrderByDescending(m => m.Alcance)
            .ThenByDescending(m => m.Fecha)
            .Take(10)
            .Select(Map)
            .ToList();

        return new ModeloReporte
        {
            Empresa = empresa.Nombre,
            Informe = informe.Nombre,
            Periodicidad = informe.Periodicidad == Periodicidad.Diario ? "Informe diario" : "Informe mensual",
            Periodo = FormatearPeriodo(localDesde, localHasta),
            Generado = $"Generado el {localAhora.ToString("dd 'de' MMMM 'de' yyyy, HH:mm", Cultura)} (hora de Lima)",
            PeriodoDesde = periodoDesdeUtc,
            PeriodoHasta = periodoHastaUtc,
            Menciones = todas,
            Resumen = new ResumenReporte
            {
                TotalMenciones = total,
                AlcanceTotal = menciones.Sum(m => m.Alcance).ToString("N0", Cultura),
                Positivas = positivas,
                Neutras = neutras,
                Negativas = negativas,
                PorcentajePositivas = Porcentaje(positivas, total),
                PorcentajeNeutras = Porcentaje(neutras, total),
                PorcentajeNegativas = Porcentaje(negativas, total),
                Fuentes = fuentes,
                Topicos = topicos,
                TopMenciones = topMenciones
            }
        };
    }

    public static string FormatearPeriodo(DateTime localDesde, DateTime localHasta)
    {
        if (localDesde.Date == localHasta.Date)
        {
            return localDesde.ToString("dd 'de' MMMM 'de' yyyy", Cultura);
        }

        if (localDesde.Year == localHasta.Year && localDesde.Month == localHasta.Month)
        {
            return $"Del {localDesde.Day} al {localHasta.Day} de {localHasta.ToString("MMMM 'de' yyyy", Cultura)}";
        }

        if (localDesde.Year == localHasta.Year)
        {
            return $"Del {localDesde.ToString("dd 'de' MMMM", Cultura)} al {localHasta.ToString("dd 'de' MMMM 'de' yyyy", Cultura)}";
        }

        return $"Del {localDesde.ToString("dd 'de' MMMM 'de' yyyy", Cultura)} al {localHasta.ToString("dd 'de' MMMM 'de' yyyy", Cultura)}";
    }

    private MencionReporte Map(Mencion mencion)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(mencion.Fecha, _zona);
        return new MencionReporte
        {
            Fuente = mencion.Fuente,
            Autor = mencion.Autor,
            Texto = mencion.Texto,
            Sentimiento = mencion.Sentimiento switch
            {
                Sentimiento.Positivo => "Positivo",
                Sentimiento.Negativo => "Negativo",
                _ => "Neutro"
            },
            Topico = mencion.Topico,
            Alcance = mencion.Alcance,
            AlcanceTexto = mencion.Alcance.ToString("N0", Cultura),
            Fecha = mencion.Fecha,
            FechaLocal = local,
            FechaTexto = local.ToString("dd/MM/yyyy HH:mm", Cultura)
        };
    }

    private static int Porcentaje(int parte, int total)
        => total == 0 ? 0 : (int)Math.Round(parte * 100d / total, MidpointRounding.AwayFromZero);

    private static CultureInfo ObtenerCultura()
    {
        try
        {
            return CultureInfo.GetCultureInfo("es-PE");
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.GetCultureInfo("es-ES");
        }
    }
}
