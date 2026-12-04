using System.Text.Json;

namespace PersonalizaWindows;

public enum TemaApp { Sistema, Claro, Oscuro }

public enum FondoVentana { Mica, MicaAlt, Acrilico }

/// <summary>Preferencias de la propia app, guardadas en %LOCALAPPDATA%\PersonalizaWindows\preferencias.json.</summary>
internal sealed class Preferencias
{
    public TemaApp Tema { get; set; } = TemaApp.Sistema;
    public FondoVentana Fondo { get; set; } = FondoVentana.Mica;

    private static string Ruta => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PersonalizaWindows", "preferencias.json");

    public static Preferencias Cargar()
    {
        try
        {
            return File.Exists(Ruta)
                ? JsonSerializer.Deserialize<Preferencias>(File.ReadAllText(Ruta)) ?? new()
                : new();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return new();
        }
    }

    public void Guardar()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Ruta)!);
            File.WriteAllText(Ruta, JsonSerializer.Serialize(this));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // No guardar preferencias no debe romper la app.
        }
    }
}
