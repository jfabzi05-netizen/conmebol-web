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

    private static string ConEdicion(string baseUrl, string? edicion)
        => string.IsNullOrWhiteSpace(edicion)
            ? baseUrl
            : $"{baseUrl}?edicion={Uri.EscapeDataString(edicion.Trim())}";

    // =========================================================================
    // 1. CONSULTAS GENERALES Y ESTADO
    // =========================================================================

    public async Task<EstadoTemporadaDto?> GetEstadoTemporadaAsync(
        string torneo,
        string? edicion = null,
        CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<EstadoTemporadaDto>(
            ConEdicion($"api/torneos/{torneo}/estado", edicion), JsonOptions, ct);
    }

    public async Task<List<EquipoDisponibleDto>> GetEquiposDisponiblesAsync(
        string edicion = "2026-I",
        CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<List<EquipoDisponibleDto>>(
            ConEdicion("api/torneos/equipos-disponibles", edicion), JsonOptions, ct) ?? [];
    }

    // =========================================================================
    // 2. CONSULTAS POR APARTADO (1 SOLA PETICIÓN POR VISTA)
    // =========================================================================

    public async Task<VistaSorteosDto?> GetVistaSorteosAsync(
        string torneo,
        string? edicion = null,
        CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<VistaSorteosDto>(
            ConEdicion($"api/torneos/{torneo}/vista-sorteos", edicion), JsonOptions, ct);
    }

    public async Task<VistaFasePreviaDto?> GetVistaFasePreviaAsync(
        string torneo,
        string? edicion = null,
        CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<VistaFasePreviaDto>(
            ConEdicion($"api/torneos/{torneo}/vista-fase-previa", edicion), JsonOptions, ct);
    }

    public async Task<VistaFaseLigaDto?> GetVistaFaseLigaAsync(
        string torneo,
        string? edicion = null,
        CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<VistaFaseLigaDto>(
            ConEdicion($"api/torneos/{torneo}/vista-fase-liga", edicion), JsonOptions, ct);
    }

    public async Task<VistaFaseFinalDto?> GetVistaFaseFinalAsync(
        string torneo,
        string? edicion = null,
        CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<VistaFaseFinalDto>(
            ConEdicion($"api/torneos/{torneo}/vista-fase-final", edicion), JsonOptions, ct);
    }

    public async Task<DetallePartidoDto?> GetDetallePartidoAsync(
        long partidoId,
        CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<DetallePartidoDto>(
            $"api/torneos/partidos/{partidoId}/detalle", JsonOptions, ct);
    }

    public async Task<VistaCarruselDto?> GetVistaCarruselAsync(
        string torneo,
        string? edicion = null,
        CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<VistaCarruselDto>(
            ConEdicion($"api/torneos/{torneo}/carrusel", edicion), JsonOptions, ct);
    }

    public async Task<VistaPartidosDto?> GetVistaPartidosAsync(
        string torneo,
        string? edicion = null,
        CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<VistaPartidosDto>(
            ConEdicion($"api/torneos/{torneo}/partidos", edicion), JsonOptions, ct);
    }

    public async Task ActualizarPartidoAsync(
        long partidoId,
        DateTime? fechaHora,
        string? estadio,
        CancellationToken ct = default)
    {
        var payload = new ActualizarPartidoRequest(fechaHora, estadio);
        var response = await _http.PatchAsJsonAsync($"api/torneos/partidos/{partidoId}", payload, JsonOptions, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
    }

    // =========================================================================
    // 3. ACCIONES DE INSCRIPCIÓN, SORTEOS Y RESULTADOS
    // =========================================================================

    public async Task InscribirEquiposAsync(
        string torneo,
        string edicion,
        List<EquipoInscritoRequest> directosLiga,
        List<EquipoInscritoRequest> fasePrevia,
        CancellationToken ct = default)
    {
        var payload = new InscripcionRequest(directosLiga, fasePrevia);
        var response = await _http.PostAsJsonAsync(
            ConEdicion($"api/torneos/{torneo}/inscribir", edicion), payload, JsonOptions, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
    }

    public async Task<VistaSorteosDto?> SortearFasePreviaAsync(
        string torneo,
        string edicion = "2026-I",
        CancellationToken ct = default)
    {
        var response = await _http.PostAsync(
            ConEdicion($"api/torneos/{torneo}/sortear/previa", edicion), null, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<VistaSorteosDto>(JsonOptions, ct);
    }

    public async Task<VistaSorteosDto?> SortearFaseLigaAsync(
        string torneo,
        string edicion = "2026-I",
        CancellationToken ct = default)
    {
        var response = await _http.PostAsync(
            ConEdicion($"api/torneos/{torneo}/sortear/liga", edicion), null, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<VistaSorteosDto>(JsonOptions, ct);
    }

    public async Task<VistaSorteosDto?> SortearFaseEliminatoriaAsync(
        string torneo,
        string edicion = "2026-I",
        CancellationToken ct = default)
    {
        var response = await _http.PostAsync(
            ConEdicion($"api/torneos/{torneo}/sortear/eliminatoria", edicion), null, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<VistaSorteosDto>(JsonOptions, ct);
    }

    private sealed record CrearTemporadaResponse(string Edicion);

    public async Task<string> CrearNuevaTemporadaAsync(
        string? edicion = null,
        bool mismoAnio = true,
        CancellationToken ct = default)
    {
        var query = new List<string> { $"mismoAnio={mismoAnio.ToString().ToLowerInvariant()}" };
        if (!string.IsNullOrWhiteSpace(edicion))
        {
            query.Add($"edicion={Uri.EscapeDataString(edicion.Trim())}");
        }

        string url = $"api/torneos/temporadas?{string.Join("&", query)}";
        var response = await _http.PostAsync(url, null, ct);
        await EnsureSuccessWithMessageAsync(response, ct);

        var result = await response.Content.ReadFromJsonAsync<CrearTemporadaResponse>(JsonOptions, ct);
        return result?.Edicion ?? edicion ?? $"{DateTime.Now.Year}-I";
    }

    public async Task RegistrarResultadoAsync(
        long partidoId,
        int golesLocal,
        int golesVisitante,
        int? penalesLocal = null,
        int? penalesVisitante = null,
        List<string>? goleadoresLocal = null,
        List<string>? goleadoresVisita = null,
        CancellationToken ct = default)
    {
        var payload = new ResultadoRequest(
            golesLocal,
            golesVisitante,
            penalesLocal,
            penalesVisitante,
            goleadoresLocal ?? [],
            goleadoresVisita ?? []);

        var response = await _http.PutAsJsonAsync($"api/torneos/partidos/{partidoId}/resultado", payload, JsonOptions, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
    }

    public async Task<List<string>> GetTemporadasDisponiblesAsync(string torneo, CancellationToken ct = default)
    {
        try
        {
            var ediciones = await _http.GetFromJsonAsync<List<string>>(
                $"api/torneos/{torneo.ToLowerInvariant()}/temporadas", JsonOptions, ct);

            if (ediciones is { Count: > 0 })
            {
                return ediciones.Distinct().ToList();
            }
        }
        catch
        {
            // Fallback si aún no hay respuesta del endpoint
        }

        return [$"{DateTime.Now.Year}-I"];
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
}