namespace IpNoticias.Web.Models;

public static class PlantillaEjemplo
{
    public const string Html = """
<!DOCTYPE html>
<html lang="es">
<head><meta charset="utf-8"><title>{{ informe | html.escape }}</title></head>
<body style="margin:0;padding:24px;background:#eef2f7;font-family:Arial,sans-serif;color:#243447">
<main style="max-width:760px;margin:auto;background:#fff;border-radius:12px;overflow:hidden">
<header style="padding:28px 32px;background:#0e2a47;color:#fff">
  <div style="font-size:12px;letter-spacing:2px;color:#9fc2ea">CORES · IP NOTICIAS</div>
  <h1 style="margin:8px 0;font-size:26px">{{ informe | html.escape }}</h1>
  <div>{{ empresa | html.escape }} · {{ periodicidad | html.escape }}</div>
</header>
<section style="padding:24px 32px"><strong>Periodo: {{ periodo | html.escape }}</strong><div style="color:#6b7a90;font-size:12px">{{ generado | html.escape }}</div>
  <div style="display:flex;gap:8px;margin-top:20px;flex-wrap:wrap">
    <div style="flex:1;min-width:120px;padding:14px;background:#f2f6fb;border-left:3px solid #1f6feb"><small>MENCIONES</small><h2>{{ resumen.total_menciones }}</h2></div>
    <div style="flex:1;min-width:120px;padding:14px;background:#f2f6fb;border-left:3px solid #1f6feb"><small>ALCANCE</small><h2>{{ resumen.alcance_total }}</h2></div>
    <div style="flex:1;min-width:120px;padding:14px;background:#f2f6fb;border-left:3px solid #1b8a5a"><small>POSITIVAS</small><h2>{{ resumen.positivas }}</h2></div>
    <div style="flex:1;min-width:120px;padding:14px;background:#f2f6fb;border-left:3px solid #c0392b"><small>NEGATIVAS</small><h2>{{ resumen.negativas }}</h2></div>
  </div>
  <h3 style="font-size:15px;border-bottom:2px solid #e3ebf5;padding-bottom:7px;margin-top:28px">Sentimiento</h3>
  <p><b style="color:#1b8a5a">Positivo {{ resumen.porcentaje_positivas }}%</b> · <b>Neutro {{ resumen.porcentaje_neutras }}%</b> · <b style="color:#c0392b">Negativo {{ resumen.porcentaje_negativas }}%</b></p>
  <h3 style="font-size:15px;border-bottom:2px solid #e3ebf5;padding-bottom:7px;margin-top:28px">Menciones por fuente</h3>
  {{ if resumen.fuentes.size == 0 }}<p>No se registraron menciones.</p>{{ else }}
  <table style="width:100%;border-collapse:collapse"><tr style="background:#f2f6fb"><th align="left">Fuente</th><th align="right">Menciones</th><th align="right">%</th></tr>
  {{ for fuente in resumen.fuentes }}<tr><td>{{ fuente.nombre | html.escape }}</td><td align="right">{{ fuente.total }}</td><td align="right">{{ fuente.porcentaje }}%</td></tr>{{ end }}</table>{{ end }}
  <h3 style="font-size:15px;border-bottom:2px solid #e3ebf5;padding-bottom:7px;margin-top:28px">Tópicos frecuentes</h3>
  <p>{{ for topico in resumen.topicos }}<span style="display:inline-block;background:#f2f6fb;border-radius:12px;padding:5px 10px;margin:3px">{{ topico.nombre | html.escape }} <b>{{ topico.total }}</b></span>{{ end }}</p>
  <h3 style="font-size:15px;border-bottom:2px solid #e3ebf5;padding-bottom:7px;margin-top:28px">Menciones destacadas</h3>
  {{ if resumen.top_menciones.size == 0 }}<p>No hay menciones.</p>{{ else }}{{ for mencion in resumen.top_menciones }}<article style="padding:12px;margin:10px 0;background:#f8fafd;border-left:3px solid #9fc2ea"><small>{{ mencion.fuente | html.escape }} · {{ mencion.autor | html.escape }} · {{ mencion.fecha_texto }}</small><div>{{ mencion.texto | html.escape }}</div><small>{{ mencion.sentimiento }} · {{ mencion.topico | html.escape }} · Alcance {{ mencion.alcance_texto }}</small></article>{{ end }}{{ end }}
</section><footer style="padding:20px 32px;color:#8a99ad;font-size:11px;border-top:1px solid #e3ebf5">Informe de demostración del Área CORES. El contenido se puede editar libremente.</footer>
</main></body></html>
""";
}
