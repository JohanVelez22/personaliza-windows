using PersonalizaWindows.Core.Configuracion;
using PersonalizaWindows.Core.Localizacion;
using PersonalizaWindows.Vistas;

namespace PersonalizaWindows;

/// <summary>Exportar e importar la configuración: de un paso (una sección) o completa, para llevarla a otro equipo.</summary>
internal static class ImportarExportar
{
    /// <summary>Guarda en un archivo lo elegido (solo la sección indicada, o todo si es null).</summary>
    public static async Task ExportarAsync(SeccionConfig? seccion)
    {
        if (Servicios.Ventana is not { } ventana) return;
        var nombre = seccion is { } s ? ConfiguracionApp.Nombre(s) : "configuracion completa";
        var selector = new Microsoft.Windows.Storage.Pickers.FileSavePicker(ventana.AppWindow.Id)
        {
            SuggestedFileName = "wolfcore-" + string.Concat(nombre.Replace(' ', '-').Split(Path.GetInvalidFileNameChars())),
        };
        selector.FileTypeChoices.Add(Idiomas.T("Configuración de WolfCore Engine"), [".json"]);
        var archivo = await selector.PickSaveFileAsync();
        if (archivo is null) return;
        var ruta = archivo.Path.EndsWith(ConfiguracionWolfCore.Extension, StringComparison.OrdinalIgnoreCase)
            ? archivo.Path
            : Path.Combine(Path.GetDirectoryName(archivo.Path)!, Path.GetFileName(archivo.Path).Split('.')[0] + ConfiguracionWolfCore.Extension);
        try
        {
            var c = ConfiguracionApp.Capturar();
            (seccion is { } sec ? c.Solo(sec) : c).Guardar(ruta);
            Servicios.Avisar($"✓ {Idiomas.T("Exportado en")} {ruta}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Servicios.Avisar($"{Idiomas.T("No se pudo exportar:")} {ex.Message}");
        }
    }

    /// <summary>
    /// Lee un archivo y pone en la app lo que trae (solo la sección indicada, o todo si es null). No instala nada:
    /// el usuario lo revisa y lo aplica con "Aplicar todo" o en cada paso. Devuelve true si cargó algo.
    /// </summary>
    public static async Task<bool> ImportarAsync(SeccionConfig? seccion)
    {
        if (Servicios.Ventana is not { } ventana) return false;
        var selector = new Microsoft.Windows.Storage.Pickers.FileOpenPicker(ventana.AppWindow.Id);
        selector.FileTypeFilter.Add(".json");
        var archivo = await selector.PickSingleFileAsync();
        if (archivo is null) return false;
        var raiz = ventana.Content.XamlRoot;
        try
        {
            var c = ConfiguracionWolfCore.Leer(archivo.Path);
            if (seccion is { } s)
            {
                if (!c.Tiene(s))
                {
                    await Ui.InformarAsync(raiz, Idiomas.T("No se pudo importar"),
                        $"{Idiomas.T("El archivo no trae esta parte:")} {ConfiguracionApp.Nombre(s)}.");
                    return false;
                }
                c = c.Solo(s);
            }
            var hecho = ConfiguracionApp.Cargar(c);
            Servicios.Avisar(hecho.Count == 0
                ? Idiomas.T("El archivo no traía nada que se pueda usar en este equipo.")
                : $"✓ {Idiomas.T("Importado:")} {string.Join(", ", hecho)}. {Idiomas.T("Revísalo y pulsa «Aplicar todo» para ponerlo.")}");
            return hecho.Count > 0;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            await Ui.InformarAsync(raiz, Idiomas.T("No se pudo importar"), ex.Message);
            return false;
        }
    }
}
