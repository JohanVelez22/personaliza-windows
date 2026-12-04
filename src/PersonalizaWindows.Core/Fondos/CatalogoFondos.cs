namespace PersonalizaWindows.Core.Fondos;

public enum TipoFondo
{
    /// <summary>Animación HTML/WebGL incluida en la app (hecha para Personaliza Windows, MIT). Se adapta a cualquier resolución.</summary>
    Generativo,
    /// <summary>Video que se descarga de su fuente oficial al elegirlo.</summary>
    Video,
}

/// <summary>Fondo animado del catálogo, con lo necesario para previsualizarlo antes de aplicarlo.</summary>
public sealed record FondoAnimado
{
    public required string Clave { get; init; }
    public required string Nombre { get; init; }
    public required string Descripcion { get; init; }
    public required TipoFondo Tipo { get; init; }
    /// <summary>"4K", "Se adapta a tu pantalla"…</summary>
    public required string Calidad { get; init; }
    public required string Autor { get; init; }
    public required string Licencia { get; init; }
    public required string Pagina { get; init; }
    /// <summary>Estilos con los que combina (los mismos nombres que las plantillas).</summary>
    public required IReadOnlyList<string> Estilos { get; init; }

    /// <summary>Generativo: carpeta dentro de Assets\Fondos con su index.html.</summary>
    public string? Carpeta { get; init; }

    /// <summary>Video: archivo final (el de mejor calidad).</summary>
    public Uri? UrlVideo { get; init; }
    /// <summary>Video: versión ligera para la vista previa (se reproduce sin descargar el 4K).</summary>
    public Uri? UrlVistaPrevia { get; init; }
    /// <summary>Imagen fija para la tarjeta de la galería.</summary>
    public Uri? UrlPortada { get; init; }
    public int TamanoMb { get; init; }

    public string ArchivoVideo => UrlVideo is null ? string.Empty : Path.GetFileName(UrlVideo.AbsolutePath);
}

/// <summary>
/// Fondos animados con permiso claro para descargarse desde una app:
/// animaciones propias (MIT) y videos de la NASA (obras del gobierno de EE. UU., dominio público; se cita a la NASA).
/// Para anime u otros estilos están los sitios de descarga manual (DesktopHut, MoeWalls…), que la app abre y luego detecta.
/// </summary>
public static class CatalogoFondos
{
    private const string Propio = "Personaliza Windows";
    private const string Mit = "MIT";
    private const string Nasa = "Dominio público (NASA)";

    private static FondoAnimado Generativo(string clave, string nombre, string descripcion, params string[] estilos) => new()
    {
        Clave = clave, Nombre = nombre, Descripcion = descripcion, Tipo = TipoFondo.Generativo,
        Calidad = "Se adapta a tu pantalla (incluso 4K)", Autor = Propio, Licencia = Mit,
        Pagina = "https://github.com/JohanVelez22/personaliza-windows", Estilos = estilos, Carpeta = clave,
    };

    public static IReadOnlyList<FondoAnimado> Todos { get; } =
    [
        Generativo("vidrio-liquido", "Vidrio líquido", "Burbujas de color que flotan tras un cristal esmerilado, al estilo Liquid Glass.",
            "Minimalista", "Estilo macOS", "Creativo"),
        Generativo("aurora", "Aurora boreal", "Cortinas de luz verde y violeta sobre un cielo estrellado.",
            "Minimalista", "Productivo", "Estudiante"),
        Generativo("synthwave", "Synthwave", "Sol retro, montañas y cuadrícula de neón en movimiento.",
            "Gamer / Neón", "Creativo"),
        Generativo("galaxia", "Galaxia", "Viaje lento entre estrellas y nebulosas de colores.",
            "Gamer / Neón", "Programador", "Estudiante"),
        Generativo("ondas", "Ondas", "Capas de color que ondulan como el fondo de Windows 11.",
            "Minimalista", "Productivo", "Estilo macOS"),
        Generativo("matrix", "Lluvia digital", "La lluvia de caracteres verde de las películas de hackers.",
            "Programador", "Gamer / Neón"),
        new()
        {
            Clave = "tierra-noche", Nombre = "La Tierra de noche", Tipo = TipoFondo.Video, Calidad = "4K (4096×2304)",
            Descripcion = "El planeta gira despacio mostrando las luces de las ciudades, visto por el satélite Suomi NPP.",
            Autor = "NASA Scientific Visualization Studio", Licencia = Nasa, Pagina = "https://svs.gsfc.nasa.gov/30082/",
            Estilos = ["Minimalista", "Programador", "Productivo"],
            UrlVideo = new("https://svs.gsfc.nasa.gov/vis/a030000/a030000/a030082/viirs_dnb_night_lights_rotating_earth_2304p.mp4"),
            UrlVistaPrevia = new("https://svs.gsfc.nasa.gov/vis/a030000/a030000/a030082/viirs_dnb_night_lights_rotating_earth_360p.mp4"),
            UrlPortada = new("https://svs.gsfc.nasa.gov/vis/a030000/a030000/a030082/viirs_dnb_night_lights_rotating_earth_print.jpg"),
            TamanoMb = 21,
        },
        new()
        {
            Clave = "iss-tierra", Nombre = "La Tierra desde la Estación Espacial", Tipo = TipoFondo.Video, Calidad = "4K (3840×2160)",
            Descripcion = "Nubes, océanos y amaneceres grabados por la tripulación de la ISS.",
            Autor = "NASA (ISS)", Licencia = Nasa, Pagina = "https://svs.gsfc.nasa.gov/30771/",
            Estilos = ["Minimalista", "Estudiante", "Productivo"],
            UrlVideo = new("https://svs.gsfc.nasa.gov/vis/a030000/a030700/a030771/ISS_Crew_Earth_Observations_2160p.mp4"),
            UrlVistaPrevia = new("https://svs.gsfc.nasa.gov/vis/a030000/a030700/a030771/ISS_Crew_Earth_Observations_720p.mp4"),
            UrlPortada = new("https://svs.gsfc.nasa.gov/vis/a030000/a030700/a030771/earth_obs_00720_print.jpg"),
            TamanoMb = 81,
        },
    ];

    public static FondoAnimado Buscar(string clave) =>
        Todos.FirstOrDefault(f => f.Clave == clave) ?? throw new ArgumentException($"No existe el fondo '{clave}'.", nameof(clave));

    /// <summary>Solo se descargan videos de estas fuentes (con permiso explícito para hacerlo).</summary>
    public static IReadOnlyList<string> HostsPermitidos { get; } = ["svs.gsfc.nasa.gov", "images-assets.nasa.gov"];
}
