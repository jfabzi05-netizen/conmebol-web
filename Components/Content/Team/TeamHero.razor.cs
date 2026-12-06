using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CONMEBOL_Web.Components.Content.Team;

public partial class TeamHero
{
    [Inject] private NavigationManager Nav { get; set; } = default!;

    [Parameter] public EquipoResumenDto? Equipo { get; set; }
    [Parameter] public string TorneoNormalizado { get; set; } = "libertadores";
    [Parameter] public int AnioActual { get; set; } = 2026;
    [Parameter] public bool MostrarTabPosiciones { get; set; }
    [Parameter] public bool MostrarTabResultados { get; set; }
    [Parameter] public bool MostrarTabProximos { get; set; }
    [Parameter] public string TabActivo { get; set; } = "posiciones";
    [Parameter] public EventCallback<string> TabActivoChanged { get; set; }

    private async Task SeleccionarTabAsync(string tab)
    {
        if (TabActivo == tab) return;
        TabActivo = tab;
        await TabActivoChanged.InvokeAsync(tab);
    }

    private async Task VolverAsync()
    {
        try
        {
            var tieneHistorial = await JS.InvokeAsync<bool>("eval", "window.history.length > 1");
            if (tieneHistorial)
            {
                await JS.InvokeVoidAsync("history.back");
                return;
            }
        }
        catch { }

        Nav.NavigateTo($"/{TorneoNormalizado}/equipos?anio={AnioActual}");
    }

    private static string ObtenerEscudo(string? escudoUrl, string? id)
        => !string.IsNullOrWhiteSpace(escudoUrl)
            ? escudoUrl
            : $"/equipos/{(id ?? "default").ToLowerInvariant()}.png";

    private static string FormatearCodigoPais(string pais)
    {
        var limpio = pais.Trim();
        return limpio.Length <= 3
            ? limpio.ToUpperInvariant()
            : limpio[..3].ToUpperInvariant();
    }
}