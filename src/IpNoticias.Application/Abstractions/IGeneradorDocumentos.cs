using IpNoticias.Application.Models;

namespace IpNoticias.Application.Abstractions;

public sealed record DocumentosReporte(byte[] Pdf, byte[] Excel, string Html);

public interface IGeneradorDocumentos
{
    Task<DocumentosReporte> GenerarAsync(
        string plantillaHtml,
        ModeloReporte modelo,
        CancellationToken cancellationToken = default);
}
