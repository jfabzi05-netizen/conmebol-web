using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;
using System.Globalization;

namespace CONMEBOL_Web.Components.Content.Partidos
{
    public partial class Fixture
    {
        [Parameter] public IEnumerable<PartidoResumenDto> Partidos { get; set; } = Enumerable.Empty<PartidoResumenDto>();
        [Parameter] public bool Cargando { get; set; }
        [Parameter] public string SubtituloInstancia { get; set; } = "";
        [Parameter] public string TorneoSlug { get; set; } = "libertadores";
        [Parameter] public string Edicion { get; set; } = string.Empty;

        [Parameter] public string? EdicionHistoria { get; set; }

        private string ObtenerHrefPartido(long partidoId) =>
            !string.IsNullOrWhiteSpace(EdicionHistoria)
                ? $"/{TorneoSlug}/historia/{Uri.EscapeDataString(EdicionHistoria)}/partido/{partidoId}"
                : $"/{TorneoSlug}/partido/{partidoId}";

        private record GrupoFecha(string FechaTexto, List<PartidoResumenDto> Partidos);

        private IEnumerable<GrupoFecha> GruposPorFecha => Partidos
            .OrderBy(p => p.FechaHora ?? DateTime.MaxValue)
            .GroupBy(p => p.FechaHora?.Date ?? DateTime.MinValue)
            .Select(g => new GrupoFecha(
                g.Key == DateTime.MinValue ? "Fecha por confirmar" : FormatearFechaLarga(g.Key),
                g.ToList()
            ));

        private static string FormatearFechaLarga(DateTime fecha)
        {
            var cultura = new CultureInfo("es-ES");
            return fecha.ToString("dddd d MMMM yyyy", cultura);
        }
    }
}