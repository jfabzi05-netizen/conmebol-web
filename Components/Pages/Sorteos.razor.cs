using CONMEBOL_Web.Models;
using CONMEBOL_Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CONMEBOL_Web.Components.Pages
{
    public partial class Sorteos
    {
        [Parameter] public string Torneo { get; set; } = "libertadores";
        [CascadingParameter(Name = "EdicionActiva")] public string? EdicionCascada { get; set; }

        private string EdicionActual => EdicionCascada ?? "";
        private string TorneoNormalizado => string.IsNullOrWhiteSpace(Torneo) ? "libertadores" : Torneo.ToLowerInvariant();
        private string NombreTorneo => TorneoNormalizado == "sudamericana" ? "CONMEBOL Sudamericana" : "CONMEBOL Libertadores";

        private TabSorteo _tabActiva = TabSorteo.Bolilleros;

        private static readonly List<RondaSorteoOpcion> Rondas =
        [
            new("FASE_PREVIA", "Fase Previa"),
            new("FASE_LIGA", "Fase de Liga"),
            new("FASE_FINAL", "Fase Final")
        ];

        private string _rondaSeleccionada = "FASE_PREVIA";
        private VistaSorteosDto? _vista;
        private List<PartidoResumenDto> _partidosLiga = [];
        private bool _ligaCargadaParaTemporada = false;

        private bool _cargando = true;
        private bool _cargandoResultadosLiga = false;
        private bool _enCursoCarga = false;
        private bool _ejecutandoSorteo = false;
        private bool _rondaInicializada = false;
        private string? _errorAccion;

        private string? _ultimoTorneoCargado;
        private string? _ultimaEdicionCargada;

        private string EstadoActualNormalizado => _vista?.Estado?.Trim().ToUpperInvariant() ?? "";

        private IEnumerable<RondaSorteoOpcion> RondasDisponibles => Rondas.Where(r => EsRondaDisponible(r.Codigo));

        private bool EsRondaDisponible(string codigo)
        {
            if (string.IsNullOrEmpty(EstadoActualNormalizado)) return codigo == "FASE_PREVIA";

            return codigo switch
            {
                "FASE_PREVIA" => true,
                "FASE_LIGA" => EstadoActualNormalizado is "LISTO_SORTEO_LIGA"
                                                       or "EN_JUEGO_LIGA"
                                                       or "LISTO_SORTEO_PLAYOFF"
                                                       or "EN_JUEGO_ELIMINATORIA"
                                                       or "FINALIZADA",
                "FASE_FINAL" => EstadoActualNormalizado is "LISTO_SORTEO_PLAYOFF"
                                                        or "EN_JUEGO_ELIMINATORIA"
                                                        or "FINALIZADA",
                _ => false
            };
        }

        private bool PuedeMostrarBotonAccion => !string.IsNullOrEmpty(EstadoActualNormalizado) && (
            EstadoActualNormalizado == "SIN_EQUIPOS" ||
            (_rondaSeleccionada == "FASE_PREVIA" && EstadoActualNormalizado != "SIN_EQUIPOS") ||
            (_rondaSeleccionada == "FASE_LIGA" && EsRondaDisponible("FASE_LIGA")) ||
            (_rondaSeleccionada == "FASE_FINAL" && EsRondaDisponible("FASE_FINAL"))
        );

        protected override async Task OnParametersSetAsync()
        {
            if (string.IsNullOrWhiteSpace(EdicionActual))
            {
                _cargando = true;
                return;
            }

            if (_enCursoCarga) return;
            if (_ultimoTorneoCargado == TorneoNormalizado && _ultimaEdicionCargada == EdicionActual) return;

            _rondaInicializada = false;
            _ligaCargadaParaTemporada = false;
            _partidosLiga = [];
            await CargarDatosAsync();
        }

        private async Task CargarDatosAsync()
        {
            _enCursoCarga = true;
            _cargando = true;
            _errorAccion = null;

            string torneoObjetivo = TorneoNormalizado;
            string edicionObjetivo = EdicionActual;

            try
            {
                var vista = await Api.GetVistaSorteosAsync(torneoObjetivo, edicionObjetivo);
                if (vista is not null)
                {
                    AplicarVista(vista);
                }
                _ultimoTorneoCargado = torneoObjetivo;
                _ultimaEdicionCargada = edicionObjetivo;
            }
            finally
            {
                _cargando = false;
                _enCursoCarga = false;
            }

            if (_tabActiva == TabSorteo.Resultados && _rondaSeleccionada == "FASE_LIGA")
            {
                await AsegurarPartidosLigaAsync();
            }
        }

        private void AplicarVista(VistaSorteosDto vista)
        {
            _vista = vista;

            if ((!_rondaInicializada || !EsRondaDisponible(_rondaSeleccionada)) && !string.IsNullOrEmpty(EstadoActualNormalizado))
            {
                _rondaSeleccionada = EstadoActualNormalizado switch
                {
                    "LISTO_SORTEO_LIGA" or "EN_JUEGO_LIGA" => "FASE_LIGA",
                    "LISTO_SORTEO_PLAYOFF" or "EN_JUEGO_ELIMINATORIA" or "FINALIZADA" => "FASE_FINAL",
                    _ => "FASE_PREVIA"
                };
                _rondaInicializada = true;
            }
        }

        private async Task OnRondaChanged(string codigo)
        {
            if (!EsRondaDisponible(codigo)) return;
            _rondaSeleccionada = codigo;

            if (_tabActiva == TabSorteo.Resultados && _rondaSeleccionada == "FASE_LIGA")
            {
                await AsegurarPartidosLigaAsync();
            }
        }

        private async Task OnTabChanged(TabSorteo tab)
        {
            _tabActiva = tab;

            if (_tabActiva == TabSorteo.Resultados && _rondaSeleccionada == "FASE_LIGA")
            {
                await AsegurarPartidosLigaAsync();
            }
        }

        private async Task AsegurarPartidosLigaAsync(bool forzar = false)
        {
            if (_ligaCargadaParaTemporada && !forzar) return;
            if (EstadoActualNormalizado is not ("EN_JUEGO_LIGA" or "LISTO_SORTEO_PLAYOFF" or "EN_JUEGO_ELIMINATORIA" or "FINALIZADA"))
            {
                _partidosLiga = [];
                return;
            }

            _cargandoResultadosLiga = true;
            try
            {
                var vistaLiga = await Api.GetVistaFaseLigaAsync(TorneoNormalizado, EdicionActual);
                _partidosLiga = vistaLiga?.Jornadas.SelectMany(j => j.Partidos).ToList() ?? [];
                _ligaCargadaParaTemporada = true;
            }
            finally
            {
                _cargandoResultadosLiga = false;
            }
        }

        private Task EjecutarSorteoPreviaAsync() => EjecutarAccionSorteoAsync(
            () => Api.SortearFasePreviaAsync(TorneoNormalizado, EdicionActual),
            "FASE_PREVIA",
            requiereConfirmacion: EstadoActualNormalizado != "LISTO_SORTEO_PREVIA",
            mensajeConfirmacion: "¿Deseas volver a sortear la Fase Previa? Se reiniciarán todos los partidos, llaves y resultados del torneo.");

        private Task EjecutarSorteoLigaAsync() => EjecutarAccionSorteoAsync(
            () => Api.SortearFaseLigaAsync(TorneoNormalizado, EdicionActual),
            "FASE_LIGA",
            requiereConfirmacion: EstadoActualNormalizado != "LISTO_SORTEO_LIGA",
            mensajeConfirmacion: "¿Deseas volver a sortear la Fase de Liga? Se borrarán los partidos y resultados de Fase de Liga y fases posteriores.");

        private Task EjecutarSorteoEliminatoriaAsync() => EjecutarAccionSorteoAsync(
            () => Api.SortearFaseEliminatoriaAsync(TorneoNormalizado, EdicionActual),
            "FASE_FINAL",
            requiereConfirmacion: EstadoActualNormalizado != "LISTO_SORTEO_PLAYOFF",
            mensajeConfirmacion: "¿Deseas volver a sortear la Fase Final? Se borrarán los cruces y resultados desde Playoffs hasta la Final.");

        private async Task EjecutarAccionSorteoAsync(
            Func<Task<VistaSorteosDto?>> accion,
            string rondaDestino,
            bool requiereConfirmacion,
            string mensajeConfirmacion)
        {
            if (_ejecutandoSorteo) return;

            if (requiereConfirmacion)
            {
                bool confirmado = await JS.InvokeAsync<bool>("confirm", mensajeConfirmacion);
                if (!confirmado) return;
            }

            _ejecutandoSorteo = true;
            _errorAccion = null;

            try
            {
                var vistaActualizada = await accion();
                if (vistaActualizada is not null)
                {
                    AplicarVista(vistaActualizada);
                }

                _rondaSeleccionada = rondaDestino;
                _tabActiva = TabSorteo.Resultados;
                _ligaCargadaParaTemporada = false;

                if (rondaDestino == "FASE_LIGA")
                {
                    await AsegurarPartidosLigaAsync(forzar: true);
                }
            }
            catch (Exception ex)
            {
                _errorAccion = $"Error al ejecutar el sorteo: {ex.Message}";
            }
            finally
            {
                _ejecutandoSorteo = false;
            }
        }
    }
}