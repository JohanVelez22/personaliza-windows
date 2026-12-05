namespace PersonalizaWindows.Core.Modelos;

/// <summary>Sitio para descargar a mano. La app solo lo abre; nunca descarga de él por su cuenta.</summary>
public sealed record SitioRecomendado(string Nombre, string ParaQue, string Url);

public static class SitiosRecomendados
{
    public static IReadOnlyList<SitioRecomendado> Fondos { get; } =
    [
        new("DesktopHut", "Fondos animados en 4K", "https://www.desktophut.com/"),
        new("MotionBGs", "Fondos animados", "https://motionbgs.com/"),
        new("MoeWalls", "Fondos animados, mucho anime", "https://moewalls.com/"),
        new("Wallhaven", "Imágenes en 4K y ultrawide", "https://wallhaven.cc/"),
    ];

    public static IReadOnlyList<SitioRecomendado> Widgets { get; } =
    [
        new("VisualSkins", "Skins de Rainmeter", "https://visualskins.com/"),
        new("DeviantArt", "Skins de Rainmeter", "https://www.deviantart.com/rainmeter"),
    ];

    public static IReadOnlyList<SitioRecomendado> Barra { get; } =
    [
        new("Mods de Windhawk", "Catálogo oficial de mods", "https://windhawk.net/mods"),
    ];
}
