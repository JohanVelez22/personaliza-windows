namespace PersonalizaWindows;

/// <summary>
/// Modo sin ventana que usa el desinstalador:
/// WolfCoreEngine.exe --desinstalar [--restaurar] [--quitar-programas]
/// Con --restaurar vuelve al punto "Original" (antes de usar WolfCore) y desactiva los estilos de Windhawk añadidos;
/// con --quitar-programas desinstala los programas del catálogo que no estaban antes.
/// Al final borra los datos de la app salvo las plantillas propias (y los cursores si siguen en uso).
/// </summary>
internal static class Desinstalacion
{
    public static async Task<int> EjecutarAsync(string[] argumentos)
    {
        var restaurar = argumentos.Contains("--restaurar");
        var programas = argumentos.Contains("--quitar-programas");
        var registro = new List<string> { $"Desinstalación {DateTime.Now:g} (restaurar={restaurar}, programas={programas})" };
        try
        {
            if (restaurar || programas)
            {
                if (Servicios.Puntos.Original is { } original)
                    registro.AddRange(await Servicios.RestaurarAsync(original, ajustes: restaurar, quitarEstilos: restaurar, quitarProgramas: programas));
                else
                    registro.Add("No hay punto original: WolfCore no llegó a cambiar nada.");
            }
            Limpiar(registro);
        }
        catch (Exception ex)
        {
            registro.Add("Error: " + ex);
        }
        File.WriteAllLines(Path.Combine(Path.GetTempPath(), "WolfCore-desinstalacion.txt"), registro);
        return 0;
    }

    /// <summary>Borra %LOCALAPPDATA%\PersonalizaWindows salvo plantillas.json y los cursores en uso.</summary>
    private static void Limpiar(List<string> registro)
    {
        var carpeta = Servicios.CarpetaDatos;
        if (!Directory.Exists(carpeta)) return;
        var cursoresEnUso = Servicios.CursoresActivos is not null;
        foreach (var entrada in Directory.EnumerateFileSystemEntries(carpeta))
        {
            var nombre = Path.GetFileName(entrada);
            if (nombre.Equals("plantillas.json", StringComparison.OrdinalIgnoreCase)) continue;
            if (cursoresEnUso && nombre.Equals("Cursores", StringComparison.OrdinalIgnoreCase))
            {
                registro.Add("Se conservan los cursores porque siguen en uso.");
                continue;
            }
            try
            {
                if (Directory.Exists(entrada)) Directory.Delete(entrada, recursive: true);
                else File.Delete(entrada);
            }
            catch (Exception ex)
            {
                registro.Add($"No se pudo borrar {nombre}: {ex.Message}");
            }
        }
    }
}
