namespace PersonalizaWindows.Core.Fuentes;

public enum TipoFuente { Terminal, Texto }

/// <summary>
/// Una fuente libre que la app instala para el usuario (sin permisos de administrador).
/// Las Nerd Fonts se descargan del release oficial: primero el .tar.xz (pocos MB) y, si Windows no lo sabe abrir,
/// el .zip; de ellas solo se instalan los archivos que empiezan por <see cref="Prefijo"/>.
/// </summary>
public sealed record FuenteLibre(
    string Id,
    string Nombre,
    string Familia,
    TipoFuente Tipo,
    string Descripcion,
    string Autor,
    string Licencia,
    IReadOnlyList<Uri> Archivos,
    string? Prefijo = null)
{
    public bool EsNerdFont => Prefijo is not null;
}

public static class CatalogoFuentes
{
    /// <summary>Versión fija de Nerd Fonts (se actualiza a mano tras comprobar los nombres de archivo).</summary>
    public const string VersionNerd = "v3.5.1";

    public const string IdPorDefecto = "meslo";

    public static IReadOnlyList<string> HostsPermitidos { get; } =
        ["github.com", "objects.githubusercontent.com", "release-assets.githubusercontent.com", "raw.githubusercontent.com"];

    private const string Ofl = "SIL Open Font License 1.1";

    private static FuenteLibre Nerd(string id, string nombre, string paquete, string prefijo, string familia, string descripcion,
        string autor, string licencia = Ofl) =>
        new(id, nombre, familia, TipoFuente.Terminal, descripcion, autor, licencia,
        [
            new Uri($"https://github.com/ryanoasis/nerd-fonts/releases/download/{VersionNerd}/{paquete}.tar.xz"),
            new Uri($"https://github.com/ryanoasis/nerd-fonts/releases/download/{VersionNerd}/{paquete}.zip"),
        ], prefijo);

    private static FuenteLibre Google(string id, string nombre, string descripcion, string autor, params string[] rutas) =>
        new(id, nombre, nombre, TipoFuente.Texto, descripcion, autor, Ofl,
            rutas.Select(r => new Uri("https://raw.githubusercontent.com/google/fonts/main/ofl/" + r)).ToList());

    public static IReadOnlyList<FuenteLibre> Todas { get; } =
    [
        Nerd("meslo", "Meslo Nerd Font", "Meslo", "MesloLGMNerdFont", "MesloLGM Nerd Font",
            "La recomendada por Oh My Posh: clara y con todos los iconos.", "André Berg", "Apache 2.0"),
        Nerd("jetbrains", "JetBrains Mono Nerd Font", "JetBrainsMono", "JetBrainsMonoNerdFont", "JetBrainsMono Nerd Font",
            "Pensada para programar, con ligaduras (=> se ve como una flecha).", "JetBrains"),
        Nerd("firacode", "Fira Code Nerd Font", "FiraCode", "FiraCodeNerdFont", "FiraCode Nerd Font",
            "La fuente con ligaduras más popular.", "Nikita Prokopov"),
        Nerd("cascadia", "Caskaydia Cove Nerd Font", "CascadiaCode", "CaskaydiaCoveNerdFont", "CaskaydiaCove Nerd Font",
            "Cascadia Code (la de Windows Terminal) con iconos.", "Microsoft"),
        Nerd("hack", "Hack Nerd Font", "Hack", "HackNerdFont", "Hack Nerd Font",
            "Muy legible en tamaños pequeños.", "Source Foundry", "MIT"),
        Nerd("geist", "Geist Mono Nerd Font", "GeistMono", "GeistMonoNerdFont", "GeistMono Nerd Font",
            "Moderna y geométrica, de Vercel.", "Vercel"),
        Nerd("sourcecode", "Sauce Code Pro Nerd Font", "SourceCodePro", "SauceCodeProNerdFont", "SauceCodePro Nerd Font",
            "Source Code Pro de Adobe, sobria y clásica.", "Adobe"),
        Nerd("ubuntu", "Ubuntu Mono Nerd Font", "UbuntuMono", "UbuntuMonoNerdFont", "UbuntuMono Nerd Font",
            "La de la terminal de Ubuntu.", "Canonical", "Ubuntu Font Licence 1.0"),
        Nerd("0xproto", "0xProto Nerd Font", "0xProto", "0xProtoNerdFont", "0xProto Nerd Font",
            "Letras muy distinguibles (0/O, 1/l).", "0xType"),
        Nerd("mononoki", "Mononoki Nerd Font", "Mononoki", "MononokiNerdFont", "Mononoki Nerd Font",
            "Redondeada y amistosa.", "Matthias Tellen"),

        Google("inter", "Inter", "La sans serif de interfaces más usada.", "Rasmus Andersson", "inter/Inter%5Bopsz,wght%5D.ttf",
            "inter/Inter-Italic%5Bopsz,wght%5D.ttf"),
        Google("poppins", "Poppins", "Geométrica y redonda, muy de moda en diseño.", "Indian Type Foundry",
            "poppins/Poppins-Regular.ttf", "poppins/Poppins-Medium.ttf", "poppins/Poppins-SemiBold.ttf", "poppins/Poppins-Bold.ttf",
            "poppins/Poppins-Italic.ttf"),
        Google("montserrat", "Montserrat", "Elegante, ideal para títulos.", "Julieta Ulanovsky", "montserrat/Montserrat%5Bwght%5D.ttf",
            "montserrat/Montserrat-Italic%5Bwght%5D.ttf"),
        Google("roboto", "Roboto", "La de Android, neutra y versátil.", "Christian Robertson", "roboto/Roboto%5Bwdth,wght%5D.ttf",
            "roboto/Roboto-Italic%5Bwdth,wght%5D.ttf"),
        Google("nunito", "Nunito", "Redondeada y suave.", "Vernon Adams", "nunito/Nunito%5Bwght%5D.ttf", "nunito/Nunito-Italic%5Bwght%5D.ttf"),
        Google("outfit", "Outfit", "Geométrica y limpia, para un estilo minimalista.", "Rodrigo Fuenzalida", "outfit/Outfit%5Bwght%5D.ttf"),
        Google("spacegrotesk", "Space Grotesk", "Con carácter tecnológico.", "Florian Karsten", "spacegrotesk/SpaceGrotesk%5Bwght%5D.ttf"),
    ];

    public static IEnumerable<FuenteLibre> DeTipo(TipoFuente tipo) => Todas.Where(f => f.Tipo == tipo);

    public static FuenteLibre? Buscar(string? id) => Todas.FirstOrDefault(f => string.Equals(f.Id, id, StringComparison.OrdinalIgnoreCase));

    public static bool UrlPermitida(Uri url) =>
        url.Scheme == Uri.UriSchemeHttps && HostsPermitidos.Contains(url.Host, StringComparer.OrdinalIgnoreCase);

    private static readonly string[] EstilosBasicos = ["Regular", "Bold", "Italic", "BoldItalic"];

    /// <summary>
    /// Elige qué archivos de un paquete de Nerd Fonts se instalan: la variante normal (no Mono ni Propo)
    /// y solo los cuatro estilos básicos, para no llenar la lista de fuentes de Windows.
    /// </summary>
    public static IReadOnlyList<string> ElegirArchivos(IEnumerable<string> nombres, string prefijo) =>
        nombres.Where(n =>
        {
            var archivo = Path.GetFileName(n.Replace('\\', '/'));
            var ext = Path.GetExtension(archivo);
            if (!ext.Equals(".ttf", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".otf", StringComparison.OrdinalIgnoreCase)) return false;
            if (!archivo.StartsWith(prefijo + "-", StringComparison.OrdinalIgnoreCase)) return false;
            var estilo = Path.GetFileNameWithoutExtension(archivo)[(prefijo.Length + 1)..];
            return EstilosBasicos.Contains(estilo, StringComparer.OrdinalIgnoreCase);
        }).ToList();

    /// <summary>Nombre con el que Windows registra el archivo: "Hack Nerd Font Bold Italic (TrueType)".</summary>
    public static string NombreRegistro(FuenteLibre f, string archivo)
    {
        var sinExt = Path.GetFileNameWithoutExtension(archivo);
        var guion = sinExt.LastIndexOf('-');
        var estilo = guion > 0 ? sinExt[(guion + 1)..] : string.Empty;
        if (estilo.Contains('[')) estilo = string.Empty; // fuentes variables: un archivo con todos los pesos
        if (sinExt.Contains("Italic", StringComparison.OrdinalIgnoreCase) && estilo.Length == 0) estilo = "Italic";
        estilo = System.Text.RegularExpressions.Regex.Replace(estilo, "(?<=[a-z])(?=[A-Z])", " ");
        var tipo = Path.GetExtension(archivo).Equals(".otf", StringComparison.OrdinalIgnoreCase) ? "OpenType" : "TrueType";
        return $"{f.Familia}{(estilo.Length > 0 && estilo != "Regular" ? " " + estilo : string.Empty)} ({tipo})";
    }
}
