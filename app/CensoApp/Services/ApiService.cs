using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CensoApp.Models;
using CensoApp.Services.Interfaces;

namespace CensoApp.Services;

public class ApiService : IApiService
{
    private readonly HttpClient _httpClient;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ApiResult<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("/api/auth/login", request, JsonOptions, cancellationToken);
            return await ProcesarRespuestaAsync<LoginResponse>(response, cancellationToken);
        }
        catch (Exception)
        {
            return ApiResult<LoginResponse>.Fail("No se pudo conectar con el servidor.", 0);
        }
    }

    public async Task<ApiResult<UsuarioSesion>> ObtenerPerfilAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync("/api/auth/me", cancellationToken);
            return await ProcesarRespuestaAsync<UsuarioSesion>(response, cancellationToken);
        }
        catch (Exception)
        {
            return ApiResult<UsuarioSesion>.Fail("No se pudo obtener el perfil de usuario.", 0);
        }
    }

    public async Task<ApiResult<List<SectorApiDto>>> ObtenerSectoresAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync("/api/sectores", cancellationToken);
            return await ProcesarRespuestaAsync<List<SectorApiDto>>(response, cancellationToken);
        }
        catch (Exception)
        {
            return ApiResult<List<SectorApiDto>>.Fail("No se pudieron cargar los sectores.", 0);
        }
    }

    public async Task<ApiResult<PersonasPaginadasResponse>> ObtenerPersonasAsync(
        string? search,
        int? sectorId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var parametros = new List<string>
            {
                $"page={page}",
                $"pageSize={pageSize}"
            };

            if (!string.IsNullOrWhiteSpace(search))
            {
                parametros.Add($"search={Uri.EscapeDataString(search.Trim())}");
            }

            if (sectorId.HasValue && sectorId.Value > 0)
            {
                parametros.Add($"sectorId={sectorId.Value}");
            }

            var url = "/api/personas?" + string.Join("&", parametros);
            var response = await _httpClient.GetAsync(url, cancellationToken);
            return await ProcesarRespuestaAsync<PersonasPaginadasResponse>(response, cancellationToken);
        }
        catch (Exception)
        {
            return ApiResult<PersonasPaginadasResponse>.Fail("No se pudo consultar la lista de personas.", 0);
        }
    }

    public async Task<ApiResult<PersonaApiDto>> ObtenerPersonaPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync($"/api/personas/{id}", cancellationToken);
            return await ProcesarRespuestaAsync<PersonaApiDto>(response, cancellationToken);
        }
        catch (Exception)
        {
            return ApiResult<PersonaApiDto>.Fail("No se pudo consultar el detalle de la persona.", 0);
        }
    }

    public async Task<ApiResult<PersonaApiDto>> CrearPersonaAsync(CrearPersonaRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("/api/personas", request, JsonOptions, cancellationToken);
            return await ProcesarRespuestaAsync<PersonaApiDto>(response, cancellationToken);
        }
        catch (Exception)
        {
            return ApiResult<PersonaApiDto>.Fail("No se pudo enviar el registro al servidor.", 0);
        }
    }

    public async Task<ApiResult<PersonaApiDto>> ActualizarPersonaAsync(Guid id, ActualizarPersonaRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.PutAsJsonAsync($"/api/personas/{id}", request, JsonOptions, cancellationToken);
            return await ProcesarRespuestaAsync<PersonaApiDto>(response, cancellationToken);
        }
        catch (Exception)
        {
            return ApiResult<PersonaApiDto>.Fail("No se pudo actualizar el registro en el servidor.", 0);
        }
    }

    public async Task<ApiResult<bool>> EliminarPersonaAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.DeleteAsync($"/api/personas/{id}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NoContent || response.IsSuccessStatusCode)
            {
                return ApiResult<bool>.Ok(true, (int)response.StatusCode);
            }

            var mensaje = await ExtraerMensajeErrorAsync(response, cancellationToken);
            return ApiResult<bool>.Fail(mensaje, (int)response.StatusCode);
        }
        catch (Exception)
        {
            return ApiResult<bool>.Fail("No se pudo eliminar el registro en el servidor.", 0);
        }
    }

    public async Task<ApiResult<List<PersonaApiDto>>> ObtenerCambiosAsync(DateTime? desdeUtc, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = desdeUtc.HasValue
                ? $"/api/personas/cambios?desde={Uri.EscapeDataString(desdeUtc.Value.ToString("O"))}"
                : "/api/personas/cambios";
            var response = await _httpClient.GetAsync(url, cancellationToken);
            return await ProcesarRespuestaAsync<List<PersonaApiDto>>(response, cancellationToken);
        }
        catch (Exception)
        {
            return ApiResult<List<PersonaApiDto>>.Fail("No se pudieron descargar los cambios del servidor.", 0);
        }
    }

    public async Task<ApiResult<ResumenCensoResponse>> ObtenerResumenAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync("/api/reportes/resumen", cancellationToken);
            return await ProcesarRespuestaAsync<ResumenCensoResponse>(response, cancellationToken);
        }
        catch (Exception)
        {
            return ApiResult<ResumenCensoResponse>.Fail("No se pudo cargar el resumen estadístico.", 0);
        }
    }

    private static async Task<ApiResult<T>> ProcesarRespuestaAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
            if (data is null)
            {
                return ApiResult<T>.Fail("La respuesta del servidor está vacía.", (int)response.StatusCode);
            }
            return ApiResult<T>.Ok(data, (int)response.StatusCode);
        }

        var mensaje = await ExtraerMensajeErrorAsync(response, cancellationToken);
        return ApiResult<T>.Fail(mensaje, (int)response.StatusCode);
    }

    private static async Task<string> ExtraerMensajeErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            return "No tiene permisos para realizar esta acción.";
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return "Su sesión ha expirado. Inicie sesión nuevamente.";
        }

        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions, cancellationToken);
            if (!string.IsNullOrWhiteSpace(problem?.Detail))
            {
                return problem.Detail;
            }
            if (!string.IsNullOrWhiteSpace(problem?.Title))
            {
                return problem.Title;
            }
        }
        catch
        {
        }

        return $"Error del servidor con código {(int)response.StatusCode}.";
    }
}

