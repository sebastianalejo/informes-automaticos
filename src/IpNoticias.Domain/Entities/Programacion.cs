namespace IpNoticias.Domain.Entities;

public class Programacion
{
    public Guid Id { get; set; }
    public Guid InformeId { get; set; }
    public TimeOnly HoraLocal { get; set; }
    public int? DiaDelMes { get; set; }
    public DateTime ProximaEjecucionUtc { get; set; }
    public bool Activa { get; set; } = true;
    public DateTime ActualizadoEn { get; set; }
}
