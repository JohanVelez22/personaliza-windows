using System.Text.Json;
using System.Text.Json.Serialization;
using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Plantillas;
using PersonalizaWindows.Core.Terminal;
using PersonalizaWindows.Core.Windows;

namespace PersonalizaWindows.Core.Configuracion;

/// <summary>Partes de la configuración que se pueden exportar o importar por separado (una por paso del asistente).</summary>
public enum SeccionConfig { Plantilla, Fondo, Barra, Widgets, Cursores, Terminal, Avanzado, Windows, Apariencia, PlantillasPropias }

public sealed record ConfigCursores(string? Paquete, string Tamano);

/// <summary>Lo elegido en el paso Avanzado (sin propiedades de solo lectura, para que se lea y escriba igual).</summary>
public sealed record ConfigAvanzado(bool Sandbox, bool Wsl, string Distro, List<string> HerramientasLinux, bool LogoAlAbrirLinux,
    string Shell, string TemaZsh, string TemaBash, string TemaOhMyPosh)
{
    public static ConfigAvanzado Desde(OpcionesAvanzadas o) =>
        new(o.Sandbox, o.Wsl, o.Distro, [.. o.HerramientasLinux], o.LogoAlAbrirLinux, o.Shell.ToString(), o.TemaZsh, o.TemaBash, o.TemaOhMyPosh);

    public void Aplicar(OpcionesAvanzadas o)
    {
        o.Sandbox = Sandbox;
        o.Wsl = Wsl;
        if (CatalogoDistros.EsValido(Distro)) o.Distro = Distro;
        o.HerramientasLinux.Clear();
        foreach (var h in HerramientasLinux.Where(h => CatalogoLinux.Todas.Any(x => x.Id == h))) o.HerramientasLinux.Add(h);
        o.LogoAlAbrirLinux = LogoAlAbrirLinux;
        if (Enum.TryParse<ShellLinux>(Shell, out var s) && Enum.IsDefined(s)) o.Shell = s;
        if (ConfiguracionWolfCore.Seguro(TemaZsh)) o.TemaZsh = TemaZsh;
        if (ConfiguracionWolfCore.Seguro(TemaBash)) o.TemaBash = TemaBash;
        if (ConfiguracionWolfCore.Seguro(TemaOhMyPosh)) o.TemaOhMyPosh = TemaOhMyPosh;
    }
}

/// <summary>
/// Toda la configuración de WolfCore en un archivo (.wolfcore-config.json): lo que se eligió en cada paso,
/// la apariencia de la app y las plantillas propias. Sirve para llevarla a otro equipo: se importa y se aplica.
/// Cada sección es opcional: un archivo puede traer solo una (p. ej. solo los cursores).
/// </summary>
public sealed class ConfiguracionWolfCore
{
    public const string Formato = "wolfcore-configuracion";
    public const string Extension = ".wolfcore-config.json";
    public const int TamanoMaximo = 1024 * 1024;

    public string Tipo { get; set; } = Formato;
    public int Version { get; set; } = 1;
    public DateTimeOffset Fecha { get; set; } = DateTimeOffset.Now;

    public string? Plantilla { get; set; }
    public string? PlantillaPropia { get; set; }
    public string? Fondo { get; set; }
    public List<string>? EstilosWindhawk { get; set; }
    public List<string>? Skins { get; set; }
    public ConfigCursores? Cursores { get; set; }
    public OpcionesTerminal? Terminal { get; set; }
    public ConfigAvanzado? Avanzado { get; set; }
    public OpcionesWindows? Windows { get; set; }
    public Dictionary<string, JsonElement>? Apariencia { get; set; }
    public List<PlantillaPropia>? PlantillasPropias { get; set; }

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    /// <summary>Secciones que trae este archivo.</summary>
    [JsonIgnore]
    public IReadOnlyList<SeccionConfig> Secciones => Enum.GetValues<SeccionConfig>().Where(Tiene).ToList();

    public bool Tiene(SeccionConfig s) => s switch
    {
        SeccionConfig.Plantilla => Plantilla is not null || PlantillaPropia is not null,
        SeccionConfig.Fondo => Fondo is not null,
        SeccionConfig.Barra => EstilosWindhawk is not null,
        SeccionConfig.Widgets => Skins is not null,
        SeccionConfig.Cursores => Cursores is not null,
        SeccionConfig.Terminal => Terminal is not null,
        SeccionConfig.Avanzado => Avanzado is not null,
        SeccionConfig.Windows => Windows is not null,
        SeccionConfig.Apariencia => Apariencia is not null,
        SeccionConfig.PlantillasPropias => PlantillasPropias is not null,
        _ => false,
    };

    /// <summary>Copia con solo una sección (para exportar o importar un paso).</summary>
    public ConfiguracionWolfCore Solo(SeccionConfig s) => new()
    {
        Fecha = Fecha,
        Plantilla = s == SeccionConfig.Plantilla ? Plantilla : null,
        PlantillaPropia = s == SeccionConfig.Plantilla ? PlantillaPropia : null,
        PlantillasPropias = s is SeccionConfig.Plantilla or SeccionConfig.PlantillasPropias ? PlantillasPropias : null,
        Fondo = s == SeccionConfig.Fondo ? Fondo : null,
        EstilosWindhawk = s == SeccionConfig.Barra ? EstilosWindhawk : null,
        Skins = s == SeccionConfig.Widgets ? Skins : null,
        Cursores = s == SeccionConfig.Cursores ? Cursores : null,
        Terminal = s == SeccionConfig.Terminal ? Terminal : null,
        Avanzado = s == SeccionConfig.Avanzado ? Avanzado : null,
        Windows = s == SeccionConfig.Windows ? Windows : null,
        Apariencia = s == SeccionConfig.Apariencia ? Apariencia : null,
    };

    /// <summary>Nombres y claves: letras, números y signos sencillos, sin comillas ni caracteres de control.</summary>
    public static bool Seguro(string? t) =>
        t is { Length: > 0 and <= 80 } && !t.Contains("..") && t.All(c => char.IsLetterOrDigit(c) || " ._-+/()&'".Contains(c));

    public string ATexto() => JsonSerializer.Serialize(this, Json);

    public void Guardar(string ruta) => File.WriteAllText(ruta, ATexto());

    /// <summary>Lee y valida un archivo. Lanza <see cref="ArgumentException"/> si no es una configuración de WolfCore válida.</summary>
    public static ConfiguracionWolfCore Leer(string ruta)
    {
        if (new FileInfo(ruta).Length > TamanoMaximo) throw new ArgumentException("El archivo es demasiado grande para ser una configuración.");
        return DesdeTexto(File.ReadAllText(ruta));
    }

    public static ConfiguracionWolfCore DesdeTexto(string texto)
    {
        ConfiguracionWolfCore? c;
        try
        {
            c = JsonSerializer.Deserialize<ConfiguracionWolfCore>(texto, Json);
        }
        catch (JsonException ex)
        {
            throw new ArgumentException("El archivo no es una configuración de WolfCore: " + ex.Message);
        }
        if (c is null || c.Tipo != Formato) throw new ArgumentException("El archivo no es una configuración de WolfCore.");
        if (c.Version > 1) throw new ArgumentException("La configuración es de una versión más nueva de WolfCore. Actualiza la app.");
        var errores = new List<string>();
        foreach (var t in new[] { c.Plantilla, c.PlantillaPropia, c.Fondo, c.Cursores?.Paquete, c.Cursores?.Tamano })
            if (t is not null && !Seguro(t)) errores.Add($"Valor no válido: {t}");
        foreach (var t in (c.EstilosWindhawk ?? []).Concat(c.Skins ?? []))
            if (!Seguro(t)) errores.Add($"Valor no válido: {t}");
        foreach (var p in c.PlantillasPropias ?? []) errores.AddRange(p.Validar());
        if (c.Terminal is { } term && !Seguro(term.TemaOhMyPosh)) errores.Add("Tema de Oh My Posh no válido.");
        if (errores.Count > 0) throw new ArgumentException(string.Join(" ", errores));
        if (c.Terminal is { } o) o.Opacidad = Math.Clamp(o.Opacidad, 30, 100);
        return c;
    }
}
