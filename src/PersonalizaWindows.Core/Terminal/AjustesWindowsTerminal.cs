using System.Text.Json;
using System.Text.Json.Nodes;

namespace PersonalizaWindows.Core.Terminal;

/// <summary>Modifica el settings.json de Windows Terminal conservando el resto de la configuración del usuario.</summary>
public static class AjustesWindowsTerminal
{
    /// <summary>GUID fijo del perfil "PowerShell" (7) que crea Windows Terminal.</summary>
    public const string GuidPowerShell7 = "{574e775e-4f2a-5b96-ac1e-a2962a402336}";
    public const string FuenteNerd = "MesloLGM Nerd Font";

    /// <summary>Rutas de settings.json: versión de la Tienda/winget, Preview y versión sin paquete.</summary>
    public static IReadOnlyList<string> RutasPosibles { get; } =
    [
        @"%LOCALAPPDATA%\Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json",
        @"%LOCALAPPDATA%\Packages\Microsoft.WindowsTerminalPreview_8wekyb3d8bbwe\LocalState\settings.json",
        @"%LOCALAPPDATA%\Microsoft\Windows Terminal\settings.json",
    ];

    private static readonly JsonDocumentOptions Lectura = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static readonly JsonSerializerOptions Escritura = new() { WriteIndented = true };

    /// <param name="json">Contenido actual, o null si la terminal aún no creó su archivo.</param>
    /// <param name="hayPowerShell7">Solo se pone PowerShell 7 como perfil por defecto si está instalado.</param>
    public static string Aplicar(string? json, OpcionesTerminal o, bool hayPowerShell7)
    {
        var raiz = string.IsNullOrWhiteSpace(json)
            ? new JsonObject()
            : JsonNode.Parse(json, documentOptions: Lectura) as JsonObject
              ?? throw new InvalidOperationException("settings.json de Windows Terminal no es un objeto JSON.");

        var perfiles = raiz["profiles"] switch
        {
            JsonObject obj => obj,
            // Formato antiguo: "profiles" era directamente la lista.
            JsonArray lista => Envolver(raiz, lista),
            _ => (JsonObject)(raiz["profiles"] = new JsonObject()),
        };
        var defaults = perfiles["defaults"] as JsonObject ?? (JsonObject)(perfiles["defaults"] = new JsonObject());

        if (o.Acrilico)
        {
            defaults["opacity"] = Math.Clamp(o.Opacidad, 30, 100);
            defaults["useAcrylic"] = true;
            raiz["useAcrylicInTabRow"] = true;
        }
        else
        {
            defaults.Remove("useAcrylic");
            defaults["opacity"] = 100;
        }

        if (o.FuenteNerd)
        {
            var fuente = defaults["font"] as JsonObject ?? (JsonObject)(defaults["font"] = new JsonObject());
            fuente["face"] = Fuentes.CatalogoFuentes.Buscar(o.FuenteTerminal)?.Familia ?? FuenteNerd;
        }

        if (o.InstalarPowerShell7 && hayPowerShell7)
            raiz["defaultProfile"] = GuidPowerShell7;

        return raiz.ToJsonString(Escritura);
    }

    private static JsonObject Envolver(JsonObject raiz, JsonArray lista)
    {
        raiz.Remove("profiles");
        var nuevo = new JsonObject { ["list"] = lista };
        raiz["profiles"] = nuevo;
        return nuevo;
    }
}
