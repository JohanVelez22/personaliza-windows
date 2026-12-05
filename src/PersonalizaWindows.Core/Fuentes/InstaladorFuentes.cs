using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Fuentes;

/// <summary>Dónde y cómo Windows conoce las fuentes del usuario. Se abstrae para probar sin tocar el registro.</summary>
public interface IRegistroFuentes
{
    /// <summary>Carpeta de fuentes del usuario (%LOCALAPPDATA%\Microsoft\Windows\Fonts).</summary>
    string Carpeta { get; }

    /// <summary>Nombres registrados (del usuario y del sistema), p. ej. "Hack Nerd Font Bold (TrueType)".</summary>
    IReadOnlyCollection<string> Instaladas();

    void Registrar(string nombre, string ruta);

    /// <summary>Avisa a las apps abiertas de que hay fuentes nuevas.</summary>
    void Notificar();
}

public sealed record ResultadoFuente(bool Exito, string Mensaje, int Archivos = 0);

/// <summary>
/// Descarga e instala fuentes libres solo para el usuario actual: sin permisos de administrador y
/// sin ventanas. Solo descarga de GitHub (release oficial de Nerd Fonts y repositorio de Google Fonts).
/// </summary>
public sealed class InstaladorFuentes(HttpClient http, IEjecutorProcesos procesos, IRegistroFuentes registro)
{
    public const long TamanoMaximo = 200L * 1024 * 1024;

    /// <summary>Por dónde llegó la última Nerd Font ("tar.xz" o "zip"); para diagnóstico.</summary>
    public string? UltimaVia { get; private set; }

    public bool EstaInstalada(FuenteLibre f)
    {
        var instaladas = registro.Instaladas();
        return instaladas.Any(n => n.StartsWith(f.Familia + " ", StringComparison.OrdinalIgnoreCase)
                                   || n.Equals(f.Familia, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<ResultadoFuente> InstalarAsync(FuenteLibre f, IProgress<double>? progreso = null, CancellationToken cancelacion = default)
    {
        if (EstaInstalada(f)) { progreso?.Report(100); return new(true, $"{f.Nombre} ya estaba instalada."); }
        var temporal = Path.Combine(Path.GetTempPath(), "WolfCoreEngine", "fuentes", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporal);
        try
        {
            var archivos = f.EsNerdFont
                ? await DescargarNerdAsync(f, temporal, progreso, cancelacion).ConfigureAwait(false)
                : await DescargarSueltosAsync(f, temporal, progreso, cancelacion).ConfigureAwait(false);
            if (archivos.Count == 0) return new(false, $"El paquete de {f.Nombre} no trae los archivos esperados.");

            Directory.CreateDirectory(registro.Carpeta);
            foreach (var archivo in archivos)
            {
                var destino = Path.Combine(registro.Carpeta, Path.GetFileName(archivo));
                File.Copy(archivo, destino, overwrite: true);
                registro.Registrar(CatalogoFuentes.NombreRegistro(f, destino), destino);
            }
            registro.Notificar();
            progreso?.Report(100);
            return new(true, $"{f.Nombre} instalada para tu usuario ({archivos.Count} archivos).", archivos.Count);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or InvalidOperationException
                                       or UnauthorizedAccessException or TaskCanceledException && !cancelacion.IsCancellationRequested)
        {
            return new(false, $"No se pudo instalar {f.Nombre}: {ex.Message}");
        }
        finally
        {
            try { Directory.Delete(temporal, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>
    /// Nerd Fonts: el .tar.xz pesa unos MB y lo abre el tar.exe de Windows 11; si no puede (Windows 10),
    /// se usa el .zip del mismo release y se extraen solo los archivos necesarios.
    /// </summary>
    private async Task<IReadOnlyList<string>> DescargarNerdAsync(FuenteLibre f, string temporal, IProgress<double>? progreso, CancellationToken c)
    {
        var tar = Path.Combine(Environment.SystemDirectory, "tar.exe");
        if (OperatingSystem.IsWindows() && File.Exists(tar))
        {
            var xz = Path.Combine(temporal, "paquete.tar.xz");
            await DescargarAsync(f.Archivos[0], xz, progreso, c).ConfigureAwait(false);
            var carpeta = Path.Combine(temporal, "tar");
            Directory.CreateDirectory(carpeta);
            var r = await procesos.EjecutarAsync(tar, $"-xf \"{xz}\" -C \"{carpeta}\"", TimeSpan.FromMinutes(2), c).ConfigureAwait(false);
            if (r.Exito)
            {
                var elegidos = CatalogoFuentes.ElegirArchivos(Directory.EnumerateFiles(carpeta, "*", SearchOption.AllDirectories), f.Prefijo!);
                if (elegidos.Count > 0) { UltimaVia = "tar.xz"; return elegidos; }
            }
        }

        UltimaVia = "zip";
        var zip = Path.Combine(temporal, "paquete.zip");
        await DescargarAsync(f.Archivos[1], zip, progreso, c).ConfigureAwait(false);
        using var paquete = ZipFile.OpenRead(zip);
        var nombres = CatalogoFuentes.ElegirArchivos(paquete.Entries.Select(e => e.FullName), f.Prefijo!);
        var salida = new List<string>();
        foreach (var e in paquete.Entries.Where(e => nombres.Contains(e.FullName)))
        {
            var destino = Path.Combine(temporal, Path.GetFileName(e.FullName)); // sin carpetas: evita rutas peligrosas
            e.ExtractToFile(destino, overwrite: true);
            salida.Add(destino);
        }
        return salida;
    }

    private async Task<IReadOnlyList<string>> DescargarSueltosAsync(FuenteLibre f, string temporal, IProgress<double>? progreso, CancellationToken c)
    {
        var salida = new List<string>();
        for (var i = 0; i < f.Archivos.Count; i++)
        {
            var nombre = Uri.UnescapeDataString(Path.GetFileName(f.Archivos[i].AbsolutePath));
            if (nombre.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) throw new InvalidOperationException("Nombre de archivo no válido.");
            var destino = Path.Combine(temporal, nombre);
            var parte = i;
            await DescargarAsync(f.Archivos[i], destino,
                new Progress<double>(p => progreso?.Report((parte + p / 100) * 100 / f.Archivos.Count)), c).ConfigureAwait(false);
            salida.Add(destino);
        }
        return salida;
    }

    private async Task DescargarAsync(Uri url, string destino, IProgress<double>? progreso, CancellationToken c)
    {
        if (!CatalogoFuentes.UrlPermitida(url)) throw new InvalidOperationException($"Origen no permitido: {url.Host}");
        using var respuesta = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, c).ConfigureAwait(false);
        respuesta.EnsureSuccessStatusCode();
        if (respuesta.RequestMessage?.RequestUri is { } final && !CatalogoFuentes.UrlPermitida(final))
            throw new InvalidOperationException($"La descarga redirigió a un origen no permitido: {final.Host}");
        var total = respuesta.Content.Headers.ContentLength;
        if (total > TamanoMaximo) throw new InvalidOperationException("El paquete es demasiado grande.");

        await using var origen = await respuesta.Content.ReadAsStreamAsync(c).ConfigureAwait(false);
        await using var archivo = File.Create(destino);
        var bufer = new byte[81920];
        long leidos = 0;
        int n;
        while ((n = await origen.ReadAsync(bufer, c).ConfigureAwait(false)) > 0)
        {
            leidos += n;
            if (leidos > TamanoMaximo) throw new InvalidOperationException("El paquete es demasiado grande.");
            await archivo.WriteAsync(bufer.AsMemory(0, n), c).ConfigureAwait(false);
            if (total > 0) progreso?.Report(leidos * 100.0 / total.Value);
        }
    }
}

/// <summary>Registro real de Windows: HKCU\...\Fonts (fuentes por usuario, Windows 10 1809 o posterior).</summary>
[SupportedOSPlatform("windows")]
public sealed class RegistroFuentesWindows : IRegistroFuentes
{
    private const string Clave = @"Software\Microsoft\Windows NT\CurrentVersion\Fonts";

    public string Carpeta { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "Fonts");

    public IReadOnlyCollection<string> Instaladas()
    {
        var nombres = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raiz in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine })
        {
            using var k = raiz.OpenSubKey(Clave);
            if (k is not null) nombres.UnionWith(k.GetValueNames());
        }
        return nombres;
    }

    public void Registrar(string nombre, string ruta)
    {
        using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Clave);
        k.SetValue(nombre, ruta, Microsoft.Win32.RegistryValueKind.String);
        AddFontResourceW(ruta); // disponible ya en esta sesión, sin reiniciar
    }

    public void Notificar() => _ = Task.Run(() => SendMessageTimeoutW(0xFFFF, 0x001D /* WM_FONTCHANGE */, 0, 0, 0x0002, 1000, out _));

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern int AddFontResourceW(string archivo);

    [DllImport("user32.dll")]
    private static extern nint SendMessageTimeoutW(nint hWnd, uint msg, nuint wParam, nint lParam, uint flags, uint timeout, out nuint result);
}
