using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;
using System.Globalization;

namespace CONMEBOL_Web.Components.Content.Partidos;

public partial class FixtureContexto
{
    [Parameter] public IEnumerable<PartidoResumenDto> Partidos { get; set; } = Enumerable.Empty<PartidoResumenDto>();
    [Parameter] public bool Cargando { get; set; }
    [Parameter] public int CantidadSkeletons { get; set; } = 4;
    [Parameter] public bool OrdenDescendente { get; set; }
    [Parameter] public string? SubtituloInstancia { get; set; }
    [Parameter] public string MensajeVacio { get; set; } = "No hay partidos disponibles.";
    [Parameter] public string TorneoSlug { get; set; } = "libertadores";

    [Parameter] public string? EdicionHistoria { get; set; }

    private string ObtenerHrefPartido(long partidoId) =>
        !string.IsNullOrWhiteSpace(EdicionHistoria)
            ? $"/{TorneoSlug}/historia/{Uri.EscapeDataString(EdicionHistoria)}/partido/{partidoId}"
            : $"/{TorneoSlug}/partido/{partidoId}";

    private record GrupoFecha(string FechaTexto, string Subtitulo, List<PartidoResumenDto> Partidos);

    private IEnumerable<GrupoFecha> GruposPorFecha
    {
        get
        {
            var ordenados = OrdenDescendente
                ? Partidos.OrderByDescending(p => p.FechaHora ?? DateTime.MinValue)
                : Partidos.OrderBy(p => p.FechaHora ?? DateTime.MaxValue);

            if (!string.IsNullOrWhiteSpace(SubtituloInstancia))
            {
                return ordenados
                    .GroupBy(p => p.FechaHora?.Date ?? DateTime.MinValue)
                    .Select(g => new GrupoFecha(
                        g.Key == DateTime.MinValue ? "Fecha por confirmar" : FormatearFechaLarga(g.Key),
                        SubtituloInstancia,
                        g.ToList()
                    ));
            }

            return ordenados
                .GroupBy(p => new { Fecha = p.FechaHora?.Date ?? DateTime.MinValue, p.Fase, p.Jornada })
                .Select(g => new GrupoFecha(
                    g.Key.Fecha == DateTime.MinValue ? "Fecha por confirmar" : FormatearFechaLarga(g.Key.Fecha),
                    FormatearSubtituloInstancia(g.Key.Fase, g.Key.Jornada),
                    g.ToList()
                ));
        }
    }

    private static string FormatearFechaLarga(DateTime fecha)
    {
        var cultura = new CultureInfo("es-ES");
        return fecha.ToString("dddd d MMMM yyyy", cultura);
    }

    private static string FormatearSubtituloInstancia(string? fase, string? jornada)
    {
        string nombreFase = fase?.Trim().ToUpperInvariant() switch
        {
            "FASE_PREVIA" or "PREVIA" => "Fase Previa",
            "FASE_LIGA" => "Fase de Liga",
            "PLAYOFF" => "Play-offs",
            "OCTAVOS" => "Octavos de Final",
            "CUARTOS" => "Cuartos de Final",
            "SEMIFINAL" => "Semifinales",
            "FINAL" => "Final",
            _ => ""
        };

        string nombreJornada = jornada?.Trim().ToUpperInvariant() switch
        {
            "JORNADA_1" => "Jornada 1",
            "JORNADA_2" => "Jornada 2",
            "JORNADA_3" => "Jornada 3",
            "JORNADA_4" => "Jornada 4",
            "JORNADA_5" => "Jornada 5",
            "JORNADA_6" => "Jornada 6",
            "JORNADA_7" => "Jornada 7",
            "JORNADA_8" => "Jornada 8",
            "IDA" => "Ida",
            "VUELTA" => "Vuelta",
            "UNICO" or "PARTIDO_UNICO" => "Partido Único",
            _ => ""
        };

        if (!string.IsNullOrEmpty(nombreFase) && !string.IsNullOrEmpty(nombreJornada))
            return $"{nombreFase} - {nombreJornada}";

        return !string.IsNullOrEmpty(nombreFase) ? nombreFase : nombreJornada;
    }
}