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
        var descargas = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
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
            boton.Click += async (_, _) => await InstalarRmskinAsync(ruta);
            MostrarAviso("Nueva skin en Descargas", nombre, InfoBarSeverity.Informational, boton);
        }
        else
        {
            boton.Content = "Poner de fondo con Lively";
            boton.Click += async (_, _) => await AplicarFondoAsync(ruta);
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
                    "Trae plugins (programas DLL). Por seguridad no se instalaron: hazlo solo si confías en quien la publicó.",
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

    /// <summary>Pone un video como fondo con la utilidad de línea de comandos de Lively (Livelycu.exe).</summary>
    private async Task AplicarFondoAsync(string ruta)
    {
        var lively = CatalogoHerramientas.Lively.RutasEjecutable
            .Select(Environment.ExpandEnvironmentVariables).FirstOrDefault(File.Exists);
        if (lively is null)
        {
            var estado = await Servicios.InstalarAsync(CatalogoHerramientas.Lively);
            lively = CatalogoHerramientas.Lively.RutasEjecutable.Select(Environment.ExpandEnvironmentVariables).FirstOrDefault(File.Exists);
            if (lively is null)
            {
                MostrarAviso("Falta Lively Wallpaper", estado.Mensaje, InfoBarSeverity.Error);
                return;
            }
        }

        var cu = Directory.EnumerateFiles(Path.GetDirectoryName(lively)!, "Livelycu.exe", SearchOption.AllDirectories).FirstOrDefault();
        if (cu is null)
        {
            MostrarAviso("No encontré Livelycu.exe", "Abre Lively y arrastra el video a su ventana.", InfoBarSeverity.Warning);
            return;
        }

        if (!System.Diagnostics.Process.GetProcessesByName("Lively").Any())
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(lively) { UseShellExecute = false });
            await Task.Delay(TimeSpan.FromSeconds(5));
        }

        var inicio = new System.Diagnostics.ProcessStartInfo(cu) { UseShellExecute = false, CreateNoWindow = true };
        inicio.ArgumentList.Add("setwp");
        inicio.ArgumentList.Add("--file");
        inicio.ArgumentList.Add(ruta);
        using var p = System.Diagnostics.Process.Start(inicio);
        if (p is not null) await p.WaitForExitAsync();
        MostrarAviso("Fondo aplicado", Path.GetFileName(ruta), p?.ExitCode == 0 ? InfoBarSeverity.Success : InfoBarSeverity.Warning);
    }
}
