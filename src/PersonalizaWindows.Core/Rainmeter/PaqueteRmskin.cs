using System.IO.Compression;
using System.Text;

namespace PersonalizaWindows.Core.Rainmeter;

/// <summary>Datos de RMSKIN.ini: qué es el paquete y qué cargar al instalarlo.</summary>
public sealed record InfoRmskin(string Nombre, string Autor, string Version, string? TipoCarga, string? Cargar)
{
    /// <summary>Para LoadType=Skin, Load="Config\Sub\Archivo.ini" → ("Config\Sub", "Archivo.ini").</summary>
    public (string Config, string Archivo)? SkinACargar
    {
        get
        {
            if (!string.Equals(TipoCarga, "Skin", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(Cargar)) return null;
            var ruta = Cargar.Replace('/', '\\');
            var corte = ruta.LastIndexOf('\\');
            return corte <= 0 ? null : (ruta[..corte], ruta[(corte + 1)..]);
        }
    }

    public string? DisposicionACargar =>
        string.Equals(TipoCarga, "Layout", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(Cargar) ? Cargar : null;
}

/// <summary>Dónde se instala cada parte de un .rmskin.</summary>
public sealed record RutasRainmeter(string Skins, string Layouts, string Plugins);

/// <summary>Resultado de instalar un .rmskin.</summary>
/// <summary>Skin presente en la carpeta de Rainmeter.</summary>
public sealed record SkinLocal(string Nombre, string Carpeta, IReadOnlyList<VarianteSkin> Variantes)
{
    public bool Activa => Variantes.Any(v => v.Activa);
}

/// <param name="Config">Ruta de la config dentro de Skins, p. ej. "Sonder\Clock".</param>
/// <param name="Archivo">El .ini de la variante.</param>
public sealed record VarianteSkin(string Config, string Archivo, bool Activa);

public sealed record SkinInstalada(InfoRmskin Info, IReadOnlyList<string> Carpetas, bool TraiaPlugins, bool PluginsInstalados);

/// <summary>
/// Lee e instala archivos .rmskin sin abrir el instalador de Rainmeter.
/// Un .rmskin es un ZIP con un pie de 16 bytes: tamaño del ZIP (8 bytes) + "RMSKIN\0" (8 bytes).
/// </summary>
public static class PaqueteRmskin
{
    private static readonly byte[] Firma = "RMSKIN\0"u8.ToArray();

    /// <summary>Devuelve el ZIP sin el pie de RMSKIN (o el archivo tal cual si no lo tiene).</summary>
    public static MemoryStream QuitarPie(byte[] datos)
    {
        if (datos.Length > 16 && datos.AsSpan(datos.Length - 8, 7).SequenceEqual(Firma))
        {
            var tamano = BitConverter.ToInt64(datos, datos.Length - 16);
            if (tamano > 0 && tamano <= datos.Length - 16)
                return new MemoryStream(datos, 0, (int)tamano, writable: false);
        }
        return new MemoryStream(datos, writable: false);
    }

    public static InfoRmskin LeerInfo(ZipArchive zip)
    {
        var entrada = zip.Entries.FirstOrDefault(e => string.Equals(e.FullName, "RMSKIN.ini", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidDataException("El archivo no es un .rmskin válido (falta RMSKIN.ini).");
        using var lector = new StreamReader(entrada.Open(), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var valores = LeerIni(lector.ReadToEnd(), "rmskin");
        return new InfoRmskin(
            valores.GetValueOrDefault("Name") ?? "Skin",
            valores.GetValueOrDefault("Author") ?? "Desconocido",
            valores.GetValueOrDefault("Version") ?? "",
            valores.GetValueOrDefault("LoadType"),
            valores.GetValueOrDefault("Load"));
    }

    /// <summary>Lee las claves de una sección de un .ini sencillo.</summary>
    internal static Dictionary<string, string> LeerIni(string texto, string seccion)
    {
        var valores = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var dentro = false;
        foreach (var linea in texto.Split('\n').Select(l => l.Trim()))
        {
            if (linea.StartsWith('[') && linea.EndsWith(']'))
            {
                dentro = string.Equals(linea[1..^1], seccion, StringComparison.OrdinalIgnoreCase);
                continue;
            }
            var igual = linea.IndexOf('=');
            if (dentro && igual > 0 && !linea.StartsWith(';'))
                valores[linea[..igual].Trim()] = linea[(igual + 1)..].Trim();
        }
        return valores;
    }

    /// <summary>Todas las secciones de un .ini con sus claves, en orden.</summary>
    internal static List<(string Seccion, Dictionary<string, string> Valores)> LeerSecciones(string texto)
    {
        var r = new List<(string, Dictionary<string, string>)>();
        Dictionary<string, string>? actual = null;
        foreach (var linea in texto.Split('\n').Select(l => l.Trim()))
        {
            if (linea.StartsWith('[') && linea.EndsWith(']'))
            {
                actual = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                r.Add((linea[1..^1], actual));
                continue;
            }
            var igual = linea.IndexOf('=');
            if (actual is not null && igual > 0 && !linea.StartsWith(';'))
                actual[linea[..igual].Trim()] = linea[(igual + 1)..].Trim();
        }
        return r;
    }

    /// <summary>
    /// Calcula a dónde va cada entrada del ZIP. Devuelve null para lo que no se instala.
    /// Protege contra rutas con ".." que intenten escribir fuera de la carpeta (zip slip).
    /// </summary>
    internal static string? Destino(string entrada, RutasRainmeter rutas, bool incluirPlugins)
    {
        var partes = entrada.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length < 2 || partes.Any(p => p is "." or "..")) return null;

        string? baseCarpeta;
        string[] resto;
        switch (partes[0].ToLowerInvariant())
        {
            case "skins": baseCarpeta = rutas.Skins; resto = partes[1..]; break;
            case "layouts": baseCarpeta = rutas.Layouts; resto = partes[1..]; break;
            case "plugins" when incluirPlugins && partes.Length >= 3 && partes[1].Equals("64bit", StringComparison.OrdinalIgnoreCase):
                baseCarpeta = rutas.Plugins; resto = partes[2..]; break;
            default: return null;
        }

        var raiz = Path.GetFullPath(baseCarpeta);
        var destino = Path.GetFullPath(Path.Combine([raiz, .. resto]));
        var prefijo = raiz.EndsWith(Path.DirectorySeparatorChar) ? raiz : raiz + Path.DirectorySeparatorChar;
        return destino.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase) ? destino : null;
    }

    public const long MaximoDescomprimido = 500L * 1024 * 1024;
    public const long MaximoArchivo = 100L * 1024 * 1024;

    public static SkinInstalada Instalar(byte[] datos, RutasRainmeter rutas, bool incluirPlugins)
    {
        using var flujo = QuitarPie(datos);
        using var zip = new ZipArchive(flujo, ZipArchiveMode.Read);
        var info = LeerInfo(zip);

        // Un paquete normal ocupa pocos MB: se rechazan las "bombas zip" que se inflan al descomprimir.
        if (zip.Entries.Sum(e => e.Length) > MaximoDescomprimido)
            throw new InvalidDataException("El paquete ocupa demasiado al descomprimirlo (más de 500 MB); no se instaló.");

        var traiaPlugins = zip.Entries.Any(e => e.FullName.StartsWith("Plugins/", StringComparison.OrdinalIgnoreCase)
                                             || e.FullName.StartsWith("Plugins\\", StringComparison.OrdinalIgnoreCase));
        var carpetas = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entrada in zip.Entries)
        {
            if (string.IsNullOrEmpty(entrada.Name)) continue; // carpeta
            var destino = Destino(entrada.FullName, rutas, incluirPlugins);
            if (destino is null) continue;

            Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
            entrada.ExtractToFile(destino, overwrite: true);

            var partes = entrada.FullName.Replace('\\', '/').Split('/');
            if (partes[0].Equals("Skins", StringComparison.OrdinalIgnoreCase)) carpetas.Add(partes[1]);
        }
        return new SkinInstalada(info, carpetas.ToList(), traiaPlugins, traiaPlugins && incluirPlugins);
    }
}
