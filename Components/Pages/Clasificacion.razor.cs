using CONMEBOL_Web.Models;
using CONMEBOL_Web.Services;
using Microsoft.AspNetCore.Components;

namespace CONMEBOL_Web.Components.Pages;

public partial class Clasificacion
{
    [Inject] private TorneoApiService Api { get; set; } = default!;

    [Parameter] public string Torneo { get; set; } = "libertadores";
    [CascadingParameter(Name = "EdicionActiva")] public string? EdicionCascada { get; set; }

    private string EdicionActual => EdicionCascada ?? "";
    private string TorneoNormalizado => string.IsNullOrWhiteSpace(Torneo) ? "libertadores" : Torneo.ToLowerInvariant();
    private string NombreTorneo => TorneoNormalizado == "sudamericana" ? "CONMEBOL Sudamericana" : "CONMEBOL Libertadores";

    private bool _esVistaLiga = true;
    private VistaFaseLigaDto? _vistaLiga;
    private VistaFaseFinalDto? _vistaFinal;
    private bool _cargando = true;

    private string? _ultimoTorneoCargado;
    private string? _ultimaEdicionCargada;

    private bool FaseLigaDisponible => _vistaLiga?.Disponible ?? _vistaFinal?.FaseLigaDisponible ?? false;
    private bool FaseFinalDisponible => _vistaFinal?.FaseFinalDisponible ?? false;

    private List<PartidoResumenDto> PartidosLigaFinalizados => _vistaLiga?.Jornadas
        .SelectMany(j => j.Partidos)
        .ToList() ?? [];

    protected override async Task OnParametersSetAsync()
    {
        if (string.IsNullOrWhiteSpace(EdicionActual))
        {
            _cargando = true;
            return;
        }

        if (_ultimoTorneoCargado == TorneoNormalizado && _ultimaEdicionCargada == EdicionActual && _vistaLiga is not null)
            return;

        _cargando = true;
        try
        {
            var ligaTask = Api.GetVistaFaseLigaAsync(TorneoNormalizado, EdicionActual);
            var finalTask = Api.GetVistaFaseFinalAsync(TorneoNormalizado, EdicionActual);
            await Task.WhenAll(ligaTask, finalTask);

            _vistaLiga = await ligaTask;
            _vistaFinal = await finalTask;
            _ultimoTorneoCargado = TorneoNormalizado;
            _ultimaEdicionCargada = EdicionActual;
        }
        finally
        {
            _cargando = false;
        }
    }
}