using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Models;

namespace IpNoticias.Infrastructure.Reportes;

public sealed class GeneradorDocumentos : IGeneradorDocumentos
{
    private readonly RenderizadorHtml _renderizador;
    private readonly GeneradorPdf _pdf;
    private readonly GeneradorExcel _excel;

    public GeneradorDocumentos(
        RenderizadorHtml renderizador,
        GeneradorPdf pdf,
        GeneradorExcel excel)
    {
        _renderizador = renderizador;
        _pdf = pdf;
        _excel = excel;
    }

    public Task<DocumentosReporte> GenerarAsync(
        string plantillaHtml,
        ModeloReporte modelo,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var html = _renderizador.Renderizar(plantillaHtml, modelo);
        var pdf = _pdf.Generar(modelo);
        var excel = _excel.Generar(modelo);

        return Task.FromResult(new DocumentosReporte(pdf, excel, html));
    }
}
