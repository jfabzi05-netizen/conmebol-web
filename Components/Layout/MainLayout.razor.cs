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
        private int AnioActual { get; set; } = 2026;
        private bool _tieneAnioEnUrl;

        protected override async Task OnInitializedAsync()
        {
            SincronizarDesdeUrl(Nav.Uri);
            Nav.LocationChanged += OnLocationChanged;

            if (!_tieneAnioEnUrl)
            {
                var temporadas = await Api.GetTemporadasDisponiblesAsync(TorneoActual.Slug);
                if (temporadas is { Count: > 0 })
                {
                    AnioActual = temporadas.Max();
                }
            }
        }

        private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
        {
            SincronizarDesdeUrl(e.Location);
            _errorBoundary?.Recover();
            StateHasChanged();
        }

        private void SincronizarDesdeUrl(string url)
        {
            var uri = new Uri(url);
            var path = uri.AbsolutePath.TrimStart('/');
            var primerSegmento = path.Split('/').FirstOrDefault();
            TorneoActual = TorneoConfig.ObtenerPorSlug(primerSegmento);

            var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
            if (int.TryParse(query["anio"], out int anioUrl) && anioUrl > 0)
            {
                AnioActual = anioUrl;
                _tieneAnioEnUrl = true;
            }
            else
            {
                _tieneAnioEnUrl = false;
            }
        }

        private void CambiarAnio(int nuevoAnio)
        {
            AnioActual = nuevoAnio;
            _tieneAnioEnUrl = true;
            var uri = new Uri(Nav.Uri);
            var basePath = uri.GetLeftPart(UriPartial.Path);
            Nav.NavigateTo($"{basePath}?anio={nuevoAnio}");
        }

        private void RecuperarError() => _errorBoundary?.Recover();

        public void Dispose() => Nav.LocationChanged -= OnLocationChanged;
    }
}