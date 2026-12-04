namespace PersonalizaWindows.Core.Modelos;

/// <summary>
/// Herramientas que instala el asistente. IDs de winget verificados en el documento de diseño v1.
/// Los argumentos silenciosos del respaldo deben confirmarse en Windows real (ver README).
/// </summary>
public static class CatalogoHerramientas
{
    public static readonly Herramienta Lively = new()
    {
        Clave = "lively",
        Nombre = "Lively Wallpaper",
        Descripcion = "Fondos de pantalla animados: videos, páginas web y fondos interactivos.",
        WingetId = "rocksdanister.LivelyWallpaper",
        SitioWeb = "https://www.rocksdanister.com/lively/",
        Licencia = "GPL-3.0",
        Respaldo = new InstaladorOficial(
            "rocksdanister/lively",
            @"^lively_setup.*full.*\.exe$",
            "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART"),
        RutasEjecutable =
        [
            @"%LOCALAPPDATA%\Programs\Lively Wallpaper\Lively.exe",
            @"%ProgramFiles%\Lively Wallpaper\Lively.exe",
        ],
    };

    public static readonly Herramienta Rainmeter = new()
    {
        Clave = "rainmeter",
        Nombre = "Rainmeter",
        Descripcion = "Widgets de escritorio: relojes, clima, uso del sistema y visualizadores de música.",
        WingetId = "Rainmeter.Rainmeter",
        SitioWeb = "https://www.rainmeter.net/",
        Licencia = "GPL-2.0",
        Respaldo = new InstaladorOficial(
            "rainmeter/rainmeter",
            @"^Rainmeter-.*\.exe$",
            "/S /AUTOSTARTUP=1"),
        RutasEjecutable = [@"%ProgramFiles%\Rainmeter\Rainmeter.exe"],
    };

    public static readonly Herramienta Windhawk = new()
    {
        Clave = "windhawk",
        Nombre = "Windhawk",
        Descripcion = "Mods para la barra de tareas, el menú Inicio y las ventanas.",
        WingetId = "RamenSoftware.Windhawk",
        SitioWeb = "https://windhawk.net/",
        Licencia = "GPL-3.0",
        Respaldo = new InstaladorOficial(
            "ramensoftware/windhawk",
            @"^windhawk.*setup.*\.exe$",
            "/S /STANDARD"),
        RutasEjecutable = [@"%ProgramFiles%\Windhawk\windhawk.exe"],
    };

    /// <summary>En el orden en que aparecen en el asistente (pasos 3, 4 y 5).</summary>
    public static IReadOnlyList<Herramienta> Todas { get; } = [Lively, Rainmeter, Windhawk];

    public static Herramienta Buscar(string clave) =>
        Todas.FirstOrDefault(h => string.Equals(h.Clave, clave, StringComparison.OrdinalIgnoreCase))
        ?? throw new ArgumentException($"No existe la herramienta '{clave}'.", nameof(clave));
}
