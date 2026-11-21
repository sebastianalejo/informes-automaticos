using IpNoticias.Domain.Enums;

namespace IpNoticias.Domain.Exceptions;

public sealed class TransicionEstadoInvalidaException : Exception
{
    public TransicionEstadoInvalidaException(EstadoEjecucion actual, string accion)
        : base($"No se puede ejecutar '{accion}' cuando la ejecución está en estado {actual}.")
    {
        EstadoActual = actual;
        Accion = accion;
    }

    public EstadoEjecucion EstadoActual { get; }

    public string Accion { get; }
}
