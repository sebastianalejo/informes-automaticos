using ClosedXML.Excel;
using IpNoticias.Application.Models;

namespace IpNoticias.Infrastructure.Reportes;

public sealed class GeneradorExcel
{
    private static readonly XLColor AzulOscuro = XLColor.FromHtml("#0E2A47");
    private static readonly XLColor Azul = XLColor.FromHtml("#1F6FEB");
    private static readonly XLColor FondoPanel = XLColor.FromHtml("#F2F6FB");
    private static readonly XLColor Borde = XLColor.FromHtml("#D7E2EF");
    private static readonly XLColor TextoSuave = XLColor.FromHtml("#6B7A90");

    public byte[] Generar(ModeloReporte modelo)
    {
        using var workbook = new XLWorkbook();
        CrearHojaResumen(workbook, modelo);
        CrearHojaMenciones(workbook, modelo);
        CrearHojaPorDia(workbook, modelo);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void CrearHojaResumen(XLWorkbook workbook, ModeloReporte modelo)
    {
        var hoja = workbook.Worksheets.Add("Resumen");

        hoja.Cell(1, 1).Value = "CORES · IP Noticias";
        hoja.Range(1, 1, 1, 3).Merge();
        hoja.Range(1, 1, 1, 3).Style
            .Fill.SetBackgroundColor(AzulOscuro)
            .Font.SetFontColor(XLColor.White)
            .Font.SetBold()
            .Font.SetFontSize(16)
            .Alignment.SetVertical(XLAlignmentVerticalValues.Center);
        hoja.Row(1).Height = 30;

        hoja.Cell(2, 1).Value = "Informe";
        hoja.Cell(2, 1).Style.Font.SetBold();
        hoja.Cell(2, 2).Value = modelo.Informe;
        hoja.Range(2, 2, 2, 3).Merge();

        hoja.Cell(3, 1).Value = "Empresa";
        hoja.Cell(3, 1).Style.Font.SetBold();
        hoja.Cell(3, 2).Value = modelo.Empresa;
        hoja.Cell(3, 3).Value = modelo.Periodicidad;

        hoja.Cell(4, 1).Value = "Periodo";
        hoja.Cell(4, 1).Style.Font.SetBold();
        hoja.Cell(4, 2).Value = modelo.Periodo;
        hoja.Range(4, 2, 4, 3).Merge();

        hoja.Cell(5, 1).Value = "Generado";
        hoja.Cell(5, 1).Style.Font.SetBold();
        hoja.Cell(5, 2).Value = modelo.Generado;
        hoja.Range(5, 2, 5, 3).Merge();

        hoja.Cell(7, 1).Value = "Indicador";
        hoja.Cell(7, 2).Value = "Valor";
        EstiloCabecera(hoja.Range(7, 1, 7, 2));

        var indicadores = new (string Etiqueta, object Valor)[]
        {
            ("Menciones", modelo.Resumen.TotalMenciones),
            ("Alcance total", modelo.Resumen.AlcanceTotal),
            ("Positivas", modelo.Resumen.Positivas),
            ("Neutras", modelo.Resumen.Neutras),
            ("Negativas", modelo.Resumen.Negativas)
        };

        var fila = 8;
        foreach (var indicador in indicadores)
        {
            hoja.Cell(fila, 1).Value = indicador.Etiqueta;
            hoja.Cell(fila, 2).Value = indicador.Valor switch
            {
                int entero => entero,
                long largo => largo,
                decimal dec => dec,
                double dbl => dbl,
                _ => indicador.Valor?.ToString() ?? string.Empty
            };
            hoja.Cell(fila, 1).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            hoja.Cell(fila, 1).Style.Border.BottomBorderColor = Borde;
            hoja.Cell(fila, 2).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            hoja.Cell(fila, 2).Style.Border.BottomBorderColor = Borde;
            fila++;
        }

        fila += 1;
        hoja.Cell(fila, 1).Value = "Menciones por fuente";
        hoja.Range(fila, 1, fila, 3).Merge();
        hoja.Range(fila, 1, fila, 3).Style
            .Fill.SetBackgroundColor(FondoPanel)
            .Font.SetBold()
            .Font.SetFontColor(AzulOscuro);
        fila++;

        hoja.Cell(fila, 1).Value = "Fuente";
        hoja.Cell(fila, 2).Value = "Menciones";
        hoja.Cell(fila, 3).Value = "%";
        EstiloCabecera(hoja.Range(fila, 1, fila, 3));
        fila++;

        foreach (var fuente in modelo.Resumen.Fuentes)
        {
            hoja.Cell(fila, 1).Value = fuente.Nombre;
            hoja.Cell(fila, 2).Value = fuente.Total;
            hoja.Cell(fila, 3).Value = fuente.Porcentaje / 100d;
            hoja.Cell(fila, 3).Style.NumberFormat.Format = "0%";
            fila++;
        }

        if (modelo.Resumen.Fuentes.Count == 0)
        {
            hoja.Cell(fila, 1).Value = "Sin menciones en el periodo.";
            hoja.Cell(fila, 1).Style.Font.SetItalic();
            hoja.Cell(fila, 1).Style.Font.SetFontColor(TextoSuave);
            hoja.Range(fila, 1, fila, 3).Merge();
            fila++;
        }

        fila += 1;
        hoja.Cell(fila, 1).Value = "Sentimiento";
        hoja.Range(fila, 1, fila, 3).Merge();
        hoja.Range(fila, 1, fila, 3).Style
            .Fill.SetBackgroundColor(FondoPanel)
            .Font.SetBold()
            .Font.SetFontColor(AzulOscuro);
        fila++;

        hoja.Cell(fila, 1).Value = "Tipo";
        hoja.Cell(fila, 2).Value = "Menciones";
        hoja.Cell(fila, 3).Value = "%";
        EstiloCabecera(hoja.Range(fila, 1, fila, 3));
        fila++;

        var sentimientos = new[]
        {
            ("Positivo", modelo.Resumen.Positivas, modelo.Resumen.PorcentajePositivas),
            ("Neutro", modelo.Resumen.Neutras, modelo.Resumen.PorcentajeNeutras),
            ("Negativo", modelo.Resumen.Negativas, modelo.Resumen.PorcentajeNegativas)
        };

        foreach (var (nombre, total, porcentaje) in sentimientos)
        {
            hoja.Cell(fila, 1).Value = nombre;
            hoja.Cell(fila, 2).Value = total;
            hoja.Cell(fila, 3).Value = porcentaje / 100d;
            hoja.Cell(fila, 3).Style.NumberFormat.Format = "0%";
            fila++;
        }

        if (modelo.Resumen.Topicos.Count > 0)
        {
            fila += 1;
            hoja.Cell(fila, 1).Value = "Tópicos";
            hoja.Range(fila, 1, fila, 3).Merge();
            hoja.Range(fila, 1, fila, 3).Style
                .Fill.SetBackgroundColor(FondoPanel)
                .Font.SetBold()
                .Font.SetFontColor(AzulOscuro);
            fila++;

            hoja.Cell(fila, 1).Value = "Tópico";
            hoja.Cell(fila, 2).Value = "Menciones";
            hoja.Cell(fila, 3).Value = "%";
            EstiloCabecera(hoja.Range(fila, 1, fila, 3));
            fila++;

            foreach (var topico in modelo.Resumen.Topicos)
            {
                hoja.Cell(fila, 1).Value = topico.Nombre;
                hoja.Cell(fila, 2).Value = topico.Total;
                hoja.Cell(fila, 3).Value = topico.Porcentaje / 100d;
                hoja.Cell(fila, 3).Style.NumberFormat.Format = "0%";
                fila++;
            }
        }

        hoja.Column(1).Width = 32;
        hoja.Column(2).Width = 18;
        hoja.Column(3).Width = 12;
        hoja.SheetView.FreezeRows(1);
    }

    private static void CrearHojaMenciones(XLWorkbook workbook, ModeloReporte modelo)
    {
        var hoja = workbook.Worksheets.Add("Menciones");
        string[] cabeceras = ["Fecha", "Fuente", "Autor", "Texto", "Sentimiento", "Tópico", "Alcance"];

        for (var i = 0; i < cabeceras.Length; i++)
        {
            hoja.Cell(1, i + 1).Value = cabeceras[i];
        }

        EstiloCabecera(hoja.Range(1, 1, 1, cabeceras.Length));

        var fila = 2;
        foreach (var mencion in modelo.Menciones)
        {
            hoja.Cell(fila, 1).Value = mencion.FechaLocal;
            hoja.Cell(fila, 1).Style.DateFormat.Format = "dd/mm/yyyy hh:mm";
            hoja.Cell(fila, 2).Value = mencion.Fuente;
            hoja.Cell(fila, 3).Value = mencion.Autor;
            hoja.Cell(fila, 4).Value = mencion.Texto;
            hoja.Cell(fila, 5).Value = mencion.Sentimiento;
            hoja.Cell(fila, 6).Value = mencion.Topico;
            hoja.Cell(fila, 7).Value = mencion.Alcance;
            hoja.Cell(fila, 7).Style.NumberFormat.Format = "#,##0";
            fila++;
        }

        if (modelo.Menciones.Count > 0)
        {
            var rango = hoja.Range(1, 1, fila - 1, cabeceras.Length);
            rango.Style.Border.BottomBorder = XLBorderStyleValues.Hair;
            rango.Style.Border.BottomBorderColor = Borde;
            rango.SetAutoFilter();
        }

        hoja.Column(1).Width = 18;
        hoja.Column(2).Width = 16;
        hoja.Column(3).Width = 24;
        hoja.Column(4).Width = 80;
        hoja.Column(5).Width = 13;
        hoja.Column(6).Width = 16;
        hoja.Column(7).Width = 12;
        hoja.SheetView.FreezeRows(1);

        var rangoTexto = hoja.Column(4).CellsUsed();
        foreach (var celda in rangoTexto)
        {
            celda.Style.Alignment.WrapText = true;
        }
    }

    private static void CrearHojaPorDia(XLWorkbook workbook, ModeloReporte modelo)
    {
        var hoja = workbook.Worksheets.Add("Por día");
        string[] cabeceras = ["Día", "Menciones", "Positivas", "Neutras", "Negativas", "Alcance"];

        for (var i = 0; i < cabeceras.Length; i++)
        {
            hoja.Cell(1, i + 1).Value = cabeceras[i];
        }

        EstiloCabecera(hoja.Range(1, 1, 1, cabeceras.Length));

        var fila = 2;
        var grupos = modelo.Menciones
            .GroupBy(m => m.FechaLocal.Date)
            .OrderBy(g => g.Key);

        foreach (var grupo in grupos)
        {
            hoja.Cell(fila, 1).Value = grupo.Key;
            hoja.Cell(fila, 1).Style.DateFormat.Format = "dd/mm/yyyy";
            hoja.Cell(fila, 2).Value = grupo.Count();
            hoja.Cell(fila, 3).Value = grupo.Count(m => m.Sentimiento == "Positivo");
            hoja.Cell(fila, 4).Value = grupo.Count(m => m.Sentimiento == "Neutro");
            hoja.Cell(fila, 5).Value = grupo.Count(m => m.Sentimiento == "Negativo");
            hoja.Cell(fila, 6).Value = grupo.Sum(m => m.Alcance);
            hoja.Cell(fila, 6).Style.NumberFormat.Format = "#,##0";
            fila++;
        }

        if (modelo.Menciones.Count > 0)
        {
            hoja.Range(1, 1, fila - 1, cabeceras.Length).SetAutoFilter();
        }

        hoja.Column(1).Width = 14;
        hoja.Columns(2, 6).Width = 12;
        hoja.SheetView.FreezeRows(1);
    }

    private static void EstiloCabecera(IXLRange rango)
    {
        rango.Style
            .Fill.SetBackgroundColor(FondoPanel)
            .Font.SetBold()
            .Font.SetFontColor(AzulOscuro)
            .Border.SetBottomBorder(XLBorderStyleValues.Thin)
            .Border.SetBottomBorderColor(Azul)
            .Alignment.SetVertical(XLAlignmentVerticalValues.Center);
    }
}
