using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;

namespace CONMEBOL_Web.Components.Content.Clasificaciones;

public partial class ClasificacionFinal
{
    [Parameter, EditorRequired] public string TorneoNormalizado { get; set; } = "libertadores";
    [Parameter] public List<TablaPosicionDto> TablaLiga { get; set; } = [];
    [Parameter] public VistaFaseFinalDto? VistaFinal { get; set; }
    [Parameter] public bool Cargando { get; set; }
    [Parameter] public bool FaseLigaDisponible { get; set; }
    [Parameter] public bool FaseFinalDisponible { get; set; }
    [Parameter] public string? TrofeoUrl { get; set; }

    private sealed record EquipoSeedInfo(int Posicion, string EquipoId, string Nombre, string Codigo, string? EscudoUrl);

    private Dictionary<int, EquipoSeedInfo> _tablaPorPosicion = [];
    private Dictionary<string, int> _posicionPorEquipo = new(StringComparer.OrdinalIgnoreCase);

    private bool _hayPosiciones => !Cargando && FaseLigaDisponible && _tablaPorPosicion.Count > 0;
    private bool _haySorteoDefinido => !Cargando && FaseFinalDisponible && VistaFinal is not null &&
        (VistaFinal.Playoffs.Count > 0 || VistaFinal.Octavos.Count > 0 || VistaFinal.Cuartos.Count > 0 ||
         VistaFinal.Semifinales.Count > 0 || VistaFinal.FinalTorneo is not null);

    private string EtiquetaTrofeo => TorneoNormalizado == "sudamericana" ? "LA GRAN CONQUISTA" : "LA GLORIA ETERNA";
    private string ImagenTrofeo => !string.IsNullOrWhiteSpace(TrofeoUrl)
        ? TrofeoUrl
        : TorneoConfig.ObtenerPorSlug(TorneoNormalizado).Trofeo;

    private static readonly ((int PosA, int PosB) Superior, (int PosA, int PosB) Inferior)[] ParesSorteoPlayoff =
    [
        ((21, 22), (11, 12)),
        ((19, 20), (13, 14)),
        ((23, 24), (9, 10)),
        ((17, 18), (15, 16)),
        ((21, 22), (11, 12)),
        ((19, 20), (13, 14)),
        ((23, 24), (9, 10)),
        ((17, 18), (15, 16))
    ];

    private static readonly (int PosA, int PosB)[] ParejasTop8 =
    [
        (5, 6),
        (3, 4),
        (7, 8),
        (1, 2),
        (5, 6),
        (3, 4),
        (7, 8),
        (1, 2)
    ];

    protected override void OnParametersSet()
    {
        _tablaPorPosicion.Clear();
        _posicionPorEquipo.Clear();

        for (int i = 0; i < TablaLiga.Count; i++)
        {
            var item = TablaLiga[i];
            int pos = item.Posicion > 0 ? item.Posicion : i + 1;
            string codigo = ObtenerCodigoEquipo(item.Equipo);

            _tablaPorPosicion[pos] = new EquipoSeedInfo(pos, item.Equipo.Id, item.Equipo.Nombre, codigo, item.Equipo.EscudoUrl);
            if (!string.IsNullOrWhiteSpace(item.Equipo.Id))
                _posicionPorEquipo[item.Equipo.Id] = pos;
        }
    }

    private LlaveEliminatoriaDto? ObtenerLlave(string ronda, int indice)
    {
        if (VistaFinal is null) return null;

        if (ronda == "FINAL")
            return VistaFinal.FinalTorneo;

        var lista = ronda switch
        {
            "PLAYOFF" => VistaFinal.Playoffs,
            "OCTAVOS" => VistaFinal.Octavos,
            "CUARTOS" => VistaFinal.Cuartos,
            "SEMIFINAL" => VistaFinal.Semifinales,
            _ => []
        };

        return (indice >= 0 && indice < lista.Count) ? lista[indice] : null;
    }

    private int? BuscarPosicion(string? id)
    {
        if (!string.IsNullOrWhiteSpace(id) && _posicionPorEquipo.TryGetValue(id, out int pos))
            return pos;
        return null;
    }

    private static string ObtenerCodigoEquipo(EquipoResumenDto eq)
    {
        if (!string.IsNullOrWhiteSpace(eq.Codigo))
            return eq.Codigo.Trim().ToUpperInvariant();

        if (!string.IsNullOrWhiteSpace(eq.Id))
            return eq.Id.Trim().ToUpperInvariant();

        return "TBD";
    }
}