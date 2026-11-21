using IpNoticias.Application.Abstractions;

namespace IpNoticias.Infrastructure.Servicios;

public sealed class RelojSistema : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
