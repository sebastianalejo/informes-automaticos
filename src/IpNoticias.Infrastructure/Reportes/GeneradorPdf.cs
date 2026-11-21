using IpNoticias.Application.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace IpNoticias.Infrastructure.Reportes;

public sealed class GeneradorPdf
{
    private static readonly Color AzulOscuro = Color.FromHex("#0E2A47");
    private static readonly Color Azul = Color.FromHex("#1F6FEB");
    private static readonly Color AzulClaro = Color.FromHex("#9FC2EA");
    private static readonly Color FondoPanel = Color.FromHex("#F2F6FB");
    private static readonly Color Borde = Color.FromHex("#E3EBF5");
    private static readonly Color Texto = Color.FromHex("#243447");
    private static readonly Color TextoSuave = Color.FromHex("#6B7A90");
    private static readonly Color Verde = Color.FromHex("#1B8A5A");
    private static readonly Color Rojo = Color.FromHex("#C0392B");

    static GeneradorPdf()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Generar(ModeloReporte modelo)
    {
        using var stream = new MemoryStream();

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(style => style.FontFamily("Lato").FontSize(9).FontColor(Texto));

                page.Header().Element(header => ComponerCabecera(header, modelo));
                page.Content().PaddingTop(16).Element(content => ComponerContenido(content, modelo));
                page.Footer().Element(ComponerPie);
            });
        }).GeneratePdf(stream);

        return stream.ToArray();
    }

    private static void ComponerCabecera(IContainer container, ModeloReporte modelo)
    {
        container
            .Background(AzulOscuro)
            .Padding(22)
            .Column(column =>
            {
                column.Item()
                    .Text("CORES · IP NOTICIAS")
                    .FontSize(8)
                    .Bold()
                    .FontColor(AzulClaro);

                column.Item()
                    .PaddingTop(6)
                    .Text(modelo.Informe)
                    .FontSize(19)
                    .Bold()
                    .FontColor(Colors.White);

                column.Item()
                    .PaddingTop(3)
                    .Text($"{modelo.Empresa} · {modelo.Periodicidad}")
                    .FontSize(10)
                    .FontColor(Color.FromHex("#D4E4F7"));
            });
    }

    private static void ComponerContenido(IContainer container, ModeloReporte modelo)
    {
        container.Column(column =>
        {
            column.Spacing(14);

            column.Item().Row(row =>
            {
                row.RelativeItem().Text(text =>
                {
                    text.Span("Periodo: ").Bold().FontColor(AzulOscuro);
                    text.Span(modelo.Periodo);
                });

                row.RelativeItem().AlignRight().Text(modelo.Generado).FontColor(TextoSuave).FontSize(8);
            });

            column.Item().Row(row =>
            {
                row.Spacing(8);
                row.RelativeItem().Element(c => Kpi(c, "MENCIONES", modelo.Resumen.TotalMenciones.ToString(), AzulOscuro, Azul));
                row.RelativeItem().Element(c => Kpi(c, "ALCANCE", modelo.Resumen.AlcanceTotal, AzulOscuro, Azul));
                row.RelativeItem().Element(c => Kpi(c, "POSITIVAS", modelo.Resumen.Positivas.ToString(), Verde, Verde));
                row.RelativeItem().Element(c => Kpi(c, "NEGATIVAS", modelo.Resumen.Negativas.ToString(), Rojo, Rojo));
            });

            column.Item().Row(row =>
            {
                row.RelativeItem().Element(c => ComponerFuentes(c, modelo));
                row.ConstantItem(18);
                row.RelativeItem().Element(c => ComponerSentimiento(c, modelo));
            });

            column.Item().Element(c => ComponerTopMenciones(c, modelo));
        });
    }

    private static void Kpi(IContainer container, string etiqueta, string valor, Color colorValor, Color colorBorde)
    {
        container
            .Background(FondoPanel)
            .BorderLeft(3)
            .BorderColor(colorBorde)
            .Padding(10)
            .Column(column =>
            {
                column.Item().Text(etiqueta).FontSize(7).Bold().FontColor(TextoSuave);
                column.Item().PaddingTop(4).Text(valor).FontSize(18).Bold().FontColor(colorValor);
            });
    }

    private static void ComponerFuentes(IContainer container, ModeloReporte modelo)
    {
        container.Column(column =>
        {
            column.Item().PaddingBottom(6).Text("Menciones por fuente").FontSize(11).Bold().FontColor(AzulOscuro);

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(1);
                });

                table.Header(header =>
                {
                    header.Cell().Element(CeldaCabecera).Text("Fuente");
                    header.Cell().Element(CeldaCabecera).AlignRight().Text("Total");
                    header.Cell().Element(CeldaCabecera).AlignRight().Text("%");
                });

                if (modelo.Resumen.Fuentes.Count == 0)
                {
                    table.Cell().ColumnSpan(3).Element(Celda).Text("Sin menciones en el periodo.").FontColor(TextoSuave);
                }

                foreach (var fuente in modelo.Resumen.Fuentes)
                {
                    table.Cell().Element(Celda).Text(fuente.Nombre);
                    table.Cell().Element(Celda).AlignRight().Text(fuente.Total.ToString());
                    table.Cell().Element(Celda).AlignRight().Text($"{fuente.Porcentaje}%").FontColor(TextoSuave);
                }
            });
        });
    }

    private static void ComponerSentimiento(IContainer container, ModeloReporte modelo)
    {
        container.Column(column =>
        {
            column.Item().PaddingBottom(6).Text("Sentimiento").FontSize(11).Bold().FontColor(AzulOscuro);

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(1);
                });

                table.Header(header =>
                {
                    header.Cell().Element(CeldaCabecera).Text("Tipo");
                    header.Cell().Element(CeldaCabecera).AlignRight().Text("Total");
                    header.Cell().Element(CeldaCabecera).AlignRight().Text("%");
                });

                FilaSentimiento(table, "Positivo", modelo.Resumen.Positivas, modelo.Resumen.PorcentajePositivas, Verde);
                FilaSentimiento(table, "Neutro", modelo.Resumen.Neutras, modelo.Resumen.PorcentajeNeutras, TextoSuave);
                FilaSentimiento(table, "Negativo", modelo.Resumen.Negativas, modelo.Resumen.PorcentajeNegativas, Rojo);
            });

            column.Item().PaddingTop(12).Text("Tópicos").FontSize(11).Bold().FontColor(AzulOscuro);

            column.Item().PaddingTop(6).Column(topicos =>
            {
                topicos.Spacing(4);
                foreach (var topico in modelo.Resumen.Topicos)
                {
                    topicos.Item().Row(row =>
                    {
                        row.RelativeItem().Text(topico.Nombre).FontSize(8);
                        row.ConstantItem(50).AlignRight().Text(topico.Total.ToString()).FontSize(8).Bold();
                    });
                }

                if (modelo.Resumen.Topicos.Count == 0)
                {
                    topicos.Item().Text("Sin datos.").FontColor(TextoSuave).FontSize(8);
                }
            });
        });
    }

    private static void FilaSentimiento(
        TableDescriptor table,
        string nombre,
        int total,
        int porcentaje,
        Color color)
    {
        table.Cell().Element(Celda).Text(text =>
        {
            text.Span(nombre).FontColor(color).Bold();
        });
        table.Cell().Element(Celda).AlignRight().Text(total.ToString());
        table.Cell().Element(Celda).AlignRight().Text($"{porcentaje}%").FontColor(TextoSuave);
    }

    private static void ComponerTopMenciones(IContainer container, ModeloReporte modelo)
    {
        container.Column(column =>
        {
            column.Item().PaddingBottom(6).Text("Top 10 menciones por alcance").FontSize(11).Bold().FontColor(AzulOscuro);

            if (modelo.Resumen.TopMenciones.Count == 0)
            {
                column.Item().Text("No hay menciones para mostrar en el periodo.").FontColor(TextoSuave);
                return;
            }

            foreach (var mencion in modelo.Resumen.TopMenciones)
            {
                column.Item()
                    .BorderBottom(1)
                    .BorderColor(Borde)
                    .PaddingVertical(7)
                    .Row(row =>
                    {
                        row.RelativeItem().Column(info =>
                        {
                            info.Item().Text(text =>
                            {
                                text.Span($"{mencion.Fuente} · {mencion.Autor} · {mencion.FechaTexto}")
                                    .FontSize(7)
                                    .FontColor(TextoSuave);
                            });

                            info.Item().PaddingTop(2).Text(mencion.Texto).FontSize(8.5f).LineHeight(1.25f);

                            info.Item().PaddingTop(2).Text(text =>
                            {
                                text.Span(mencion.Sentimiento)
                                    .FontSize(7)
                                    .Bold()
                                    .FontColor(ColorSentimiento(mencion.Sentimiento));
                                text.Span($" · {mencion.Topico}").FontSize(7).FontColor(TextoSuave);
                            });
                        });

                        row.ConstantItem(70).AlignRight().Text(text =>
                        {
                            text.Span(mencion.AlcanceTexto).FontSize(9).Bold().FontColor(AzulOscuro);
                        });
                    });
            }
        });
    }

    private static Color ColorSentimiento(string sentimiento) => sentimiento switch
    {
        "Positivo" => Verde,
        "Negativo" => Rojo,
        _ => TextoSuave
    };

    private static void ComponerPie(IContainer container)
    {
        container
            .BorderTop(1)
            .BorderColor(Borde)
            .PaddingTop(6)
            .Row(row =>
            {
                row.RelativeItem()
                    .Text("CORES · IP Noticias · Informe generado automáticamente")
                    .FontSize(7)
                    .FontColor(TextoSuave);

                row.ConstantItem(100).AlignRight().Text(text =>
                {
                    text.DefaultTextStyle(style => style.FontSize(7).FontColor(TextoSuave));
                    text.Span("Página ");
                    text.CurrentPageNumber();
                    text.Span(" de ");
                    text.TotalPages();
                });
            });
    }

    private static IContainer CeldaCabecera(IContainer container)
        => container
            .Background(FondoPanel)
            .BorderBottom(1)
            .BorderColor(Borde)
            .PaddingVertical(4)
            .PaddingHorizontal(4)
            .DefaultTextStyle(style => style.FontSize(7).Bold().FontColor(TextoSuave));

    private static IContainer Celda(IContainer container)
        => container
            .BorderBottom(1)
            .BorderColor(Borde)
            .PaddingVertical(4)
            .PaddingHorizontal(4);
}
