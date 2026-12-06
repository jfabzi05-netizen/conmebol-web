using CONMEBOL_Web.Models;
using Microsoft.AspNetCore.Components;

namespace CONMEBOL_Web.Components.Layout;

public partial class BannerSponsor
{
    [CascadingParameter] public TorneoConfig? Torneo { get; set; }

    [Parameter] public string ImagenUrl { get; set; } = "/eafc_sponsor.png";
    [Parameter] public string? AltText { get; set; }

    private string TextoAlt =>
        !string.IsNullOrWhiteSpace(AltText)
            ? AltText
            : $"Patrocinadores oficiales {(Torneo?.Nombre ?? "CONMEBOL")}";
}