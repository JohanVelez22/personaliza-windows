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
            procesos.Iniciar(exe);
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

    internal static string ArgumentosActivar(string config, string archivo) =>
        $"!ActivateConfig \"{Limpiar(config)}\" \"{Limpiar(archivo)}\"";

    /// <summary>Quita comillas para que un RMSKIN.ini malicioso no pueda añadir otros comandos.</summary>
    private static string Limpiar(string texto) => texto.Replace("\"", string.Empty);
}
