using System.Globalization;

namespace PersonalizaWindows.Core.Apariencia;

/// <summary>Color RGB con utilidades de contraste (WCAG 2.x).</summary>
public readonly record struct ColorRgb(byte R, byte G, byte B)
{
    public static ColorRgb Desde(string hex)
    {
        var h = hex.TrimStart('#');
        if (h.Length != 6 || !int.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v))
            throw new FormatException($"Color no válido: {hex}");
        return new((byte)(v >> 16), (byte)(v >> 8), (byte)v);
    }

    public string Hex => $"#{R:X2}{G:X2}{B:X2}";

    /// <summary>Luminancia relativa (0 negro, 1 blanco).</summary>
    public double Luminancia
    {
        get
        {
            static double Canal(byte c)
            {
                var s = c / 255d;
                return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Canal(R) + 0.7152 * Canal(G) + 0.0722 * Canal(B);
        }
    }

    public static double Contraste(ColorRgb a, ColorRgb b)
    {
        var (l1, l2) = (Math.Max(a.Luminancia, b.Luminancia), Math.Min(a.Luminancia, b.Luminancia));
        return (l1 + 0.05) / (l2 + 0.05);
    }

    /// <summary>Mezcla con otro color: 0 = este, 1 = el otro.</summary>
    public ColorRgb Mezclar(ColorRgb otro, double t) => new(
        (byte)Math.Round(R + (otro.R - R) * t), (byte)Math.Round(G + (otro.G - G) * t), (byte)Math.Round(B + (otro.B - B) * t));

    public ColorRgb Aclarar(double t) => Mezclar(Blanco, t);
    public ColorRgb Oscurecer(double t) => Mezclar(Negro, t);

    /// <summary>Aclara u oscurece lo justo para que el color se lea sobre <paramref name="fondo"/>.</summary>
    public ColorRgb ConContraste(ColorRgb fondo, double minimo)
    {
        var hacia = fondo.Luminancia < 0.5 ? Blanco : Negro;
        for (var t = 0d; t <= 1.0001; t += 0.02)
        {
            var c = Mezclar(hacia, t);
            if (Contraste(c, fondo) >= minimo) return c;
        }
        return hacia;
    }

    /// <summary>Texto blanco o negro, el que mejor se lea encima de este color.</summary>
    public ColorRgb TextoEncima => Contraste(Blanco, this) >= Contraste(Negro, this) ? Blanco : Negro;

    public static readonly ColorRgb Blanco = new(255, 255, 255);
    public static readonly ColorRgb Negro = new(0, 0, 0);
}

/// <summary>
/// Tema de la propia app: color de acento, degradado de fondo (se ve a través del vidrio Mica/acrílico)
/// y si es claro u oscuro.
/// </summary>
public sealed record TemaVisual
{
    public required string Clave { get; init; }
    public required string Nombre { get; init; }
    public required string Descripcion { get; init; }
    /// <summary>"Populares" o "Por tipo de usuario".</summary>
    public required string Grupo { get; init; }
    public required bool Oscuro { get; init; }
    public required string Acento { get; init; }
    /// <summary>De 2 a 3 colores, de arriba a la izquierda hacia abajo a la derecha.</summary>
    public required IReadOnlyList<string> Degradado { get; init; }
    /// <summary>Plantilla (tipo de usuario) a la que acompaña, si la hay.</summary>
    public string? Plantilla { get; init; }

    /// <summary>Fondo de referencia de las tarjetas en WinUI (Mica claro u oscuro), para calcular contrastes.</summary>
    public ColorRgb FondoBase => Oscuro ? ColorRgb.Desde("#202020") : ColorRgb.Desde("#F3F3F3");

    public ColorRgb ColorAcento => ColorRgb.Desde(Acento);

    /// <summary>
    /// Texto sobre los rellenos de acento: blanco como en Windows, salvo en acentos muy claros (verde fósforo, pastel), que llevan negro.
    /// </summary>
    public ColorRgb TextoRelleno => ColorAcento.Luminancia < 0.3 ? ColorRgb.Blanco : ColorRgb.Negro;

    /// <summary>Acento para rellenos (botones principales), oscurecido o aclarado lo justo para que su texto se lea (4.5:1).</summary>
    public ColorRgb Relleno
    {
        get
        {
            var c = ColorAcento;
            var texto = TextoRelleno;
            for (var i = 0; i < 40 && ColorRgb.Contraste(c, texto) < 4.5; i++)
                c = texto == ColorRgb.Blanco ? c.Oscurecer(0.04) : c.Aclarar(0.04);
            return c;
        }
    }

    /// <summary>Acento para texto y enlaces sobre el fondo del tema (4.5:1).</summary>
    public ColorRgb TextoAcento => ColorAcento.ConContraste(FondoBase, 4.5);

    public IReadOnlyList<ColorRgb> ColoresDegradado => Degradado.Select(ColorRgb.Desde).ToList();
}

public static class CatalogoTemas
{
    public const string Populares = "Populares";
    public const string PorUsuario = "Por tipo de usuario";
    /// <summary>Usa el color de acento de Windows y el modo claro/oscuro del sistema, sin degradado.</summary>
    public const string ClaveSistema = "sistema";
    public const string ClavePorDefecto = "wolfcore";

    public static IReadOnlyList<TemaVisual> Todos { get; } =
    [
        // --- Populares (paletas conocidas de editores y terminales; todas con licencia MIT o libre) ---
        new() { Clave = ClavePorDefecto, Nombre = "WolfCore", Grupo = Populares, Oscuro = true,
            Descripcion = "El de la casa: acero oscuro y azul hielo.", Acento = "#4FC3F7", Degradado = ["#0B1320", "#13263F", "#1B3A5B"] },
        new() { Clave = "catppuccin", Nombre = "Catppuccin Mocha", Grupo = Populares, Oscuro = true,
            Descripcion = "Pastel suave sobre fondo oscuro. El favorito de los ricers.", Acento = "#CBA6F7", Degradado = ["#1E1E2E", "#302D41", "#45375A"] },
        new() { Clave = "tokyo-night", Nombre = "Tokyo Night", Grupo = Populares, Oscuro = true,
            Descripcion = "Las luces de Tokio de noche: azul y violeta.", Acento = "#7AA2F7", Degradado = ["#1A1B26", "#24283B", "#3B2E5A"] },
        new() { Clave = "dracula", Nombre = "Dracula", Grupo = Populares, Oscuro = true,
            Descripcion = "Clásico oscuro con rosa y morado.", Acento = "#BD93F9", Degradado = ["#21222C", "#282A36", "#44263F"] },
        new() { Clave = "nord", Nombre = "Nord", Grupo = Populares, Oscuro = true,
            Descripcion = "Ártico, frío y tranquilo.", Acento = "#88C0D0", Degradado = ["#2E3440", "#3B4252", "#434C5E"] },
        new() { Clave = "gruvbox", Nombre = "Gruvbox", Grupo = Populares, Oscuro = true,
            Descripcion = "Retro cálido: ocres y naranjas.", Acento = "#FE8019", Degradado = ["#1D2021", "#282828", "#3C3836"] },
        new() { Clave = "rose-pine", Nombre = "Rosé Pine", Grupo = Populares, Oscuro = true,
            Descripcion = "Rosa empolvado y pino; elegante.", Acento = "#EBBCBA", Degradado = ["#191724", "#26233A", "#3A2A40"] },
        new() { Clave = "one-dark", Nombre = "One Dark", Grupo = Populares, Oscuro = true,
            Descripcion = "El de Atom y VS Code: equilibrado.", Acento = "#61AFEF", Degradado = ["#1E2127", "#282C34", "#2F3A4A"] },
        new() { Clave = "solarized", Nombre = "Solarized Claro", Grupo = Populares, Oscuro = false,
            Descripcion = "Claro y descansado para la vista.", Acento = "#268BD2", Degradado = ["#FDF6E3", "#EEE8D5", "#E3EDF3"] },
        new() { Clave = "github-claro", Nombre = "GitHub Claro", Grupo = Populares, Oscuro = false,
            Descripcion = "Limpio y neutro, como GitHub.", Acento = "#0969DA", Degradado = ["#FFFFFF", "#F6F8FA", "#EAF2FC"] },

        // --- Degradados pensados para cada tipo de usuario (van con las plantillas) ---
        new() { Clave = "gamer", Nombre = "Neón gamer", Grupo = PorUsuario, Oscuro = true, Plantilla = "Gamer / Neón",
            Descripcion = "Magenta y cian eléctricos.", Acento = "#FF2BD6", Degradado = ["#12002B", "#3A0066", "#00334D"] },
        new() { Clave = "programador", Nombre = "Código nocturno", Grupo = PorUsuario, Oscuro = true, Plantilla = "Programador",
            Descripcion = "Azul profundo que no cansa en sesiones largas.", Acento = "#82AAFF", Degradado = ["#0F111A", "#1A1C2C", "#20304A"] },
        new() { Clave = "hacker", Nombre = "Terminal verde", Grupo = PorUsuario, Oscuro = true, Plantilla = "Hacker / Cyberpunk",
            Descripcion = "Negro y verde fósforo.", Acento = "#39FF14", Degradado = ["#000000", "#03140A", "#0A2A12"] },
        new() { Clave = "estudiante", Nombre = "Enfoque", Grupo = PorUsuario, Oscuro = false, Plantilla = "Estudiante",
            Descripcion = "Turquesa y azul claro para concentrarse.", Acento = "#0F7B8A", Degradado = ["#E0F7FA", "#E8F0FE", "#F1F8E9"] },
        new() { Clave = "productivo", Nombre = "Oficina clara", Grupo = PorUsuario, Oscuro = false, Plantilla = "Productivo",
            Descripcion = "Azul corporativo sobre blanco.", Acento = "#0F6CBD", Degradado = ["#F5F9FF", "#E6EFFA", "#EEF4F8"] },
        new() { Clave = "minimalista", Nombre = "Grafito", Grupo = PorUsuario, Oscuro = true, Plantilla = "Minimalista",
            Descripcion = "Grises y un toque de blanco. Nada sobra.", Acento = "#E0E0E0", Degradado = ["#151515", "#1F1F1F", "#2A2A2A"] },
        new() { Clave = "macos", Nombre = "Aqua", Grupo = PorUsuario, Oscuro = false, Plantilla = "Estilo macOS",
            Descripcion = "Vidrio claro con azul y lila, estilo Sonoma.", Acento = "#007AFF", Degradado = ["#E3F0FF", "#EDE7FF", "#FFE9F3"] },
        new() { Clave = "creativo", Nombre = "Atardecer lo-fi", Grupo = PorUsuario, Oscuro = true, Plantilla = "Creativo / Lo-fi",
            Descripcion = "Naranja, rosa y violeta de atardecer.", Acento = "#FF9E64", Degradado = ["#2B1030", "#5A1E4A", "#7A3B2E"] },
        new() { Clave = "anime", Nombre = "Sakura", Grupo = PorUsuario, Oscuro = false, Plantilla = "Anime",
            Descripcion = "Rosa cerezo y lila.", Acento = "#D6336C", Degradado = ["#FFE4EE", "#F3E5FF", "#E4F1FF"] },
    ];

    public static TemaVisual? Buscar(string? clave) =>
        Todos.FirstOrDefault(t => string.Equals(t.Clave, clave, StringComparison.OrdinalIgnoreCase));

    /// <summary>Tema que acompaña a una plantilla (o null si no hay uno pensado para ella).</summary>
    public static TemaVisual? ParaPlantilla(string? plantilla) =>
        Todos.FirstOrDefault(t => string.Equals(t.Plantilla, plantilla, StringComparison.OrdinalIgnoreCase));
}
