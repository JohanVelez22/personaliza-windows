namespace PersonalizaWindows.Core.Sistema;

/// <summary>Acceso mínimo a disco y variables de entorno, abstraído para las pruebas.</summary>
public interface ISistemaArchivos
{
    bool ExisteArchivo(string ruta);
    bool ExisteCarpeta(string ruta);
    string ExpandirVariables(string ruta);
    string CarpetaTemporal();
    string? LeerTexto(string ruta);
    void CrearCarpeta(string ruta);

    /// <summary>Escribe el archivo; si ya existía, guarda antes una copia "*.respaldo-personaliza-AAAAMMDD-HHMMSS".</summary>
    void EscribirConRespaldo(string ruta, string contenido);
}

public sealed class SistemaArchivos : ISistemaArchivos
{
    public bool ExisteArchivo(string ruta) => File.Exists(ruta);
    public bool ExisteCarpeta(string ruta) => Directory.Exists(ruta);
    public string ExpandirVariables(string ruta) => Environment.ExpandEnvironmentVariables(ruta);

    public string CarpetaTemporal()
    {
        var carpeta = Path.Combine(Path.GetTempPath(), "PersonalizaWindows");
        Directory.CreateDirectory(carpeta);
        return carpeta;
    }

    public void CrearCarpeta(string ruta) => Directory.CreateDirectory(ruta);

    public string? LeerTexto(string ruta) => File.Exists(ruta) ? File.ReadAllText(ruta) : null;

    public void EscribirConRespaldo(string ruta, string contenido)
    {
        var carpeta = Path.GetDirectoryName(ruta);
        if (!string.IsNullOrEmpty(carpeta)) Directory.CreateDirectory(carpeta);
        if (File.Exists(ruta))
            File.Copy(ruta, $"{ruta}.respaldo-personaliza-{DateTime.Now:yyyyMMdd-HHmmss}", overwrite: true);

        // Se escribe en un temporal y se reemplaza, para no dejar un archivo a medias si algo falla.
        var temporal = ruta + ".tmp-personaliza";
        File.WriteAllText(temporal, contenido, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        File.Move(temporal, ruta, overwrite: true);
    }
}
