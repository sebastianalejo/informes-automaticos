# Automatización de informes — IP Noticias / Área CORES

Proyecto en **C# / .NET 9** que automatiza la generación y el envío de los informes diarios y mensuales de monitoreo de medios descritos en el caso **IP Noticias – Área CORES** (proyecto T3).

El sistema permite configurar informes, programarlos, extraer las menciones, generar **HTML, PDF y Excel**, aplicar una revisión opcional y enviarlos por correo a los grupos de contacto, con trazabilidad de estados y reintentos automáticos.

---

## 1. Qué implementa

| Capacidad | Implementación |
|---|---|
| Configuración de informes | API REST + Swagger + dashboard web |
| Programación diaria y mensual | Worker con zona horaria `America/Lima` |
| Extracción de menciones | Repositorio sobre datos de demostración (5,381 menciones) |
| Generación de documentos | Plantilla HTML (Scriban), PDF (QuestPDF) y Excel (ClosedXML) |
| Revisión antes del envío | Estado `PendienteRevision` + endpoint de aprobación |
| Envío por correo | MailKit + Gmail SMTP con contraseña de aplicación |
| Reintentos y errores | Backoff 1/5/15 min, hasta 3 intentos, estado `Error` |
| Trazabilidad | Estados, intentos, último error, destinatarios y fechas |
| Persistencia | SQLite + Dapper con los prefijos del PDF (`CO_MA_*`, `CO_RE_*`) |
| Almacenamiento | Carpeta local equivalente a DA-01 (PDF, Excel y HTML) |
| Monitoreo | Dashboard web, filtros por estado y latido del worker |
| Pruebas | 28 pruebas unitarias y de integración |

> Alcance acordado: **MVP backend + worker + dashboard web**, sin RabbitMQ, con datos simulados porque no hay acceso a las credenciales ni a las bases CORES/NUMA de la empresa. El portal Next.js del PDF se adaptó a un frontend ASP.NET Core MVC.

---

## 2. Arquitectura

```
┌─────────────────────────────┐
│  Dashboard web (SW-01)      │   ASP.NET Core MVC
│  IpNoticias.Web             │
└──────────────┬──────────────┘
               │ HTTP (JSON)
┌──────────────▼──────────────┐
│  Swagger / API REST         │   SW-02 · .NET 9 + Dapper
│  IpNoticias.Api             │
└──────────────┬──────────────┘
               │ escribe ejecuciones EN_COLA
┌──────────────▼──────────────┐
│  SQLite (BD-02)             │   cola persistente + configuración
└──────────────┬──────────────┘
               │
┌──────────────▼──────────────┐
│  Worker (SW-03)             │   scheduler + procesamiento + latido
│  IpNoticias.Worker          │
└──────┬───────────┬──────────┘
       │           │
       ▼           ▼
  PDF/Excel     Correo SMTP (SW-05)
  (DA-01)       Gmail / MailKit
```

**Capas**

```
src/
├─ IpNoticias.Domain/          Entidades y máquina de estados
├─ IpNoticias.Application/     Casos de uso, puertos y reglas del flujo
├─ IpNoticias.Infrastructure/  SQLite/Dapper, plantillas, PDF, Excel, SMTP, storage
├─ IpNoticias.Api/             Minimal API + Swagger
├─ IpNoticias.Worker/          Scheduler, procesamiento y latido
└─ IpNoticias.Web/             Dashboard y administración ASP.NET Core MVC
tests/IpNoticias.Tests/        xUnit + FluentAssertions
docs/                          Mapeo de IC y guion de demo
```

---

## 3. Requisitos

- **.NET SDK 9.0** (el proyecto se probó con 9.0.321).
- Windows, Linux o macOS.
- Una cuenta de Gmail con verificación en dos pasos (solo si se desea envío real).

Verificar la instalación:

```bash
dotnet --version
```

---

## 4. Puesta en marcha

Desde la raíz de la solución:

```bash
dotnet restore
dotnet build
```

Abrir **tres terminales**.

**Terminal 1 — API:**

```bash
dotnet run --project src/IpNoticias.Api --urls http://localhost:5080
```

Swagger: <http://localhost:5080/swagger>

**Terminal 2 — Worker:**

```bash
dotnet run --project src/IpNoticias.Worker
```

**Terminal 3 — Dashboard web:**

```bash
dotnet run --project src/IpNoticias.Web --urls http://localhost:5290
```

Dashboard: <http://localhost:5290>

El API crea la base de datos y carga los datos de demostración en el primer arranque. El worker revisa las programaciones cada 30 segundos, procesa la cola cada 5 segundos y registra un latido cada 10 segundos.

### Rutas de datos

Por defecto todo se guarda fuera del repositorio, en:

| Sistema | Ruta |
|---|---|
| Windows | `%LOCALAPPDATA%\IpNoticias.Informes` |
| Linux | `~/.local/share/IpNoticias.Informes` |
| macOS | `~/Library/Application Support/IpNoticias.Informes` |

Contenido:

```
IpNoticias.Informes/
├─ cores.db        Base SQLite (configuración, menciones y ejecuciones)
├─ storage/        PDF, Excel y HTML generados (DA-01)
└─ outbox/         Correos .eml cuando SMTP está en modo simulación
```

Se puede cambiar con `Datos:Root` en `appsettings.json`.

### Dashboard de monitoreo

Disponible en <http://localhost:5290>:

- Cantidad de **empresas** e **informes** configurados.
- Totales de ejecuciones **pendientes, enviadas, fallidas y canceladas**.
- **Ejecuciones recientes** con estado, periodo, intentos y enlaces al PDF/Excel.
- Filtros por categoría.
- Estado de **API** y **worker**, con el último latido del worker.
- Actualización automática cada 15 segundos.

El worker registra su latido cada 10 segundos en `CO_MA_SERVICIO`. La API lo considera en línea si la última señal tiene menos de 30 segundos. Ambos valores se configuran en `Monitoreo`:

```json
"Monitoreo": {
  "IntervaloLatidoSegundos": 10,
  "UmbralWorkerSegundos": 30
}
```

Endpoints de monitoreo:

```http
GET http://localhost:5080/api/dashboard?categoria=todos&limite=20
GET http://localhost:5080/api/monitoreo/servicios
```

---

## 5. Configurar Gmail (envío real)

1. Activá la **verificación en dos pasos** en la cuenta de Google.
2. Creá una **contraseña de aplicación** en <https://myaccount.google.com/apppasswords>.
3. Guardá las credenciales en **user-secrets** del worker (no se suben al repositorio):

```bash
cd src/IpNoticias.Worker

dotnet user-secrets set "Smtp:User" "tucorreo@gmail.com"
dotnet user-secrets set "Smtp:Password" "abcdefghijklmnop"
dotnet user-secrets set "Smtp:FromEmail" "tucorreo@gmail.com"
dotnet user-secrets set "Smtp:FromName" "CORES · IP Noticias"
```

> La contraseña de aplicación tiene 16 caracteres. Pegala **sin espacios**.

4. Indicá el correo de destino de los datos de demostración en `Seed:EmailDestino`, en **ambos** archivos:

- `src/IpNoticias.Api/appsettings.json`
- `src/IpNoticias.Worker/appsettings.json`

```json
"Seed": {
  "Habilitado": true,
  "EmailDestino": "tucorreo@gmail.com"
}
```

5. **Reiniciá el API y el worker** para que tomen la nueva configuración y, si la base ya fue creada, reiniciá los datos de demostración:

```http
POST http://localhost:5080/api/demo/reiniciar
```

También podés borrar la carpeta `%LOCALAPPDATA%\IpNoticias.Informes`.

> **Sin credenciales** el sistema funciona igual: guarda cada correo como `.eml` en `outbox/`. Esto permite probar el flujo completo sin enviar nada.

---

## 6. Flujo y estados

```
PROGRAMADO → EN_COLA → GENERANDO_PDF → PENDIENTE_REVISION → PENDIENTE_ENVIO → ENVIADO
                 │          │
                 │          ├─ falla y quedan intentos → EN_COLA (1, 5, 15 min)
                 │          └─ falla sin intentos → ERROR
                 └─ reenvío manual / regeneración → EN_COLA
Cualquier estado no enviado → CANCELADO
```

- Los informes **diarios** procesan el día anterior completo (00:00 a 00:00, hora Lima).
- Los informes **mensuales** procesan el mes anterior completo.
- Si `requiereRevision = true`, el worker genera los documentos y espera la aprobación manual.
- Los correos se envían con los destinatarios en **BCC** para proteger su privacidad.

---

## 7. Endpoints principales

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/health` | Estado del servicio |
| GET | `/api/dashboard` | Métricas, ejecuciones recientes y estado de servicios |
| GET | `/api/monitoreo/servicios` | Estado de la API y latido del worker |
| GET | `/api/demo/estado` | Conteo de datos de la demo |
| POST | `/api/demo/reiniciar` | Reinicia datos y archivos |
| GET/POST | `/api/empresas` | Empresas |
| GET/POST | `/api/empresas/{id}/grupos` | Grupos de contacto |
| GET/POST | `/api/grupos/{id}/destinatarios` | Destinatarios |
| DELETE | `/api/destinatarios/{id}` | Elimina un destinatario |
| GET | `/api/plantillas` | Plantillas disponibles |
| GET | `/api/plantillas/{id}` | Plantilla con su HTML |
| POST | `/api/plantillas/{id}/versiones` | Nueva versión de plantilla |
| GET/POST | `/api/informes` | Lista y creación de informes |
| GET/PUT | `/api/informes/{id}` | Detalle y actualización |
| POST | `/api/informes/{id}/programacion` | Hora y día de ejecución |
| POST | `/api/informes/{id}/ejecutar` | Ejecuta ahora (periodo natural) |
| GET | `/api/ejecuciones` | Lista con filtros `estado`, `informeId`, `empresaId` |
| GET | `/api/ejecuciones/{id}` | Detalle + destinatarios |
| POST | `/api/ejecuciones/{id}/aprobar` | Aprueba un informe en revisión |
| POST | `/api/ejecuciones/{id}/reintentar` | Reencola tras un error |
| POST | `/api/ejecuciones/{id}/regenerar` | Descarta documentos y regenera |
| POST | `/api/ejecuciones/{id}/cancelar` | Cancela la ejecución |
| GET | `/api/ejecuciones/{id}/pdf` | Descarga el PDF |
| GET | `/api/ejecuciones/{id}/excel` | Descarga el Excel |
| GET | `/api/ejecuciones/{id}/html` | Descarga el HTML |

Fechas y horas: la API devuelve **UTC en formato ISO 8601**. La programación se expresa en hora de Lima (`America/Lima`).

---

## 8. Datos de demostración

Al primer arranque se crean:

- 3 empresas: Grupo Andino S.A., Banco Pacífico y Telecom Sur.
- 4 grupos de contacto y 9 destinatarios.
- 1 plantilla HTML versionada.
- 3 informes:
  - **Informe diario de menciones** (Grupo Andino) — 08:00, sin revisión.
  - **Informe mensual consolidado** (Banco Pacífico) — día 1 a las 09:00, con revisión.
  - **Reporte diario de marca** (Telecom Sur) — 18:00, sin revisión.
- **5,381 menciones simuladas** de los últimos 75 días (fuentes, sentimiento, tópico y alcance).

Los IDs fijos permiten probar con `curl` o Swagger, por ejemplo:

```
Informe diario Andina:     66666666-6666-6666-6666-666666666666
Informe mensual Banco:     77777777-7777-7777-7777-777777777777
Informe diario Telecom:    88888888-8888-8888-8888-888888888888
Plantilla base:            55555555-5555-5555-5555-555555555555
```

---

## 9. Pruebas

```bash
dotnet test
```

Resultado esperado: **28 pruebas superadas**.

Incluyen:

- Máquina de estados: flujo feliz, reintentos, revisión, cancelación y regeneración.
- Cálculo de próxima ejecución y periodos (diario/mensual, zona Lima).
- Construcción del resumen del informe (porcentajes, fuentes, Top 10).
- Generación real de PDF, Excel y HTML.
- Estado del worker: en línea, sin señal y umbral de latido.
- Totales del dashboard y filtros por categoría.
- **Prueba de integración completa**: SQLite + seed + generación + envío simulado + aprobación + dashboard.

---

## 10. Demo

El guion paso a paso está en [`docs/demo.md`](docs/demo.md).

Resumen:

```powershell
# 1. Ejecutar el informe diario
Invoke-RestMethod -Method Post `
  -Uri "http://localhost:5080/api/informes/66666666-6666-6666-6666-666666666666/ejecutar" `
  -ContentType "application/json" -Body "{}"

# 2. Consultar el estado
Invoke-RestMethod "http://localhost:5080/api/ejecuciones?limite=5"

# 3. Descargar el PDF (reemplazar {id})
Invoke-WebRequest "http://localhost:5080/api/ejecuciones/{id}/pdf" -OutFile "informe.pdf"
```

---

## 11. Mapeo con los IC del PDF

Ver [`docs/mapeo-ic.md`](docs/mapeo-ic.md). Resumen:

- **SW-02** → `IpNoticias.Api` + `Application` + repositorios Dapper.
- **SW-03** → `IpNoticias.Worker` + generadores PDF/Excel + latido.
- **SW-04** → reemplazado por cola persistente en SQLite (sin RabbitMQ).
- **SW-05** → `SmtpEmailSender` (MailKit/Gmail).
- **BD-01** → tabla `CO_MA_MENCION` con datos simulados.
- **BD-02** → SQLite con tablas `CO_RE_*` y `CO_MA_SERVICIO`.
- **DA-01** → `LocalFileStorage`.
- **SW-01** → `IpNoticias.Web` (dashboard y administración MVC).
- **HW / RD / EN** → fuera del alcance del MVP.

---

## 12. Limitaciones y siguientes pasos

- **RabbitMQ** no se usa: la cola vive en SQLite (`EN_COLA` + `ProximoIntentoEn`). Es suficiente para un worker y sobrevive reinicios.
- **Playwright** no se usa: el PDF se genera con QuestPDF. La interfaz `IGeneradorDocumentos` permite cambiarlo.
- **SQLite** reemplaza PostgreSQL/SQL Server. Los repositorios Dapper están aislados para migrar.
- **Sin autenticación** en la API ni en el dashboard (MVP). En producción: API key, JWT o login.
- **Un solo worker**: el diseño actual no implementa bloqueo distribuido. Para escalar, usar RabbitMQ y *leases*.
- **Gmail** tiene límites de envío; en producción corresponde Postfix (SW-05 del PDF).
- El dashboard cubre administración y monitoreo; el portal de clientes con dashboards históricos (SW-01 del PDF) queda como siguiente paso.

---

## 13. Estructura de la documentación

| Archivo | Contenido |
|---|---|
| `README.md` | Este documento |
| `docs/mapeo-ic.md` | Relación entre los 17 IC del PDF y el código |
| `docs/demo.md` | Guion de demostración paso a paso |
| `docs/decisiones.md` | Decisiones técnicas del MVP |
| `src/IpNoticias.Api/IpNoticias.Api.http` | Peticiones de ejemplo para VS Code / Rider |
