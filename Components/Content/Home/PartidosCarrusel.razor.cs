using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CONMEBOL_Web.Components.Content.Home;

public partial class PartidosCarrusel
{
    [Parameter] public TorneoConfig? TorneoActual { get; set; }
    [Parameter] public string? EdicionActual { get; set; }

    [CascadingParameter] public TorneoConfig? Torneo { get; set; }
    [CascadingParameter(Name = "EdicionActiva")] public string? EdicionCascada { get; set; }

    private TorneoConfig TorneoEfectivo => TorneoActual ?? Torneo ?? TorneoConfig.ObtenerPorSlug("libertadores");
    private string? EdicionEfectiva => !string.IsNullOrWhiteSpace(EdicionActual)
        ? EdicionActual
        : EdicionCascada;

    private ElementReference _trackRef;
    private List<PartidoResumenDto> partidos = [];
    private int indiceFoco = 0;
    private bool cargando = true;
    private bool _enfocarPendiente = false;
    private string? _ultimoTorneo;
    private string? _ultimaEdicion;

    protected override async Task OnParametersSetAsync()
    {
        if (string.IsNullOrWhiteSpace(EdicionEfectiva))
        {
            cargando = true;
            return;
        }

        if (_ultimoTorneo == TorneoEfectivo.Slug &&
            string.Equals(_ultimaEdicion, EdicionEfectiva, StringComparison.OrdinalIgnoreCase))
            return;

        _ultimoTorneo = TorneoEfectivo.Slug;
        _ultimaEdicion = EdicionEfectiva;
        cargando = true;

        var vista = await ApiService.GetVistaCarruselAsync(TorneoEfectivo.Slug, EdicionEfectiva);
        partidos = vista?.Partidos ?? [];
        indiceFoco = vista?.IndiceFoco ?? 0;
        cargando = false;
        _enfocarPendiente = partidos.Count > 0 && indiceFoco > 0;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_enfocarPendiente)
        {
            _enfocarPendiente = false;
            await JS.InvokeVoidAsync("scrollCarruselPartidos", _trackRef, indiceFoco, 1);
        }
    }

    private async Task Desplazar(int direccion)
    {
        await JS.InvokeVoidAsync("scrollCarruselPartidos", _trackRef, direccion, 2);
    }
}