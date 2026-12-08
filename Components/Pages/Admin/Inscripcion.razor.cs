using System.Text.RegularExpressions;
using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;

namespace CONMEBOL_Web.Components.Pages.Admin;

public partial class Inscripcion
{
    [Parameter] public string? Torneo { get; set; }
    [CascadingParameter(Name = "EdicionActiva")] public string? EdicionCascada { get; set; }

    private string TorneoOrigen => string.IsNullOrWhiteSpace(Torneo) ? "libertadores" : Torneo.Trim().ToLowerInvariant();

    private int _anioInput = DateTime.Now.Year;
    private string _romanoInput = "I";

    private string RomanoNormalizado => (_romanoInput ?? string.Empty).Trim().ToUpperInvariant();
    private string EdicionFormateada => $"{_anioInput}-{(string.IsNullOrEmpty(RomanoNormalizado) ? "?" : RomanoNormalizado)}";

    private static readonly Regex RegexRomano = new(
        @"^(?=[MDCLXVI])M{0,3}(CM|CD|D?C{0,3})(XC|XL|L?X{0,3})(IX|IV|V?I{0,3})$",
        RegexOptions.Compiled);

    private HashSet<string> _edicionesExistentes = new(StringComparer.OrdinalIgnoreCase);

    private bool EdicionFormatoValido =>
        _anioInput is >= 2000 and <= 2100 &&
        !string.IsNullOrEmpty(RomanoNormalizado) &&
        RegexRomano.IsMatch(RomanoNormalizado);

    private bool EdicionYaExiste =>
        EdicionFormatoValido && _edicionesExistentes.Contains(EdicionFormateada);

    private bool EdicionValida => EdicionFormatoValido && !EdicionYaExiste;

    private List<EquipoDisponibleDto> _catalogo = [];
    private Dictionary<string, EquipoDisponibleDto> _catalogoMap = new(StringComparer.OrdinalIgnoreCase);
    private List<BloqueInscripcion> _bloques = [];

    private bool _cargando = true;
    private bool _enviando;
    private string? _errorMensaje;
    private bool _catalogoCargado;

    private IEnumerable<SlotCupo> TodosLosSlots => _bloques.SelectMany(b => b.Slots);

    private int TotalFgLib => TodosLosSlots.Count(s => s.Torneo == "libertadores" && s.EsFaseLiga && !string.IsNullOrWhiteSpace(s.EquipoId));
    private int TotalFpLib => TodosLosSlots.Count(s => s.Torneo == "libertadores" && !s.EsFaseLiga && !string.IsNullOrWhiteSpace(s.EquipoId));
    private int TotalFgSud => TodosLosSlots.Count(s => s.Torneo == "sudamericana" && s.EsFaseLiga && !string.IsNullOrWhiteSpace(s.EquipoId));
    private int TotalFpSud => TodosLosSlots.Count(s => s.Torneo == "sudamericana" && !s.EsFaseLiga && !string.IsNullOrWhiteSpace(s.EquipoId));
    private int TotalAsignados => TodosLosSlots.Count(s => !string.IsNullOrWhiteSpace(s.EquipoId));

    private bool FormularioCompleto =>
        TotalFgLib == 31 && TotalFpLib == 10 &&
        TotalFgSud == 18 && TotalFpSud == 18;

    private bool PuedeCrearEInscribir => EdicionValida && FormularioCompleto && !_enviando;

    protected override async Task OnInitializedAsync()
    {
        SugerirSiguienteEdicion(EdicionCascada);
        await CargarDatosInicialesAsync();
    }

    private void SugerirSiguienteEdicion(string? edicionActiva)
    {
        if (string.IsNullOrWhiteSpace(edicionActiva)) return;

        var partes = edicionActiva.Split('-', StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length == 2 && int.TryParse(partes[0], out int anio))
        {
            _anioInput = anio;
            _romanoInput = IncrementarRomano(partes[1].Trim().ToUpperInvariant());
        }
    }

    private static string IncrementarRomano(string actual) => actual switch
    {
        "I" => "II",
        "II" => "III",
        "III" => "IV",
        "IV" => "V",
        "V" => "VI",
        _ => "I"
    };

    private async Task CargarDatosInicialesAsync()
    {
        if (_catalogoCargado) return;

        _cargando = true;
        _errorMensaje = null;

        try
        {
            var tempLibTask = Api.GetTemporadasDisponiblesAsync("libertadores");
            var tempSudTask = Api.GetTemporadasDisponiblesAsync("sudamericana");
            var clubesTask = Api.GetEquiposDisponiblesAsync(EdicionCascada ?? "2026-I");

            await Task.WhenAll(tempLibTask, tempSudTask, clubesTask);

            _edicionesExistentes = new HashSet<string>(
                (await tempLibTask).Concat(await tempSudTask),
                StringComparer.OrdinalIgnoreCase);

            while (_edicionesExistentes.Contains(EdicionFormateada))
            {
                string siguiente = IncrementarRomano(RomanoNormalizado);
                if (siguiente == "I") _anioInput++;
                _romanoInput = siguiente;
            }

            _catalogo = (await clubesTask)
                .OrderBy(c => c.RankingConmebol ?? 9999)
                .ThenBy(c => c.Nombre)
                .ToList();

            _catalogoMap = _catalogo.ToDictionary(c => c.Id, StringComparer.OrdinalIgnoreCase);

            ConstruirEstructuraCupos();
            _catalogoCargado = true;
        }
        catch (Exception ex)
        {
            _errorMensaje = ex.Message;
        }
        finally
        {
            _cargando = false;
        }
    }

    private void ConstruirEstructuraCupos()
    {
        _bloques =
        [
            new("Campeones Vigentes", [
                new("libertadores", true, "CAMPEON_LIBERTADORES", "FG LIB", "Campeón Vigente Libertadores (FG)", "fg-lib", null),
                new("libertadores", true, "CAMPEON_SUDAMERICANA", "FG LIB", "Campeón Vigente Sudamericana (FG)", "fg-lib", null)
            ]),
            CrearBloqueConmebolMayor("Argentina", "ARG"),
            CrearBloqueConmebolMayor("Brasil", "BRA"),
            new("Estados Unidos", [
                new("libertadores", true, "NINGUNA", "FG LIB", "Fase de Grupos Libertadores", "fg-lib", ["USA"]),
                new("libertadores", true, "NINGUNA", "FG LIB", "Fase de Grupos Libertadores", "fg-lib", ["USA"])
            ]),
            new("México", [
                new("libertadores", true, "NINGUNA", "FG LIB", "Fase de Grupos Libertadores", "fg-lib", ["MEX"]),
                new("libertadores", true, "NINGUNA", "FG LIB", "Fase de Grupos Libertadores", "fg-lib", ["MEX"])
            ]),
            new("Leagues Cup", [
                new("libertadores", true, "NINGUNA", "FG LIB", "Campeón Leagues Cup (MEX / USA)", "fg-lib", ["MEX", "USA"])
            ]),
            CrearBloqueConmebolEstandar("Bolivia", "BOL"),
            CrearBloqueConmebolEstandar("Chile", "CHI"),
            CrearBloqueConmebolEstandar("Colombia", "COL"),
            CrearBloqueConmebolEstandar("Ecuador", "ECU"),
            CrearBloqueConmebolEstandar("Paraguay", "PAR"),
            CrearBloqueConmebolEstandar("Perú", "PER"),
            CrearBloqueConmebolEstandar("Uruguay", "URU"),
            CrearBloqueConmebolEstandar("Venezuela", "VEN")
        ];
    }

    private static BloqueInscripcion CrearBloqueConmebolMayor(string nombrePais, string codigoPais)
    {
        string[] pais = [codigoPais];
        return new(nombrePais, [
            new("libertadores", true,  "NINGUNA", "FG LIB", "Fase de Grupos Libertadores", "fg-lib", pais),
            new("libertadores", true,  "NINGUNA", "FG LIB", "Fase de Grupos Libertadores", "fg-lib", pais),
            new("libertadores", true,  "NINGUNA", "FG LIB", "Fase de Grupos Libertadores", "fg-lib", pais),
            new("libertadores", true,  "NINGUNA", "FG LIB", "Fase de Grupos Libertadores", "fg-lib", pais),
            new("libertadores", false, "NINGUNA", "FP LIB", "Fase Previa Libertadores",    "fp-lib", pais),
            new("sudamericana", true,  "NINGUNA", "FG SUD", "Fase de Grupos Sudamericana", "fg-sud", pais),
            new("sudamericana", true,  "NINGUNA", "FG SUD", "Fase de Grupos Sudamericana", "fg-sud", pais),
            new("sudamericana", true,  "NINGUNA", "FG SUD", "Fase de Grupos Sudamericana", "fg-sud", pais),
            new("sudamericana", true,  "NINGUNA", "FG SUD", "Fase de Grupos Sudamericana", "fg-sud", pais),
            new("sudamericana", true,  "NINGUNA", "FG SUD", "Fase de Grupos Sudamericana", "fg-sud", pais),
            new("sudamericana", false, "NINGUNA", "FP SUD", "Fase Previa Sudamericana",    "fp-sud", pais)
        ]);
    }

    private static BloqueInscripcion CrearBloqueConmebolEstandar(string nombrePais, string codigoPais)
    {
        string[] pais = [codigoPais];
        return new(nombrePais, [
            new("libertadores", true,  "NINGUNA", "FG LIB", "Fase de Grupos Libertadores", "fg-lib", pais),
            new("libertadores", true,  "NINGUNA", "FG LIB", "Fase de Grupos Libertadores", "fg-lib", pais),
            new("libertadores", false, "NINGUNA", "FP LIB", "Fase Previa Libertadores",    "fp-lib", pais),
            new("sudamericana", true,  "NINGUNA", "FG SUD", "Fase de Grupos Sudamericana", "fg-sud", pais),
            new("sudamericana", false, "NINGUNA", "FP SUD", "Fase Previa Sudamericana",    "fp-sud", pais),
            new("sudamericana", false, "NINGUNA", "FP SUD", "Fase Previa Sudamericana",    "fp-sud", pais)
        ]);
    }

    private IEnumerable<EquipoDisponibleDto> ObtenerOpcionesParaSlot(SlotCupo slot)
    {
        var usadosEnOtrosSlots = TodosLosSlots
            .Where(s => s != slot && !string.IsNullOrWhiteSpace(s.EquipoId))
            .Select(s => s.EquipoId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return _catalogo.Where(eq =>
            !usadosEnOtrosSlots.Contains(eq.Id) &&
            (slot.PaisesPermitidos is null || slot.PaisesPermitidos.Contains(eq.Pais, StringComparer.OrdinalIgnoreCase)));
    }

    private EquipoDisponibleDto? ObtenerClubPorId(string? id) =>
        !string.IsNullOrWhiteSpace(id) && _catalogoMap.TryGetValue(id, out var club) ? club : null;

    private static string ObtenerEscudo(string? escudoUrl, string id) =>
        !string.IsNullOrWhiteSpace(escudoUrl) ? escudoUrl : $"/equipos/{id.ToLowerInvariant()}.png";

    private void OnSeleccionarEquipo(SlotCupo slot, string? nuevoId)
    {
        slot.EquipoId = nuevoId ?? string.Empty;
        _errorMensaje = null;
    }

    private void LimpiarTodo()
    {
        foreach (var slot in TodosLosSlots)
        {
            slot.EquipoId = string.Empty;
        }
        _errorMensaje = null;
    }

    private async Task ConfirmarInscripcionAmbosAsync()
    {
        if (!PuedeCrearEInscribir) return;

        _enviando = true;
        _errorMensaje = null;

        string edicionDestino = EdicionFormateada;

        try
        {
            // 1. Verificar contra las temporadas disponibles que la edición no exista todavía
            var tempLib = await Api.GetTemporadasDisponiblesAsync("libertadores");
            var tempSud = await Api.GetTemporadasDisponiblesAsync("sudamericana");

            if (tempLib.Contains(edicionDestino, StringComparer.OrdinalIgnoreCase) ||
                tempSud.Contains(edicionDestino, StringComparer.OrdinalIgnoreCase))
            {
                _edicionesExistentes.Add(edicionDestino);
                _errorMensaje = $"La edición {edicionDestino} ya existe registrada en el sistema. Elige otro año o edición.";
                return;
            }

            // 2. Crear la nueva edición/temporada en el backend
            string edicionCreada = await Api.CrearNuevaTemporadaAsync(edicion: edicionDestino);

            // 3. Armar listas de cupos
            var directosLib = TodosLosSlots
                .Where(s => s.Torneo == "libertadores" && s.EsFaseLiga)
                .Select(s => new EquipoInscritoRequest(s.EquipoId, s.EtiquetaCampeon))
                .ToList();

            var previaLib = TodosLosSlots
                .Where(s => s.Torneo == "libertadores" && !s.EsFaseLiga)
                .Select(s => new EquipoInscritoRequest(s.EquipoId, "NINGUNA"))
                .ToList();

            var directosSud = TodosLosSlots
                .Where(s => s.Torneo == "sudamericana" && s.EsFaseLiga)
                .Select(s => new EquipoInscritoRequest(s.EquipoId, "NINGUNA"))
                .ToList();

            var previaSud = TodosLosSlots
                .Where(s => s.Torneo == "sudamericana" && !s.EsFaseLiga)
                .Select(s => new EquipoInscritoRequest(s.EquipoId, "NINGUNA"))
                .ToList();

            // 4. Inscribir los equipos en ambos torneos para la edición recién creada
            await Api.InscribirEquiposAsync("libertadores", edicionCreada, directosLib, previaLib);
            await Api.InscribirEquiposAsync("sudamericana", edicionCreada, directosSud, previaSud);

            // 5. Navegar limpio al inicio (la nueva edición queda activa)
            Nav.NavigateTo($"/{TorneoOrigen}", forceLoad: true);
        }
        catch (Exception ex)
        {
            _errorMensaje = ex.Message;
        }
        finally
        {
            _enviando = false;
        }
    }

    private sealed record BloqueInscripcion(string Titulo, List<SlotCupo> Slots);

    private sealed class SlotCupo(
        string torneo,
        bool esFaseLiga,
        string etiquetaCampeon,
        string etiquetaCorta,
        string descripcionCupo,
        string claseColor,
        string[]? paisesPermitidos)
    {
        public string Torneo { get; } = torneo;
        public bool EsFaseLiga { get; } = esFaseLiga;
        public string EtiquetaCampeon { get; } = etiquetaCampeon;
        public string EtiquetaCorta { get; } = etiquetaCorta;
        public string DescripcionCupo { get; } = descripcionCupo;
        public string ClaseColor { get; } = claseColor;
        public string[]? PaisesPermitidos { get; } = paisesPermitidos;
        public string EquipoId { get; set; } = string.Empty;
    }
}