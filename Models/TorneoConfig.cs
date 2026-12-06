namespace CONMEBOL_Web.Models;

public class TorneoConfig
{
    public string Slug { get; init; } = "libertadores";
    public string Nombre { get; init; } = "CONMEBOL Libertadores";
    public string LogoUrl { get; init; } = "";
    public string HeaderBgUrl { get; init; } = "";
    public string ColorPrimario { get; init; } = "";
    public string ColorSecundario { get; init; } = "";

    public string ColorTerciario { get; init; } = "";
    public string Titulo { get; init; } = "";
    public string Trofeo { get; init; } = "";
    public string ColorBg { get; init; } = "";

    public static TorneoConfig ObtenerPorSlug(string? slug) =>
        slug?.ToLower() == "sudamericana"
            ? new TorneoConfig
            {
                Slug = "sudamericana",
                Nombre = "CONMEBOL Sudamericana",
                LogoUrl = "sudamericana/logo.png",
                ColorPrimario = "#0327C5",
                ColorTerciario  = "#000D7F",
                ColorSecundario = "#FBC541",
                HeaderBgUrl = "sudamericana/header.png",
                Titulo = "sudamericana/logo_letras.png",
                Trofeo = "sudamericana/trofeo.png",
                ColorBg = "#071544"
            }
            : new TorneoConfig
            {
                Slug = "libertadores",
                Nombre = "CONMEBOL Libertadores",
                LogoUrl = "libertadores/logo.png",
                HeaderBgUrl = "libertadores/header.png",
                ColorPrimario = "#000000",
                ColorTerciario = "#1C1C1E",
                //ColorSecundario = "#DBA536",
                ColorSecundario = "#EDB75D",
                Titulo = "libertadores/logo_letras.png",
                Trofeo = "libertadores/trofeo.png",
                ColorBg = "000000"
            };
}