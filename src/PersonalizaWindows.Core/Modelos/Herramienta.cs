namespace PersonalizaWindows.Core.Modelos;

/// <summary>Programa de terceros que la app instala (Rainmeter, Windhawk, Lively...).</summary>
public sealed record Herramienta
{
    /// <summary>Clave interna corta, p. ej. "rainmeter".</summary>
    public required string Clave { get; init; }
    public required string Nombre { get; init; }
    public required string Descripcion { get; init; }

    /// <summary>ID exacto del paquete en winget.</summary>
    public required string WingetId { get; init; }

    public required string SitioWeb { get; init; }
    public required string Licencia { get; init; }

    /// <summary>Respaldo si winget no está: instalador oficial publicado en GitHub Releases.</summary>
    public InstaladorOficial? Respaldo { get; init; }

    /// <summary>Rutas donde suele quedar el ejecutable; admite variables de entorno (%ProgramFiles%...).</summary>
    public IReadOnlyList<string> RutasEjecutable { get; init; } = [];
}

/// <summary>Cómo descargar y ejecutar en silencio el instalador oficial.</summary>
/// <param name="RepositorioGitHub">"dueño/repo" donde se publica el instalador.</param>
/// <param name="PatronArchivo">Expresión regular que identifica el .exe correcto entre los archivos de la versión.</param>
/// <param name="ArgumentosSilenciosos">Argumentos para instalar sin ventanas.</param>
public sealed record InstaladorOficial(string RepositorioGitHub, string PatronArchivo, string ArgumentosSilenciosos);
