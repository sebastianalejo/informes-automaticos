
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace IpNoticias.Web.Services;

public sealed class ApiClient : IApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _httpClient;

    public ApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<DashboardDto> ObtenerDashboardAsync(CancellationToken cancellationToken = default) =>
        GetAsync<DashboardDto>("api/dashboard", cancellationToken);

    public Task<IReadOnlyList<EmpresaDto>> ObtenerEmpresasAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<EmpresaDto>>("api/empresas", cancellationToken);

    public Task<EmpresaDto?> ObtenerEmpresaAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAsync<EmpresaDto?>($"api/empresas/{id}", cancellationToken);

    public Task<EmpresaDto> CrearEmpresaAsync(CrearEmpresaDto request, CancellationToken cancellationToken = default) =>
        PostAsync<EmpresaDto>("api/empresas", request, cancellationToken);

    public async Task EliminarEmpresaAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.DeleteAsync($"api/empresas/{id}", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public Task<IReadOnlyList<InformeDto>> ObtenerInformesAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<InformeDto>>("api/informes", cancellationToken);

    public Task<InformeDetalleDto?> ObtenerInformeAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAsync<InformeDetalleDto?>($"api/informes/{id}", cancellationToken);

    public async Task<Guid> CrearInformeAsync(CrearInformeDto request, CancellationToken cancellationToken = default)
    {
        var response = await PostAsync<IdResponse>("api/informes", request, cancellationToken);
        return response.Id;
    }

    public Task<InformeDto> ActualizarInformeAsync(Guid id, ActualizarInformeDto request, CancellationToken cancellationToken = default) =>
        PutAsync<InformeDto>($"api/informes/{id}", request, cancellationToken);

    public Task<ProgramacionDto?> ProgramarInformeAsync(Guid id, ProgramarInformeDto request, CancellationToken cancellationToken = default) =>
        PostAsync<ProgramacionDto?>($"api/informes/{id}/programacion", request, cancellationToken);

    public async Task<Guid> EjecutarInformeAhoraAsync(Guid id, EjecutarAhoraDto? request = null, CancellationToken cancellationToken = default)
    {
        var response = await PostAsync<IdResponse>($"api/informes/{id}/ejecutar", request ?? new EjecutarAhoraDto(), cancellationToken);
        return response.Id;
    }

    public Task<IReadOnlyList<EjecucionDto>> ObtenerEjecucionesAsync(
        string? estado = null, Guid? informeId = null, Guid? empresaId = null, int? limite = null,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(estado)) query.Add($"estado={Uri.EscapeDataString(estado)}");
        if (informeId.HasValue) query.Add($"informeId={informeId.Value}");
        if (empresaId.HasValue) query.Add($"empresaId={empresaId.Value}");
        if (limite.HasValue) query.Add($"limite={limite.Value}");
        var suffix = query.Count == 0 ? string.Empty : "?" + string.Join("&", query);
        return GetAsync<IReadOnlyList<EjecucionDto>>($"api/ejecuciones{suffix}", cancellationToken);
    }

    public Task<EjecucionDetalleDto?> ObtenerEjecucionAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAsync<EjecucionDetalleDto?>($"api/ejecuciones/{id}", cancellationToken);

    public Task<ApiFileDownload> DescargarEjecucionPdfAsync(Guid id, CancellationToken cancellationToken = default) =>
        DescargarEjecucionAsync(id, "pdf", "application/pdf", cancellationToken);

    public Task<ApiFileDownload> DescargarEjecucionExcelAsync(Guid id, CancellationToken cancellationToken = default) =>
        DescargarEjecucionAsync(id, "excel", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", cancellationToken);

    public Task<ApiFileDownload> DescargarEjecucionHtmlAsync(Guid id, CancellationToken cancellationToken = default) =>
        DescargarEjecucionAsync(id, "html", "text/html; charset=utf-8", cancellationToken);

    public Task AprobarEjecucionAsync(Guid id, CancellationToken cancellationToken = default) => PostWithoutContentAsync($"api/ejecuciones/{id}/aprobar", cancellationToken);
    public Task ReintentarEjecucionAsync(Guid id, CancellationToken cancellationToken = default) => PostWithoutContentAsync($"api/ejecuciones/{id}/reintentar", cancellationToken);
    public Task RegenerarEjecucionAsync(Guid id, CancellationToken cancellationToken = default) => PostWithoutContentAsync($"api/ejecuciones/{id}/regenerar", cancellationToken);
    public Task CancelarEjecucionAsync(Guid id, CancellationToken cancellationToken = default) => PostWithoutContentAsync($"api/ejecuciones/{id}/cancelar", cancellationToken);

    private async Task PostWithoutContentAsync(string uri, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.PostAsync(uri, content: null, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    private async Task<ApiFileDownload> DescargarEjecucionAsync(
        Guid id,
        string formato,
        string contentTypePorDefecto,
        CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync(
            $"api/ejecuciones/{id}/{formato}",
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var contentType = response.Content.Headers.ContentType?.ToString() ?? contentTypePorDefecto;
        var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
            ?? $"ejecucion_{id:N}.{(formato == "excel" ? "xlsx" : formato)}";

        return new ApiFileDownload(content, contentType, fileName);
    }

    public Task<IReadOnlyList<GrupoDto>> ObtenerGruposPorEmpresaAsync(Guid empresaId, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<GrupoDto>>($"api/empresas/{empresaId}/grupos", cancellationToken);

    public Task<GrupoDto?> ObtenerGrupoAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAsync<GrupoDto?>($"api/grupos/{id}", cancellationToken);

    public Task<GrupoDto> CrearGrupoAsync(Guid empresaId, CrearGrupoDto request, CancellationToken cancellationToken = default) =>
        PostAsync<GrupoDto>($"api/empresas/{empresaId}/grupos", request, cancellationToken);

    public async Task EliminarGrupoAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.DeleteAsync($"api/grupos/{id}", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public Task<IReadOnlyList<DestinatarioDto>> ObtenerDestinatariosAsync(Guid grupoId, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<DestinatarioDto>>($"api/grupos/{grupoId}/destinatarios", cancellationToken);

    public Task<DestinatarioDto> CrearDestinatarioAsync(Guid grupoId, CrearDestinatarioDto request, CancellationToken cancellationToken = default) =>
        PostAsync<DestinatarioDto>($"api/grupos/{grupoId}/destinatarios", request, cancellationToken);

    public async Task EliminarDestinatarioAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.DeleteAsync($"api/destinatarios/{id}", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public Task<DashboardDto> ObtenerDashboardAsync(
        string categoria,
        int limite = 20,
        CancellationToken cancellationToken = default) =>
        GetAsync<DashboardDto>(
            $"api/dashboard?categoria={Uri.EscapeDataString(categoria)}&limite={limite}",
            cancellationToken);

    public Task<EstadoServiciosDto> ObtenerEstadoServiciosAsync(CancellationToken cancellationToken = default) =>
        GetAsync<EstadoServiciosDto>("api/monitoreo/servicios", cancellationToken);

    public Task<IReadOnlyList<PlantillaDto>> ObtenerPlantillasAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<PlantillaDto>>("api/plantillas", cancellationToken);

    public Task<PlantillaDetalleDto?> ObtenerPlantillaAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAsync<PlantillaDetalleDto?>($"api/plantillas/{id}", cancellationToken);

    public async Task<Guid> CrearPlantillaAsync(
        CrearPlantillaDto request,
        CancellationToken cancellationToken = default)
    {
        var response = await PostAsync<CrearPlantillaResponse>("api/plantillas", request, cancellationToken);
        return response.Id;
    }

    public Task<PlantillaDetalleDto> ActualizarPlantillaAsync(
        Guid id,
        ActualizarPlantillaDto request,
        CancellationToken cancellationToken = default) =>
        PutAsync<PlantillaDetalleDto>($"api/plantillas/{id}", request, cancellationToken);

    public Task<IReadOnlyList<PlantillaDetalleDto>> ObtenerVersionesPlantillaAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<PlantillaDetalleDto>>($"api/plantillas/{id}/versiones", cancellationToken);

    public async Task EliminarPlantillaAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.DeleteAsync($"api/plantillas/{id}", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    private async Task<T> GetAsync<T>(string uri, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync(uri, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return (await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken))!;
    }

    private async Task<T> PostAsync<T>(string uri, object request, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.PostAsJsonAsync(uri, request, JsonOptions, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return (await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken))!;
    }

    private async Task<T> PutAsync<T>(string uri, object request, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.PutAsJsonAsync(uri, request, JsonOptions, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return (await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken))!;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var message = response.StatusCode switch
        {
            HttpStatusCode.NotFound => "El recurso solicitado no existe.",
            HttpStatusCode.BadRequest => "La API rechazó los datos enviados.",
            _ => "No fue posible completar la operación en la API."
        };

        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsDto>(JsonOptions, cancellationToken);
            message = problem?.Detail ?? problem?.Mensaje ?? problem?.Title ?? message;

            if (problem?.Errors is { Count: > 0 })
            {
                message = string.Join(" ", problem.Errors.SelectMany(error => error.Value));
            }
        }
        catch (JsonException)
        {
        }

        throw new ApiException(message, (int)response.StatusCode);
    }
}
