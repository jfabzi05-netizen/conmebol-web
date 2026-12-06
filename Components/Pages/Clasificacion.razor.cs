using CONMEBOL_Web.Models;
using CONMEBOL_Web.Services;
using Microsoft.AspNetCore.Components;

namespace CONMEBOL_Web.Components.Pages;

public partial class Clasificacion
{
    [Inject] private TorneoApiService Api { get; set; } = default!;

    [Parameter] public string Torneo { get; set; } = "libertadores";
    [CascadingParameter(Name = "AnioSeleccionado")] public int AnioCascada { get; set; } = 2026;
    [SupplyParameterFromQuery(Name = "anio")] public int? AnioQuery { get; set; }

    private int AnioActual => AnioQuery ?? (AnioCascada > 0 ? AnioCascada : 2026);
    private string TorneoNormalizado => string.IsNullOrWhiteSpace(Torneo) ? "libertadores" : Torneo.ToLowerInvariant();
    private string NombreTorneo => TorneoNormalizado == "sudamericana" ? "CONMEBOL Sudamericana" : "CONMEBOL Libertadores";

    private bool _esVistaLiga = true;
    private VistaFaseLigaDto? _vistaLiga;
    private VistaFaseFinalDto? _vistaFinal;
    private bool _cargando = true;

    private string? _ultimoTorneoCargado;
    private int _ultimoAnioCargado;

    private bool FaseLigaDisponible => _vistaLiga?.Disponible ?? _vistaFinal?.FaseLigaDisponible ?? false;
    private bool FaseFinalDisponible => _vistaFinal?.FaseFinalDisponible ?? false;

    private List<PartidoResumenDto> PartidosLigaFinalizados => _vistaLiga?.Jornadas
        .SelectMany(j => j.Partidos)
        .ToList() ?? [];

    protected override async Task OnParametersSetAsync()
    {
        if (_ultimoTorneoCargado == TorneoNormalizado && _ultimoAnioCargado == AnioActual && _vistaLiga is not null)
            return;

        _cargando = true;
        try
        {
            var ligaTask = Api.GetVistaFaseLigaAsync(TorneoNormalizado, AnioActual);
            var finalTask = Api.GetVistaFaseFinalAsync(TorneoNormalizado, AnioActual);
            await Task.WhenAll(ligaTask, finalTask);

            _vistaLiga = await ligaTask;
            _vistaFinal = await finalTask;
            _ultimoTorneoCargado = TorneoNormalizado;
            _ultimoAnioCargado = AnioActual;
        }
        finally
        {
            _cargando = false;
        }
    }
}