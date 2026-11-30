namespace IpNoticias.Web.Services;

public interface IApiClient
{
    Task<DashboardDto> ObtenerDashboardAsync(string categoria, int limite = 20, CancellationToken cancellationToken = default);
    Task<EstadoServiciosDto> ObtenerEstadoServiciosAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EmpresaDto>> ObtenerEmpresasAsync(CancellationToken cancellationToken = default);
    Task<EmpresaDto?> ObtenerEmpresaAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EmpresaDto> CrearEmpresaAsync(CrearEmpresaDto request, CancellationToken cancellationToken = default);
    Task EliminarEmpresaAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GrupoDto>> ObtenerGruposPorEmpresaAsync(Guid empresaId, CancellationToken cancellationToken = default);
    Task<GrupoDto?> ObtenerGrupoAsync(Guid id, CancellationToken cancellationToken = default);
    Task<GrupoDto> CrearGrupoAsync(Guid empresaId, CrearGrupoDto request, CancellationToken cancellationToken = default);
    Task EliminarGrupoAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DestinatarioDto>> ObtenerDestinatariosAsync(Guid grupoId, CancellationToken cancellationToken = default);
    Task<DestinatarioDto> CrearDestinatarioAsync(Guid grupoId, CrearDestinatarioDto request, CancellationToken cancellationToken = default);
    Task EliminarDestinatarioAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PlantillaDto>> ObtenerPlantillasAsync(CancellationToken cancellationToken = default);
    Task<PlantillaDetalleDto?> ObtenerPlantillaAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Guid> CrearPlantillaAsync(CrearPlantillaDto request, CancellationToken cancellationToken = default);
    Task<PlantillaDetalleDto> ActualizarPlantillaAsync(Guid id, ActualizarPlantillaDto request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PlantillaDetalleDto>> ObtenerVersionesPlantillaAsync(Guid id, CancellationToken cancellationToken = default);
    Task EliminarPlantillaAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InformeDto>> ObtenerInformesAsync(CancellationToken cancellationToken = default);
    Task<InformeDetalleDto?> ObtenerInformeAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Guid> CrearInformeAsync(CrearInformeDto request, CancellationToken cancellationToken = default);
    Task<InformeDto> ActualizarInformeAsync(Guid id, ActualizarInformeDto request, CancellationToken cancellationToken = default);
    Task<ProgramacionDto?> ProgramarInformeAsync(Guid id, ProgramarInformeDto request, CancellationToken cancellationToken = default);
    Task<Guid> EjecutarInformeAhoraAsync(Guid id, EjecutarAhoraDto? request = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EjecucionDto>> ObtenerEjecucionesAsync(string? estado = null, Guid? informeId = null, Guid? empresaId = null, int? limite = null, CancellationToken cancellationToken = default);
    Task<EjecucionDetalleDto?> ObtenerEjecucionAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiFileDownload> DescargarEjecucionPdfAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiFileDownload> DescargarEjecucionExcelAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiFileDownload> DescargarEjecucionHtmlAsync(Guid id, CancellationToken cancellationToken = default);
    Task AprobarEjecucionAsync(Guid id, CancellationToken cancellationToken = default);
    Task ReintentarEjecucionAsync(Guid id, CancellationToken cancellationToken = default);
    Task RegenerarEjecucionAsync(Guid id, CancellationToken cancellationToken = default);
    Task CancelarEjecucionAsync(Guid id, CancellationToken cancellationToken = default);
}
