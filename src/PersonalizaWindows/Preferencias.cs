using System.Text.Json;

namespace PersonalizaWindows;

public enum TemaApp { Sistema, Claro, Oscuro }

public enum FondoVentana { Mica, MicaAlt, Acrilico }

/// <summary>Preferencias de la propia app, guardadas en %LOCALAPPDATA%\PersonalizaWindows\preferencias.json.</summary>
internal sealed class Preferencias
{
    public TemaApp Tema { get; set; } = TemaApp.Sistema;
    public FondoVentana Fondo { get; set; } = FondoVentana.Mica;

    /// <summary>Tema de colores de la app (clave de CatalogoTemas, o "sistema" para el acento de Windows).</summary>
    public string TemaVisual { get; set; } = Core.Apariencia.CatalogoTemas.ClavePorDefecto;

    /// <summary>Al elegir una plantilla, la app se viste con el tema que va con ella.</summary>
    public bool TemaSiguePlantilla { get; set; } = true;

    /// <summary>Opacidad del degradado sobre el vidrio (0.3 sutil … 1 intenso).</summary>
    public double Intensidad { get; set; } = 0.85;

    /// <summary>Idioma de la app (es, en, pt, fr, de). Null: el de Windows si está disponible, si no español.</summary>
    public string? Idioma { get; set; }

    private static string Ruta => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PersonalizaWindows", "preferencias.json");

    public static Preferencias Cargar()
    {
        try
        {
            var p = File.Exists(Ruta) ? JsonSerializer.Deserialize<Preferencias>(File.ReadAllText(Ruta)) ?? new() : new();
            // Un archivo editado a mano o de otra versión no debe romper la página de Apariencia.
            if (!Enum.IsDefined(p.Tema)) p.Tema = TemaApp.Sistema;
            if (!Enum.IsDefined(p.Fondo)) p.Fondo = default;
            if (p.Idioma is not null && !Core.Localizacion.Idiomas.Existe(p.Idioma)) p.Idioma = null;
            p.Intensidad = double.IsFinite(p.Intensidad) ? Math.Clamp(p.Intensidad, 0.3, 1) : 1;
            return p;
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
