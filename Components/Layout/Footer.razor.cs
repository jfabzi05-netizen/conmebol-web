using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;

namespace CONMEBOL_Web.Components.Layout
{
    public partial class Footer
    {
        [Inject] private IWebHostEnvironment Env { get; set; } = default!;

        [CascadingParameter] public TorneoConfig Torneo { get; set; } = default!;

        private string? _ultimoSlug;
        private List<string> _sponsorsUrls = [];

        private static readonly HashSet<string> ExtensionesValidas =
            new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".webp", ".svg", ".avif" };

        protected override void OnParametersSet()
        {
            if (string.IsNullOrWhiteSpace(Torneo?.Slug)) return;

            var slugActual = Torneo.Slug.Trim().ToLowerInvariant();
            if (_ultimoSlug == slugActual) return;

            _ultimoSlug = slugActual;
            CargarSponsors(slugActual);
        }

        private void CargarSponsors(string slug)
        {
            var contenido = Env.WebRootFileProvider.GetDirectoryContents($"/{slug}/sponsors");

            if (!contenido.Exists)
            {
                _sponsorsUrls = [];
                return;
            }

            _sponsorsUrls = contenido
                .Where(f => !f.IsDirectory && ExtensionesValidas.Contains(Path.GetExtension(f.Name)))
                .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                .Select(f => $"/{slug}/sponsors/{f.Name}")
                .ToList();
        }
    }
}