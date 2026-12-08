using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using CONMEBOL_Web.Models;

namespace CONMEBOL_Web.Services;

public sealed class TorneoApiCache
{
    private sealed record CacheEntry(object? Value, DateTime ExpiresAtUtc);

    private readonly ConcurrentDictionary<string, CacheEntry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, Task<object?>> _inFlight = new(StringComparer.OrdinalIgnoreCase);
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromSeconds(30);

    public async Task<T?> GetOrAddAsync<T>(string key, Func<Task<T?>> factory, TimeSpan? ttl = null)
    {
        var now = DateTime.UtcNow;

        if (_entries.TryGetValue(key, out var existing) && existing.ExpiresAtUtc > now)
        {
            return (T?)existing.Value;
        }

        var task = _inFlight.GetOrAdd(key, async _ =>
        {
            try
            {
                var result = await factory();
                _entries[key] = new CacheEntry(result, DateTime.UtcNow.Add(ttl ?? DefaultTtl));
                return result;
            }
            finally
            {
                _inFlight.TryRemove(key, out _);
            }
        });

        return (T?)await task;
    }

    public void InvalidarTodo()
    {
        _entries.Clear();
    }

    public void InvalidarPorPrefijo(string prefijo)
    {
        foreach (var key in _entries.Keys)
        {
            if (key.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase))
            {
                _entries.TryRemove(key, out _);
            }
        }
    }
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
    // 1. CONSULTAS GENERALES Y ESTADO
    // =========================================================================

    public Task<EstadoTemporadaDto?> GetEstadoTemporadaAsync(
        string torneo,
        string? edicion = null,
        CancellationToken ct = default)
    {
        var url = ConEdicion($"api/torneos/{torneo}/estado", edicion);
        return _cache.GetOrAddAsync(url, () => _http.GetFromJsonAsync<EstadoTemporadaDto>(url, JsonOptions, ct));
    }

    public async Task<List<EquipoDisponibleDto>> GetEquiposDisponiblesAsync(
        string edicion = "2026-I",
        CancellationToken ct = default)
    {
        var url = ConEdicion("api/torneos/equipos-disponibles", edicion);
        var result = await _cache.GetOrAddAsync(url, () => _http.GetFromJsonAsync<List<EquipoDisponibleDto>>(url, JsonOptions, ct));
        return result ?? [];
    }

    // =========================================================================
    // 2. CONSULTAS POR APARTADO (1 SOLA PETICIÓN POR VISTA + CACHÉ)
    // =========================================================================

    public Task<VistaSorteosDto?> GetVistaSorteosAsync(
        string torneo,
        string? edicion = null,
        CancellationToken ct = default)
    {
        var url = ConEdicion($"api/torneos/{torneo}/vista-sorteos", edicion);
        return _cache.GetOrAddAsync(url, () => _http.GetFromJsonAsync<VistaSorteosDto>(url, JsonOptions, ct));
    }

    public Task<VistaFasePreviaDto?> GetVistaFasePreviaAsync(
        string torneo,
        string? edicion = null,
        CancellationToken ct = default)
    {
        var url = ConEdicion($"api/torneos/{torneo}/vista-fase-previa", edicion);
        return _cache.GetOrAddAsync(url, () => _http.GetFromJsonAsync<VistaFasePreviaDto>(url, JsonOptions, ct));
    }

    public Task<VistaFaseLigaDto?> GetVistaFaseLigaAsync(
        string torneo,
        string? edicion = null,
        CancellationToken ct = default)
    {
        var url = ConEdicion($"api/torneos/{torneo}/vista-fase-liga", edicion);
        return _cache.GetOrAddAsync(url, () => _http.GetFromJsonAsync<VistaFaseLigaDto>(url, JsonOptions, ct));
    }

    public Task<VistaFaseFinalDto?> GetVistaFaseFinalAsync(
        string torneo,
        string? edicion = null,
        CancellationToken ct = default)
    {
        var url = ConEdicion($"api/torneos/{torneo}/vista-fase-final", edicion);
        return _cache.GetOrAddAsync(url, () => _http.GetFromJsonAsync<VistaFaseFinalDto>(url, JsonOptions, ct));
    }

    public Task<DetallePartidoDto?> GetDetallePartidoAsync(
        long partidoId,
        CancellationToken ct = default)
    {
        var url = $"api/torneos/partidos/{partidoId}/detalle";
        return _cache.GetOrAddAsync(url, () => _http.GetFromJsonAsync<DetallePartidoDto>(url, JsonOptions, ct));
    }

    public Task<VistaCarruselDto?> GetVistaCarruselAsync(
        string torneo,
        string? edicion = null,
        CancellationToken ct = default)
    {
        var url = ConEdicion($"api/torneos/{torneo}/carrusel", edicion);
        return _cache.GetOrAddAsync(url, () => _http.GetFromJsonAsync<VistaCarruselDto>(url, JsonOptions, ct));
    }

    public Task<VistaPartidosDto?> GetVistaPartidosAsync(
        string torneo,
        string? edicion = null,
        CancellationToken ct = default)
    {
        var url = ConEdicion($"api/torneos/{torneo}/partidos", edicion);
        return _cache.GetOrAddAsync(url, () => _http.GetFromJsonAsync<VistaPartidosDto>(url, JsonOptions, ct));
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
        _cache.InvalidarTodo();
    }

    // =========================================================================
    // 3. ACCIONES DE INSCRIPCIÓN, SORTEOS Y RESULTADOS (INVALIDAN CACHÉ)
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
        _cache.InvalidarTodo();
    }

    public async Task<VistaSorteosDto?> SortearFasePreviaAsync(
        string torneo,
        string edicion = "2026-I",
        CancellationToken ct = default)
    {
        var response = await _http.PostAsync(
            ConEdicion($"api/torneos/{torneo}/sortear/previa", edicion), null, ct);
        await EnsureSuccessWithMessageAsync(response, ct);
        _cache.InvalidarTodo();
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
        _cache.InvalidarTodo();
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
        _cache.InvalidarTodo();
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

    public async Task<List<string>> GetTemporadasDisponiblesAsync(string torneo, CancellationToken ct = default)
    {
        var url = $"api/torneos/{torneo.ToLowerInvariant()}/temporadas";

        var cached = await _cache.GetOrAddAsync<List<string>>(url, async () =>
        {
            try
            {
                var ediciones = await _http.GetFromJsonAsync<List<string>>(url, JsonOptions, ct);
                if (ediciones is { Count: > 0 })
                {
                    return ediciones.Distinct().ToList();
                }
            }
            catch
            {
                // Fallback si aún no hay respuesta del endpoint
            }

            return null;
        }, ttl: TimeSpan.FromMinutes(5));

        return cached is { Count: > 0 } ? cached : [$"{DateTime.Now.Year}-I"];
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