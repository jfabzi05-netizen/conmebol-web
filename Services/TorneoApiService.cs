using System.Net.Http.Json;
using System.Text.Json;
using CONMEBOL_Web.Models;

namespace CONMEBOL_Web.Services;

public class TorneoApiService
{
    private readonly HttpClient _http;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public TorneoApiService(HttpClient http)
    {
        _http = http;
    }

    // =========================================================================
    // 1. CONSULTAS GENERALES Y ESTADO
    // =========================================================================

    public async Task<EstadoTemporadaDto?> GetEstadoTemporadaAsync(string torneo, int anio = 2026, CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<EstadoTemporadaDto>(
            $"api/{torneo}/estado?anio={anio}", JsonOptions, ct);
    }

    public async Task<List<EquipoDisponibleDto>> GetEquiposDisponiblesAsync(int anio = 2026, CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<List<EquipoDisponibleDto>>(
            $"api/equipos/disponibles?anio={anio}", JsonOptions, ct) ?? [];
    }

    // =========================================================================
    // 2. CONSULTAS POR APARTADO (1 SOLA PETICIÓN POR VISTA)
    // =========================================================================

    public async Task<VistaSorteosDto?> GetVistaSorteosAsync(string torneo, int anio = 2026, CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<VistaSorteosDto>(
            $"api/{torneo}/vista-sorteos?anio={anio}", JsonOptions, ct);
    }

    public async Task<VistaFasePreviaDto?> GetVistaFasePreviaAsync(string torneo, int anio = 2026, CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<VistaFasePreviaDto>(
            $"api/{torneo}/vista-fase-previa?anio={anio}", JsonOptions, ct);
    }

    public async Task<VistaFaseLigaDto?> GetVistaFaseLigaAsync(string torneo, int anio = 2026, CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<VistaFaseLigaDto>(
            $"api/{torneo}/vista-fase-liga?anio={anio}", JsonOptions, ct);
    }

    public async Task<VistaFaseFinalDto?> GetVistaFaseFinalAsync(string torneo, int anio = 2026, CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<VistaFaseFinalDto>(
            $"api/{torneo}/vista-fase-final?anio={anio}", JsonOptions, ct);
    }

    public async Task<DetallePartidoDto?> GetDetallePartidoAsync(long partidoId, CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<DetallePartidoDto>(
            $"api/partidos/{partidoId}", JsonOptions, ct);
    }

    public async Task<VistaCarruselDto?> GetVistaCarruselAsync(string torneo, int anio = 2026, CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<VistaCarruselDto>(
            $"api/{torneo}/carrusel?anio={anio}", JsonOptions, ct);
    }

    public async Task<VistaPartidosDto?> GetVistaPartidosAsync(string torneo, int anio = 2026, CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<VistaPartidosDto>(
            $"api/{torneo}/vista-partidos?anio={anio}", JsonOptions, ct);
    }

    public async Task ActualizarPartidoAsync(
        long partidoId,
        DateTime? fechaHora,
        string? estadio,
        CancellationToken ct = default)
    {
        var payload = new ActualizarPartidoRequest(fechaHora, estadio);
        var response = await _http.PutAsJsonAsync($"api/partidos/{partidoId}", payload, JsonOptions, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
    }

    // =========================================================================
    // 3. ACCIONES DE INSCRIPCIÓN, SORTEOS Y RESULTADOS
    // =========================================================================

    public async Task InscribirEquiposAsync(
        string torneo,
        int anio,
        List<EquipoInscritoRequest> directosLiga,
        List<EquipoInscritoRequest> fasePrevia,
        CancellationToken ct = default)
    {
        var payload = new InscripcionRequest(directosLiga, fasePrevia);
        var response = await _http.PostAsJsonAsync($"api/{torneo}/inscripcion?anio={anio}", payload, JsonOptions, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
    }

    public async Task<VistaSorteosDto?> SortearFasePreviaAsync(string torneo, int anio = 2026, CancellationToken ct = default)
    {
        var response = await _http.PostAsync($"api/{torneo}/sorteos/previa?anio={anio}", null, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<VistaSorteosDto>(JsonOptions, ct);
    }

    public async Task<VistaSorteosDto?> SortearFaseLigaAsync(string torneo, int anio = 2026, CancellationToken ct = default)
    {
        var response = await _http.PostAsync($"api/{torneo}/sorteos/liga?anio={anio}", null, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<VistaSorteosDto>(JsonOptions, ct);
    }

    public async Task<VistaSorteosDto?> SortearFaseEliminatoriaAsync(string torneo, int anio = 2026, CancellationToken ct = default)
    {
        var response = await _http.PostAsync($"api/{torneo}/sorteos/eliminatoria?anio={anio}", null, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<VistaSorteosDto>(JsonOptions, ct);
    }

    private sealed record CrearTemporadaResponse(int Anio);

    public async Task<int> CrearNuevaTemporadaAsync(int? anio = null, CancellationToken ct = default)
    {
        string url = anio.HasValue ? $"api/temporadas?anio={anio.Value}" : "api/temporadas";
        var response = await _http.PostAsync(url, null, ct);
        await EnsureSuccessWithMessageAsync(response, ct);

        var result = await response.Content.ReadFromJsonAsync<CrearTemporadaResponse>(JsonOptions, ct);
        return result?.Anio ?? (anio ?? DateTime.Now.Year + 1);
    }

    public async Task RegistrarResultadoAsync(
        long partidoId,
        int golesLocal,
        int golesVisitante,
        int? penalesLocal = null,
        int? penalesVisitante = null,
        CancellationToken ct = default)
    {
        var payload = new ResultadoRequest(golesLocal, golesVisitante, penalesLocal, penalesVisitante);
        var response = await _http.PutAsJsonAsync($"api/partidos/{partidoId}/resultado", payload, JsonOptions, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
    }

    private static async Task EnsureSuccessWithMessageAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;

        string detalle = await response.Content.ReadAsStringAsync(ct);
        throw new HttpRequestException(
            string.IsNullOrWhiteSpace(detalle)
                ? $"Error HTTP {(int)response.StatusCode} ({response.ReasonPhrase})"
                : detalle);
    }

    public async Task<List<int>> GetTemporadasDisponiblesAsync(string torneo, CancellationToken ct = default)
    {
        try
        {
            var anios = await _http.GetFromJsonAsync<List<int>>(
                $"api/{torneo.ToLowerInvariant()}/temporadas", JsonOptions, ct);

            if (anios is { Count: > 0 })
            {
                return anios
                    .Distinct()
                    .OrderByDescending(a => a)
                    .ToList();
            }
        }
        catch
        {
            // Fallback si aún no hay respuesta del endpoint
        }

        return [DateTime.Now.Year];
    }
}