using IpNoticias.Application.Abstractions;
using IpNoticias.Infrastructure.Configuracion;

namespace IpNoticias.Infrastructure.Archivos;

public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(RutasApp rutas)
    {
        _root = Path.GetFullPath(rutas.StorageRoot);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> GuardarAsync(
        string rutaRelativa,
        ReadOnlyMemory<byte> contenido,
        CancellationToken cancellationToken = default)
    {
        var absoluta = RutaAbsoluta(rutaRelativa);
        var directorio = Path.GetDirectoryName(absoluta);
        if (!string.IsNullOrWhiteSpace(directorio))
        {
            Directory.CreateDirectory(directorio);
        }

        await File.WriteAllBytesAsync(absoluta, contenido.ToArray(), cancellationToken);
        return Normalizar(rutaRelativa);
    }

    public async Task<byte[]?> LeerAsync(string rutaRelativa, CancellationToken cancellationToken = default)
    {
        var absoluta = RutaAbsoluta(rutaRelativa);
        return File.Exists(absoluta)
            ? await File.ReadAllBytesAsync(absoluta, cancellationToken)
            : null;
    }

    public bool Existe(string rutaRelativa)
    {
        if (string.IsNullOrWhiteSpace(rutaRelativa))
        {
            return false;
        }

        return File.Exists(RutaAbsoluta(rutaRelativa));
    }

    public string RutaAbsoluta(string rutaRelativa)
    {
        if (string.IsNullOrWhiteSpace(rutaRelativa))
        {
            throw new ArgumentException("La ruta relativa no puede estar vacía.", nameof(rutaRelativa));
        }

        var relativa = Normalizar(rutaRelativa);
        var absoluta = Path.GetFullPath(Path.Combine(_root, relativa));
        var rootConSeparador = _root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (!absoluta.StartsWith(rootConSeparador, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("La ruta solicitada está fuera del almacenamiento de informes.");
        }

        return absoluta;
    }

    public Task EliminarAsync(string rutaRelativa, CancellationToken cancellationToken = default)
    {
        var absoluta = RutaAbsoluta(rutaRelativa);
        if (File.Exists(absoluta))
        {
            File.Delete(absoluta);
        }

        return Task.CompletedTask;
    }

    public Task LimpiarAsync(CancellationToken cancellationToken = default)
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }

        Directory.CreateDirectory(_root);
        return Task.CompletedTask;
    }

    private static string Normalizar(string ruta) => ruta.Replace('\\', '/').TrimStart('/');
}
