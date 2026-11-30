# Decisiones técnicas del MVP

## ADR-01 — SQLite + Dapper en lugar de PostgreSQL/SQL Server

**Contexto:** el PDF define SQL Server 2019 para las menciones (BD-01) y PostgreSQL 16 para el proceso (BD-02), pero no hay acceso a las credenciales ni a la infraestructura de la empresa.

**Decisión:** usar un único archivo SQLite con los mismos prefijos de tabla (`CO_MA_*`, `CO_RE_*`) y Dapper como capa de acceso, manteniendo el estilo del SW-02 original.

**Consecuencias:** el proyecto corre sin instalar servidores. Los repositorios están detrás de interfaces, por lo que migrar a PostgreSQL o SQL Server implica cambiar la implementación de `ISqliteConnectionFactory`/repositorios, no los casos de uso.

## ADR-02 — Cola persistente en SQLite en lugar de RabbitMQ

**Contexto:** el PDF usa RabbitMQ 3.13 (SW-04) para desacoplar la API de los workers, pero se acordó un MVP sin RabbitMQ.

**Decisión:** la cola es la propia tabla `CO_RE_EJECUCION`. El worker consulta las filas en `EnCola`/`PendienteEnvio` con `ProximoIntentoEn <= ahora`. La espera de reintentos también se persiste.

**Consecuencias:** sobrevive reinicios, no requiere infraestructura y es suficiente para un worker. Para escalar horizontalmente haría falta un *lease* distribuido o volver a RabbitMQ.

## ADR-03 — QuestPDF en lugar de Playwright

**Contexto:** el PDF define workers con Playwright 1.48 para generar PDF a partir de HTML.

**Decisión:** generar el PDF con QuestPDF (layout nativo) y el HTML con Scriban. Ambos comparten el mismo modelo de reporte.

**Consecuencias:** no hay que descargar Chromium ni levantar un navegador; el PDF es más liviano y determinista. `IGeneradorDocumentos` permite reemplazar QuestPDF por Playwright si se requiere fidelidad HTML→PDF.

## ADR-04 — Gmail SMTP con contraseña de aplicación

**Contexto:** el PDF usa Postfix 3.8 (SW-05). No hay servidor de correo corporativo disponible.

**Decisión:** MailKit contra `smtp.gmail.com:587` con *app password*. Si no hay credenciales, el correo se guarda como `.eml` en `outbox/`.

**Consecuencias:** se puede probar el flujo completo sin enviar correos. Para producción solo cambian `Smtp:Host`, `Smtp:Port` y las credenciales.

## ADR-05 — Destinatarios en BCC

**Decisión:** enviar un único mensaje con todos los destinatarios en BCC.

**Consecuencias:** se evita exponer las direcciones entre clientes. El registro por destinatario se guarda en `CO_RE_EJECUCION_DESTINATARIO`.

## ADR-06 — Zona horaria del negocio

**Decisión:** toda la programación y los periodos se calculan en `America/Lima` (configurable con `ZonaHoraria`). La base y la API trabajan en UTC.

**Consecuencias:** el informe diario cubre el día calendario peruano, no el día UTC. En Windows se usa el ID IANA con respaldo a `SA Pacific Standard Time`.

## ADR-07 — Un worker secuencial

**Decisión:** un solo proceso worker procesa las ejecuciones de a una, con un máximo configurable por ciclo.

**Consecuencias:** no hay condiciones de carrera y SQLite se mantiene simple. El volumen del caso (≈2,000 informes/mes) es holgado para este diseño. Escalar requiere varias instancias y un mecanismo de bloqueo.

## ADR-08 — Datos simulados deterministas

**Decisión:** el seed usa una semilla fija (`20261121`), 3 empresas y 5,381 menciones de 75 días.

**Consecuencias:** las demostraciones y pruebas son reproducibles. Los correos apuntan a `Seed:EmailDestino` (por defecto `demo@ipnoticias.test`).

## ADR-09 — Dashboard MVC y latido del worker

**Contexto:** el caso pide mostrar cantidades, ejecuciones recientes, estados y salud de los servicios. El PDF original define un portal Next.js, pero el equipo incorporó un frontend ASP.NET Core MVC (`IpNoticias.Web`).

**Decisión:** el dashboard vive en `IpNoticias.Web` y consume `GET /api/dashboard`. El worker registra un latido cada 10 segundos en `CO_MA_SERVICIO` mediante un `BackgroundService` independiente del procesamiento. La API marca al worker como `EnLinea` si el último latido tiene menos de 30 segundos.

**Consecuencias:** el estado del worker es visible sin exponer un puerto HTTP adicional y sobrevive reinicios. El latido es independiente de la generación, por lo que un informe lento no marca falsamente al worker como caído. El umbral y el intervalo son configurables con `Monitoreo`.
