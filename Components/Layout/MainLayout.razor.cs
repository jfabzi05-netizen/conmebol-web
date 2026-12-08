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
        private string EdicionActiva { get; set; } = $"{DateTime.Now.Year}-I";
        private readonly Dictionary<string, string> _edicionesPorTorneo = new(StringComparer.OrdinalIgnoreCase);

        protected override async Task OnInitializedAsync()
        {
            SincronizarTorneoDesdeUrl(Nav.Uri);
            Nav.LocationChanged += OnLocationChanged;
            await CargarEdicionActivaAsync(TorneoActual.Slug);
        }

        private async void OnLocationChanged(object? sender, LocationChangedEventArgs e)
        {
            var slugAnterior = TorneoActual.Slug;
            SincronizarTorneoDesdeUrl(e.Location);
            _errorBoundary?.Recover();

            if (!string.Equals(slugAnterior, TorneoActual.Slug, StringComparison.OrdinalIgnoreCase))
            {
                if (_edicionesPorTorneo.TryGetValue(TorneoActual.Slug, out var edicionCache))
                {
                    EdicionActiva = edicionCache;
                }
                else
                {
                    await CargarEdicionActivaAsync(TorneoActual.Slug);
                }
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

        private async Task CargarEdicionActivaAsync(string slugObjetivo)
        {
            var completa = await Api.GetVistaCompletaAsync(slugObjetivo);
            var edicionResuelta = !string.IsNullOrWhiteSpace(completa?.EdicionActiva)
                ? completa.EdicionActiva
                : $"{DateTime.Now.Year}-I";

            _edicionesPorTorneo[slugObjetivo] = edicionResuelta;

            if (string.Equals(TorneoActual.Slug, slugObjetivo, StringComparison.OrdinalIgnoreCase))
            {
                EdicionActiva = edicionResuelta;
            }
        }

        private void RecuperarError() => _errorBoundary?.Recover();

        public void Dispose() => Nav.LocationChanged -= OnLocationChanged;
    }
}