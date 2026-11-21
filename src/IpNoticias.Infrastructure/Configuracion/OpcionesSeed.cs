namespace IpNoticias.Infrastructure.Configuracion;

public sealed class OpcionesSeed
{
    public bool Habilitado { get; set; } = true;

    /// <summary>
    /// Correo que se asigna a los destinatarios de ejemplo. Si está vacío se usa
    /// demo@ipnoticias.test (válido para el modo de guardado en disco).
    /// </summary>
    public string EmailDestino { get; set; } = string.Empty;
}
