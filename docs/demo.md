# Guion de demostración

Este guion recorre el flujo completo del BPMN usando los datos de ejemplo.

## Preparación

1. Abrir tres terminales en la raíz del proyecto.
2. Terminal 1:

```bash
dotnet run --project src/IpNoticias.Api --urls http://localhost:5080
```

3. Terminal 2:

```bash
dotnet run --project src/IpNoticias.Worker
```

4. Terminal 3:

```bash
dotnet run --project src/IpNoticias.Web --urls http://localhost:5290
```

5. Abrir el dashboard: <http://localhost:5290> y Swagger: <http://localhost:5080/swagger>

> La primera ejecución crea la base y carga las 5,381 menciones. Puede tardar unos segundos.

## Paso 1 — Estado inicial

```powershell
Invoke-RestMethod http://localhost:5080/api/health
Invoke-RestMethod http://localhost:5080/api/demo/estado
```

Resultado esperado:

```json
{
  "empresas": 3,
  "informes": 3,
  "ejecuciones": 0,
  "menciones": 5381,
  "enviadas": 0,
  "pendientes": 0
}
```

## Paso 2 — Ver los informes configurados

```powershell
Invoke-RestMethod http://localhost:5080/api/informes | Format-Table nombre, empresa, periodicidad, proximaEjecucionUtc
```

| Informe | Empresa | Periodicidad | Revisión |
|---|---|---|---|
| Informe diario de menciones | Grupo Andino S.A. | Diario 08:00 | No |
| Informe mensual consolidado | Banco Pacífico | Mensual día 1, 09:00 | Sí |
| Reporte diario de marca | Telecom Sur | Diario 18:00 | No |

## Paso 2.1 — Dashboard de monitoreo

Abrir <http://localhost:5290>. El panel muestra:

- Cantidad de **empresas** e **informes**.
- Totales de ejecuciones **pendientes, enviadas, fallidas y canceladas**.
- **Ejecuciones recientes** con enlaces a PDF y Excel.
- Estado de **API** y **worker**.

Probar los filtros:

- **Todas:** `/`
- **Pendientes:** `/?categoria=pendientes`
- **Enviadas:** `/?categoria=enviados`
- **Fallidas:** `/?categoria=fallidos`
- **Canceladas:** `/?categoria=cancelados`

Para comprobar el estado del worker:

1. Detener la terminal del worker.
2. Esperar 35 segundos.
3. Actualizar el dashboard: el worker aparece como **Sin señal**.
4. Volver a iniciar el worker: en pocos segundos pasa a **En línea**.

También se puede consultar por API:

```powershell
Invoke-RestMethod "http://localhost:5080/api/dashboard?categoria=todos&limite=10"
Invoke-RestMethod "http://localhost:5080/api/monitoreo/servicios"
```

## Paso 3 — Ejecutar el informe diario

```powershell
$id = "66666666-6666-6666-6666-666666666666"

Invoke-RestMethod -Method Post `
  -Uri "http://localhost:5080/api/informes/$id/ejecutar" `
  -ContentType "application/json" -Body "{}"
```

El worker lo procesa en pocos segundos. Consultar:

```powershell
Invoke-RestMethod "http://localhost:5080/api/ejecuciones?limite=5" |
  Format-Table informe, estado, origen, periodoDesde, periodoHasta
```

Estados esperados: `EnCola` → `GenerandoPdf` → `Enviado`.

Ver el detalle con destinatarios:

```powershell
Invoke-RestMethod "http://localhost:5080/api/ejecuciones/{id}" | ConvertTo-Json -Depth 6
```

## Paso 4 — Descargar los documentos

```powershell
$ejecucion = (Invoke-RestMethod "http://localhost:5080/api/ejecuciones?limite=1")[0].id

Invoke-WebRequest "http://localhost:5080/api/ejecuciones/$ejecucion/pdf"   -OutFile "informe.pdf"
Invoke-WebRequest "http://localhost:5080/api/ejecuciones/$ejecucion/excel" -OutFile "informe.xlsx"
Invoke-WebRequest "http://localhost:5080/api/ejecuciones/$ejecucion/html"  -OutFile "informe.html"
```

También se pueden abrir directamente desde Swagger con el botón **Try it out**.

## Paso 5 — Flujo con revisión (informe mensual)

```powershell
$mensual = "77777777-7777-7777-7777-777777777777"

Invoke-RestMethod -Method Post `
  -Uri "http://localhost:5080/api/informes/$mensual/ejecutar" `
  -ContentType "application/json" -Body "{}"
```

Esperar y verificar que queda **sin enviar**:

```powershell
Invoke-RestMethod "http://localhost:5080/api/ejecuciones?estado=PendienteRevision"
```

Aprobar:

```powershell
$id = (Invoke-RestMethod "http://localhost:5080/api/ejecuciones?estado=PendienteRevision")[0].id
Invoke-RestMethod -Method Post "http://localhost:5080/api/ejecuciones/$id/aprobar"
```

El worker lo envía y el estado pasa a `Enviado`.

## Paso 6 — Demostrar el scheduler

Programar el informe diario para dentro de 2 minutos (hora Lima):

```powershell
$hora = [DateTime]::UtcNow.AddHours(-5).AddMinutes(2).ToString("HH:mm")

Invoke-RestMethod -Method Post `
  -Uri "http://localhost:5080/api/informes/66666666-6666-6666-6666-666666666666/programacion" `
  -ContentType "application/json" `
  -Body (@{ hora = $hora; diaDelMes = $null } | ConvertTo-Json)
```

Esperar hasta 2 minutos y consultar:

```powershell
Invoke-RestMethod "http://localhost:5080/api/ejecuciones?informeId=66666666-6666-6666-6666-666666666666" |
  Format-Table estado, origen, creadoEn
```

Debe aparecer una ejecución con `origen = Programada`.

## Paso 7 — Reintentos y errores (opcional)

Para una demostración rápida del error:

1. Configurar `Procesamiento:MaxIntentos` en `1` (en `appsettings.json` del worker).
2. Poner una contraseña SMTP inválida en user-secrets.
3. Ejecutar un informe.
4. El estado pasa a `Error` y se registra `ultimoError`.
5. Corregir la credencial y usar `POST /api/ejecuciones/{id}/reintentar`.

Con la configuración normal (`MaxIntentos = 3`) los reintentos esperan 1, 5 y 15 minutos.

## Paso 8 — Reiniciar la demo

```powershell
Invoke-RestMethod -Method Post `
  -Uri "http://localhost:5080/api/demo/reiniciar" `
  -ContentType "application/json" -Body "{}"
```

Borra ejecuciones, archivos y correos `.eml`, y vuelve a sembrar empresas, informes y menciones.

---

## Dónde mirar

- **Logs del worker**: consola de la terminal 2. Muestra cada ejecución, el resultado y los reintentos.
- **Correos en modo simulación**: carpeta `%LOCALAPPDATA%\IpNoticias.Informes\outbox` (archivos `.eml`).
- **Documentos**: `%LOCALAPPDATA%\IpNoticias.Informes\storage`.
- **Base de datos**: `%LOCALAPPDATA%\IpNoticias.Informes\cores.db`.
