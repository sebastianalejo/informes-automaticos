# IpNoticias.Web

Frontend ASP.NET Core MVC (.NET 9) para el módulo de Empresas y Destinatarios.

## Ejecución

1. Iniciar `IpNoticias.Api` (por defecto en `http://localhost:5080`).
2. Ejecutar `dotnet run --project src/IpNoticias.Web/IpNoticias.Web.csproj`.
3. Abrir la URL indicada por ASP.NET Core. La URL de la API se configura en `appsettings.json` mediante `ApiSettings:BaseUrl`.

## Rutas MVC

- `/Empresas` — listado de empresas.
- `/Empresas/Create` — registro de empresas.
- `/Empresas/Details/{id}` — detalle de empresa y sus grupos.
- `/Grupos/Create?empresaId={id}` — registro de grupos.
- `/Grupos/Details/{id}` — detalle de grupo y sus destinatarios.
- `/Destinatarios/Create?grupoId={id}` — alta de destinatarios.
- `/Destinatarios/Delete?id={id}&grupoId={grupoId}` — confirmación y eliminación.

## Endpoints de API consumidos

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
- Añadir los nuevos controladores al `sidebar-nav` del layout cuando se incorporen módulos posteriores.
- Mantener `ApiSettings:BaseUrl` como configuración única para la API.
- Las vistas están organizadas por controlador y no requieren modificar los proyectos backend.

## Limitaciones del backend

La API actual no expone operaciones de edición o eliminación de grupos, ni edición de destinatarios. Tampoco modela varias direcciones de correo: cada destinatario tiene un único `Email`. El frontend no simula esas operaciones y las indica en la interfaz.
