using System.Text;
using FluentAssertions;
using IpNoticias.Application.Servicios;
using IpNoticias.Domain.Entities;
using IpNoticias.Domain.Enums;
using IpNoticias.Infrastructure.Reportes;

namespace IpNoticias.Tests.Infrastructure;

public sealed class GeneradorDocumentosTests
{
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");

    [Fact]
    public async Task Genera_pdf_excel_y_html_con_los_datos_del_informe()
    {
        var ahora = new DateTime(2026, 11, 21, 17, 0, 0, DateTimeKind.Utc);
        var empresa = new Empresa { Id = Guid.NewGuid(), Nombre = "ACME" };
        var informe = new Informe
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresa.Id,
            Nombre = "Informe de prueba",
            Periodicidad = Periodicidad.Diario
        };

        var menciones = new List<Mencion>
        {
            new()
            {
                EmpresaId = empresa.Id,
                Fuente = "X (Twitter)",
                Autor = "@usuario",
                Texto = "Mencion de prueba para el informe",
                Sentimiento = Sentimiento.Positivo,
                Topico = "Marca",
                Alcance = 1500,
                Fecha = ahora.AddHours(-2)
            }
        };

        var constructor = new ConstructorModeloReporte(Zona);
        var modelo = constructor.Construir(
            informe,
            empresa,
            menciones,
            ahora.AddDays(-1),
            ahora,
            ahora);

        var plantilla = LeerPlantilla();
        var generador = new GeneradorDocumentos(new RenderizadorHtml(), new GeneradorPdf(), new GeneradorExcel());

        var documentos = await generador.GenerarAsync(plantilla, modelo);

        documentos.Pdf.Should().NotBeEmpty();
        Encoding.ASCII.GetString(documentos.Pdf, 0, 4).Should().Be("%PDF");

        documentos.Excel.Should().NotBeEmpty();
        Encoding.ASCII.GetString(documentos.Excel, 0, 2).Should().Be("PK");

        documentos.Html.Should().Contain("ACME");
        documentos.Html.Should().Contain("Informe de prueba");
        documentos.Html.Should().NotContain("{{");
    }

    private static string LeerPlantilla()
    {
        var assembly = typeof(GeneradorDocumentos).Assembly;
        using var stream = assembly.GetManifestResourceStream("IpNoticias.Infrastructure.Templates.informe.html")
            ?? throw new InvalidOperationException("No se encontró la plantilla embebida.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
