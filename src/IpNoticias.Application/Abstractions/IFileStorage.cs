namespace IpNoticias.Application.Abstractions;

/// <summary>Equivalente local del IC DA-01: almacenamiento de los PDF, Excel y HTML generados.</summary>
public interface IFileStorage
{
    Task<string> GuardarAsync(string rutaRelativa, ReadOnlyMemory<byte> contenido, CancellationToken cancellationToken = default);

    Task<byte[]?> LeerAsync(string rutaRelativa, CancellationToken cancellationToken = default);

    bool Existe(string rutaRelativa);

    string RutaAbsoluta(string rutaRelativa);

    Task EliminarAsync(string rutaRelativa, CancellationToken cancellationToken = default);

    Task LimpiarAsync(CancellationToken cancellationToken = default);
}
