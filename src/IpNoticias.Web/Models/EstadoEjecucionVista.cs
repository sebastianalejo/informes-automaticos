namespace IpNoticias.Web.Models;

public static class EstadoEjecucionVista
{
    public static IReadOnlyDictionary<string, string> Etiquetas { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Programado"] = "Programado",
        ["EnCola"] = "En cola",
        ["GenerandoPdf"] = "Generando PDF",
        ["PendienteRevision"] = "Pendiente de revisión",
        ["PendienteEnvio"] = "Pendiente de envío",
        ["Enviando"] = "Enviando",
        ["Enviado"] = "Enviado",
        ["Error"] = "Fallido",
        ["Cancelado"] = "Cancelado"
    };

    public static string Etiqueta(string estado) => Etiquetas.GetValueOrDefault(estado, estado);

    public static string Clase(string estado) => estado switch
    {
        "Enviado" => "status-pill status-active",
        "Error" => "status-pill status-error",
        "Cancelado" => "status-pill status-inactive",
        _ => "status-pill status-pending"
    };
}
