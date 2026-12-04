using System.Text;
using System.Text.RegularExpressions;

namespace PersonalizaWindows.Core.Terminal;

/// <summary>
/// Genera el bloque que la app añade al perfil de PowerShell 7 ($PROFILE).
/// Va entre marcas para poder actualizarlo o quitarlo sin tocar lo que el usuario ya tenía.
/// </summary>
public static class PerfilPowerShell
{
    public const string Inicio = "# >>> PersonalizaWindows >>>";
    public const string Fin = "# <<< PersonalizaWindows <<<";

    private static readonly Regex BloqueExistente =
        new($@"{Regex.Escape(Inicio)}.*?{Regex.Escape(Fin)}\r?\n?", RegexOptions.Singleline | RegexOptions.CultureInvariant);

    public static string GenerarBloque(OpcionesTerminal o, string? rutaTemaOmp)
    {
        var b = new StringBuilder();
        b.AppendLine(Inicio);
        b.AppendLine("# Añadido por Personaliza Windows. Puedes borrar este bloque cuando quieras.");

        if (o.Autocompletado)
        {
            b.AppendLine("if ($Host.Name -eq 'ConsoleHost' -and (Get-Module -ListAvailable PSReadLine)) {");
            b.AppendLine("    Import-Module PSReadLine");
            b.AppendLine("    Set-PSReadLineOption -HistoryNoDuplicates -BellStyle None");
            b.AppendLine("    # Sugerencias del historial en una lista mientras escribes (flechas para elegir).");
            b.AppendLine("    # Si la salida está redirigida (scripts), PSReadLine no permite sugerencias: se ignora sin mostrar error.");
            b.AppendLine("    try { Set-PSReadLineOption -PredictionSource HistoryAndPlugin -PredictionViewStyle ListView -ErrorAction Stop } catch { }");
            b.AppendLine("    Set-PSReadLineKeyHandler -Key Tab -Function MenuComplete");
            b.AppendLine("    Set-PSReadLineKeyHandler -Key UpArrow -Function HistorySearchBackward");
            b.AppendLine("    Set-PSReadLineKeyHandler -Key DownArrow -Function HistorySearchForward");
            b.AppendLine("}");
        }

        if (o.Iconos)
            b.AppendLine("if (Get-Module -ListAvailable Terminal-Icons) { Import-Module Terminal-Icons }");

        if (o.OhMyPosh)
        {
            var config = rutaTemaOmp ?? o.TemaOhMyPosh;
            b.AppendLine("if (Get-Command oh-my-posh -ErrorAction SilentlyContinue) {");
            b.AppendLine($"    oh-my-posh init pwsh --config '{config.Replace("'", "''")}' | Invoke-Expression");
            b.AppendLine("}");
        }

        if (o.ComandosLinux)
        {
            b.AppendLine("# Comandos al estilo Linux.");
            b.AppendLine("function ll { Get-ChildItem -Force @args }");
            b.AppendLine("function touch([Parameter(Mandatory)][string]$Ruta) { if (Test-Path $Ruta) { (Get-Item $Ruta).LastWriteTime = Get-Date } else { New-Item -ItemType File $Ruta | Out-Null } }");
            b.AppendLine("function which([Parameter(Mandatory)][string]$Nombre) { (Get-Command $Nombre -ErrorAction SilentlyContinue).Source }");
            b.AppendLine("function grep { $input | Select-String @args }");
            b.AppendLine("function df { Get-PSDrive -PSProvider FileSystem }");
        }

        if (o.Fastfetch)
        {
            b.AppendLine("# Logo ASCII e información del equipo al abrir la terminal.");
            b.AppendLine("if ($Host.Name -eq 'ConsoleHost' -and -not [Console]::IsOutputRedirected -and (Get-Command fastfetch -ErrorAction SilentlyContinue)) { fastfetch }");
        }

        b.AppendLine(Fin);
        return b.ToString().ReplaceLineEndings("\r\n");
    }

    /// <summary>Pone el bloque en el perfil: reemplaza el anterior de la app o lo añade al final.</summary>
    public static string Aplicar(string? perfilActual, string bloque)
    {
        var actual = perfilActual ?? string.Empty;
        if (BloqueExistente.IsMatch(actual))
            return BloqueExistente.Replace(actual, bloque.Replace("$", "$$"), 1);
        if (actual.Length > 0 && !actual.EndsWith('\n')) actual += "\r\n";
        return actual + (actual.Length > 0 ? "\r\n" : "") + bloque;
    }

    /// <summary>Quita el bloque de la app y deja el resto del perfil intacto.</summary>
    public static string Quitar(string perfilActual) => BloqueExistente.Replace(perfilActual, string.Empty);
}
