namespace IpNoticias.Application.Models;

public sealed class MencionReporte
{
    public string Fuente { get; init; } = string.Empty;
    public string Autor { get; init; } = string.Empty;
    public string Texto { get; init; } = string.Empty;
    public string Sentimiento { get; init; } = string.Empty;
    public string Topico { get; init; } = string.Empty;
    public long Alcance { get; init; }
    public string AlcanceTexto { get; init; } = string.Empty;
    public DateTime Fecha { get; init; }
    public DateTime FechaLocal { get; init; }
    public string FechaTexto { get; init; } = string.Empty;
}

public sealed class ConteoItem
{
    public string Nombre { get; init; } = string.Empty;
    public int Total { get; init; }
    public int Porcentaje { get; init; }
}

public sealed class ResumenReporte
{
    public int TotalMenciones { get; init; }
    public string AlcanceTotal { get; init; } = "0";
    public int Positivas { get; init; }
    public int Neutras { get; init; }
    public int Negativas { get; init; }
    public int PorcentajePositivas { get; init; }
    public int PorcentajeNeutras { get; init; }
    public int PorcentajeNegativas { get; init; }
    public IReadOnlyList<ConteoItem> Fuentes { get; init; } = [];
    public IReadOnlyList<ConteoItem> Topicos { get; init; } = [];
    public IReadOnlyList<MencionReporte> TopMenciones { get; init; } = [];
}

public sealed class ModeloReporte
{
    public string Empresa { get; init; } = string.Empty;
    public string Informe { get; init; } = string.Empty;
    public string Periodicidad { get; init; } = string.Empty;
    public string Periodo { get; init; } = string.Empty;
    public string Generado { get; init; } = string.Empty;
    public DateTime PeriodoDesde { get; init; }
    public DateTime PeriodoHasta { get; init; }
    public ResumenReporte Resumen { get; init; } = new();
    public IReadOnlyList<MencionReporte> Menciones { get; init; } = [];
}
