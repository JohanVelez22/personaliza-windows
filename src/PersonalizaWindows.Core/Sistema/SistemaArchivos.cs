namespace PersonalizaWindows.Core.Sistema;

/// <summary>Acceso mínimo a disco y variables de entorno, abstraído para las pruebas.</summary>
public interface ISistemaArchivos
{
    bool ExisteArchivo(string ruta);
    string ExpandirVariables(string ruta);
    string CarpetaTemporal();
}

public sealed class SistemaArchivos : ISistemaArchivos
{
    public bool ExisteArchivo(string ruta) => File.Exists(ruta);
    public string ExpandirVariables(string ruta) => Environment.ExpandEnvironmentVariables(ruta);
    public string CarpetaTemporal()
    {
        var carpeta = Path.Combine(Path.GetTempPath(), "PersonalizaWindows");
        Directory.CreateDirectory(carpeta);
        return carpeta;
    }
}
