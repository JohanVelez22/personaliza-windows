using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Fondos;
using PersonalizaWindows.Core.Rainmeter;
using PersonalizaWindows.Core.Terminal;
using PersonalizaWindows.Core.Windows;

namespace PersonalizaWindows.Core.Plantillas;

/// <summary>
/// Combinación lista de fondo, widgets, terminal y ajustes de Windows pensada para un tipo de usuario.
/// Elegirla rellena todos los pasos; después se puede cambiar cualquier cosa.
/// </summary>
public sealed record Plantilla
{
    public required string Nombre { get; init; }
    public required string ParaQuien { get; init; }
    public required string Descripcion { get; init; }
    /// <summary>Colores del degradado de la tarjeta (#RRGGBB).</summary>
    public required string ColorDesde { get; init; }
    public required string ColorHasta { get; init; }
    /// <summary>Clave del fondo animado, o null si el fondo se baja a mano (p. ej. anime desde MoeWalls).</summary>
    public string? Fondo { get; init; }
    public required IReadOnlyList<string> Skins { get; init; }
    public required string TemaOhMyPosh { get; init; }
    public bool ModoOscuro { get; init; } = true;
    public bool BarraTransparente { get; init; } = true;
    /// <summary>Herramientas de Linux extra a las recomendadas (o null para dejar las recomendadas).</summary>
    public IReadOnlyList<string>? HerramientasLinux { get; init; }
    /// <summary>Sitio sugerido para el fondo cuando no hay uno en el catálogo.</summary>
    public string? SugerenciaFondo { get; init; }
}

public static class CatalogoPlantillas
{
    public static IReadOnlyList<Plantilla> Todas { get; } =
    [
        new()
        {
            Nombre = "Minimalista", ParaQuien = "Para quien quiere un escritorio limpio y sin distracciones",
            Descripcion = "Fondo de ondas suaves, reloj y fecha elegantes, terminal sobria.",
            ColorDesde = "#465064", ColorHasta = "#96A0B4",
            Fondo = "ondas", Skins = ["elementary"], TemaOhMyPosh = "paradox",
        },
        new()
        {
            Nombre = "Gamer / Neón", ParaQuien = "Para jugar y streamear con mucho color",
            Descripcion = "Synthwave animado, visualizador de música que reacciona al sonido y monitor del sistema.",
            ColorDesde = "#7800C8", ColorHasta = "#00C8FF",
            Fondo = "synthwave", Skins = ["monstercat", "sysdash"], TemaOhMyPosh = "powerlevel10k_rainbow",
        },
        new()
        {
            Nombre = "Programador", ParaQuien = "Para desarrollo: terminal potente y Linux a mano",
            Descripcion = "Lluvia digital, uso de CPU y RAM a la vista, Oh My Posh con git y herramientas de Linux.",
            ColorDesde = "#0A2A12", ColorHasta = "#00B464",
            Fondo = "matrix", Skins = ["sysdash"], TemaOhMyPosh = "atomic",
            HerramientasLinux = [.. CatalogoLinux.Recomendadas],
        },
        new()
        {
            Nombre = "Estilo macOS", ParaQuien = "Para quien viene de Mac o le gusta su estética",
            Descripcion = "Vidrio líquido, widgets al estilo Monterey y colores pastel.",
            ColorDesde = "#282840", ColorHasta = "#C8785A",
            Fondo = "vidrio-liquido", Skins = ["monterey"], TemaOhMyPosh = "catppuccin_mocha", ModoOscuro = false,
        },
        new()
        {
            Nombre = "Productivo", ParaQuien = "Para trabajo y oficina",
            Descripcion = "Clima, calendario y uso del sistema; modo claro y ventanas ordenadas.",
            ColorDesde = "#0A5046", ColorHasta = "#3CAA78",
            Fondo = "aurora", Skins = ["win10widgets"], TemaOhMyPosh = "jandedobbeleer", ModoOscuro = false, BarraTransparente = false,
        },
        new()
        {
            Nombre = "Estudiante", ParaQuien = "Para estudiar con calma y saber la hora de un vistazo",
            Descripcion = "La Tierra desde el espacio, relojes grandes y un escritorio ordenado.",
            ColorDesde = "#1E3A8A", ColorHasta = "#60A5FA",
            Fondo = "iss-tierra", Skins = ["modernclocks", "meenimal"], TemaOhMyPosh = "tokyonight_storm",
        },
        new()
        {
            Nombre = "Creativo / Lo-fi", ParaQuien = "Para diseño, música y ambiente relajado",
            Descripcion = "Colores pastel, visualizador de música circular y widgets con estilo.",
            ColorDesde = "#B4508C", ColorHasta = "#F0B478",
            Fondo = "vidrio-liquido", Skins = ["sonder", "fountain"], TemaOhMyPosh = "catppuccin_mocha",
        },
        new()
        {
            Nombre = "Anime", ParaQuien = "Para fans del anime",
            Descripcion = "Widgets suaves y un fondo anime animado que eliges en MoeWalls o DesktopHut.",
            ColorDesde = "#FF78AA", ColorHasta = "#78AAFF",
            Fondo = null, SugerenciaFondo = "MoeWalls", Skins = ["sonder"], TemaOhMyPosh = "catppuccin_mocha",
        },
        new()
        {
            Nombre = "Hacker / Cyberpunk", ParaQuien = "Para presumir el setup (r/unixporn)",
            Descripcion = "Galaxia, visualizador, terminal de alto contraste y las pantallas de hacker de película.",
            ColorDesde = "#0F0F23", ColorHasta = "#FF2A8A",
            Fondo = "galaxia", Skins = ["monstercat", "sysdash"], TemaOhMyPosh = "night-owl",
            HerramientasLinux = [.. CatalogoLinux.Todas.Select(h => h.Id)],
        },
    ];

    public static Plantilla Buscar(string nombre) =>
        Todas.FirstOrDefault(p => p.Nombre == nombre) ?? throw new ArgumentException($"No existe la plantilla '{nombre}'.", nameof(nombre));

    /// <summary>Copia la plantilla en las opciones de cada paso. Devuelve la clave del fondo elegido (o null).</summary>
    public static string? Aplicar(Plantilla p, OpcionesTerminal terminal, OpcionesWindows windows, ISet<string> skins,
        OpcionesAvanzadas avanzadas)
    {
        skins.Clear();
        foreach (var s in p.Skins) skins.Add(s);

        terminal.OhMyPosh = true;
        terminal.TemaOhMyPosh = p.TemaOhMyPosh;

        windows.ModoOscuro = p.ModoOscuro;
        windows.Transparencias = true;
        windows.BarraTransparente = p.BarraTransparente;

        if (p.HerramientasLinux is { } linux)
        {
            avanzadas.HerramientasLinux.Clear();
            foreach (var h in linux) avanzadas.HerramientasLinux.Add(h);
        }
        return p.Fondo;
    }
}
