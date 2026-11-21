namespace IpNoticias.Infrastructure.Configuracion;

public sealed class RutasApp
{
    public RutasApp(string root)
    {
        Root = Path.GetFullPath(root);
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public string DatabasePath => Path.Combine(Root, "cores.db");

    public string StorageRoot => Path.Combine(Root, "storage");

    public string OutboxRoot => Path.Combine(Root, "outbox");

    public string ConnectionString => $"Data Source={DatabasePath};Default Timeout=30;Pooling=True";

    public static RutasApp Crear(string? rutaConfigurada)
    {
        var root = string.IsNullOrWhiteSpace(rutaConfigurada)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "IpNoticias.Informes")
            : rutaConfigurada!;

        return new RutasApp(root);
    }
}
