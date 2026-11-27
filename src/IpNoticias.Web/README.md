# IpNoticias.Web

Frontend ASP.NET Core MVC (.NET 9) para la administración y el monitoreo de los informes automáticos.

## Módulos

- **Dashboard de monitoreo** (`/`): métricas, ejecuciones recientes, filtros por estado y salud de la API/worker.
- **Empresas y destinatarios**: CRUD de empresas, grupos de contacto y destinatarios.

## Ejecución

1. Iniciar `IpNoticias.Api` (por defecto en `http://localhost:5080`).
2. Iniciar `IpNoticias.Worker` para que procese la cola y registre su latido.
3. Ejecutar:

```bash
dotnet run --project src/IpNoticias.Web --urls http://localhost:5290
```

4. Abrir <http://localhost:5290>.

La URL de la API se configura en `appsettings.json` mediante `ApiSettings:BaseUrl`.

## Dashboard

El dashboard consulta `GET /api/dashboard` y muestra:

- Cantidad de empresas e informes.
- Totales de ejecuciones pendientes, enviadas, fallidas y canceladas.
- Ejecuciones recientes con enlaces de descarga de PDF y Excel.
- Estado de la API y del worker (último latido).
- Actualización automática cada 15 segundos.

Filtros disponibles:

| Ruta | Contenido |
|---|---|
| `/` | Todas las ejecuciones recientes |
| `/?categoria=pendientes` | En cola, generando, pendientes de revisión o de envío |
| `/?categoria=enviados` | Ejecuciones enviadas |
| `/?categoria=fallidos` | Ejecuciones con error |
| `/?categoria=cancelados` | Ejecuciones canceladas |

El worker se considera en línea si su último latido tiene menos de 30 segundos. El umbral se configura en el worker y en la API con `Monitoreo:UmbralWorkerSegundos`.

## Rutas MVC

- `/` — dashboard de monitoreo.
- `/Empresas` — listado de empresas.
- `/Empresas/Create` — registro de empresas.
- `/Empresas/Details/{id}` — detalle de empresa y sus grupos.
- `/Grupos/Create?empresaId={id}` — registro de grupos.
- `/Grupos/Details/{id}` — detalle de grupo y sus destinatarios.
- `/Destinatarios/Create?grupoId={id}` — alta de destinatarios.
- `/Destinatarios/Delete?id={id}&grupoId={grupoId}` — confirmación y eliminación.

## Endpoints de API consumidos

- `GET /api/dashboard?categoria={categoria}&limite={limite}`
- `GET /api/monitoreo/servicios`
- `GET /api/empresas`
- `GET /api/empresas/{id}`
- `POST /api/empresas`
- `GET /api/empresas/{empresaId}/grupos`
- `GET /api/grupos/{id}`
- `POST /api/empresas/{empresaId}/grupos`
- `GET /api/grupos/{grupoId}/destinatarios`
- `POST /api/grupos/{grupoId}/destinatarios`
- `DELETE /api/destinatarios/{id}`

La comunicación está encapsulada en `Services/ApiClient.cs`; los controladores no construyen URLs ni realizan serialización manual.

## Integración con otros módulos

- Reutilizar `Views/Shared/_Layout.cshtml`, `wwwroot/css/site.css` y los componentes de estado (`_Alerts.cshtml`) como base visual.
- Mantener `ApiSettings:BaseUrl` como configuración única para la API.
- Las vistas están organizadas por controlador y no requieren modificar los proyectos backend.

## Limitaciones

- La API no expone edición/eliminación de grupos ni edición de destinatarios. El frontend no simula esas operaciones.
- Cada destinatario tiene un único `Email`.
- El dashboard no tiene autenticación en el MVP.
