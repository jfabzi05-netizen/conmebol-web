using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CONMEBOL_Web.Components.Content.Clasificaciones;

public partial class TablaPosicionesContexto
{
    [Inject] private NavigationManager Nav { get; set; } = default!;

    [Parameter, EditorRequired] public List<TablaPosicionDto> Tabla { get; set; } = [];
    [Parameter, EditorRequired] public List<PartidoResumenDto> PartidosLiga { get; set; } = [];

    /// <summary>Opcional: si se pasa un partido, resalta automáticamente a Local y Visitante.</summary>
    [Parameter] public PartidoResumenDto? Partido { get; set; }

    /// <summary>Opcional: IDs o nombres directos para resaltar 1 o 2 equipos (ej. en detalle de equipo).</summary>
    [Parameter] public string? Equipo1Id { get; set; }
    [Parameter] public string? Equipo1Nombre { get; set; }
    [Parameter] public string? Equipo2Id { get; set; }
    [Parameter] public string? Equipo2Nombre { get; set; }

    /// <summary>Altura visible de la ventana con scroll vertical (por defecto ~6-7 filas).</summary>
    [Parameter] public string AlturaMaxima { get; set; } = "430px";

    [Parameter] public string? Torneo { get; set; }
    [Parameter] public int? Anio { get; set; }

    [CascadingParameter(Name = "AnioSeleccionado")] public int AnioCascada { get; set; }

    private ElementReference _scrollWrapperRef;
    private string _ultimaClaveContexto = "";

    private sealed class FilaClasificacion
    {
        public int Posicion { get; set; }
        public string EquipoId { get; set; } = "";
        public string NombreEquipo { get; set; } = "";
        public string? EscudoUrl { get; set; }
        public int PartidosJugados { get; set; }
        public int Ganados { get; set; }
        public int Empatados { get; set; }
        public int Perdidos { get; set; }
        public int GolesFavor { get; set; }
        public int GolesContra { get; set; }
        public int DiferenciaGoles { get; set; }
        public int Puntos { get; set; }
        public int Tendencia { get; set; }
        public List<char> UltimosResultados { get; set; } = [];
    }

    private List<FilaClasificacion> FilasTabla =>
        Tabla.Count == 0 ? [] : ConstruirFilas(Tabla, PartidosLiga);

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (Tabla.Count == 0) return;

        string id1 = Partido?.Local?.Id ?? Equipo1Id ?? "";
        string nom1 = Partido?.Local?.Nombre ?? Equipo1Nombre ?? "";
        string id2 = Partido?.Visitante?.Id ?? Equipo2Id ?? "";
        string nom2 = Partido?.Visitante?.Nombre ?? Equipo2Nombre ?? "";

        string claveActual = $"{Tabla.Count}|{Partido?.Id}|{id1}|{nom1}|{id2}|{nom2}";
        if (claveActual == _ultimaClaveContexto)
            return;

        _ultimaClaveContexto = claveActual;

        try
        {
            await JS.InvokeVoidAsync("eval", """
                ((el) => {
                    if (!el) return;
                    const primeraDestacada = el.querySelector('tbody tr.equipo-destacado');
                    if (!primeraDestacada) {
                        el.scrollTop = 0;
                        return;
                    }
                    const thead = el.querySelector('thead');
                    const zona = el.querySelector('.zona-divider-row');
                    const offsetSticky = (thead ? thead.offsetHeight : 48) + (zona ? zona.offsetHeight : 34);
                    el.scrollTop = Math.max(0, primeraDestacada.offsetTop - offsetSticky);
                })(document.querySelector('.tabla-scroll-wrapper'))
            """);
        }
        catch { }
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

    private bool EsEquipoResaltado(FilaClasificacion fila)
    {
        string? id1 = Partido?.Local?.Id ?? Equipo1Id;
        string? nom1 = Partido?.Local?.Nombre ?? Equipo1Nombre;

        string? id2 = Partido?.Visitante?.Id ?? Equipo2Id;
        string? nom2 = Partido?.Visitante?.Nombre ?? Equipo2Nombre;

        return CoincideEquipo(fila, id1, nom1) || CoincideEquipo(fila, id2, nom2);
    }

    private static bool CoincideEquipo(FilaClasificacion fila, string? id, string? nombre)
    {
        if (!string.IsNullOrWhiteSpace(id) &&
            string.Equals(fila.EquipoId, id, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(nombre) &&
            string.Equals(fila.NombreEquipo.Trim(), nombre.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    private static List<FilaClasificacion> ConstruirFilas(List<TablaPosicionDto> tablaApi, List<PartidoResumenDto> partidosLiga)
    {
        var filas = new List<FilaClasificacion>(tablaApi.Count);

        for (int i = 0; i < tablaApi.Count; i++)
        {
            var item = tablaApi[i];
            filas.Add(new FilaClasificacion
            {
                Posicion = item.Posicion > 0 ? item.Posicion : i + 1,
                EquipoId = item.Equipo.Id,
                NombreEquipo = item.Equipo.Nombre,
                EscudoUrl = item.Equipo.EscudoUrl,
                PartidosJugados = item.Pj,
                Ganados = item.Pg,
                Empatados = item.Pe,
                Perdidos = item.Pp,
                GolesFavor = item.Gf,
                GolesContra = item.Gc,
                DiferenciaGoles = item.Dg,
                Puntos = item.Pts
            });
        }

        var finalizados = partidosLiga
            .Where(p => string.Equals(p.Estado?.Trim(), "FINALIZADO", StringComparison.OrdinalIgnoreCase) &&
                        p.GolesLocal.HasValue && p.GolesVisitante.HasValue)
            .OrderBy(p => ExtraerNumeroJornada(p.Jornada))
            .ThenBy(p => p.FechaHora)
            .ToList();

        if (finalizados.Count > 0)
        {
            var porId = filas
                .Where(f => !string.IsNullOrWhiteSpace(f.EquipoId))
                .ToDictionary(f => f.EquipoId, f => f, StringComparer.OrdinalIgnoreCase);

            var porNombre = filas
                .Where(f => !string.IsNullOrWhiteSpace(f.NombreEquipo))
                .GroupBy(f => f.NombreEquipo.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            int ultimaJornada = finalizados.Select(p => ExtraerNumeroJornada(p.Jornada)).DefaultIfEmpty(0).Max();
            var puntosPrevios = filas.ToDictionary(f => f.NombreEquipo, _ => 0, StringComparer.OrdinalIgnoreCase);
            var dgPrevios = filas.ToDictionary(f => f.NombreEquipo, _ => 0, StringComparer.OrdinalIgnoreCase);

            foreach (var p in finalizados)
            {
                int gl = p.GolesLocal!.Value;
                int gv = p.GolesVisitante!.Value;
                int numJ = ExtraerNumeroJornada(p.Jornada);

                string? locId = p.Local?.Id;
                string? locNombre = p.Local?.Nombre;
                string? visId = p.Visitante?.Id;
                string? visNombre = p.Visitante?.Nombre;

                FilaClasificacion? loc = (!string.IsNullOrEmpty(locId) && porId.TryGetValue(locId, out var l1)) ? l1
                                       : (!string.IsNullOrEmpty(locNombre) && porNombre.TryGetValue(locNombre, out var l2)) ? l2 : null;
                FilaClasificacion? vis = (!string.IsNullOrEmpty(visId) && porId.TryGetValue(visId, out var v1)) ? v1
                                       : (!string.IsNullOrEmpty(visNombre) && porNombre.TryGetValue(visNombre, out var v2)) ? v2 : null;

                if (loc is not null && vis is not null)
                {
                    char rLoc = gl > gv ? 'V' : (gl == gv ? 'E' : 'D');
                    char rVis = gv > gl ? 'V' : (gv == gl ? 'E' : 'D');

                    AgregarARacha(loc.UltimosResultados, rLoc);
                    AgregarARacha(vis.UltimosResultados, rVis);

                    if (ultimaJornada > 1 && numJ < ultimaJornada)
                    {
                        puntosPrevios[loc.NombreEquipo] += (rLoc == 'V' ? 3 : (rLoc == 'E' ? 1 : 0));
                        puntosPrevios[vis.NombreEquipo] += (rVis == 'V' ? 3 : (rVis == 'E' ? 1 : 0));
                        dgPrevios[loc.NombreEquipo] += (gl - gv);
                        dgPrevios[vis.NombreEquipo] += (gv - gl);
                    }
                }
            }

            if (ultimaJornada > 1)
            {
                var ordenPrevio = filas
                    .OrderByDescending(f => puntosPrevios.GetValueOrDefault(f.NombreEquipo))
                    .ThenByDescending(f => dgPrevios.GetValueOrDefault(f.NombreEquipo))
                    .Select((f, idx) => new { f.NombreEquipo, PosPrevia = idx + 1 })
                    .ToDictionary(x => x.NombreEquipo, x => x.PosPrevia, StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < filas.Count; i++)
                {
                    if (ordenPrevio.TryGetValue(filas[i].NombreEquipo, out int posPrev))
                    {
                        filas[i].Tendencia = posPrev.CompareTo(i + 1);
                    }
                }
            }
        }

        return filas;
    }

    private static string ObtenerZonaEquipo(int pos) => pos switch
    {
        >= 1 and <= 8 => "DIRECTOS A OCTAVOS",
        >= 9 and <= 16 => "PLAYOFFS DE OCTAVOS (CABEZAS DE SERIE)",
        >= 17 and <= 24 => "PLAYOFFS DE OCTAVOS (NO CABEZAS DE SERIE)",
        >= 25 => "ELIMINADOS",
        _ => ""
    };

    private static void AgregarARacha(List<char> racha, char resultado)
    {
        racha.Add(resultado);
        if (racha.Count > 5) racha.RemoveAt(0);
    }

    private static int ExtraerNumeroJornada(string? jornada)
    {
        if (string.IsNullOrWhiteSpace(jornada)) return 0;
        var digitos = new string(jornada.Where(char.IsDigit).ToArray());
        return int.TryParse(digitos, out int n) ? n : 0;
    }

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