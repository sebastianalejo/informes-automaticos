# Mapeo de los IC del PDF al proyecto

El PDF del caso **IP Noticias – Área CORES** define 17 elementos de configuración (IC): 9 de software/datos/documentación y 8 de hardware/red/energía. Este documento indica cómo se cubre cada uno en el MVP.

## Software, datos y documentación

| IC | Nombre en el PDF | Implementación en el proyecto | Estado |
|---|---|---|---|
| **SW-01** | Portal web Next.js 14.2 | `src/IpNoticias.Web` (ASP.NET Core MVC) con dashboard de monitoreo y administración de empresas, grupos y destinatarios. Se adaptó Next.js a MVC por el alcance en C#. | Implementado (tecnología adaptada) |
| **SW-02** | API backend .NET 9 + Dapper | `src/IpNoticias.Api` (endpoints), `src/IpNoticias.Application` (casos de uso) y `src/IpNoticias.Infrastructure/Persistencia/Repositorios` (Dapper). | Implementado |
| **SW-03** | Workers PDF (Playwright) | `src/IpNoticias.Worker` + `GeneradorPdf` y `GeneradorExcel`. Se usa QuestPDF en lugar de Playwright y la interfaz `IGeneradorDocumentos` permite sustituirlo. | Implementado (tecnología adaptada) |
| **SW-04** | RabbitMQ 3.13 | Reemplazado por una **cola persistente en SQLite**: estado `EnCola` + `ProximoIntentoEn`. | Adaptado al MVP |
| **SW-05** | Servicio SMTP (Postfix) | `SmtpEmailSender` con MailKit. En desarrollo usa Gmail SMTP; en producción se apunta a Postfix. | Implementado |
| **BD-01** | SQL Server CORES/NUMA (menciones) | No hay acceso a la base de la empresa. Se creó la tabla `CO_MA_MENCION` y un *seed* de 5,381 menciones. El repositorio `IMencionRepository` queda listo para conectar la fuente real. | Simulado |
| **BD-02** | PostgreSQL 16 (proceso) | SQLite `cores.db` con los mismos prefijos del PDF: `CO_MA_EMPRESA`, `CO_MA_GRUPO_CONTACTO`, `CO_MA_DESTINATARIO`, `CO_MA_PLANTILLA`, `CO_RE_INFORME`, `CO_RE_PROGRAMACION`, `CO_RE_EJECUCION`, `CO_RE_EJECUCION_DESTINATARIO` y `CO_MA_SERVICIO` (latido del worker). | Adaptado al MVP |
| **DA-01** | Archivos PDF/Excel | `LocalFileStorage` guarda HTML, PDF y Excel en `storage/{empresa}/{informe}/{periodo}_{ejecucion}/`. Se descargan por API. | Implementado |
| **DOC-01** | Documentación del proyecto | `README.md`, `docs/mapeo-ic.md`, `docs/demo.md`, `docs/decisiones.md` y `IpNoticias.Api.http`. | Implementado |

## Hardware, red y energía

Los IC de infraestructura física no se virtualizan en el MVP; el sistema corre en el equipo de desarrollo.

| IC | Nombre | Tratamiento |
|---|---|---|
| **HW-01** | Servidor de aplicaciones | Equipo local ejecutando `IpNoticias.Api`. |
| **HW-02** | Servidor de workers | Equipo local ejecutando `IpNoticias.Worker`. |
| **HW-03** | Servidor de base de datos | Archivo SQLite local (`cores.db`). |
| **HW-04** | Servidor de correo | Se usa Gmail SMTP; en producción sería el servidor Postfix. |
| **HW-05** | Almacenamiento NAS | Carpeta local `storage/` (configurable con `Datos:Root`). |
| **HW-06** | Equipos de trabajo | Navegador con el dashboard `IpNoticias.Web` y Swagger del equipo del administrador. |
| **RD-01** | Equipos de red | Fuera de alcance (sin infraestructura corporativa). |
| **EN-01** | Respaldo de energía | Fuera de alcance. |

## Trazabilidad con el BPMN

| Paso del BPMN | Implementación |
|---|---|
| Configurar informe (Administrador) | `POST/PUT /api/informes`, grupos y plantillas |
| Programar ejecución (Programador) | `POST /api/informes/{id}/programacion` + `ProgramadorInformes` |
| Encolar informe (`EN_COLA`) | `Ejecucion.Encolar` + worker |
| Extraer datos de menciones | `IMencionRepository.ObtenerPorEmpresaYPeriodoAsync` |
| Generar HTML, PDF y Excel (`GENERANDO_PDF`) | `GeneradorDocumentos` |
| ¿Generación exitosa? | `RegistrarDocumentos` / `RegistrarFallo` |
| ¿Quedan reintentos? | `Ejecucion.RegistrarFallo` con backoff 1/5/15 min |
| Cancelar y registrar error | Estado `Error`; `POST /api/ejecuciones/{id}/cancelar` |
| Revisar informe | Estado `PendienteRevision` |
| Corregir plantilla/configuración | `POST /api/plantillas/{id}/versiones`, `POST /api/ejecuciones/{id}/regenerar` |
| Enviar correo (`ENVIADO`) | `SmtpEmailSender` + estado `Enviado` |
| Recibir informe (Destinatarios) | Correo con PDF y Excel adjuntos |
| Consultar estado y ejecuciones | `GET /api/dashboard`, `GET /api/monitoreo/servicios` y `IpNoticias.Web` |
| Detectar worker caído | `LatidoWorkerService` + tabla `CO_MA_SERVICIO` + umbral configurable |

## Solicitudes de cambio del PDF

| SC | Cambio solicitado | Soporte en el proyecto |
|---|---|---|
| **SC-002** | Agregar el grupo de contacto “Gerencia Comercial” con 3 destinatarios | `POST /api/empresas/{id}/grupos` y `POST /api/grupos/{id}/destinatarios`, sin cambios de código. Es un cambio estándar de configuración. |
| **SC-003** | Nueva sección “Top 10 de fuentes con más menciones” | La plantilla HTML incluye el bloque de fuentes y el Top 10 de menciones. `POST /api/plantillas/{id}/versiones` crea una nueva versión y actualiza los informes. |
| **SC-001** | Restauración urgente de los workers de PDF | El worker reencola automáticamente las ejecuciones que quedaron en `GenerandoPdf` al reiniciarse. `POST /api/ejecuciones/{id}/regenerar` y `/reintentar` permiten reprocesar. |
