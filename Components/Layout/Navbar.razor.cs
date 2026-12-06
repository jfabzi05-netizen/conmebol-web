using CONMEBOL_Web.Models;
using CONMEBOL_Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CONMEBOL_Web.Components.Layout
{
    public partial class Navbar
    {
        [Inject] private TorneoApiService Api { get; set; } = default!;

        [CascadingParameter] public TorneoConfig Torneo { get; set; } = default!;
        [Parameter] public int AnioSeleccionado { get; set; } = 2026;
        [Parameter] public EventCallback<int> OnAnioChanged { get; set; }

        private bool _menuHistoriaAbierto;
        private bool _musicaActiva;
        private string? _ultimoTorneoSlug;
        private List<int> _temporadasDisponibles = [];

        private string RutaMusicaActual =>
            string.Equals(Torneo?.Slug?.Trim(), "sudamericana", StringComparison.OrdinalIgnoreCase)
                ? "/sudamericana/himno.mp3"
                : "/libertadores/himno.mp3";

        protected override async Task OnParametersSetAsync()
        {
            var slugActual = Torneo?.Slug ?? "libertadores";
            bool cambioTorneo = _ultimoTorneoSlug != slugActual;

            if (cambioTorneo)
            {
                _ultimoTorneoSlug = slugActual;
                await CargarTemporadasAsync(slugActual);

                try
                {
                    _musicaActiva = await JS.InvokeAsync<bool>("torneoAudio.cambiarPista", RutaMusicaActual);
                }
                catch { }
            }
            else if (_temporadasDisponibles.Count == 0 || !_temporadasDisponibles.Contains(AnioSeleccionado))
            {
                await CargarTemporadasAsync(slugActual);
            }
        }

        private async Task CargarTemporadasAsync(string slug)
        {
            var lista = await Api.GetTemporadasDisponiblesAsync(slug);

            if (!lista.Contains(AnioSeleccionado))
                lista.Add(AnioSeleccionado);

            _temporadasDisponibles = lista
                .Distinct()
                .OrderByDescending(a => a)
                .ToList();
        }

        private async Task ToggleMusicaAsync()
        {
            try
            {
                _musicaActiva = await JS.InvokeAsync<bool>("torneoAudio.toggle", RutaMusicaActual);
            }
            catch { }
        }

        private async Task ToggleMenuHistoriaAsync()
        {
            _menuHistoriaAbierto = !_menuHistoriaAbierto;

            if (_menuHistoriaAbierto)
            {
                await CargarTemporadasAsync(Torneo?.Slug ?? "libertadores");
            }
        }

        private void CerrarMenuHistoria() => _menuHistoriaAbierto = false;

        private async Task SeleccionarTemporadaAsync(int anio)
        {
            _menuHistoriaAbierto = false;
            await OnAnioChanged.InvokeAsync(anio);
        }

        private bool _creandoTemporada;

        private async Task CrearNuevaTemporadaAsync()
        {
            if (_creandoTemporada) return;
            _creandoTemporada = true;

            try
            {
                var slugActual = Torneo?.Slug ?? "libertadores";
                await CargarTemporadasAsync(slugActual);

                int nuevoAnio = _temporadasDisponibles.Count > 0
                    ? _temporadasDisponibles.Max() + 1
                    : DateTime.Now.Year + 1;

                // Crea la temporada para ambos torneos (libertadores y sudamericana)
                await Api.CrearNuevaTemporadaAsync(nuevoAnio);

                if (!_temporadasDisponibles.Contains(nuevoAnio))
                {
                    _temporadasDisponibles.Insert(0, nuevoAnio);
                }

                _menuHistoriaAbierto = false;
                await OnAnioChanged.InvokeAsync(nuevoAnio);
                Nav.NavigateTo($"/inscripcion?anio={nuevoAnio}&origen={slugActual}");
            }
            finally
            {
                _creandoTemporada = false;
            }
        }
    }
}