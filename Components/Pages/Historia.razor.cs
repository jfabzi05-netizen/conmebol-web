using CONMEBOL_Web.Models;
using CONMEBOL_Web.Services;
using Microsoft.AspNetCore.Components;

namespace CONMEBOL_Web.Components.Pages;

public partial class Historia
{
    [Parameter] public string TorneoSlug { get; set; } = "libertadores";
    [CascadingParameter] public TorneoConfig TorneoActual { get; set; } = TorneoConfig.ObtenerPorSlug("libertadores");

    [Inject] private TorneoApiService Api { get; set; } = default!;

    private List<HistorialEdicionDto> _ediciones = [];
    private string? _edicionSeleccionada;
    private VistaTorneoCompletaDto? _detalleEdicion;
    private string _tabActivo = "PARTIDOS";

    private bool _cargandoHistorial = true;
    private bool _cargandoDetalle = false;
    private bool _creandoTemporada = false;
    private string? _errorMensaje;

    private HistorialEdicionDto? EdicionActualInfo
        => _ediciones.FirstOrDefault(e => string.Equals(e.Edicion, _edicionSeleccionada, StringComparison.OrdinalIgnoreCase));

    protected override async Task OnParametersSetAsync()
    {
        await CargarHistorialAsync();
    }

    private async Task CargarHistorialAsync(string? edicionForzar = null)
    {
        _cargandoHistorial = true;
        _errorMensaje = null;

        try
        {
            _ediciones = await Api.GetHistorialTorneoAsync(TorneoActual.Slug);

            // Auto-selecciona la edición más reciente al entrar.
            // Si prefieres que HistoriaHero no se muestre hasta que el usuario haga clic, elimina este bloque if:
            if (_ediciones.Count > 0)
            {
                string objetivo = !string.IsNullOrWhiteSpace(edicionForzar)
                    ? edicionForzar
                    : _ediciones[0].Edicion;

                await SeleccionarEdicionAsync(objetivo);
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

    private async Task SeleccionarEdicionAsync(string edicion)
    {
        _edicionSeleccionada = edicion;
        _tabActivo = "PARTIDOS";
        _cargandoDetalle = true;
        _errorMensaje = null;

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
            string nuevaEdicion = await Api.CrearNuevaTemporadaAsync();
            await CargarHistorialAsync(nuevaEdicion);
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
}