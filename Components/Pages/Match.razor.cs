using CONMEBOL_Web.Models;
using CONMEBOL_Web.Services;
using Microsoft.AspNetCore.Components;

namespace CONMEBOL_Web.Components.Pages;

public partial class Match
{
    [Inject] private TorneoApiService Api { get; set; } = default!;

    [Parameter] public string Torneo { get; set; } = "libertadores";
    [Parameter] public string? Edicion { get; set; }
    [Parameter] public long PartidoId { get; set; }
    [CascadingParameter(Name = "EdicionActiva")] public string? EdicionCascada { get; set; }

    private bool EsModoHistoria => !string.IsNullOrWhiteSpace(Edicion);
    private string EdicionActual => EsModoHistoria ? Edicion! : (EdicionCascada ?? "");

    private string TorneoNormalizado => string.IsNullOrWhiteSpace(Torneo) ? "libertadores" : Torneo.ToLowerInvariant();
    private string NombreTorneo => TorneoNormalizado == "sudamericana" ? "CONMEBOL Sudamericana" : "CONMEBOL Libertadores";
    private string TituloPagina => _partido is null
        ? "Detalle del partido"
        : $"{_partido.Local?.Nombre ?? "Por definir"} vs {_partido.Visitante?.Nombre ?? "Por definir"}";

    private PartidoResumenDto? _partido;
    private PartidoResumenDto? _otroPartidoSerie;
    private List<TablaPosicionDto> _tablaPosiciones = [];
    private List<PartidoResumenDto> _partidosLiga = [];

    private bool _cargando = true;
    private bool _guardando;
    private string _tabActivo = "posiciones";

    private bool EsPartidoFasePrevia =>
        _partido is not null &&
        (_partido.Fase?.Trim().ToUpperInvariant() is "FASE_PREVIA" or "PREVIA" or "FASE_1" or "FASE_2" or "FASE_3");

    private bool MostrarPosiciones => !EsPartidoFasePrevia && _tablaPosiciones.Count > 0;

    private string? TextoTabOtroPartido => _otroPartidoSerie is null
        ? null
        : _partido?.Jornada?.Trim().ToUpperInvariant() switch
        {
            "VUELTA" => "Ida",
            "IDA" => "Vuelta",
            _ => FormatearJornada(_otroPartidoSerie.Jornada)
        };

    protected override async Task OnParametersSetAsync()
    {
        if (string.IsNullOrWhiteSpace(EdicionActual))
        {
            _cargando = true;
            return;
        }

        await CargarPartidoAsync();
    }

    private async Task CargarPartidoAsync()
    {
        _cargando = true;

        try
        {
            var detalle = await Api.GetDetallePartidoAsync(PartidoId);
            _partido = detalle?.Partido;
            _otroPartidoSerie = null;
            _tablaPosiciones = [];
            _partidosLiga = [];

            if (_partido is not null)
            {
                if (detalle?.ContextoLlave is { } llave)
                {
                    if (llave.PartidoIda is not null && llave.PartidoIda.Id != _partido.Id)
                        _otroPartidoSerie = llave.PartidoIda;
                    else if (llave.PartidoVuelta is not null && llave.PartidoVuelta.Id != _partido.Id)
                        _otroPartidoSerie = llave.PartidoVuelta;
                }

                if (!EsPartidoFasePrevia)
                {
                    var vistaLiga = await Api.GetVistaFaseLigaAsync(TorneoNormalizado, EdicionActual);
                    if (vistaLiga is not null)
                    {
                        _tablaPosiciones = vistaLiga.TablaPosiciones;
                        _partidosLiga = vistaLiga.Jornadas.SelectMany(j => j.Partidos).ToList();
                    }
                }

                _tabActivo = MostrarPosiciones ? "posiciones" : "otro";
            }
        }
        finally
        {
            _cargando = false;
        }
    }

    private async Task GuardarResultadoAsync(ResultadoRequest request)
    {
        if (_partido is null || _guardando) return;
        _guardando = true;

        try
        {
            await Api.RegistrarResultadoAsync(
                _partido.Id,
                request.GolesLocal,
                request.GolesVisitante,
                request.PenalesLocal,
                request.PenalesVisitante);

            await CargarPartidoAsync();
        }
        finally
        {
            _guardando = false;
        }
    }

    private static string FormatearJornada(string? jornada) => jornada?.ToUpperInvariant() switch
    {
        "IDA" => "Ida",
        "VUELTA" => "Vuelta",
        "PARTIDO_UNICO" => "Partido único",
        _ => string.IsNullOrWhiteSpace(jornada) ? "" : jornada.Replace('_', ' ')
    };

    private async Task ActualizarPartidoAsync(ActualizarPartidoRequest request)
    {
        if (_partido is null || _guardando) return;
        _guardando = true;

        try
        {
            await Api.ActualizarPartidoAsync(
                _partido.Id,
                request.FechaHora,
                request.Estadio);

            await CargarPartidoAsync();
        }
        finally
        {
            _guardando = false;
        }
    }
}