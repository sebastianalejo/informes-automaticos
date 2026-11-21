using IpNoticias.Application.Models;
using Scriban;

namespace IpNoticias.Infrastructure.Reportes;

public sealed class RenderizadorHtml
{
    public string Renderizar(string plantillaHtml, ModeloReporte modelo)
    {
        var plantilla = Template.Parse(plantillaHtml);

        if (plantilla.HasErrors)
        {
            var errores = string.Join("; ", plantilla.Messages.Select(m => m.Message));
            throw new InvalidOperationException($"La plantilla HTML tiene errores de sintaxis: {errores}");
        }

        return plantilla.Render(modelo);
    }
}
