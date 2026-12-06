using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;

namespace CONMEBOL_Web.Components.Pages.Admin;

public partial class Inscripcion
{
    [SupplyParameterFromQuery(Name = "anio")] public int? AnioQuery { get; set; }
    [SupplyParameterFromQuery(Name = "origen")] public string? OrigenQuery { get; set; }

    private int AnioActual => AnioQuery is > 0 ? AnioQuery.Value : DateTime.Now.Year;
    private string TorneoOrigen => string.IsNullOrWhiteSpace(OrigenQuery) ? "libertadores" : OrigenQuery.ToLowerInvariant();

    private List<EquipoDisponibleDto> _catalogo = [];
    private Dictionary<string, EquipoDisponibleDto> _catalogoMap = new(StringComparer.OrdinalIgnoreCase);
    private List<BloqueInscripcion> _bloques = [];

    private bool _cargando = true;
    private bool _enviando;
    private bool _yaInscritos;
    private string? _errorMensaje;
    private int _ultimoAnioCargado;

    private IEnumerable<SlotCupo> TodosLosSlots => _bloques.SelectMany(b => b.Slots);

    private int TotalFgLib => TodosLosSlots.Count(s => s.Torneo == "libertadores" && s.EsFaseLiga && !string.IsNullOrWhiteSpace(s.EquipoId));
    private int TotalFpLib => TodosLosSlots.Count(s => s.Torneo == "libertadores" && !s.EsFaseLiga && !string.IsNullOrWhiteSpace(s.EquipoId));
    private int TotalFgSud => TodosLosSlots.Count(s => s.Torneo == "sudamericana" && s.EsFaseLiga && !string.IsNullOrWhiteSpace(s.EquipoId));
    private int TotalFpSud => TodosLosSlots.Count(s => s.Torneo == "sudamericana" && !s.EsFaseLiga && !string.IsNullOrWhiteSpace(s.EquipoId));
    private int TotalAsignados => TodosLosSlots.Count(s => !string.IsNullOrWhiteSpace(s.EquipoId));

    private bool FormularioCompleto =>
        TotalFgLib == 31 && TotalFpLib == 10 &&
        TotalFgSud == 18 && TotalFpSud == 18;

    protected override async Task OnParametersSetAsync()
    {
        if (_ultimoAnioCargado == AnioActual && _bloques.Count > 0)
            return;

        _ultimoAnioCargado = AnioActual;
        _cargando = true;
        _errorMensaje = null;

        try
        {
            var estLibTask = Api.GetEstadoTemporadaAsync("libertadores", AnioActual);
            var estSudTask = Api.GetEstadoTemporadaAsync("sudamericana", AnioActual);
            var clubesTask = Api.GetEquiposDisponiblesAsync(AnioActual);

            await Task.WhenAll(estLibTask, estSudTask, clubesTask);

            var estLib = await estLibTask;
            var estSud = await estSudTask;

            _yaInscritos =
                (estLib is not null && !string.Equals(estLib.Estado, "SIN_EQUIPOS", StringComparison.OrdinalIgnoreCase)) &&
                (estSud is not null && !string.Equals(estSud.Estado, "SIN_EQUIPOS", StringComparison.OrdinalIgnoreCase));

            _catalogo = (await clubesTask)
                .OrderBy(c => c.RankingConmebol ?? 9999)
                .ThenBy(c => c.Nombre)
                .ToList();

            _catalogoMap = _catalogo.ToDictionary(c => c.Id, StringComparer.OrdinalIgnoreCase);

            ConstruirEstructuraCupos();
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
        if (!FormularioCompleto || _enviando) return;

        _enviando = true;
        _errorMensaje = null;

        try
        {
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

            var estLib = await Api.GetEstadoTemporadaAsync("libertadores", AnioActual);
            if (estLib is null || string.Equals(estLib.Estado, "SIN_EQUIPOS", StringComparison.OrdinalIgnoreCase))
            {
                await Api.InscribirEquiposAsync("libertadores", AnioActual, directosLib, previaLib);
            }

            var estSud = await Api.GetEstadoTemporadaAsync("sudamericana", AnioActual);
            if (estSud is null || string.Equals(estSud.Estado, "SIN_EQUIPOS", StringComparison.OrdinalIgnoreCase))
            {
                await Api.InscribirEquiposAsync("sudamericana", AnioActual, directosSud, previaSud);
            }

            Nav.NavigateTo($"/{TorneoOrigen}?anio={AnioActual}");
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