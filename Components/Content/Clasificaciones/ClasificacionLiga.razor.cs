using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;

namespace CONMEBOL_Web.Components.Content.Clasificaciones;

public partial class ClasificacionLiga
{
    [Inject] private NavigationManager Nav { get; set; } = default!;

    [Parameter, EditorRequired] public List<TablaPosicionDto> Tabla { get; set; } = [];
    [Parameter] public List<PartidoResumenDto> PartidosLiga { get; set; } = [];
    [Parameter] public bool Cargando { get; set; }
    [Parameter] public bool FaseLigaDisponible { get; set; }
    [Parameter] public string? Torneo { get; set; }
    [CascadingParameter(Name = "AnioSeleccionado")] public int AnioCascada { get; set; }
    [Parameter] public int? Anio { get; set; }

    private bool _esModoCompleto = true;
    private Dictionary<string, List<char>> _rachasPorEquipo = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, int> _tendenciasPorEquipo = new(StringComparer.OrdinalIgnoreCase);

    protected override void OnParametersSet()
    {
        _rachasPorEquipo.Clear();
        _tendenciasPorEquipo.Clear();

        if (Tabla.Count == 0 || PartidosLiga.Count == 0)
            return;

        var finalizados = PartidosLiga
            .Where(p => string.Equals(p.Estado?.Trim(), "FINALIZADO", StringComparison.OrdinalIgnoreCase) &&
                        p.GolesLocal.HasValue && p.GolesVisitante.HasValue &&
                        p.Local is not null && p.Visitante is not null)
            .OrderBy(p => ExtraerNumeroJornada(p.Jornada))
            .ThenBy(p => p.FechaHora)
            .ToList();

        if (finalizados.Count == 0)
            return;

        int ultimaJornada = finalizados.Select(p => ExtraerNumeroJornada(p.Jornada)).DefaultIfEmpty(0).Max();
        var puntosPrevios = Tabla.ToDictionary(f => f.Equipo.Id, _ => 0, StringComparer.OrdinalIgnoreCase);
        var dgPrevios = Tabla.ToDictionary(f => f.Equipo.Id, _ => 0, StringComparer.OrdinalIgnoreCase);

        foreach (var p in finalizados)
        {
            int gl = p.GolesLocal!.Value;
            int gv = p.GolesVisitante!.Value;
            int numJ = ExtraerNumeroJornada(p.Jornada);
            string idLoc = p.Local!.Id;
            string idVis = p.Visitante!.Id;

            char rLoc = gl > gv ? 'V' : (gl == gv ? 'E' : 'D');
            char rVis = gv > gl ? 'V' : (gv == gl ? 'E' : 'D');

            AgregarARacha(idLoc, rLoc);
            AgregarARacha(idVis, rVis);

            if (ultimaJornada > 1 && numJ < ultimaJornada)
            {
                if (puntosPrevios.ContainsKey(idLoc))
                {
                    puntosPrevios[idLoc] += rLoc == 'V' ? 3 : (rLoc == 'E' ? 1 : 0);
                    dgPrevios[idLoc] += gl - gv;
                }
                if (puntosPrevios.ContainsKey(idVis))
                {
                    puntosPrevios[idVis] += rVis == 'V' ? 3 : (rVis == 'E' ? 1 : 0);
                    dgPrevios[idVis] += gv - gl;
                }
            }
        }

        if (ultimaJornada > 1)
        {
            var ordenPrevio = Tabla
                .OrderByDescending(f => puntosPrevios.GetValueOrDefault(f.Equipo.Id))
                .ThenByDescending(f => dgPrevios.GetValueOrDefault(f.Equipo.Id))
                .Select((f, idx) => new { f.Equipo.Id, PosPrevia = idx + 1 })
                .ToDictionary(x => x.Id, x => x.PosPrevia, StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < Tabla.Count; i++)
            {
                string id = Tabla[i].Equipo.Id;
                if (ordenPrevio.TryGetValue(id, out int posPrev))
                {
                    _tendenciasPorEquipo[id] = posPrev.CompareTo(i + 1);
                }
            }
        }
    }

    private void IrAEquipo(string? equipoId)
    {
        if (string.IsNullOrWhiteSpace(equipoId)) return;

        var uri = Nav.ToBaseRelativePath(Nav.Uri);
        var rutaSinQuery = uri.Split('?')[0].Trim('/');
        var segmentos = rutaSinQuery.Split('/', StringSplitOptions.RemoveEmptyEntries);

        var torneoSlug = !string.IsNullOrWhiteSpace(Torneo)
            ? Torneo.Trim().ToLowerInvariant()
            : (segmentos.Length > 0 ? segmentos[0].ToLowerInvariant() : "libertadores");

        int anioDestino = Anio ?? (AnioCascada > 0 ? AnioCascada : ObtenerAnioDeUri());
        Nav.NavigateTo($"/{torneoSlug}/equipo/{equipoId}?anio={anioDestino}");
    }

    private int ObtenerAnioDeUri()
    {
        var query = Nav.ToAbsoluteUri(Nav.Uri).Query;
        if (!string.IsNullOrWhiteSpace(query))
        {
            foreach (var par in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = par.Split('=', 2);
                if (kv.Length == 2 && string.Equals(kv[0], "anio", StringComparison.OrdinalIgnoreCase) && int.TryParse(kv[1], out int a))
                    return a;
            }
        }
        return 2026;
    }

    private void AgregarARacha(string equipoId, char resultado)
    {
        if (!_rachasPorEquipo.TryGetValue(equipoId, out var lista))
        {
            lista = [];
            _rachasPorEquipo[equipoId] = lista;
        }
        lista.Add(resultado);
        if (lista.Count > 5) lista.RemoveAt(0);
    }

    private List<char> ObtenerRachaEquipo(string equipoId) =>
        _rachasPorEquipo.TryGetValue(equipoId, out var lista) ? lista : [];

    private int ObtenerTendenciaEquipo(string equipoId) =>
        _tendenciasPorEquipo.GetValueOrDefault(equipoId, 0);

    private static int ExtraerNumeroJornada(string? jornada)
    {
        if (string.IsNullOrWhiteSpace(jornada)) return 0;
        var digitos = new string(jornada.Where(char.IsDigit).ToArray());
        return int.TryParse(digitos, out int n) ? n : 0;
    }

    private static string ObtenerEtiquetaZona(int pos) => pos switch
    {
        1 => "DIRECTOS A OCTAVOS",
        9 => "PLAYOFFS DE OCTAVOS (CABEZAS DE SERIE)",
        17 => "PLAYOFFS DE OCTAVOS (NO CABEZAS DE SERIE)",
        25 => "ELIMINADOS",
        _ => ""
    };

    private static string ObtenerClaseResultado(char res) => res switch
    {
        'V' => "win",
        'E' => "draw",
        'D' => "loss",
        _ => ""
    };

    private static string ObtenerTextoResultado(char res) => res switch
    {
        'V' => "Victoria",
        'E' => "Empate",
        'D' => "Derrota",
        _ => ""
    };

    private static string ObtenerIniciales(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return "CL";
        var partes = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length == 1) return partes[0][..Math.Min(3, partes[0].Length)].ToUpperInvariant();
        return string.Concat(partes.Take(2).Select(p => char.ToUpperInvariant(p[0])));
    }
}