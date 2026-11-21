namespace IpNoticias.Application.Exceptions;

public sealed class EntidadNoEncontradaException : Exception
{
    public EntidadNoEncontradaException(string entidad, object id)
        : base($"No se encontró {entidad} con identificador '{id}'.")
    {
        Entidad = entidad;
        Id = id;
    }

    public string Entidad { get; }

    public object Id { get; }
}
