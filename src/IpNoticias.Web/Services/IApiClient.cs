namespace IpNoticias.Web.Services;

public interface IApiClient
{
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
    Task<IReadOnlyList<InformeDto>> ObtenerInformesAsync(CancellationToken cancellationToken = default);
    Task<InformeDto?> ObtenerInformeAsync(Guid id, CancellationToken cancellationToken = default);
    Task<InformeCreadoDto> CrearInformeAsync(GuardarInformeDto request, CancellationToken cancellationToken = default);
    Task ActualizarInformeAsync(Guid id, GuardarInformeDto request, CancellationToken cancellationToken = default);
    Task ProgramarInformeAsync(Guid id, ProgramarInformeDto request, CancellationToken cancellationToken = default);
    Task<EjecucionSolicitadaDto> EjecutarInformeAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PlantillaDto>> ObtenerPlantillasAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EjecucionResumenDto>> ObtenerEjecucionesAsync(
        Guid? informeId, string? estado, int limite, long desplazamiento, CancellationToken cancellationToken = default);
    Task<EjecucionDetalleDto?> ObtenerEjecucionAsync(Guid id, CancellationToken cancellationToken = default);
    Task AprobarEjecucionAsync(Guid id, CancellationToken cancellationToken = default);
    Task CancelarEjecucionAsync(Guid id, CancellationToken cancellationToken = default);
    Task ReintentarEjecucionAsync(Guid id, CancellationToken cancellationToken = default);
    Task RegenerarEjecucionAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ArchivoInformeDto> ObtenerArchivoAsync(Guid id, string formato, CancellationToken cancellationToken = default);
    Task<DashboardDto> ObtenerDashboardAsync(string categoria, int limite = 20, CancellationToken cancellationToken = default);
    Task<EstadoServiciosDto> ObtenerEstadoServiciosAsync(CancellationToken cancellationToken = default);
}
