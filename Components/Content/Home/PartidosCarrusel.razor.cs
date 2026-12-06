using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CONMEBOL_Web.Components.Content.Home;

public partial class PartidosCarrusel
{
    [Parameter] public TorneoConfig? TorneoActual { get; set; }
    [Parameter] public int? AnioActual { get; set; }

    [CascadingParameter] public TorneoConfig? Torneo { get; set; }
    [CascadingParameter(Name = "AnioSeleccionado")] public int Anio { get; set; } = 2026;

    private TorneoConfig TorneoEfectivo => TorneoActual ?? Torneo ?? TorneoConfig.ObtenerPorSlug("libertadores");
    private int AnioEfectivo => AnioActual ?? Anio;

    private ElementReference _trackRef;
    private List<PartidoResumenDto> partidos = [];
    private int indiceFoco = 0;
    private bool cargando = true;
    private bool _enfocarPendiente = false;
    private string? _ultimoTorneo;
    private int _ultimoAnio;

    protected override async Task OnParametersSetAsync()
    {
        if (_ultimoTorneo == TorneoEfectivo.Slug && _ultimoAnio == AnioEfectivo)
            return;

        _ultimoTorneo = TorneoEfectivo.Slug;
        _ultimoAnio = AnioEfectivo;
        cargando = true;

        var vista = await ApiService.GetVistaCarruselAsync(TorneoEfectivo.Slug, AnioEfectivo);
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