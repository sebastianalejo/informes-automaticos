namespace IpNoticias.Application.Configuracion;

public sealed class OpcionesProcesamiento
{
    public int MaxIntentos { get; set; } = 3;

    public int IntervaloSegundos { get; set; } = 5;

    public int MaxEjecucionesPorTick { get; set; } = 3;
}
