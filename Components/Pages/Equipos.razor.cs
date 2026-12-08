using CONMEBOL_Web.Models;
using CONMEBOL_Web.Services;
using Microsoft.AspNetCore.Components;

namespace CONMEBOL_Web.Components.Pages;

public partial class Equipos
{
    [Inject] private TorneoApiService Api { get; set; } = default!;
    [Inject] private NavigationManager Nav { get; set; } = default!;

    [Parameter] public string Torneo { get; set; } = "libertadores";
    [CascadingParameter(Name = "EdicionActiva")] public string? EdicionCascada { get; set; }

    private string EdicionActual => EdicionCascada ?? "";
    private string TorneoNormalizado => string.IsNullOrWhiteSpace(Torneo) ? "libertadores" : Torneo.ToLowerInvariant();
    private string NombreTorneo => TorneoNormalizado == "sudamericana" ? "CONMEBOL Sudamericana" : "CONMEBOL Libertadores";

    private sealed record GrupoEquipos(int Orden, string Titulo, List<EquipoResumenDto> Equipos);
    private sealed record FaseInfo(int Orden, string Titulo);

    private List<GrupoEquipos> _grupos = [];
    private bool _cargando = true;

    private string? _ultimoTorneoCargado;
    private string? _ultimaEdicionCargada;

    protected override async Task OnParametersSetAsync()
    {
        if (string.IsNullOrWhiteSpace(EdicionActual))
        {
            _cargando = true;
            return;
        }

        if (_ultimoTorneoCargado == TorneoNormalizado && _ultimaEdicionCargada == EdicionActual && !_cargando)
            return;

        await CargarEquiposAsync();
    }

    private async Task CargarEquiposAsync()
    {
        _cargando = true;

        try
        {
            var sorteosTask = Api.GetVistaSorteosAsync(TorneoNormalizado, EdicionActual);
            var partidosTask = Api.GetVistaPartidosAsync(TorneoNormalizado, EdicionActual);

            await Task.WhenAll(sorteosTask, partidosTask);

            var vistaSorteos = await sorteosTask;
            var vistaPartidos = await partidosTask;

            var inscritos = vistaSorteos?.EquiposInscritos ?? [];
            var partidos = vistaPartidos?.Partidos ?? [];

            _grupos = AgruparPorUltimaFase(inscritos, partidos);

            _ultimoTorneoCargado = TorneoNormalizado;
            _ultimaEdicionCargada = EdicionActual;
        }
        finally
        {
            _cargando = false;
        }
    }

    private static List<GrupoEquipos> AgruparPorUltimaFase(
        List<EquipoResumenDto> inscritos,
        List<PartidoResumenDto> partidos)
    {
        if (inscritos.Count == 0)
            return [];

        var faseMasAltaPorEquipo = new Dictionary<string, FaseInfo>(StringComparer.OrdinalIgnoreCase);

        void RegistrarEquipoEnFase(string? equipoId, string? faseRaw)
        {
            if (string.IsNullOrWhiteSpace(equipoId)) return;
            var info = ObtenerFaseInfo(faseRaw);
            if (info is null) return;

            if (!faseMasAltaPorEquipo.TryGetValue(equipoId, out var actual) || info.Orden < actual.Orden)
            {
                faseMasAltaPorEquipo[equipoId] = info;
            }
        }

        foreach (var p in partidos)
        {
            RegistrarEquipoEnFase(p.Local?.Id, p.Fase);
            RegistrarEquipoEnFase(p.Visitante?.Id, p.Fase);
        }

        var gruposTemp = new Dictionary<string, (int Orden, List<EquipoResumenDto> Lista)>(StringComparer.OrdinalIgnoreCase);

        foreach (var eq in inscritos)
        {
            var fase = faseMasAltaPorEquipo.TryGetValue(eq.Id, out var encontrada)
                ? encontrada
                : (eq.ClasificadoFaseLiga
                    ? new FaseInfo(6, "Fase de Liga")
                    : new FaseInfo(7, "Fase Previa"));

            if (!gruposTemp.TryGetValue(fase.Titulo, out var entry))
            {
                entry = (fase.Orden, []);
                gruposTemp[fase.Titulo] = entry;
            }
            entry.Lista.Add(eq);
        }

        return gruposTemp
            .OrderBy(kv => kv.Value.Orden)
            .Select(kv => new GrupoEquipos(
                kv.Value.Orden,
                kv.Key,
                kv.Value.Lista.OrderBy(e => e.Nombre).ToList()))
            .ToList();
    }

    private static FaseInfo? ObtenerFaseInfo(string? fase) => fase?.Trim().ToUpperInvariant() switch
    {
        "FINAL" => new(1, "Final"),
        "SEMIFINAL" or "SEMIFINALES" => new(2, "Semifinales"),
        "CUARTOS" or "CUARTOS_FINAL" => new(3, "Cuartos de Final"),
        "OCTAVOS" or "OCTAVOS_FINAL" => new(4, "Octavos de Final"),
        "PLAYOFF" or "PLAYOFFS" => new(5, "Play-Offs"),
        "FASE_LIGA" or "LIGA" => new(6, "Fase de Liga"),
        "FASE_1" or "FASE1" or "FASE_2" or "FASE2" or "FASE_3" or "FASE3" or "FASE_PREVIA" or "PREVIA" => new(7, "Fase Previa"),
        _ => null
    };

    private static string ObtenerEscudo(string? escudoUrl, string? id)
        => !string.IsNullOrWhiteSpace(escudoUrl)
            ? escudoUrl
            : $"/equipos/{(id ?? "default").ToLowerInvariant()}.png";

    private static string FormatearPais(string? pais)
    {
        if (string.IsNullOrWhiteSpace(pais)) return "CON";
        var limpio = pais.Trim();
        return limpio.Length <= 3
            ? limpio.ToUpperInvariant()
            : limpio[..3].ToUpperInvariant();
    }
}