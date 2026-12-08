using CONMEBOL_Web.Models;
using CONMEBOL_Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;

namespace CONMEBOL_Web.Components.Layout
{
    public partial class MainLayout
    {
        [Inject] private TorneoApiService Api { get; set; } = default!;

        private ErrorBoundary? _errorBoundary;
        private TorneoConfig TorneoActual { get; set; } = TorneoConfig.ObtenerPorSlug("libertadores");
        private string? EdicionActiva { get; set; }
        private string? _ultimoSlugCargado;

        protected override async Task OnInitializedAsync()
        {
            SincronizarTorneoDesdeUrl(Nav.Uri);
            Nav.LocationChanged += OnLocationChanged;
            await CargarEdicionActivaAsync();
        }

        private async void OnLocationChanged(object? sender, LocationChangedEventArgs e)
        {
            var slugAnterior = TorneoActual.Slug;
            SincronizarTorneoDesdeUrl(e.Location);
            _errorBoundary?.Recover();

            if (!string.Equals(slugAnterior, TorneoActual.Slug, StringComparison.OrdinalIgnoreCase))
            {
                EdicionActiva = null;
                await InvokeAsync(StateHasChanged);
                await CargarEdicionActivaAsync();
            }

            await InvokeAsync(StateHasChanged);
        }

        private void SincronizarTorneoDesdeUrl(string url)
        {
            var uri = new Uri(url);
            var path = uri.AbsolutePath.TrimStart('/');
            var primerSegmento = path.Split('/').FirstOrDefault();
            TorneoActual = TorneoConfig.ObtenerPorSlug(primerSegmento);
        }

        private async Task CargarEdicionActivaAsync()
        {
            if (_ultimoSlugCargado == TorneoActual.Slug && !string.IsNullOrWhiteSpace(EdicionActiva))
                return;

            var temporadas = await Api.GetTemporadasDisponiblesAsync(TorneoActual.Slug);
            EdicionActiva = temporadas is { Count: > 0 }
                ? temporadas[0]
                : $"{DateTime.Now.Year}-I";

            _ultimoSlugCargado = TorneoActual.Slug;
        }

        private void RecuperarError() => _errorBoundary?.Recover();

        public void Dispose() => Nav.LocationChanged -= OnLocationChanged;
    }
}