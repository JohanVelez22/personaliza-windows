using PersonalizaWindows.Core.Instalacion;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Rainmeter;

/// <summary>Descarga, instala y activa skins de Rainmeter sin abrir ninguna otra ventana.</summary>
public sealed class InstaladorSkins(
    IDescargadorInstaladores descargador,
    IEjecutorProcesos procesos,
    ISistemaArchivos archivos)
{
    internal const string IniRainmeter = @"%APPDATA%\Rainmeter\Rainmeter.ini";

    public string? RutaRainmeter() =>
        CatalogoHerramientas.Rainmeter.RutasEjecutable.Select(archivos.ExpandirVariables).FirstOrDefault(archivos.ExisteArchivo);

    /// <summary>Carpeta de skins: la que diga Rainmeter.ini (SkinPath) o Documentos\Rainmeter\Skins.</summary>
    public RutasRainmeter Rutas()
    {
        var appData = archivos.ExpandirVariables(@"%APPDATA%\Rainmeter");
        var skins = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Rainmeter", "Skins");
        var ini = archivos.LeerTexto(archivos.ExpandirVariables(IniRainmeter));
        if (ini is not null && PaqueteRmskin.LeerIni(ini, "Rainmeter").TryGetValue("SkinPath", out var ruta) && ruta.Length > 0)
            skins = archivos.ExpandirVariables(ruta);
        return new RutasRainmeter(skins, Path.Combine(appData, "Layouts"), Path.Combine(appData, "Plugins"));
    }

    /// <summary>Descarga una skin del catálogo desde su página oficial y la instala.</summary>
    public async Task<SkinInstalada> InstalarDelCatalogoAsync(SkinRainmeter skin, IProgress<double>? progreso = null,
        CancellationToken cancelacion = default)
    {
        if (skin.Descarga is null)
            throw new InvalidOperationException($"{skin.Nombre} no tiene descarga directa: descárgala desde su página.");
        var ruta = await descargador.DescargarAsync(skin.Descarga, archivos.CarpetaTemporal(), progreso, cancelacion).ConfigureAwait(false);
        try
        {
            // Las skins del catálogo vienen del repositorio del autor, así que se aceptan sus plugins.
            return await InstalarArchivoAsync(ruta, incluirPlugins: true, cancelacion).ConfigureAwait(false);
        }
        finally
        {
            try { File.Delete(ruta); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>
    /// Instala un .rmskin del disco (p. ej. uno que el usuario bajó de DeviantArt) y lo activa.
    /// Por seguridad, los plugins (DLL) de archivos sueltos no se instalan salvo que se pida.
    /// </summary>
    public async Task<SkinInstalada> InstalarArchivoAsync(string ruta, bool incluirPlugins, CancellationToken cancelacion = default)
    {
        if (new FileInfo(ruta).Length > PaqueteRmskin.MaximoArchivo)
            throw new InvalidDataException("El archivo pesa más de 100 MB: no parece una skin de Rainmeter.");
        var datos = await File.ReadAllBytesAsync(ruta, cancelacion).ConfigureAwait(false);
        var resultado = PaqueteRmskin.Instalar(datos, Rutas(), incluirPlugins);
        await ActivarAsync(resultado.Info, cancelacion).ConfigureAwait(false);
        return resultado;
    }

    /// <summary>Abre Rainmeter si hace falta, le pide que lea las skins nuevas y carga la indicada en RMSKIN.ini.</summary>
    public async Task ActivarAsync(InfoRmskin info, CancellationToken cancelacion = default)
    {
        var exe = RutaRainmeter();
        if (exe is null) return;

        if (!procesos.EstaEnEjecucion("Rainmeter"))
        {
            await procesos.IniciarAsync(exe).ConfigureAwait(false);
            await Task.Delay(TimeSpan.FromSeconds(4), cancelacion).ConfigureAwait(false);
        }

        var limite = TimeSpan.FromSeconds(30);
        await procesos.EjecutarAsync(exe, "!RefreshApp", limite, cancelacion).ConfigureAwait(false);
        await Task.Delay(TimeSpan.FromSeconds(2), cancelacion).ConfigureAwait(false);

        if (info.SkinACargar is { } skin)
            await procesos.EjecutarAsync(exe, ArgumentosActivar(skin.Config, skin.Archivo), limite, cancelacion).ConfigureAwait(false);
        else if (info.DisposicionACargar is { } disposicion)
            await procesos.EjecutarAsync(exe, $"!LoadLayout \"{Limpiar(disposicion)}\"", limite, cancelacion).ConfigureAwait(false);
    }

    /// <summary>Skins instaladas en la carpeta de Rainmeter, con sus variantes (.ini) y cuáles están activas.</summary>
    public IReadOnlyList<SkinLocal> Instaladas()
    {
        var rutas = Rutas();
        var ini = archivos.LeerTexto(archivos.ExpandirVariables(IniRainmeter)) ?? string.Empty;
        var activas = ConfigsActivas(ini);
        var lista = new List<SkinLocal>();
        foreach (var carpeta in archivos.ListarCarpetas(rutas.Skins))
        {
            var nombre = Path.GetFileName(carpeta);
            if (nombre.StartsWith('@')) continue;
            var variantes = new List<VarianteSkin>();
            Recorrer(carpeta, nombre, variantes, activas, profundidad: 0);
            lista.Add(new SkinLocal(nombre, carpeta, variantes));
        }
        return lista;
    }

    private void Recorrer(string carpeta, string config, List<VarianteSkin> variantes, IReadOnlyDictionary<string, string> activas, int profundidad)
    {
        foreach (var archivo in archivos.ListarArchivos(carpeta, "*.ini"))
        {
            var nombre = Path.GetFileName(archivo);
            var activa = activas.TryGetValue(config, out var activo) && string.Equals(activo, nombre, StringComparison.OrdinalIgnoreCase);
            variantes.Add(new VarianteSkin(config, nombre, activa));
        }
        if (profundidad >= 3) return;
        foreach (var sub in archivos.ListarCarpetas(carpeta))
        {
            var n = Path.GetFileName(sub);
            if (n.StartsWith('@')) continue;
            Recorrer(sub, config + "\\" + n, variantes, activas, profundidad + 1);
        }
    }

    /// <summary>
    /// Lee de Rainmeter.ini qué variante está activa en cada config: [Config] Active=N
    /// (N es la posición, desde 1, del .ini en orden alfabético; 0 = inactiva).
    /// </summary>
    internal IReadOnlyDictionary<string, string> ConfigsActivas(string ini)
    {
        var r = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var rutas = Rutas();
        foreach (var (seccion, valores) in PaqueteRmskin.LeerSecciones(ini))
        {
            if (!valores.TryGetValue("Active", out var a) || !int.TryParse(a, out var n) || n <= 0) continue;
            var inis = archivos.ListarArchivos(Path.Combine(rutas.Skins, seccion), "*.ini");
            if (n <= inis.Count) r[seccion] = Path.GetFileName(inis[n - 1]);
        }
        return r;
    }

    public async Task ActivarVarianteAsync(VarianteSkin v, CancellationToken cancelacion = default)
    {
        if (RutaRainmeter() is not { } exe) throw new InvalidOperationException("Rainmeter no está instalado.");
        await procesos.EjecutarAsync(exe, ArgumentosActivar(v.Config, v.Archivo), TimeSpan.FromSeconds(30), cancelacion).ConfigureAwait(false);
    }

    public async Task DesactivarAsync(string config, CancellationToken cancelacion = default)
    {
        if (RutaRainmeter() is not { } exe) throw new InvalidOperationException("Rainmeter no está instalado.");
        await procesos.EjecutarAsync(exe, ArgumentosDesactivar(config), TimeSpan.FromSeconds(30), cancelacion).ConfigureAwait(false);
    }

    internal static string ArgumentosDesactivar(string config) => $"!DeactivateConfig \"{Limpiar(config)}\"";

    internal static string ArgumentosActivar(string config, string archivo) =>
        $"!ActivateConfig \"{Limpiar(config)}\" \"{Limpiar(archivo)}\"";

    /// <summary>Quita comillas para que un RMSKIN.ini malicioso no pueda añadir otros comandos.</summary>
    private static string Limpiar(string texto) => texto.Replace("\"", string.Empty);
}
