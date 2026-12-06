using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;

namespace CONMEBOL_Web.Components.Content.Home;

public partial class CarruselVideos
{
    [CascadingParameter] public TorneoConfig? Torneo { get; set; }
    [Parameter] public TorneoConfig? TorneoActual { get; set; }

    public record VideoDestacadoDto(string VideoId);

    private int _indiceActual;
    private string? _ultimoSlug;

    private TorneoConfig ConfigActual =>
        TorneoActual ?? Torneo ?? TorneoConfig.ObtenerPorSlug("libertadores");

    private IReadOnlyList<VideoDestacadoDto> VideosActuales =>
        ConfigActual.Slug.Equals("sudamericana", StringComparison.OrdinalIgnoreCase)
            ? VideosSudamericana
            : VideosLibertadores;

    private VideoDestacadoDto VideoActual =>
        VideosActuales[_indiceActual % VideosActuales.Count];

    // Reemplaza los IDs con los 5 videos de cada torneo
    private static readonly List<VideoDestacadoDto> VideosLibertadores =
    [
        new("TOfzXIhUH2I"),
        new("NO-36T-l0Bk"),
        new("YwibiN0dcSc"),
        new("iYSEGBMAb5k"),
        new("CpKxGquO_i0")
    ];

    private static readonly List<VideoDestacadoDto> VideosSudamericana =
    [
        new("4a5jEd0FGJo"),
        new("1azwV9RZ0gs"),
        new("45sF3Ifgb0o"),
        new("7HGpSxugC4I"),
        new("QsUGseTxLmc")
    ];

    protected override void OnParametersSet()
    {
        if (_ultimoSlug != ConfigActual.Slug)
        {
            _ultimoSlug = ConfigActual.Slug;
            _indiceActual = 0;
        }
    }

    private void Anterior() =>
        _indiceActual = (_indiceActual - 1 + VideosActuales.Count) % VideosActuales.Count;

    private void Siguiente() =>
        _indiceActual = (_indiceActual + 1) % VideosActuales.Count;

    private void Seleccionar(int index) =>
        _indiceActual = index;
}