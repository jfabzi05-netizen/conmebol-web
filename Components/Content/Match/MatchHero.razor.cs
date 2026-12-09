using System.Globalization;
using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace CONMEBOL_Web.Components.Content.Match;

public partial class MatchHero
{
    [Inject] private NavigationManager Nav { get; set; } = default!;

    [Parameter] public bool MostrarTabPosiciones { get; set; }
    [Parameter] public string? TextoTabOtroPartido { get; set; }
    [Parameter] public string TabActivo { get; set; } = "posiciones";
    [Parameter] public EventCallback<string> TabActivoChanged { get; set; }

    [Parameter] public PartidoResumenDto? Partido { get; set; }
    [Parameter] public bool Guardando { get; set; }
    [Parameter] public EventCallback<ResultadoRequest> OnGuardarResultado { get; set; }
    [Parameter] public EventCallback<ActualizarPartidoRequest> OnActualizarPartido { get; set; }

    [Parameter] public string TorneoNormalizado { get; set; } = "libertadores";
    [Parameter] public string? EdicionHistoria { get; set; }

    private string ObtenerUrlEquipo(string equipoId) =>
        !string.IsNullOrWhiteSpace(EdicionHistoria)
            ? $"/{TorneoNormalizado}/historia/{Uri.EscapeDataString(EdicionHistoria)}/equipo/{equipoId}"
            : $"/{TorneoNormalizado}/equipo/{equipoId}";
    private string NombreLocal => Partido?.Local?.Nombre ?? "Por definir";
    private string NombreVisitante => Partido?.Visitante?.Nombre ?? "Por definir";

    private bool EsSudamericana =>
        string.Equals(TorneoNormalizado?.Trim(), "sudamericana", StringComparison.OrdinalIgnoreCase);

    private bool _editando;
    private bool _editandoEstadio;
    private bool _enfocarEstadio;
    private long? _ultimoPartidoId;

    private int _golesLocal;
    private int _golesVisitante;
    private int? _penalesLocal;
    private int? _penalesVisitante;

    private string _estadioEdit = "";
    private string? _ultimoValorFechaLeido;
    private ElementReference _inputEstadioRef;

    private string ValorDatetimeLocal =>
        (Partido?.FechaHora ?? DateTime.Now).ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);

    private bool EsGanadorLocal =>
        Partido is not null && Partido.Estado != "PROGRAMADO" &&
        (Partido.GolesLocal > Partido.GolesVisitante ||
         (Partido.GolesLocal == Partido.GolesVisitante && Partido.PenalesLocal > Partido.PenalesVisitante));

    private bool EsGanadorVisitante =>
        Partido is not null && Partido.Estado != "PROGRAMADO" &&
        (Partido.GolesVisitante > Partido.GolesLocal ||
         (Partido.GolesLocal == Partido.GolesVisitante && Partido.PenalesVisitante > Partido.PenalesLocal));

    private bool PermitePenales =>
        Partido is not null &&
        !string.Equals(Partido.Fase, "FASE_LIGA", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(Partido.Fase, "LIGA", StringComparison.OrdinalIgnoreCase) &&
        (Partido.Jornada?.ToUpperInvariant() is "VUELTA" or "PARTIDO_UNICO");

    protected override void OnParametersSet()
    {
        if (Partido is not null && _ultimoPartidoId != Partido.Id)
        {
            _ultimoPartidoId = Partido.Id;
            _editando = false;
            _editandoEstadio = false;
            _ultimoValorFechaLeido = null;
            SincronizarCampos();
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_enfocarEstadio)
        {
            _enfocarEstadio = false;
            try
            {
                await _inputEstadioRef.FocusAsync();
            }
            catch { }
        }
    }

    private void SincronizarCampos()
    {
        if (Partido is null) return;
        _golesLocal = Partido.GolesLocal ?? 0;
        _golesVisitante = Partido.GolesVisitante ?? 0;
        _penalesLocal = Partido.PenalesLocal;
        _penalesVisitante = Partido.PenalesVisitante;
        _estadioEdit = Partido.Estadio ?? "";
    }

    private async Task SeleccionarTabAsync(string tab)
    {
        if (TabActivo == tab) return;
        TabActivo = tab;
        await TabActivoChanged.InvokeAsync(tab);
    }

    // --- EDICIÓN MARCADOR ---
    private void IniciarEdicion()
    {
        if (Partido is null) return;
        SincronizarCampos();
        _editandoEstadio = false;
        _editando = true;
    }

    private void CancelarEdicion()
    {
        SincronizarCampos();
        _editando = false;
    }

    private async Task ConfirmarGuardadoAsync()
    {
        if (Partido is null || Guardando) return;

        var request = new ResultadoRequest(
            GolesLocal: _golesLocal,
            GolesVisitante: _golesVisitante,
            PenalesLocal: PermitePenales ? _penalesLocal : null,
            PenalesVisitante: PermitePenales ? _penalesVisitante : null
        );

        await OnGuardarResultado.InvokeAsync(request);
        _editando = false;
    }

    // --- EDICIÓN DIRECTA DE FECHA Y HORA ---
    private async Task GuardarFechaDirectaAsync(ChangeEventArgs e)
    {
        _ultimoValorFechaLeido = e.Value?.ToString();
        await PersistirFechaDesdeTextoAsync(_ultimoValorFechaLeido);
    }

    private async Task GuardarFechaAlSalirAsync()
    {
        if (!string.IsNullOrWhiteSpace(_ultimoValorFechaLeido))
        {
            await PersistirFechaDesdeTextoAsync(_ultimoValorFechaLeido);
            _ultimoValorFechaLeido = null;
        }
    }

    private async Task PersistirFechaDesdeTextoAsync(string? texto)
    {
        if (Partido is null || Guardando || string.IsNullOrWhiteSpace(texto)) return;

        if (DateTime.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var nuevaFecha))
        {
            var fechaLimpia = new DateTime(nuevaFecha.Year, nuevaFecha.Month, nuevaFecha.Day, nuevaFecha.Hour, nuevaFecha.Minute, 0);
            if (Partido.FechaHora != fechaLimpia)
            {
                await OnActualizarPartido.InvokeAsync(new ActualizarPartidoRequest(fechaLimpia, Partido.Estadio));
            }
        }
    }

    // --- EDICIÓN DIRECTA SOBRE EL TEXTO DEL ESTADIO ---
    private Task ActivarEdicionEstadioAsync()
    {
        if (Partido is null || Guardando) return Task.CompletedTask;
        _estadioEdit = Partido.Estadio ?? "";
        _editando = false;
        _editandoEstadio = true;
        _enfocarEstadio = true;
        return Task.CompletedTask;
    }

    private async Task ManejarTeclaActivarEstadioAsync(KeyboardEventArgs e)
    {
        if (e.Key is "Enter" or " ")
            await ActivarEdicionEstadioAsync();
    }

    private async Task GuardarEstadioDirectoAsync()
    {
        if (!_editandoEstadio || Partido is null) return;
        _editandoEstadio = false;

        string? nuevoEstadio = string.IsNullOrWhiteSpace(_estadioEdit) ? null : _estadioEdit.Trim();
        string? estadioActual = string.IsNullOrWhiteSpace(Partido.Estadio) ? null : Partido.Estadio.Trim();

        if (!string.Equals(nuevoEstadio, estadioActual, StringComparison.Ordinal))
        {
            await OnActualizarPartido.InvokeAsync(new ActualizarPartidoRequest(Partido.FechaHora, nuevoEstadio));
        }
    }

    private async Task ManejarTeclaEstadioAsync(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
        {
            await GuardarEstadioDirectoAsync();
        }
        else if (e.Key == "Escape")
        {
            _estadioEdit = Partido?.Estadio ?? "";
            _editandoEstadio = false;
        }
    }

    private static string ObtenerEscudo(string? escudoUrl, string? id)
        => !string.IsNullOrWhiteSpace(escudoUrl)
            ? escudoUrl
            : $"/equipos/{(id ?? "default").ToLowerInvariant()}.png";

    private static string FormatearHora(DateTime? fecha)
        => fecha.HasValue ? fecha.Value.ToString("HH:mm") : "--:--";

    private static string FormatearFechaCorta(DateTime? fecha)
    {
        if (!fecha.HasValue) return "Fecha por confirmar";
        var cultura = new CultureInfo("es-ES");
        return fecha.Value.ToString("d MMM", cultura).Replace(".", "");
    }

    private static string FormatearJornada(string? jornada) => jornada?.ToUpperInvariant() switch
    {
        "IDA" => "Ida",
        "VUELTA" => "Vuelta",
        "PARTIDO_UNICO" => "Partido único",
        _ when jornada is not null && jornada.StartsWith("JORNADA_", StringComparison.OrdinalIgnoreCase)
            => $"Jornada {jornada["JORNADA_".Length..]}",
        _ => string.IsNullOrWhiteSpace(jornada) ? "" : jornada.Replace('_', ' ')
    };

    private static string FormatearInstancia(string? fase, string? jornada)
    {
        var nombreFase = fase?.ToUpperInvariant() switch
        {
            "FASE_PREVIA" or "PREVIA" => "Fase previa",
            "FASE_LIGA" or "LIGA" => "Fase liga",
            "PLAYOFF" or "PLAYOFFS" => "Playoffs",
            "OCTAVOS" or "OCTAVOS_FINAL" => "Octavos de final",
            "CUARTOS" or "CUARTOS_FINAL" => "Cuartos de final",
            "SEMIFINAL" or "SEMIFINALES" => "Semifinales",
            "FINAL" => "Final",
            _ => string.IsNullOrWhiteSpace(fase) ? "Torneo" : fase.Replace('_', ' ')
        };

        var nombreJornada = FormatearJornada(jornada);
        return string.IsNullOrWhiteSpace(nombreJornada) ? nombreFase : $"{nombreFase} • {nombreJornada}";
    }

    private async Task VolverAsync()
    {
        try
        {
            var tieneHistorial = await JS.InvokeAsync<bool>("eval", "window.history.length > 1");
            if (tieneHistorial)
            {
                await JS.InvokeVoidAsync("history.back");
                return;
            }
        }
        catch { }

        if (!string.IsNullOrWhiteSpace(EdicionHistoria))
        {
            Nav.NavigateTo($"/{TorneoNormalizado}/historia/{Uri.EscapeDataString(EdicionHistoria)}");
            return;
        }

        Nav.NavigateTo($"/{TorneoNormalizado}/partidos");
        Nav.NavigateTo($"/{TorneoNormalizado}/partidos");
    }
}