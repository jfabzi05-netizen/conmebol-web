using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using CONMEBOL_Web.Models;

namespace CONMEBOL_Web.Services;

public sealed record VistaTorneoCompletaDto(
    string Torneo,
    string EdicionActiva,
    List<string> EdicionesDisponibles,
    string Estado,
    VistaCarruselDto Carrusel,
    VistaPartidosDto Partidos,
    VistaFasePreviaDto FasePrevia,
    VistaFaseLigaDto FaseLiga,
    VistaFaseFinalDto FaseFinal,
    VistaSorteosDto Sorteos
);

public sealed class TorneoApiCache
{
    private sealed record CacheEntry(object? Value, DateTime ExpiresAtUtc);

    private readonly ConcurrentDictionary<string, CacheEntry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, Task<object?>> _inFlight = new(StringComparer.OrdinalIgnoreCase);
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromSeconds(45);

    public async Task<T?> GetOrAddAsync<T>(string key, Func<Task<T?>> factory, TimeSpan? ttl = null)
    {
        var now = DateTime.UtcNow;

        if (_entries.TryGetValue(key, out var existing) && existing.ExpiresAtUtc > now)
        {
            return (T?)existing.Value;
        }

        var task = _inFlight.GetOrAdd(key, async k =>
        {
            try
            {
                var result = await factory();
                _entries[k] = new CacheEntry(result, DateTime.UtcNow.Add(ttl ?? DefaultTtl));
                return result;
            }
            finally
            {
                _inFlight.TryRemove(k, out _);
            }
        });

        return (T?)await task;
    }

    public void InvalidarTodo() => _entries.Clear();
}

public class TorneoApiService
{
    private readonly HttpClient _http;
    private readonly TorneoApiCache _cache;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public TorneoApiService(HttpClient http, TorneoApiCache cache)
    {
        _http = http;
        _cache = cache;
    }

    private static string ConEdicion(string baseUrl, string? edicion)
        => string.IsNullOrWhiteSpace(edicion)
            ? baseUrl
            : $"{baseUrl}?edicion={Uri.EscapeDataString(edicion.Trim())}";

    // =========================================================================
    // ENDPOINT MAESTRO UNIFICADO (1 sola llamada HTTP por torneo/edición)
    // =========================================================================

    public Task<VistaTorneoCompletaDto?> GetVistaCompletaAsync(
        string torneo,
        string? edicion = null,
        CancellationToken ct = default)
    {
        var slug = torneo.Trim().ToLowerInvariant();
        var key = $"completo:{slug}:{(string.IsNullOrWhiteSpace(edicion) ? "ACTIVA" : edicion.Trim())}";
        var url = ConEdicion($"api/torneos/{slug}/completo", edicion);

        return _cache.GetOrAddAsync(key, () => _http.GetFromJsonAsync<VistaTorneoCompletaDto>(url, JsonOptions, ct));
    }

    // =========================================================================
    // VISTAS DERIVADAS DE LA RESPUESTA MAESTRA (0 HTTP EXTRA)
    // =========================================================================

    public async Task<VistaSorteosDto?> GetVistaSorteosAsync(string torneo, string? edicion = null, CancellationToken ct = default)
        => (await GetVistaCompletaAsync(torneo, edicion, ct))?.Sorteos;

    public async Task<VistaFasePreviaDto?> GetVistaFasePreviaAsync(string torneo, string? edicion = null, CancellationToken ct = default)
        => (await GetVistaCompletaAsync(torneo, edicion, ct))?.FasePrevia;

    public async Task<VistaFaseLigaDto?> GetVistaFaseLigaAsync(string torneo, string? edicion = null, CancellationToken ct = default)
        => (await GetVistaCompletaAsync(torneo, edicion, ct))?.FaseLiga;

    public async Task<VistaFaseFinalDto?> GetVistaFaseFinalAsync(string torneo, string? edicion = null, CancellationToken ct = default)
        => (await GetVistaCompletaAsync(torneo, edicion, ct))?.FaseFinal;

    public async Task<VistaCarruselDto?> GetVistaCarruselAsync(string torneo, string? edicion = null, CancellationToken ct = default)
        => (await GetVistaCompletaAsync(torneo, edicion, ct))?.Carrusel;

    public async Task<VistaPartidosDto?> GetVistaPartidosAsync(string torneo, string? edicion = null, CancellationToken ct = default)
        => (await GetVistaCompletaAsync(torneo, edicion, ct))?.Partidos;

    public async Task<List<string>> GetTemporadasDisponiblesAsync(string torneo, CancellationToken ct = default)
    {
        try
        {
            var completa = await GetVistaCompletaAsync(torneo, null, ct);
            if (completa?.EdicionesDisponibles is { Count: > 0 })
            {
                return completa.EdicionesDisponibles;
            }
        }
        catch
        {
            // Fallback si aún no responde el backend
        }

        return [$"{DateTime.Now.Year}-I"];
    }

    public Task<EstadoTemporadaDto?> GetEstadoTemporadaAsync(string torneo, string? edicion = null, CancellationToken ct = default)
    {
        var url = ConEdicion($"api/torneos/{torneo}/estado", edicion);
        return _cache.GetOrAddAsync(url, () => _http.GetFromJsonAsync<EstadoTemporadaDto>(url, JsonOptions, ct));
    }

    public async Task<List<EquipoDisponibleDto>> GetEquiposDisponiblesAsync(string edicion = "2026-I", CancellationToken ct = default)
    {
        var url = ConEdicion("api/torneos/equipos-disponibles", edicion);
        var result = await _cache.GetOrAddAsync(url, () => _http.GetFromJsonAsync<List<EquipoDisponibleDto>>(url, JsonOptions, ct));
        return result ?? [];
    }

    public Task<DetallePartidoDto?> GetDetallePartidoAsync(long partidoId, CancellationToken ct = default)
    {
        var url = $"api/torneos/partidos/{partidoId}/detalle";
        return _cache.GetOrAddAsync(url, () => _http.GetFromJsonAsync<DetallePartidoDto>(url, JsonOptions, ct));
    }

    // =========================================================================
    // ACCIONES DE ESCRITURA (INVALIDAN CACHÉ AUTOMÁTICAMENTE)
    // =========================================================================

    public async Task ActualizarPartidoAsync(long partidoId, DateTime? fechaHora, string? estadio, CancellationToken ct = default)
    {
        var payload = new ActualizarPartidoRequest(fechaHora, estadio);
        var response = await _http.PatchAsJsonAsync($"api/torneos/partidos/{partidoId}", payload, JsonOptions, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
        _cache.InvalidarTodo();
    }

    public async Task InscribirEquiposAsync(string torneo, string edicion, List<EquipoInscritoRequest> directosLiga, List<EquipoInscritoRequest> fasePrevia, CancellationToken ct = default)
    {
        var payload = new InscripcionRequest(directosLiga, fasePrevia);
        var response = await _http.PostAsJsonAsync(ConEdicion($"api/torneos/{torneo}/inscribir", edicion), payload, JsonOptions, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
        _cache.InvalidarTodo();
    }

    public async Task<VistaSorteosDto?> SortearFasePreviaAsync(string torneo, string edicion = "2026-I", CancellationToken ct = default)
    {
        var response = await _http.PostAsync(ConEdicion($"api/torneos/{torneo}/sortear/previa", edicion), null, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
        _cache.InvalidarTodo();
        return await response.Content.ReadFromJsonAsync<VistaSorteosDto>(JsonOptions, ct);
    }

    public async Task<VistaSorteosDto?> SortearFaseLigaAsync(string torneo, string edicion = "2026-I", CancellationToken ct = default)
    {
        var response = await _http.PostAsync(ConEdicion($"api/torneos/{torneo}/sortear/liga", edicion), null, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
        _cache.InvalidarTodo();
        return await response.Content.ReadFromJsonAsync<VistaSorteosDto>(JsonOptions, ct);
    }

    public async Task<VistaSorteosDto?> SortearFaseEliminatoriaAsync(string torneo, string edicion = "2026-I", CancellationToken ct = default)
    {
        var response = await _http.PostAsync(ConEdicion($"api/torneos/{torneo}/sortear/eliminatoria", edicion), null, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
        _cache.InvalidarTodo();
        return await response.Content.ReadFromJsonAsync<VistaSorteosDto>(JsonOptions, ct);
    }

    private sealed record CrearTemporadaResponse(string Edicion);

    public async Task<string> CrearNuevaTemporadaAsync(string? edicion = null, bool mismoAnio = true, CancellationToken ct = default)
    {
        var query = new List<string> { $"mismoAnio={mismoAnio.ToString().ToLowerInvariant()}" };
        if (!string.IsNullOrWhiteSpace(edicion))
        {
            query.Add($"edicion={Uri.EscapeDataString(edicion.Trim())}");
        }

        string url = $"api/torneos/temporadas?{string.Join("&", query)}";
        var response = await _http.PostAsync(url, null, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
        _cache.InvalidarTodo();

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
        _cache.InvalidarTodo();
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

    public async Task<List<HistorialEdicionDto>> GetHistorialTorneoAsync(string torneo, CancellationToken ct = default)
    {
        var slug = torneo.Trim().ToLowerInvariant();
        var key = $"historia:{slug}";
        var url = $"api/torneos/{slug}/historia";

        var result = await _cache.GetOrAddAsync(key, () => _http.GetFromJsonAsync<List<HistorialEdicionDto>>(url, JsonOptions, ct));
        return result ?? [];
    }
}