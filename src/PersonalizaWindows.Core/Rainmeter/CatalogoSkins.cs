using PersonalizaWindows.Core.Modelos;

namespace PersonalizaWindows.Core.Rainmeter;

/// <summary>Skin de Rainmeter del catálogo. La app la descarga de la página oficial del autor; no guarda copias.</summary>
public sealed record SkinRainmeter
{
    public required string Clave { get; init; }
    public required string Nombre { get; init; }
    public required string Autor { get; init; }
    public required string Descripcion { get; init; }
    public required string Licencia { get; init; }
    public required string Estilo { get; init; }
    public required string Pagina { get; init; }

    /// <summary>Captura publicada por el autor (se muestra desde su página, la app no guarda copia). Null si no hay.</summary>
    public Uri? VistaPrevia { get; init; }

    /// <summary>Si es null, la skin no tiene descarga directa: se abre la página y la app detecta el archivo descargado.</summary>
    public InstaladorOficial? Descarga { get; init; }

    public bool DescargaDirecta => Descarga is not null;
}

/// <summary>
/// Skins famosas. Licencias revisadas en GitHub (dic. 2026): solo Monstercat Visualizer y SysDash declaran MIT;
/// el resto no declara licencia, así que la app solo las descarga del autor para tu uso personal.
/// </summary>
public static class CatalogoSkins
{
    private static InstaladorOficial GitHub(string repo, string patron) => new(repo, patron, string.Empty);

    public static IReadOnlyList<SkinRainmeter> Todas { get; } =
    [
        new()
        {
            Clave = "monstercat", Nombre = "Monstercat Visualizer", Autor = "marcopixel",
            Descripcion = "Visualizador de música en barras que reacciona a lo que suena.",
            Licencia = "MIT", Estilo = "Gamer / Neón",
            Pagina = "https://github.com/marcopixel/Monstercat-Visualizer",
            VistaPrevia = new("https://i.imgur.com/cu1R235.png"),
            Descarga = GitHub("marcopixel/Monstercat-Visualizer", @"^Monstercat.*\.rmskin$"),
        },
        new()
        {
            Clave = "sonder", Nombre = "Sonder", Autor = "mpurses",
            Descripcion = "Suite completa: reloj, clima, música, sistema y accesos.",
            Licencia = "No declarada (uso personal)", Estilo = "Productivo",
            Pagina = "https://github.com/mpurses/Sonder",
            VistaPrevia = new("https://raw.githubusercontent.com/mpurses/Sonder/master/Plugins/Screenshots/Sonder-v21.11.png"),
            Descarga = GitHub("mpurses/Sonder", @"^Sonder.*\.rmskin$"),
        },
        new()
        {
            Clave = "monterey", Nombre = "Monterey", Autor = "creewick",
            Descripcion = "Widgets al estilo macOS: reloj, calendario, clima y batería.",
            Licencia = "No declarada (uso personal)", Estilo = "Estilo macOS",
            Pagina = "https://github.com/creewick/MontereyRainmeter",
            VistaPrevia = new("https://raw.githubusercontent.com/creewick/MontereyRainmeter/main/@Resources/Images/Banners/header.png"),
            Descarga = GitHub("creewick/MontereyRainmeter", @"^Monterey.*\.rmskin$"),
        },
        new()
        {
            Clave = "fountain", Nombre = "Fountain of Colors", Autor = "alatsombath",
            Descripcion = "Visualizador de audio con degradados de color.",
            Licencia = "No declarada (uso personal)", Estilo = "Gamer / Neón",
            Pagina = "https://github.com/alatsombath/Fountain-of-Colors",
            VistaPrevia = new("https://web.archive.org/web/2016id_/http://orig12.deviantart.net/f9d0/f/2015/114/2/9/fountain_of_colors__music_visualizer___rainmeter__by_alatsombath-d8kxplv.gif"),
            Descarga = GitHub("alatsombath/Fountain-of-Colors", @"^Fountain\.of\.Colors(?!.*Reset).*\.rmskin$"),
        },
        new()
        {
            Clave = "sysdash", Nombre = "SysDash", Autor = "marcopixel",
            Descripcion = "Panel con CPU, RAM, disco y red en tiempo real.",
            Licencia = "MIT", Estilo = "Productivo",
            Pagina = "https://github.com/marcopixel/SysDash",
            VistaPrevia = new("https://i.imgur.com/HiAhZpi.png"),
            Descarga = GitHub("marcopixel/SysDash", @"^SysDash.*\.rmskin$"),
        },
        new()
        {
            Clave = "win10widgets", Nombre = "Win10 Widgets", Autor = "tjmarkham",
            Descripcion = "Widgets con el diseño de Windows: reloj, sistema, batería.",
            Licencia = "No declarada (uso personal)", Estilo = "Productivo",
            Pagina = "https://github.com/tjmarkham/win10widgets",
            Descarga = GitHub("tjmarkham/win10widgets", @"^Win10\.Widgets.*\.rmskin$"),
        },
        new()
        {
            Clave = "elementary", Nombre = "Elementary", Autor = "flyinghyrax",
            Descripcion = "Reloj y fecha en tipografía fina, muy limpio.",
            Licencia = "No declarada (uso personal)", Estilo = "Minimalista",
            Pagina = "https://github.com/flyinghyrax/Elementary",
            VistaPrevia = new("https://raw.githubusercontent.com/flyinghyrax/Elementary/dev/dev/elementary_preview_2017-07-10.jpg"),
            Descarga = GitHub("flyinghyrax/Elementary", @"^Elementary.*\.rmskin$"),
        },
        new()
        {
            Clave = "meenimal", Nombre = "Meenimal", Autor = "stenakis",
            Descripcion = "Widgets minimalistas de texto: hora, clima y sistema.",
            Licencia = "No declarada (uso personal)", Estilo = "Minimalista",
            Pagina = "https://github.com/stenakis/Meenimal-for-Rainmeter",
            VistaPrevia = new("https://user-images.githubusercontent.com/73079704/144843045-093ccbb3-ab63-4f38-a7a1-96dda8e10d7b.png"),
            Descarga = GitHub("stenakis/Meenimal-for-Rainmeter", @"^Meenimal.*\.rmskin$"),
        },
        new()
        {
            Clave = "modernclocks", Nombre = "Modern Clocks", Autor = "nstechbytes",
            Descripcion = "Colección de relojes modernos.",
            Licencia = "No declarada (uso personal)", Estilo = "Minimalista",
            Pagina = "https://github.com/nstechbytes/ModernClocks",
            VistaPrevia = new("https://raw.githubusercontent.com/NSTechBytes/Projects-Templates/main/RainmeterSkins/ModernClocks/Screenshot%20(92).png"),
            Descarga = GitHub("nstechbytes/ModernClocks", @"^ModernClocks.*\.rmskin$"),
        },
        new()
        {
            Clave = "mond", Nombre = "Mond", Autor = "Ver su página",
            Descripcion = "El reloj minimalista más famoso de Rainmeter. Descárgalo y la app lo instala sola.",
            Licencia = "Ver su página", Estilo = "Minimalista",
            Pagina = "https://www.deviantart.com/search?q=mond%20rainmeter",
        },
        new()
        {
            Clave = "elegance2", Nombre = "Elegance 2", Autor = "Ver su página",
            Descripcion = "Reloj, clima y sistema con tipografía elegante. Descárgalo y la app lo instala sola.",
            Licencia = "Ver su página", Estilo = "Productivo",
            Pagina = "https://www.deviantart.com/search?q=elegance%202%20rainmeter",
        },
    ];

    public static SkinRainmeter Buscar(string clave) =>
        Todas.FirstOrDefault(s => s.Clave == clave) ?? throw new ArgumentException($"No existe la skin '{clave}'.", nameof(clave));
}
