using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;

namespace CONMEBOL_Web.Components.Pages;

public partial class Partidos
{
    [Parameter] public string Torneo { get; set; } = "libertadores";
    [CascadingParameter] public TorneoConfig? Config { get; set; }
    [CascadingParameter(Name = "EdicionActiva")] public string? EdicionCascada { get; set; }

    private string EdicionActual => EdicionCascada ?? "";
    private TorneoConfig ConfigActual => Config ?? TorneoConfig.ObtenerPorSlug(Torneo);

    private List<PartidoResumenDto> TodosLosPartidos { get; set; } = [];
    private List<InstanciaFiltroItem> InstanciasDisponibles { get; set; } = [];

    private bool Cargando { get; set; } = true;
    private int IndiceSeleccionado { get; set; } = 0;

    private string? _ultimoSlugCargado;
    private string? _ultimaEdicionCargada;

    private static readonly List<InstanciaFiltroItem> TodasLasInstancias =
    [
        new("FASE_PREVIA", "IDA", "Fase Previa - Ida"),
        new("FASE_PREVIA", "VUELTA", "Fase Previa - Vuelta"),
        new("FASE_LIGA", "JORNADA_1", "Fase de Liga - Jornada 1"),
        new("FASE_LIGA", "JORNADA_2", "Fase de Liga - Jornada 2"),
        new("FASE_LIGA", "JORNADA_3", "Fase de Liga - Jornada 3"),
        new("FASE_LIGA", "JORNADA_4", "Fase de Liga - Jornada 4"),
        new("FASE_LIGA", "JORNADA_5", "Fase de Liga - Jornada 5"),
        new("FASE_LIGA", "JORNADA_6", "Fase de Liga - Jornada 6"),
        new("FASE_LIGA", "JORNADA_7", "Fase de Liga - Jornada 7"),
        new("FASE_LIGA", "JORNADA_8", "Fase de Liga - Jornada 8"),
        new("PLAYOFF", "IDA", "Playoffs - Ida"),
        new("PLAYOFF", "VUELTA", "Playoffs - Vuelta"),
        new("OCTAVOS", "IDA", "Octavos de Final - Ida"),
        new("OCTAVOS", "VUELTA", "Octavos de Final - Vuelta"),
        new("CUARTOS", "IDA", "Cuartos de Final - Ida"),
        new("CUARTOS", "VUELTA", "Cuartos de Final - Vuelta"),
        new("SEMIFINAL", "IDA", "Semifinales - Ida"),
        new("SEMIFINAL", "VUELTA", "Semifinales - Vuelta"),
        new("FINAL", "UNICO", "Final")
    ];

    private InstanciaFiltroItem? InstanciaActual =>
        (InstanciasDisponibles.Count > 0 && IndiceSeleccionado >= 0 && IndiceSeleccionado < InstanciasDisponibles.Count)
            ? InstanciasDisponibles[IndiceSeleccionado]
            : null;

    private string SubtituloActual => InstanciaActual?.Etiqueta ?? "Sin partidos programados";

    private IEnumerable<PartidoResumenDto> PartidosFiltrados
    {
        get
        {
            if (InstanciaActual is null)
                return [];

            return TodosLosPartidos
                .Where(p =>
                    CoincideFase(p.Fase, InstanciaActual.Fase) &&
                    CoincideJornada(p.Jornada, InstanciaActual.Jornada))
                .OrderBy(p => p.FechaHora ?? DateTime.MaxValue)
                .ThenBy(p => p.Id);
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        if (string.IsNullOrWhiteSpace(EdicionActual))
        {
            Cargando = true;
            return;
        }

        var slug = string.IsNullOrWhiteSpace(Torneo) ? ConfigActual.Slug : Torneo.ToLowerInvariant();
        if (slug == _ultimoSlugCargado && EdicionActual == _ultimaEdicionCargada && TodosLosPartidos.Count > 0)
        {
            return;
        }

        Cargando = true;

        try
        {
            var vista = await Api.GetVistaPartidosAsync(slug, EdicionActual);
            _ultimoSlugCargado = slug;
            _ultimaEdicionCargada = EdicionActual;

            TodosLosPartidos = vista?.Partidos ?? [];

            InstanciasDisponibles = TodasLasInstancias
                .Where(inst => TodosLosPartidos.Any(p =>
                    CoincideFase(p.Fase, inst.Fase) && CoincideJornada(p.Jornada, inst.Jornada)))
                .ToList();

            if (InstanciasDisponibles.Count == 0)
            {
                InstanciasDisponibles = [TodasLasInstancias[0]];
                IndiceSeleccionado = 0;
                return;
            }

            var partidoActivo = TodosLosPartidos.FirstOrDefault(p => Normalizar(p.Estado) == "EN_VIVO")
                                ?? TodosLosPartidos.FirstOrDefault(p => Normalizar(p.Estado) == "PROGRAMADO" && p.Local != null)
                                ?? TodosLosPartidos.LastOrDefault(p => Normalizar(p.Estado) == "FINALIZADO")
                                ?? TodosLosPartidos.FirstOrDefault();

            if (partidoActivo is not null)
            {
                var idx = InstanciasDisponibles.FindIndex(x =>
                    CoincideFase(partidoActivo.Fase, x.Fase) &&
                    CoincideJornada(partidoActivo.Jornada, x.Jornada));

                IndiceSeleccionado = idx >= 0 ? idx : 0;
            }
            else if (!string.IsNullOrEmpty(vista?.FaseSugerida))
            {
                var idx = InstanciasDisponibles.FindIndex(x => CoincideFase(vista.FaseSugerida, x.Fase));
                IndiceSeleccionado = idx >= 0 ? idx : 0;
            }
            else
            {
                IndiceSeleccionado = 0;
            }
        }
        finally
        {
            Cargando = false;
        }
    }

    private static bool CoincideFase(string? fasePartido, string faseFiltro)
    {
        string a = Normalizar(fasePartido);
        string b = Normalizar(faseFiltro);
        return a == b || (b == "PLAYOFF" && a == "PLAYOFFS");
    }

    private static bool CoincideJornada(string? jornadaPartido, string jornadaFiltro)
    {
        string a = Normalizar(jornadaPartido);
        string b = Normalizar(jornadaFiltro);
        return a == b || (b == "UNICO" && a is "UNICO" or "PARTIDO_UNICO");
    }

    private static string Normalizar(string? valor) =>
        string.IsNullOrWhiteSpace(valor)
            ? ""
            : valor.Trim().ToUpperInvariant().Replace(" ", "_").Replace("-", "_");
}