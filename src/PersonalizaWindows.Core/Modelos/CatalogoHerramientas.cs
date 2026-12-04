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
            "lively-community/lively",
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

    // ---- Terminal (paso 6) ----

    public static readonly Herramienta WindowsTerminal = new()
    {
        Clave = "terminal",
        Nombre = "Windows Terminal",
        Descripcion = "La terminal moderna de Microsoft: pestañas, transparencia y acrílico.",
        WingetId = "Microsoft.WindowsTerminal",
        SitioWeb = "https://aka.ms/terminal",
        Licencia = "MIT",
        RutasEjecutable = [@"%LOCALAPPDATA%\Microsoft\WindowsApps\wt.exe"],
    };

    public static readonly Herramienta PowerShell = new()
    {
        Clave = "pwsh",
        Nombre = "PowerShell 7",
        Descripcion = "La versión actual de PowerShell, más rápida y con autocompletado predictivo.",
        WingetId = "Microsoft.PowerShell",
        SitioWeb = "https://github.com/PowerShell/PowerShell",
        Licencia = "MIT",
        RutasEjecutable = [@"%ProgramFiles%\PowerShell\7\pwsh.exe"],
    };

    public static readonly Herramienta OhMyPosh = new()
    {
        Clave = "ohmyposh",
        Nombre = "Oh My Posh",
        Descripcion = "Prompt de colores con iconos, rama de git, hora y más.",
        WingetId = "JanDeDobbeleer.OhMyPosh",
        SitioWeb = "https://ohmyposh.dev/",
        Licencia = "MIT",
        RutasEjecutable = [@"%LOCALAPPDATA%\Programs\oh-my-posh\bin\oh-my-posh.exe"],
    };

    public static readonly Herramienta Fastfetch = new()
    {
        Clave = "fastfetch",
        Nombre = "fastfetch",
        Descripcion = "Muestra el logo de Windows en arte ASCII y los datos del equipo.",
        WingetId = "Fastfetch-cli.Fastfetch",
        SitioWeb = "https://github.com/fastfetch-cli/fastfetch",
        Licencia = "MIT",
        RutasEjecutable = [@"%LOCALAPPDATA%\Microsoft\WinGet\Links\fastfetch.exe"],
    };

    // ---- Windows (paso 7) ----

    public static readonly Herramienta TranslucentTB = new()
    {
        Clave = "translucenttb",
        Nombre = "TranslucentTB",
        Descripcion = "Barra de tareas transparente o con desenfoque.",
        WingetId = "CharlesMilette.TranslucentTB",
        SitioWeb = "https://github.com/TranslucentTB/TranslucentTB",
        Licencia = "GPL-3.0",
    };

    /// <summary>Las tres principales, en el orden en que aparecen en el asistente (pasos 3, 4 y 5).</summary>
    public static IReadOnlyList<Herramienta> Todas { get; } = [Lively, Rainmeter, Windhawk];

    /// <summary>Todas las que la app sabe instalar.</summary>
    public static IReadOnlyList<Herramienta> Catalogo { get; } =
        [Lively, Rainmeter, Windhawk, WindowsTerminal, PowerShell, OhMyPosh, Fastfetch, TranslucentTB];

    public static Herramienta Buscar(string clave) =>
        Catalogo.FirstOrDefault(h => string.Equals(h.Clave, clave, StringComparison.OrdinalIgnoreCase))
        ?? throw new ArgumentException($"No existe la herramienta '{clave}'.", nameof(clave));
}
