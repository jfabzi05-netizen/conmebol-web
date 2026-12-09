using CONMEBOL_Web.Models;
using CONMEBOL_Web.Services;
using Microsoft.AspNetCore.Components;

namespace CONMEBOL_Web.Components.Pages;

public partial class Team
{
    [Inject] private TorneoApiService Api { get; set; } = default!;

    [Parameter] public string Torneo { get; set; } = "libertadores";
    [Parameter] public string? Edicion { get; set; }
    [Parameter] public string EquipoId { get; set; } = "";
    [CascadingParameter(Name = "EdicionActiva")] public string? EdicionCascada { get; set; }

    private bool EsModoHistoria => !string.IsNullOrWhiteSpace(Edicion);
    private string EdicionActual => EsModoHistoria ? Edicion! : (EdicionCascada ?? "");
    private string TorneoNormalizado => string.IsNullOrWhiteSpace(Torneo) ? "libertadores" : Torneo.ToLowerInvariant();
    private string NombreTorneo => TorneoNormalizado == "sudamericana" ? "CONMEBOL Sudamericana" : "CONMEBOL Libertadores";
    private string TituloPagina => _equipo?.Nombre ?? "Club";

    private EquipoResumenDto? _equipo;
    private List<TablaPosicionDto> _tablaPosiciones = [];
    private List<PartidoResumenDto> _partidosLiga = [];
    private List<PartidoResumenDto> _resultados = [];
    private List<PartidoResumenDto> _proximos = [];
    private PartidoResumenDto? _partidoReferencia;

    private bool _cargando = true;
    private string _tabActivo = "posiciones";

    private bool MostrarPosiciones =>
        _tablaPosiciones.Count > 0 &&
        _tablaPosiciones.Any(f => string.Equals(f.Equipo.Id, EquipoId, StringComparison.OrdinalIgnoreCase));

    private bool MostrarResultados => _resultados.Count > 0;
    private bool MostrarProximos => _proximos.Count > 0;

    protected override async Task OnParametersSetAsync()
    {
        if (string.IsNullOrWhiteSpace(EdicionActual))
        {
            _cargando = true;
            return;
        }

        await CargarEquipoAsync();
    }

    private async Task CargarEquipoAsync()
    {
        _cargando = true;

        try
        {
            var vistaPartidosTask = Api.GetVistaPartidosAsync(TorneoNormalizado, EdicionActual);
            var vistaLigaTask = Api.GetVistaFaseLigaAsync(TorneoNormalizado, EdicionActual);

            await Task.WhenAll(vistaPartidosTask, vistaLigaTask);

            var vistaPartidos = await vistaPartidosTask;
            var vistaLiga = await vistaLigaTask;

            _equipo = vistaPartidos?.Equipos.FirstOrDefault(e =>
                string.Equals(e.Id, EquipoId, StringComparison.OrdinalIgnoreCase));

            var partidosEquipo = (vistaPartidos?.Partidos ?? [])
                .Where(p =>
                    string.Equals(p.Local?.Id, EquipoId, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(p.Visitante?.Id, EquipoId, StringComparison.OrdinalIgnoreCase))
                .ToList();

            _resultados = partidosEquipo
                .Where(p => p.Estado is "FINALIZADO" or "EN_VIVO")
                .OrderByDescending(p => p.FechaHora ?? DateTime.MinValue)
                .ToList();

            _proximos = partidosEquipo
                .Where(p => p.Estado == "PROGRAMADO")
                .OrderBy(p => p.FechaHora ?? DateTime.MaxValue)
                .ToList();

            _tablaPosiciones = vistaLiga?.TablaPosiciones ?? [];
            _partidosLiga = vistaLiga?.Jornadas.SelectMany(j => j.Partidos).ToList() ?? [];

            _partidoReferencia = _equipo is null
                ? null
                : new PartidoResumenDto(0, null, "FASE_LIGA", "", null, null, "PROGRAMADO", _equipo, null, null, null, null, null);

            if (MostrarPosiciones)
                _tabActivo = "posiciones";
            else if (MostrarResultados)
                _tabActivo = "resultados";
            else if (MostrarProximos)
                _tabActivo = "proximos";
            else
                _tabActivo = "";
        }
        finally
        {
            _cargando = false;
        }
    }
}