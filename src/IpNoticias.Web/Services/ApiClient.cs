
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace IpNoticias.Web.Services;

public sealed class ApiClient : IApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _httpClient;

    public ApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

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

    public Task<IReadOnlyList<InformeDto>> ObtenerInformesAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<InformeDto>>("api/informes", cancellationToken);

    public async Task<InformeDto?> ObtenerInformeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await GetAsync<InformeDto>($"api/informes/{id}", cancellationToken);
        }
        catch (ApiException exception) when (exception.StatusCode == (int)HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public Task<InformeCreadoDto> CrearInformeAsync(GuardarInformeDto request, CancellationToken cancellationToken = default) =>
        PostAsync<InformeCreadoDto>("api/informes", request, cancellationToken);

    public async Task ActualizarInformeAsync(Guid id, GuardarInformeDto request, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PutAsJsonAsync($"api/informes/{id}", request, JsonOptions, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task ProgramarInformeAsync(Guid id, ProgramarInformeDto request, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync($"api/informes/{id}/programacion", request, JsonOptions, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public Task<EjecucionSolicitadaDto> EjecutarInformeAsync(Guid id, CancellationToken cancellationToken = default) =>
        PostAsync<EjecucionSolicitadaDto>($"api/informes/{id}/ejecutar", new { }, cancellationToken);

    public Task<IReadOnlyList<PlantillaDto>> ObtenerPlantillasAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<PlantillaDto>>("api/plantillas", cancellationToken);

    public Task<IReadOnlyList<EjecucionResumenDto>> ObtenerEjecucionesAsync(
        Guid? informeId, string? estado, int limite, long desplazamiento, CancellationToken cancellationToken = default)
    {
        var uri = QueryHelpers.AddQueryString("api/ejecuciones", new Dictionary<string, string?>
        {
            ["informeId"] = informeId?.ToString(),
            ["estado"] = estado,
            ["limite"] = limite.ToString(CultureInfo.InvariantCulture),
            ["desplazamiento"] = desplazamiento.ToString(CultureInfo.InvariantCulture)
        });
        return GetAsync<IReadOnlyList<EjecucionResumenDto>>(uri, cancellationToken);
    }

    public async Task<EjecucionDetalleDto?> ObtenerEjecucionAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await GetAsync<EjecucionDetalleDto>($"api/ejecuciones/{id}", cancellationToken);
        }
        catch (ApiException exception) when (exception.StatusCode == (int)HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public Task AprobarEjecucionAsync(Guid id, CancellationToken cancellationToken = default) =>
        SolicitarAccionAsync(id, "aprobar", cancellationToken);

    public Task CancelarEjecucionAsync(Guid id, CancellationToken cancellationToken = default) =>
        SolicitarAccionAsync(id, "cancelar", cancellationToken);

    public Task ReintentarEjecucionAsync(Guid id, CancellationToken cancellationToken = default) =>
        SolicitarAccionAsync(id, "reintentar", cancellationToken);

    public Task RegenerarEjecucionAsync(Guid id, CancellationToken cancellationToken = default) =>
        SolicitarAccionAsync(id, "regenerar", cancellationToken);

    public async Task<ArchivoInformeDto> ObtenerArchivoAsync(Guid id, string formato, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync($"api/ejecuciones/{id}/{formato}", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var disposition = response.Content.Headers.ContentDisposition;
        var nombre = disposition?.FileNameStar ?? disposition?.FileName?.Trim('"');
        return new ArchivoInformeDto(await response.Content.ReadAsByteArrayAsync(cancellationToken), nombre);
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

    private async Task SolicitarAccionAsync(Guid id, string accion, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.PostAsync($"api/ejecuciones/{id}/{accion}", null, cancellationToken);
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
