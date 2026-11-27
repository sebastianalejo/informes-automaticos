using IpNoticias.Domain.Enums;
using IpNoticias.Domain.Exceptions;

namespace IpNoticias.Domain.Entities;

/// <summary>
/// Ejecución de un informe. Contiene la máquina de estados del BPMN:
/// PROGRAMADO → EN_COLA → GENERANDO_PDF → (PENDIENTE_REVISION) → PENDIENTE_ENVIO → ENVIANDO → ENVIADO,
/// con reintentos y cancelación.
/// </summary>
public class Ejecucion
{
    public Guid Id { get; set; }
    public Guid InformeId { get; set; }
    public DateTime PeriodoDesde { get; set; }
    public DateTime PeriodoHasta { get; set; }
    public EstadoEjecucion Estado { get; set; } = EstadoEjecucion.Programado;
    public OrigenEjecucion Origen { get; set; } = OrigenEjecucion.Programada;
    public int Intentos { get; set; }
    public int MaxIntentos { get; set; } = 3;
    public string? UltimoError { get; set; }
    public string? HtmlPath { get; set; }
    public string? PdfPath { get; set; }
    public string? ExcelPath { get; set; }
    public DateTime CreadoEn { get; set; }
    public DateTime ActualizadoEn { get; set; }
    public DateTime? EnviadoEn { get; set; }
    public DateTime? AprobadoEn { get; set; }
    public DateTime? ProximoIntentoEn { get; set; }

    public bool EstaFinalizada => Estado is EstadoEjecucion.Enviado or EstadoEjecucion.Cancelado;

    public bool TieneDocumentos => !string.IsNullOrWhiteSpace(PdfPath) && !string.IsNullOrWhiteSpace(ExcelPath);

    /// <summary>Pone la ejecución en la cola de procesamiento.</summary>
    public void Encolar(DateTime ahora)
    {
        if (Estado is not (EstadoEjecucion.Programado or EstadoEjecucion.EnCola))
        {
            throw new TransicionEstadoInvalidaException(Estado, "Encolar");
        }

        Estado = EstadoEjecucion.EnCola;
        ProximoIntentoEn = ahora;
        ActualizadoEn = ahora;
    }

    /// <summary>El worker toma la ejecución y comienza la extracción y generación.</summary>
    public void IniciarGeneracion(DateTime ahora)
    {
        if (Estado != EstadoEjecucion.EnCola)
        {
            throw new TransicionEstadoInvalidaException(Estado, "IniciarGeneracion");
        }

        Estado = EstadoEjecucion.GenerandoPdf;
        ProximoIntentoEn = null;
        ActualizadoEn = ahora;
    }

    /// <summary>Registra las rutas de los documentos generados (HTML, PDF y Excel).</summary>
    public void RegistrarDocumentos(string htmlPath, string pdfPath, string excelPath, DateTime ahora)
    {
        if (Estado != EstadoEjecucion.GenerandoPdf)
        {
            throw new TransicionEstadoInvalidaException(Estado, "RegistrarDocumentos");
        }

        HtmlPath = htmlPath;
        PdfPath = pdfPath;
        ExcelPath = excelPath;
        ActualizadoEn = ahora;
    }

    /// <summary>El informe queda a la espera de la revisión manual del programador.</summary>
    public void MarcarPendienteRevision(DateTime ahora)
    {
        if (Estado != EstadoEjecucion.GenerandoPdf)
        {
            throw new TransicionEstadoInvalidaException(Estado, "MarcarPendienteRevision");
        }

        Estado = EstadoEjecucion.PendienteRevision;
        ActualizadoEn = ahora;
    }

    /// <summary>El programador aprobó el informe y se habilita el envío.</summary>
    public void Aprobar(DateTime ahora)
    {
        if (Estado != EstadoEjecucion.PendienteRevision)
        {
            throw new TransicionEstadoInvalidaException(Estado, "Aprobar");
        }

        Estado = EstadoEjecucion.PendienteEnvio;
        AprobadoEn = ahora;
        ProximoIntentoEn = ahora;
        ActualizadoEn = ahora;
    }

    /// <summary>El informe está listo para enviarse por correo (generación correcta o reintento de envío).</summary>
    public void MarcarPendienteEnvio(DateTime ahora)
    {
        if (Estado is not (EstadoEjecucion.GenerandoPdf or EstadoEjecucion.EnCola))
        {
            throw new TransicionEstadoInvalidaException(Estado, "MarcarPendienteEnvio");
        }

        Estado = EstadoEjecucion.PendienteEnvio;
        ProximoIntentoEn = ahora;
        UltimoError = null;
        ActualizadoEn = ahora;
    }

    /// <summary>El correo se envió a todos los destinatarios.</summary>
    public void MarcarEnviado(DateTime ahora)
    {
        if (Estado is not (EstadoEjecucion.PendienteEnvio or EstadoEjecucion.Enviando))
        {
            throw new TransicionEstadoInvalidaException(Estado, "MarcarEnviado");
        }

        Estado = EstadoEjecucion.Enviado;
        EnviadoEn = ahora;
        ProximoIntentoEn = null;
        UltimoError = null;
        ActualizadoEn = ahora;
    }

    /// <summary>Reserva el envío antes de entregar el correo al servidor SMTP.</summary>
    public void IniciarEnvio(DateTime ahora)
    {
        if (Estado != EstadoEjecucion.PendienteEnvio)
        {
            throw new TransicionEstadoInvalidaException(Estado, "IniciarEnvio");
        }

        Estado = EstadoEjecucion.Enviando;
        ProximoIntentoEn = null;
        ActualizadoEn = ahora;
    }

    /// <summary>
    /// Registra un fallo. Si quedan intentos vuelve a EN_COLA con espera exponencial;
    /// si se agotaron los intentos pasa a ERROR.
    /// </summary>
    public void RegistrarFallo(string error, DateTime ahora)
    {
        if (Estado is not (EstadoEjecucion.GenerandoPdf or EstadoEjecucion.PendienteEnvio or EstadoEjecucion.Enviando))
        {
            throw new TransicionEstadoInvalidaException(Estado, "RegistrarFallo");
        }

        Intentos++;
        UltimoError = string.IsNullOrWhiteSpace(error) ? "Error desconocido." : error;
        ActualizadoEn = ahora;

        if (Intentos < MaxIntentos)
        {
            Estado = EstadoEjecucion.EnCola;
            ProximoIntentoEn = ahora.Add(EsperaReintento(Intentos));
        }
        else
        {
            Estado = EstadoEjecucion.Error;
            ProximoIntentoEn = null;
        }
    }

    /// <summary>Reencola manualmente una ejecución fallida o cancelada, reiniciando el contador de intentos.</summary>
    public void Reintentar(DateTime ahora)
    {
        if (Estado is not (EstadoEjecucion.Error or EstadoEjecucion.Cancelado or EstadoEjecucion.EnCola))
        {
            throw new TransicionEstadoInvalidaException(Estado, "Reintentar");
        }

        Estado = EstadoEjecucion.EnCola;
        Intentos = 0;
        UltimoError = null;
        ProximoIntentoEn = ahora;
        ActualizadoEn = ahora;
    }

    /// <summary>Descarta los documentos actuales y vuelve a generar el informe.</summary>
    public void Regenerar(DateTime ahora)
    {
        if (Estado is not (EstadoEjecucion.Error or EstadoEjecucion.Cancelado or EstadoEjecucion.PendienteRevision))
        {
            throw new TransicionEstadoInvalidaException(Estado, "Regenerar");
        }

        HtmlPath = null;
        PdfPath = null;
        ExcelPath = null;
        AprobadoEn = null;
        EnviadoEn = null;
        UltimoError = null;
        Intentos = 0;
        Estado = EstadoEjecucion.EnCola;
        ProximoIntentoEn = ahora;
        ActualizadoEn = ahora;
    }

    public void Cancelar(DateTime ahora)
    {
        if (Estado is EstadoEjecucion.Enviando or EstadoEjecucion.Enviado)
        {
            throw new TransicionEstadoInvalidaException(Estado, "Cancelar");
        }

        if (Estado == EstadoEjecucion.Cancelado)
        {
            return;
        }

        Estado = EstadoEjecucion.Cancelado;
        ProximoIntentoEn = null;
        ActualizadoEn = ahora;
    }

    public static TimeSpan EsperaReintento(int intento) => intento switch
    {
        <= 1 => TimeSpan.FromMinutes(1),
        2 => TimeSpan.FromMinutes(5),
        _ => TimeSpan.FromMinutes(15)
    };
}
