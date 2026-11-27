using System.Text;
using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Exceptions;
using IpNoticias.Application.Models;
using IpNoticias.Application.Utilidades;
using IpNoticias.Domain.Entities;
using IpNoticias.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace IpNoticias.Application.Servicios;

/// <summary>
/// Ejecuta el flujo completo de una ejecución: extracción de datos, generación HTML/PDF/Excel,
/// revisión opcional y envío por correo, aplicando reintentos con espera exponencial.
/// </summary>
public sealed class ProcesadorEjecucion
{
    private const string CuerpoCorreoPorDefecto =
        "<p>Adjuntamos el informe solicitado en formato PDF y Excel.</p><p>Área CORES · IP Noticias</p>";
    private static readonly ResultadoProcesamientoDto EjecucionModificada = new(
        ResultadoProcesamiento.NoProcesable,
        "La ejecución cambió de estado durante el procesamiento.");

    private readonly IEjecucionRepository _ejecuciones;
    private readonly IInformeRepository _informes;
    private readonly IEmpresaRepository _empresas;
    private readonly IPlantillaRepository _plantillas;
    private readonly IGrupoRepository _grupos;
    private readonly IMencionRepository _menciones;
    private readonly IGeneradorDocumentos _generador;
    private readonly IEmailSender _emailSender;
    private readonly IFileStorage _storage;
    private readonly ConstructorModeloReporte _constructorModelo;
    private readonly IClock _clock;
    private readonly TimeZoneInfo _zona;
    private readonly ILogger<ProcesadorEjecucion> _logger;

    public ProcesadorEjecucion(
        IEjecucionRepository ejecuciones,
        IInformeRepository informes,
        IEmpresaRepository empresas,
        IPlantillaRepository plantillas,
        IGrupoRepository grupos,
        IMencionRepository menciones,
        IGeneradorDocumentos generador,
        IEmailSender emailSender,
        IFileStorage storage,
        ConstructorModeloReporte constructorModelo,
        IClock clock,
        TimeZoneInfo zona,
        ILogger<ProcesadorEjecucion> logger)
    {
        _ejecuciones = ejecuciones;
        _informes = informes;
        _empresas = empresas;
        _plantillas = plantillas;
        _grupos = grupos;
        _menciones = menciones;
        _generador = generador;
        _emailSender = emailSender;
        _storage = storage;
        _constructorModelo = constructorModelo;
        _clock = clock;
        _zona = zona;
        _logger = logger;
    }

    public async Task<ResultadoProcesamientoDto> ProcesarAsync(Guid ejecucionId, CancellationToken cancellationToken = default)
    {
        var ejecucion = await _ejecuciones.ObtenerPorIdAsync(ejecucionId, cancellationToken);
        if (ejecucion is null)
        {
            return new ResultadoProcesamientoDto(
                ResultadoProcesamiento.NoEncontrada,
                $"No existe la ejecución {ejecucionId}.");
        }

        var ahora = _clock.UtcNow;

        try
        {
            if (ejecucion.Estado == EstadoEjecucion.EnCola)
            {
                if (!await CambiarAsync(ejecucion, ejecucion.IniciarGeneracion, cancellationToken))
                {
                    return EjecucionModificada;
                }

                var informe = await _informes.ObtenerPorIdAsync(ejecucion.InformeId, cancellationToken)
                    ?? throw new EntidadNoEncontradaException("informe", ejecucion.InformeId);
                var empresa = await _empresas.ObtenerPorIdAsync(informe.EmpresaId, cancellationToken)
                    ?? throw new EntidadNoEncontradaException("empresa", informe.EmpresaId);
                var plantilla = await _plantillas.ObtenerPorIdAsync(informe.PlantillaId, cancellationToken)
                    ?? throw new EntidadNoEncontradaException("plantilla", informe.PlantillaId);

                var destinatariosGrupo = await _grupos.ObtenerDestinatariosAsync(informe.GrupoId, cancellationToken);
                var destinatariosActivos = destinatariosGrupo
                    .Where(d => d.Activo && !string.IsNullOrWhiteSpace(d.Email))
                    .ToList();

                if (destinatariosActivos.Count == 0)
                {
                    throw new InvalidOperationException(
                        "El grupo de contacto del informe no tiene destinatarios activos. Agregue al menos uno y reintente.");
                }

                if (!TieneDocumentosValidos(ejecucion))
                {
                    var menciones = await _menciones.ObtenerPorEmpresaYPeriodoAsync(
                        informe.EmpresaId,
                        ejecucion.PeriodoDesde,
                        ejecucion.PeriodoHasta,
                        cancellationToken);

                    var modelo = _constructorModelo.Construir(
                        informe,
                        empresa,
                        menciones,
                        ejecucion.PeriodoDesde,
                        ejecucion.PeriodoHasta,
                        ahora);

                    var documentos = await _generador.GenerarAsync(plantilla.Html, modelo, cancellationToken);

                    var carpeta = $"{Slug.Crear(empresa.Nombre)}/{Slug.Crear(informe.Nombre)}/{ejecucion.PeriodoDesde:yyyyMMdd}_{ejecucion.Id:N}";
                    var htmlPath = await _storage.GuardarAsync(
                        $"{carpeta}/informe.html",
                        Encoding.UTF8.GetBytes(documentos.Html),
                        cancellationToken);
                    var pdfPath = await _storage.GuardarAsync($"{carpeta}/informe.pdf", documentos.Pdf, cancellationToken);
                    var excelPath = await _storage.GuardarAsync($"{carpeta}/informe.xlsx", documentos.Excel, cancellationToken);

                    ejecucion.RegistrarDocumentos(htmlPath, pdfPath, excelPath, ejecucion.ActualizadoEn);

                    _logger.LogInformation(
                        "Documentos generados para la ejecución {Ejecucion} ({Menciones} menciones).",
                        ejecucion.Id,
                        menciones.Count);
                }

                await _ejecuciones.ReemplazarDestinatariosAsync(
                    ejecucion.Id,
                    destinatariosActivos.Select(d => new EjecucionDestinatario
                    {
                        Id = Guid.NewGuid(),
                        EjecucionId = ejecucion.Id,
                        Nombre = d.Nombre,
                        Email = d.Email,
                        Enviado = false
                    }).ToList(),
                    cancellationToken);

                if (informe.RequiereRevision)
                {
                    if (!await CambiarAsync(ejecucion, ejecucion.MarcarPendienteRevision, cancellationToken))
                    {
                        return EjecucionModificada;
                    }

                    _logger.LogInformation(
                        "Informe {Informe} generado y pendiente de revisión ({Ejecucion}).",
                        informe.Nombre,
                        ejecucion.Id);

                    return new ResultadoProcesamientoDto(
                        ResultadoProcesamiento.PendienteRevision,
                        "Informe generado. Pendiente de revisión y aprobación.");
                }

                if (!await CambiarAsync(ejecucion, ejecucion.MarcarPendienteEnvio, cancellationToken))
                {
                    return EjecucionModificada;
                }
            }

            if (ejecucion.Estado == EstadoEjecucion.PendienteEnvio)
            {
                var informe = await _informes.ObtenerPorIdAsync(ejecucion.InformeId, cancellationToken)
                    ?? throw new EntidadNoEncontradaException("informe", ejecucion.InformeId);
                var empresa = await _empresas.ObtenerPorIdAsync(informe.EmpresaId, cancellationToken)
                    ?? throw new EntidadNoEncontradaException("empresa", informe.EmpresaId);

                var destinatarios = await _ejecuciones.ObtenerDestinatariosAsync(ejecucion.Id, cancellationToken);
                if (destinatarios.Count == 0)
                {
                    throw new InvalidOperationException("La ejecución no tiene destinatarios registrados.");
                }

                if (string.IsNullOrWhiteSpace(ejecucion.PdfPath) ||
                    string.IsNullOrWhiteSpace(ejecucion.ExcelPath) ||
                    !_storage.Existe(ejecucion.PdfPath) ||
                    !_storage.Existe(ejecucion.ExcelPath))
                {
                    throw new InvalidOperationException("La ejecución no tiene los documentos PDF/Excel generados.");
                }

                var pdf = await _storage.LeerAsync(ejecucion.PdfPath, cancellationToken)
                    ?? throw new FileNotFoundException($"No se encontró el PDF '{ejecucion.PdfPath}'.");
                var excel = await _storage.LeerAsync(ejecucion.ExcelPath, cancellationToken)
                    ?? throw new FileNotFoundException($"No se encontró el Excel '{ejecucion.ExcelPath}'.");

                var html = CuerpoCorreoPorDefecto;
                if (!string.IsNullOrWhiteSpace(ejecucion.HtmlPath) && _storage.Existe(ejecucion.HtmlPath))
                {
                    var htmlBytes = await _storage.LeerAsync(ejecucion.HtmlPath, cancellationToken);
                    if (htmlBytes is not null)
                    {
                        html = Encoding.UTF8.GetString(htmlBytes);
                    }
                }

                var fechaInforme = TimeZoneInfo.ConvertTimeFromUtc(ejecucion.PeriodoHasta.AddTicks(-1), _zona);
                var asunto = $"{informe.Nombre} · {empresa.Nombre} · {fechaInforme:dd/MM/yyyy}";

                if (!await CambiarAsync(ejecucion, ejecucion.IniciarEnvio, cancellationToken))
                {
                    return EjecucionModificada;
                }

                await _emailSender.EnviarAsync(
                    new CorreoSalida(
                        asunto,
                        html,
                        destinatarios.Select(d => d.Email).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
                        [
                            new ArchivoAdjunto("informe.pdf", "application/pdf", pdf),
                            new ArchivoAdjunto(
                                "informe.xlsx",
                                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                                excel)
                        ]),
                    cancellationToken);

                var enviadoEn = _clock.UtcNow;
                foreach (var destinatario in destinatarios)
                {
                    destinatario.Enviado = true;
                    destinatario.EnviadoEn = enviadoEn;
                    destinatario.Error = null;
                }

                var actualizadoEnAnterior = ejecucion.ActualizadoEn;
                ejecucion.MarcarEnviado(enviadoEn);
                if (!await _ejecuciones.ActualizarSiVigenteAsync(
                        ejecucion, EstadoEjecucion.Enviando, actualizadoEnAnterior, CancellationToken.None, destinatarios))
                {
                    return EjecucionModificada;
                }

                _logger.LogInformation(
                    "Informe {Informe} enviado a {Destinatarios} destinatarios ({Ejecucion}).",
                    informe.Nombre,
                    destinatarios.Count,
                    ejecucion.Id);

                return new ResultadoProcesamientoDto(
                    ResultadoProcesamiento.Enviado,
                    $"Informe enviado a {destinatarios.Count} destinatario(s).");
            }

            return new ResultadoProcesamientoDto(
                ResultadoProcesamiento.NoProcesable,
                $"La ejecución está en estado {ejecucion.Estado} y no requiere procesamiento.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException &&
                                   ejecucion.Estado is EstadoEjecucion.GenerandoPdf or EstadoEjecucion.PendienteEnvio or EstadoEjecucion.Enviando)
        {
            if (!await CambiarAsync(ejecucion, instante => ejecucion.RegistrarFallo(ex.Message, instante), cancellationToken))
            {
                return EjecucionModificada;
            }

            _logger.LogError(
                ex,
                "Error procesando la ejecución {Ejecucion}. Estado resultante: {Estado}, intento {Intento}/{MaxIntentos}.",
                ejecucion.Id,
                ejecucion.Estado,
                ejecucion.Intentos,
                ejecucion.MaxIntentos);

            var mensaje = ejecucion.Estado == EstadoEjecucion.EnCola
                ? $"Fallo en el intento {ejecucion.Intentos}/{ejecucion.MaxIntentos}. Se reintentará automáticamente."
                : $"Fallo definitivo después de {ejecucion.Intentos} intento(s): {ex.Message}";

            return new ResultadoProcesamientoDto(ResultadoProcesamiento.Fallo, mensaje);
        }
    }

    private Task<bool> CambiarAsync(Ejecucion ejecucion, Action<DateTime> cambiarEstado, CancellationToken cancellationToken)
    {
        var estadoAnterior = ejecucion.Estado;
        var actualizadoEnAnterior = ejecucion.ActualizadoEn;
        cambiarEstado(_clock.UtcNow);
        return _ejecuciones.ActualizarSiVigenteAsync(ejecucion, estadoAnterior, actualizadoEnAnterior, cancellationToken);
    }

    private bool TieneDocumentosValidos(Ejecucion ejecucion)
    {
        return ejecucion.TieneDocumentos
               && !string.IsNullOrWhiteSpace(ejecucion.HtmlPath)
               && _storage.Existe(ejecucion.HtmlPath)
               && _storage.Existe(ejecucion.PdfPath!)
               && _storage.Existe(ejecucion.ExcelPath!);
    }
}
