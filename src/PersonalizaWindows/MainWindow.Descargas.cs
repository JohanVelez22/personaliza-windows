using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Vistas;

namespace PersonalizaWindows;

/// <summary>
/// Vigila la carpeta Descargas: cuando el usuario baja una skin (.rmskin) o un video de fondo desde un sitio
/// como DesktopHut o DeviantArt, la app ofrece aplicarlo sin que tenga que buscar el archivo.
/// </summary>
public sealed partial class MainWindow
{
    private static readonly string[] Videos = [".mp4", ".webm", ".mkv", ".mov", ".gif"];
    private FileSystemWatcher? _vigilante;

    private void VigilarDescargas()
    {
        var descargas = CarpetaDescargas();
        if (!Directory.Exists(descargas)) return;

        _vigilante = new FileSystemWatcher(descargas)
        {
            NotifyFilter = NotifyFilters.FileName,
            IncludeSubdirectories = false,
            EnableRaisingEvents = true,
        };
        // Los navegadores descargan con otro nombre (.crdownload, .part) y renombran al terminar.
        _vigilante.Created += (_, e) => AlAparecer(e.FullPath);
        _vigilante.Renamed += (_, e) => AlAparecer(e.FullPath);
        Closed += (_, _) => _vigilante?.Dispose();
    }

    /// <summary>La carpeta Descargas real, aunque el usuario la haya movido (otra unidad, OneDrive).</summary>
    private static string CarpetaDescargas()
    {
        const string Id = "{374DE290-123F-4565-9164-39C4925E467B}"; // FOLDERID_Downloads
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders");
            if (k?.GetValue(Id) is string ruta && Directory.Exists(Environment.ExpandEnvironmentVariables(ruta)))
                return Environment.ExpandEnvironmentVariables(ruta);
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException) { }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    }

    /// <summary>Algunos navegadores escriben con el nombre final: se comprueba que ya nadie lo esté escribiendo.</summary>
    private bool DescargaCompleta(string ruta)
    {
        try
        {
            using var f = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.None);
            if (f.Length > 0) return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        MostrarAviso("La descarga aún no terminó", "Espera a que acabe y vuelve a pulsar el botón.", InfoBarSeverity.Warning,
            AvisoDescarga.ActionButton);
        return false;
    }

    private void AlAparecer(string ruta)
    {
        var extension = Path.GetExtension(ruta).ToLowerInvariant();
        if (extension != ".rmskin" && !Videos.Contains(extension)) return;
        DispatcherQueue.TryEnqueue(() => OfrecerArchivo(ruta, extension));
    }

    private void OfrecerArchivo(string ruta, string extension)
    {
        var nombre = Path.GetFileName(ruta);
        var boton = new Button();
        if (extension == ".rmskin")
        {
            boton.Content = "Instalar skin";
            boton.Click += async (_, _) =>
            {
                if (!DescargaCompleta(ruta)) return;
                // Las skins pueden ejecutar programas (acciones de Rainmeter), aunque no traigan plugins.
                if (!await Ui.ConfirmarAsync(Raiz.XamlRoot, $"¿Instalar {nombre}?",
                        "Las skins de Rainmeter pueden ejecutar programas. Instálala solo si confías en quien la publicó.", "Instalar")) return;
                await InstalarRmskinAsync(ruta);
            };
            MostrarAviso("Nueva skin en Descargas", nombre, InfoBarSeverity.Informational, boton);
        }
        else
        {
            boton.Content = "Poner de fondo con Lively";
            boton.Click += async (_, _) => { if (DescargaCompleta(ruta)) await AplicarFondoAsync(ruta); };
            MostrarAviso("Nuevo fondo en Descargas", nombre, InfoBarSeverity.Informational, boton);
        }
    }

    internal void MostrarAviso(string titulo, string mensaje, InfoBarSeverity tipo, ButtonBase? accion = null)
    {
        AvisoDescarga.Title = titulo;
        AvisoDescarga.Message = mensaje;
        AvisoDescarga.Severity = tipo;
        AvisoDescarga.ActionButton = accion;
        AvisoDescarga.IsOpen = true;
    }

    /// <summary>Instala un .rmskin suelto. Sus plugins (DLL) solo se instalan si el usuario lo confirma.</summary>
    internal async Task InstalarRmskinAsync(string ruta, bool incluirPlugins = false)
    {
        MostrarAviso("Instalando skin…", Path.GetFileName(ruta), InfoBarSeverity.Informational);
        await Servicios.AsegurarOriginalAsync();
        if (!await WidgetsPagina.AsegurarRainmeterAsync())
        {
            MostrarAviso("No se pudo instalar Rainmeter", "Revisa el paso Widgets.", InfoBarSeverity.Error);
            return;
        }
        try
        {
            var r = await Servicios.Skins.InstalarArchivoAsync(ruta, incluirPlugins);
            if (r.TraiaPlugins && !r.PluginsInstalados)
            {
                var conPlugins = new Button { Content = "Instalar también sus plugins" };
                conPlugins.Click += async (_, _) => await InstalarRmskinAsync(ruta, incluirPlugins: true);
                MostrarAviso($"{r.Info.Nombre} instalada",
                    "Trae plugins (programas DLL) que no se instalaron. Sin ellos puede que no funcione del todo; instálalos solo si confías en quien la publicó.",
                    InfoBarSeverity.Warning, conPlugins);
            }
            else
            {
                MostrarAviso($"{r.Info.Nombre} instalada y activada", $"de {r.Info.Autor}", InfoBarSeverity.Success);
            }
        }
        catch (Exception ex)
        {
            MostrarAviso("No se pudo instalar la skin", ex.Message, InfoBarSeverity.Error);
        }
    }

    /// <summary>Pone un video descargado a mano como fondo con Lively (instalándolo si falta).</summary>
    private async Task AplicarFondoAsync(string ruta)
    {
        MostrarAviso("Poniendo el fondo…", Path.GetFileName(ruta), InfoBarSeverity.Informational);
        if (Servicios.Lively.RutaLively() is null)
        {
            var estado = await Servicios.InstalarAsync(CatalogoHerramientas.Lively);
            if (Servicios.Lively.RutaLively() is null)
            {
                MostrarAviso("Falta Lively Wallpaper", estado.Mensaje, InfoBarSeverity.Error);
                return;
            }
        }
        Core.Sistema.ResultadoProceso r;
        try { r = await Servicios.Lively.PonerAsync(ruta); }
        catch (Exception ex) { MostrarAviso("Lively no pudo ponerlo", ex.Message, InfoBarSeverity.Error); return; }
        MostrarAviso(r.Exito ? "Fondo aplicado" : "Lively no pudo ponerlo", Path.GetFileName(ruta),
            r.Exito ? InfoBarSeverity.Success : InfoBarSeverity.Warning);
    }
}
