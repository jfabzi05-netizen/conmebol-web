using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CONMEBOL_Web.Components.Content.Partidos;

public partial class PartidosNavbar
{
    [Parameter, EditorRequired] public List<InstanciaFiltroItem> Instancias { get; set; } = [];
    [Parameter] public int IndiceSeleccionado { get; set; }
    [Parameter] public EventCallback<int> IndiceSeleccionadoChanged { get; set; }

    private int _ultimoIndiceCentrado = -1;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (Instancias.Count > 0 && _ultimoIndiceCentrado != IndiceSeleccionado)
        {
            _ultimoIndiceCentrado = IndiceSeleccionado;
            try
            {
                await JS.InvokeVoidAsync("eval",
                    "document.querySelector('.instancias-strip .instancia-pill.active')?.scrollIntoView({ behavior: 'smooth', inline: 'center', block: 'nearest' });");
            }
            catch
            {
                // Ignorar si el circuito aún no está listo
            }
        }
    }

    private async Task SeleccionarInstancia(int index)
    {
        if (index == IndiceSeleccionado) return;
        await IndiceSeleccionadoChanged.InvokeAsync(index);
    }

    private async Task MoverInstancia(int delta)
    {
        if (Instancias.Count == 0) return;
        int nuevo = Math.Clamp(IndiceSeleccionado + delta, 0, Instancias.Count - 1);
        if (nuevo != IndiceSeleccionado)
        {
            await IndiceSeleccionadoChanged.InvokeAsync(nuevo);
        }
    }
}