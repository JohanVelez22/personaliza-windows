using System.Text.Json;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Respaldo;

/// <summary>Un archivo guardado en el punto: dónde estaba y si existía (si no existía, al restaurar se borra).</summary>
public sealed record ArchivoGuardado(string Original, string? Copia);

/// <summary>Lo que se guarda en manifiesto.json de cada punto.</summary>
public sealed record Manifiesto(
    string Nombre, DateTime Fecha, IReadOnlyList<string> Registro, IReadOnlyList<ArchivoGuardado> Archivos,
    IReadOnlyList<string> ProgramasPrevios, IReadOnlyList<string> ModsWindhawkActivos)
{
    public bool Original { get; init; }
}

/// <summary>Un punto de restauración en disco.</summary>
public sealed record PuntoRestauracion(string Carpeta, Manifiesto Manifiesto);

/// <summary>Resultado de restaurar: qué se devolvió y qué falló.</summary>
public sealed record ResultadoRestaurar(bool Exito, IReadOnlyList<string> Hecho, IReadOnlyList<string> Fallos);

/// <summary>
/// Guarda todo lo que la app puede cambiar (claves del registro de apariencia, ajustes de la terminal, perfil de PowerShell,
/// Rainmeter) antes de aplicar nada, y lo devuelve a como estaba con un clic. El primer punto ("Original") no se borra nunca.
/// </summary>
public sealed class PuntosRestauracion(IEjecutorProcesos procesos, string carpetaBase)
{
    /// <summary>Claves de HKEY_CURRENT_USER que la app o los programas que instala tocan.</summary>
    public static IReadOnlyList<string> ClavesRegistro { get; } =
    [
        @"HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
        @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
        @"HKCU\Software\Microsoft\Windows\DWM",
        @"HKCU\Control Panel\Desktop",
        @"HKCU\Control Panel\Cursors",
        @"HKCU\Control Panel\Colors",
    ];

    /// <summary>Archivos que se respaldan (admiten variables de entorno).</summary>
    public static IReadOnlyList<string> Archivos { get; } =
    [
        @"%LOCALAPPDATA%\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json",
        @"%LOCALAPPDATA%\Microsoft\Windows Terminal\settings.json",
        @"%USERPROFILE%\Documents\PowerShell\Microsoft.PowerShell_profile.ps1",
        @"%USERPROFILE%\Documents\WindowsPowerShell\Microsoft.PowerShell_profile.ps1",
        @"%APPDATA%\Rainmeter\Rainmeter.ini",
    ];

    /// <summary>Para pruebas: cómo se expanden las variables de entorno.</summary>
    public Func<string, string> Expandir { get; init; } = Environment.ExpandEnvironmentVariables;

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public IReadOnlyList<PuntoRestauracion> Listar()
    {
        if (!Directory.Exists(carpetaBase)) return [];
        var puntos = new List<PuntoRestauracion>();
        foreach (var c in Directory.GetDirectories(carpetaBase))
        {
            var m = Path.Combine(c, "manifiesto.json");
            if (!File.Exists(m)) continue;
            try
            {
                if (JsonSerializer.Deserialize<Manifiesto>(File.ReadAllText(m)) is { } manifiesto)
                    puntos.Add(new PuntoRestauracion(c, manifiesto));
            }
            catch (JsonException) { }
        }
        return puntos.OrderByDescending(p => p.Manifiesto.Fecha).ToList();
    }

    public PuntoRestauracion? Original => Listar().FirstOrDefault(p => p.Manifiesto.Original);

    /// <summary>
    /// Crea un punto. El primero que se crea queda como "Original" (cómo estaba el equipo antes de WolfCore).
    /// Se guardan como máximo <paramref name="maximo"/> puntos además del original.
    /// </summary>
    public async Task<PuntoRestauracion> CrearAsync(string nombre, IEnumerable<string> programasPrevios,
        IEnumerable<string> modsActivos, int maximo = 5, CancellationToken cancelacion = default)
    {
        var esOriginal = Original is null;
        var fecha = DateTime.Now;
        var carpeta = Path.Combine(carpetaBase, fecha.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(Path.Combine(carpeta, "registro"));
        Directory.CreateDirectory(Path.Combine(carpeta, "archivos"));

        var registro = new List<string>();
        for (var i = 0; i < ClavesRegistro.Count; i++)
        {
            var archivo = Path.Combine(carpeta, "registro", $"{i:00}.reg");
            var r = await procesos.EjecutarAsync("reg.exe", $"export \"{ClavesRegistro[i]}\" \"{archivo}\" /y",
                TimeSpan.FromSeconds(30), cancelacion).ConfigureAwait(false);
            // Una clave que no existe no se exporta: al restaurar se deja como esté.
            if (r.Exito) registro.Add(Path.GetFileName(archivo));
        }

        var archivos = new List<ArchivoGuardado>();
        for (var i = 0; i < Archivos.Count; i++)
        {
            var original = Expandir(Archivos[i]);
            if (File.Exists(original))
            {
                var copia = $"{i:00}-{Path.GetFileName(original)}";
                File.Copy(original, Path.Combine(carpeta, "archivos", copia), overwrite: true);
                archivos.Add(new ArchivoGuardado(original, copia));
            }
            else if (Directory.Exists(Path.GetDirectoryName(original)))
            {
                archivos.Add(new ArchivoGuardado(original, null)); // no existía: al restaurar se quita
            }
        }

        var manifiesto = new Manifiesto(esOriginal ? "Cómo estaba antes de WolfCore" : nombre, fecha, registro, archivos,
            programasPrevios.ToList(), modsActivos.ToList()) { Original = esOriginal };
        await File.WriteAllTextAsync(Path.Combine(carpeta, "manifiesto.json"), JsonSerializer.Serialize(manifiesto, Json), cancelacion).ConfigureAwait(false);

        foreach (var viejo in Listar().Where(p => !p.Manifiesto.Original).Skip(maximo))
            Borrar(viejo);
        return new PuntoRestauracion(carpeta, manifiesto);
    }

    /// <summary>Devuelve el registro y los archivos al estado del punto. Los programas y mods los gestiona quien llama.</summary>
    public async Task<ResultadoRestaurar> RestaurarAsync(PuntoRestauracion punto, CancellationToken cancelacion = default)
    {
        var hecho = new List<string>();
        var fallos = new List<string>();
        foreach (var reg in punto.Manifiesto.Registro)
        {
            var ruta = Path.Combine(punto.Carpeta, "registro", Path.GetFileName(reg));
            if (!File.Exists(ruta)) { fallos.Add($"Falta {reg}"); continue; }
            var r = await procesos.EjecutarAsync("reg.exe", $"import \"{ruta}\"", TimeSpan.FromSeconds(30), cancelacion).ConfigureAwait(false);
            if (r.Exito) hecho.Add(reg); else fallos.Add($"No se pudo importar {reg}: {r.Errores.Trim()}");
        }

        foreach (var a in punto.Manifiesto.Archivos)
        {
            // Solo se escribe en las rutas conocidas: un manifiesto editado no puede mandar a escribir en otro sitio.
            if (!Archivos.Select(Expandir).Contains(a.Original, StringComparer.OrdinalIgnoreCase))
            {
                fallos.Add($"Ruta no permitida: {a.Original}");
                continue;
            }
            try
            {
                if (a.Copia is null)
                {
                    if (File.Exists(a.Original)) { File.Delete(a.Original); hecho.Add($"Quitado {a.Original}"); }
                }
                else
                {
                    var copia = Path.Combine(punto.Carpeta, "archivos", Path.GetFileName(a.Copia));
                    Directory.CreateDirectory(Path.GetDirectoryName(a.Original)!);
                    File.Copy(copia, a.Original, overwrite: true);
                    hecho.Add($"Restaurado {a.Original}");
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                fallos.Add($"{a.Original}: {ex.Message}");
            }
        }
        return new ResultadoRestaurar(fallos.Count == 0, hecho, fallos);
    }

    public void Borrar(PuntoRestauracion punto)
    {
        if (punto.Manifiesto.Original) return;
        var completa = Path.GetFullPath(punto.Carpeta);
        if (!completa.StartsWith(Path.GetFullPath(carpetaBase), StringComparison.OrdinalIgnoreCase)) return;
        try { Directory.Delete(completa, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
