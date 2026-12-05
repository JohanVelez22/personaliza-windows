using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using PersonalizaWindows.Core.Apariencia;
using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Fondos;
using PersonalizaWindows.Core.Rainmeter;
using PersonalizaWindows.Core.Terminal;
using PersonalizaWindows.Core.Windows;

namespace PersonalizaWindows.Core.Plantillas;

/// <summary>
/// Plantilla creada por el usuario: guarda todo lo elegido en el asistente (fondo, widgets, terminal,
/// Windows, Linux y tema de la app) para volver a aplicarlo o compartirlo como archivo .wolfcore.json.
/// </summary>
public sealed record PlantillaPropia
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Nombre { get; init; } = "Mi plantilla";
    public string Descripcion { get; init; } = "";
    public string ColorDesde { get; init; } = "#4FC3F7";
    public string ColorHasta { get; init; } = "#1B3A5B";
    /// <summary>Plantilla del catálogo de la que partió, si la hay.</summary>
    public string? Base { get; init; }
    public string? Fondo { get; init; }
    public List<string> Skins { get; init; } = [];

    // Terminal
    public bool OhMyPosh { get; init; } = true;
    public string TemaOhMyPosh { get; init; } = TemasOhMyPosh.Todos[0].Id;
    public bool Fastfetch { get; init; } = true;
    public bool Acrilico { get; init; } = true;
    public int Opacidad { get; init; } = 80;

    // Windows
    public bool ModoOscuro { get; init; } = true;
    public bool Transparencias { get; init; } = true;
    public bool BarraTransparente { get; init; } = true;
    public bool AcentoEnBarra { get; init; }

    // Avanzado
    public bool Sandbox { get; init; }
    public bool Wsl { get; init; }
    public string Distro { get; init; } = CatalogoDistros.PorDefecto;
    public List<string> HerramientasLinux { get; init; } = [];

    /// <summary>Tema de la app que va con la plantilla.</summary>
    public string? TemaApp { get; init; }

    // Añadidos en v0.7 (opcionales: los archivos de versiones anteriores siguen sirviendo).
    public string? FuenteTerminal { get; init; }
    public string? ShellLinux { get; init; }
    public string? TemaZsh { get; init; }
    public string? TemaBash { get; init; }
    /// <summary>Paquete de cursores (id del catálogo) y tamaño.</summary>
    public string? Cursores { get; init; }
    public string? TamanoCursores { get; init; }
    /// <summary>Estilos de Windhawk (claves del catálogo).</summary>
    public List<string>? EstilosWindhawk { get; init; }

    public DateTimeOffset Modificada { get; init; } = DateTimeOffset.Now;

    /// <summary>Guarda lo que está elegido ahora mismo en el asistente.</summary>
    public static PlantillaPropia Desde(string nombre, OpcionesTerminal t, OpcionesWindows w, IEnumerable<string> skins,
        OpcionesAvanzadas a, string? fondo, string? temaApp, string? basePlantilla = null,
        string? cursores = null, string? tamanoCursores = null, IEnumerable<string>? estilosWindhawk = null)
    {
        var tema = CatalogoTemas.Buscar(temaApp);
        var desde = basePlantilla is null ? null : CatalogoPlantillas.Todas.FirstOrDefault(p => p.Nombre == basePlantilla);
        return new()
        {
            Nombre = nombre.Trim(),
            Base = desde?.Nombre,
            ColorDesde = desde?.ColorDesde ?? tema?.Acento ?? "#4FC3F7",
            ColorHasta = desde?.ColorHasta ?? tema?.Degradado[^1] ?? "#1B3A5B",
            Fondo = fondo,
            Skins = [.. skins],
            OhMyPosh = t.OhMyPosh, TemaOhMyPosh = t.TemaOhMyPosh, Fastfetch = t.Fastfetch, Acrilico = t.Acrilico, Opacidad = t.Opacidad,
            ModoOscuro = w.ModoOscuro, Transparencias = w.Transparencias, BarraTransparente = w.BarraTransparente, AcentoEnBarra = w.AcentoEnBarra,
            Sandbox = a.Sandbox, Wsl = a.Wsl, Distro = a.Distro, HerramientasLinux = [.. a.HerramientasLinux],
            TemaApp = tema?.Clave,
            FuenteTerminal = t.FuenteTerminal, ShellLinux = a.Shell.ToString(), TemaZsh = a.TemaZsh, TemaBash = a.TemaBash,
            Cursores = cursores, TamanoCursores = tamanoCursores,
            EstilosWindhawk = estilosWindhawk?.ToList() is { Count: > 0 } w2 ? w2 : null,
        };
    }

    /// <summary>Copia la plantilla en las opciones de cada paso. Devuelve la clave del fondo (o null).</summary>
    public string? Aplicar(OpcionesTerminal t, OpcionesWindows w, ISet<string> skins, OpcionesAvanzadas a)
    {
        skins.Clear();
        foreach (var s in Skins) skins.Add(s);
        t.OhMyPosh = OhMyPosh; t.TemaOhMyPosh = TemaOhMyPosh; t.Fastfetch = Fastfetch; t.Acrilico = Acrilico;
        t.Opacidad = Math.Clamp(Opacidad, 30, 100);
        w.ModoOscuro = ModoOscuro; w.Transparencias = Transparencias; w.BarraTransparente = BarraTransparente; w.AcentoEnBarra = AcentoEnBarra;
        a.Sandbox = Sandbox; a.Wsl = Wsl; a.Distro = Distro;
        a.HerramientasLinux.Clear();
        foreach (var h in HerramientasLinux) a.HerramientasLinux.Add(h);
        if (FuenteTerminal is not null) t.FuenteTerminal = FuenteTerminal;
        if (Enum.TryParse<PersonalizaWindows.Core.Avanzado.ShellLinux>(ShellLinux, out var shell)) a.Shell = shell;
        if (TemaZsh is not null) a.TemaZsh = TemaZsh;
        if (TemaBash is not null) a.TemaBash = TemaBash;
        return Fondo;
    }

    private static readonly Regex Hex = new("^#[0-9A-Fa-f]{6}$");

    /// <summary>Problemas que impiden usarla (vacío si está bien). Protege también al importar archivos ajenos.</summary>
    public IReadOnlyList<string> Validar()
    {
        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(Nombre)) e.Add("Ponle un nombre.");
        else if (Nombre.Length > 40) e.Add("El nombre puede tener hasta 40 letras.");
        if (Skins is null || HerramientasLinux is null || Descripcion is null || Distro is null || TemaOhMyPosh is null)
            return ["El archivo de la plantilla está incompleto."];
        if (Descripcion.Length > 200) e.Add("La descripción puede tener hasta 200 letras.");
        if (!Hex.IsMatch(ColorDesde ?? "") || !Hex.IsMatch(ColorHasta ?? "")) e.Add("Los colores deben ser #RRGGBB.");
        if (Fondo is not null && CatalogoFondos.Todos.All(f => f.Clave != Fondo)) e.Add($"El fondo \"{Fondo}\" no existe en esta versión.");
        foreach (var s in Skins ?? []) if (CatalogoSkins.Todas.All(x => x.Clave != s)) e.Add($"La skin \"{s}\" no existe en esta versión.");
        if (Skins?.Count > 8) e.Add("Como máximo 8 widgets.");
        if (TemasOhMyPosh.Todos.All(x => x.Id != TemaOhMyPosh)) e.Add($"El tema de terminal \"{TemaOhMyPosh}\" no existe.");
        foreach (var h in HerramientasLinux ?? []) if (CatalogoLinux.Todas.All(x => x.Id != h)) e.Add($"La herramienta \"{h}\" no existe.");
        try { CatalogoDistros.Validar(Distro); } catch (ArgumentException) { e.Add("Nombre de distribución no válido."); }
        if (TemaApp is not null && CatalogoTemas.Buscar(TemaApp) is null) e.Add($"El tema de la app \"{TemaApp}\" no existe.");
        if (FuenteTerminal is not null && Fuentes.CatalogoFuentes.Buscar(FuenteTerminal) is null) e.Add($"La fuente \"{FuenteTerminal}\" no existe.");
        if (ShellLinux is not null && !Enum.TryParse<PersonalizaWindows.Core.Avanzado.ShellLinux>(ShellLinux, out _)) e.Add("Shell de Linux no válido.");
        if (TemaZsh is not null && CatalogoShells.TemasZsh.All(x => x.Id != TemaZsh)) e.Add($"El tema de zsh \"{TemaZsh}\" no existe.");
        if (TemaBash is not null && CatalogoShells.TemasBash.All(x => x.Id != TemaBash)) e.Add($"El tema de bash \"{TemaBash}\" no existe.");
        if (Cursores is not null && PersonalizaWindows.Core.Cursores.CatalogoCursores.Buscar(Cursores) is null) e.Add($"Los cursores \"{Cursores}\" no existen.");
        if (TamanoCursores is not null && !Enum.TryParse<PersonalizaWindows.Core.Cursores.TamanoCursor>(TamanoCursores, out _)) e.Add("Tamaño de cursor no válido.");
        foreach (var w in EstilosWindhawk ?? []) if (PersonalizaWindows.Core.Windhawk.CatalogoWindhawk.Buscar(w) is null) e.Add($"El estilo \"{w}\" no existe.");
        if (EstilosWindhawk?.Count > 20) e.Add("Demasiados estilos.");
        return e;
    }
}

/// <summary>Guarda las plantillas propias en %LOCALAPPDATA%\…\plantillas.json y las importa/exporta.</summary>
public sealed class AlmacenPlantillas(string ruta)
{
    public const string Extension = ".wolfcore.json";
    public const string Formato = "wolfcore-plantilla";
    public const int TamanoMaximo = 64 * 1024;

    private static readonly JsonSerializerOptions Opciones = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private sealed record Archivo(string Formato, int Version, List<PlantillaPropia> Plantillas);

    public IReadOnlyList<PlantillaPropia> Listar()
    {
        try
        {
            if (!File.Exists(ruta)) return [];
            var a = JsonSerializer.Deserialize<Archivo>(File.ReadAllText(ruta), Opciones);
            return a?.Plantillas.Where(p => p.Validar().Count == 0).OrderBy(p => p.Nombre, StringComparer.CurrentCultureIgnoreCase).ToList() ?? [];
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return [];
        }
    }

    public PlantillaPropia? Buscar(string id) => Listar().FirstOrDefault(p => p.Id == id);

    /// <summary>Crea o actualiza (mismo Id). Lanza ArgumentException si no es válida o el nombre ya está usado.</summary>
    public PlantillaPropia Guardar(PlantillaPropia p)
    {
        var errores = p.Validar();
        if (errores.Count > 0) throw new ArgumentException(string.Join(" ", errores));
        var todas = Listar().ToList();
        if (todas.Any(x => x.Id != p.Id && string.Equals(x.Nombre, p.Nombre.Trim(), StringComparison.CurrentCultureIgnoreCase))
            || CatalogoPlantillas.Todas.Any(x => string.Equals(x.Nombre, p.Nombre.Trim(), StringComparison.CurrentCultureIgnoreCase)))
            throw new ArgumentException($"Ya hay una plantilla llamada \"{p.Nombre.Trim()}\".");
        var guardada = p with { Nombre = p.Nombre.Trim(), Modificada = DateTimeOffset.Now };
        todas.RemoveAll(x => x.Id == p.Id);
        todas.Add(guardada);
        Escribir(todas);
        return guardada;
    }

    public bool Eliminar(string id)
    {
        var todas = Listar().ToList();
        if (todas.RemoveAll(x => x.Id == id) == 0) return false;
        Escribir(todas);
        return true;
    }

    public PlantillaPropia Duplicar(string id)
    {
        var p = Buscar(id) ?? throw new ArgumentException("No existe esa plantilla.", nameof(id));
        return Guardar(p with { Id = Guid.NewGuid().ToString("N"), Nombre = NombreLibre($"{p.Nombre} (copia)") });
    }

    /// <summary>Escribe la plantilla en un archivo para compartirla.</summary>
    public void Exportar(PlantillaPropia p, string destino) =>
        File.WriteAllText(destino, JsonSerializer.Serialize(new Archivo(Formato, 1, [p]), Opciones));

    /// <summary>Lee un archivo exportado. Comprueba tamaño, formato y contenido; le da un Id nuevo y un nombre libre.</summary>
    public PlantillaPropia Importar(string origen)
    {
        var info = new FileInfo(origen);
        if (!info.Exists) throw new ArgumentException("No se encontró el archivo.");
        if (info.Length > TamanoMaximo) throw new ArgumentException("El archivo es demasiado grande para ser una plantilla.");
        Archivo? a;
        try { a = JsonSerializer.Deserialize<Archivo>(File.ReadAllText(origen), Opciones); }
        catch (JsonException) { throw new ArgumentException("El archivo no es una plantilla válida."); }
        if (a is null || a.Formato != Formato || a.Plantillas is not { Count: 1 })
            throw new ArgumentException("El archivo no es una plantilla de WolfCore Engine.");
        var p = a.Plantillas[0];
        var errores = p.Validar();
        if (errores.Count > 0) throw new ArgumentException("La plantilla tiene problemas: " + string.Join(" ", errores));
        return Guardar(p with { Id = Guid.NewGuid().ToString("N"), Nombre = NombreLibre(p.Nombre.Trim()) });
    }

    /// <summary>Añade una plantilla que viene en una configuración: si ya existe (mismo Id) se actualiza; si no, con un nombre libre.</summary>
    public PlantillaPropia Incorporar(PlantillaPropia p)
    {
        var existente = Buscar(p.Id);
        return existente is not null
            ? Guardar(p with { Nombre = existente.Nombre })
            : Guardar(p with { Nombre = NombreLibre(p.Nombre.Trim()) });
    }

    /// <summary>Nombre que no choca con otra plantilla: "X", "X (2)", "X (3)"…</summary>
    public string NombreLibre(string nombre)
    {
        var usados = Listar().Select(p => p.Nombre).Concat(CatalogoPlantillas.Todas.Select(p => p.Nombre))
            .ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        if (nombre.Length > 34) nombre = nombre[..34].TrimEnd();
        if (!usados.Contains(nombre)) return nombre;
        for (var i = 2; ; i++)
            if (!usados.Contains($"{nombre} ({i})")) return $"{nombre} ({i})";
    }

    private void Escribir(List<PlantillaPropia> todas)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ruta))!);
        var temporal = ruta + ".tmp";
        File.WriteAllText(temporal, JsonSerializer.Serialize(new Archivo(Formato, 1, todas), Opciones));
        File.Move(temporal, ruta, overwrite: true); // escritura atómica: nunca queda un archivo a medias
    }
}
