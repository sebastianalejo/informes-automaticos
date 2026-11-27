namespace IpNoticias.Domain.Enums;

/// <summary>
/// Estados del informe descritos en el BPMN del proyecto (EN_COLA, GENERANDO_PDF, ENVIADO)
/// más los estados necesarios para la revisión y los reintentos.
/// </summary>
public enum EstadoEjecucion
{
    Programado = 0,
    EnCola = 1,
    GenerandoPdf = 2,
    PendienteRevision = 3,
    PendienteEnvio = 4,
    Enviado = 5,
    Error = 6,
    Cancelado = 7,
    Enviando = 8
}
