namespace IpNoticias.Application.Configuracion;

public sealed class OpcionesMonitoreo
{
    /// <summary>Cada cuántos segundos el worker registra su latido.</summary>
    public int IntervaloLatidoSegundos { get; set; } = 10;

    /// <summary>Segundos sin latido a partir de los cuales el worker se considera caído.</summary>
    public int UmbralWorkerSegundos { get; set; } = 30;
}
