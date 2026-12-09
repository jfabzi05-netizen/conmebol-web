using CONMEBOL_Web.Models;
using CONMEBOL_Web.Services;
using Microsoft.AspNetCore.Components;

namespace CONMEBOL_Web.Components.Pages;

public partial class Historia
{
    [Parameter] public string TorneoSlug { get; set; } = "libertadores";
    [Parameter] public string? Edicion { get; set; }
    [CascadingParameter] public TorneoConfig TorneoActual { get; set; } = TorneoConfig.ObtenerPorSlug("libertadores");

    [Inject] private TorneoApiService Api { get; set; } = default!;
    [Inject] private NavigationManager Nav { get; set; } = default!;

    private List<HistorialEdicionDto> _ediciones = [];
    private string? _edicionSeleccionada;
    private VistaTorneoCompletaDto? _detalleEdicion;
    private string _tabActivo = "PARTIDOS";

    private bool _cargandoHistorial = true;
    private bool _cargandoDetalle = false;
    private bool _creandoTemporada = false;
    private string? _errorMensaje;

    private string? _ultimoSlugCargado;

    private HistorialEdicionDto? EdicionActualInfo
        => _ediciones.FirstOrDefault(e => string.Equals(e.Edicion, _edicionSeleccionada, StringComparison.OrdinalIgnoreCase));

    protected override async Task OnParametersSetAsync()
    {
        var slugActual = TorneoActual.Slug;

        // 1. Si cambiamos de torneo (ej. Libertadores -> Sudamericana), cargamos su lista histórica
        if (!string.Equals(_ultimoSlugCargado, slugActual, StringComparison.OrdinalIgnoreCase))
        {
            _ultimoSlugCargado = slugActual;
            _edicionSeleccionada = null;
            _detalleEdicion = null;
            await CargarHistorialAsync(Edicion);
            return;
        }

        // 2. Si solo cambió el parámetro {Edicion} en la URL (ej. navegación atrás/adelante o NavigateTo)
        if (!string.IsNullOrWhiteSpace(Edicion) &&
            !string.Equals(Edicion, _edicionSeleccionada, StringComparison.OrdinalIgnoreCase))
        {
            await SeleccionarEdicionAsync(Edicion, actualizarUrl: false);
        }
    }

    private async Task CargarHistorialAsync(string? edicionInicial = null)
    {
        _cargandoHistorial = true;
        _errorMensaje = null;

        try
        {
            _ediciones = await Api.GetHistorialTorneoAsync(TorneoActual.Slug);

            if (_ediciones.Count > 0)
            {
                // Si venía una edición en la URL y existe en el historial, la usamos; si no, la más reciente
                var encontrada = !string.IsNullOrWhiteSpace(edicionInicial)
                    ? _ediciones.FirstOrDefault(e => string.Equals(e.Edicion, edicionInicial, StringComparison.OrdinalIgnoreCase))
                    : null;

                string objetivo = encontrada?.Edicion ?? _ediciones[0].Edicion;
                await SeleccionarEdicionAsync(objetivo, actualizarUrl: true);
            }
        }
        catch (Exception ex)
        {
            _errorMensaje = $"No se pudo cargar el historial: {ex.Message}";
        }
        finally
        {
            _cargandoHistorial = false;
        }
    }

    private Task SeleccionarEdicionAsync(string edicion)
        => SeleccionarEdicionAsync(edicion, actualizarUrl: true);

    private async Task SeleccionarEdicionAsync(string edicion, bool actualizarUrl)
    {
        _edicionSeleccionada = edicion;
        _tabActivo = "PARTIDOS";
        _cargandoDetalle = true;
        _errorMensaje = null;

        if (actualizarUrl)
        {
            var rutaDestino = $"/{TorneoActual.Slug}/historia/{Uri.EscapeDataString(edicion)}";
            var rutaActual = "/" + Nav.ToBaseRelativePath(Nav.Uri).Split('?', '#')[0].Trim('/');

            if (!string.Equals(rutaActual, rutaDestino, StringComparison.OrdinalIgnoreCase))
            {
                Nav.NavigateTo(rutaDestino, replace: false);
            }
        }

        try
        {
            _detalleEdicion = await Api.GetVistaCompletaAsync(TorneoActual.Slug, edicion);
        }
        catch (Exception ex)
        {
            _errorMensaje = $"Error al cargar la edición {edicion}: {ex.Message}";
        }
        finally
        {
            _cargandoDetalle = false;
        }
    }

    private void CambiarTab(string nuevoTab)
    {
        _tabActivo = nuevoTab;
    }

    private async Task CrearNuevaEdicionAsync()
    {
        if (_creandoTemporada) return;
        _creandoTemporada = true;
        _errorMensaje = null;

        try
        {
            await Api.CrearNuevaTemporadaAsync();
            await CargarHistorialAsync();
        }
        catch (Exception ex)
        {
            _errorMensaje = $"No se pudo crear la nueva edición: {ex.Message}";
        }
        finally
        {
            _creandoTemporada = false;
        }
    }

    private void IrAInscripcion()
    {
        Nav.NavigateTo($"/inscripcion");
    }
}