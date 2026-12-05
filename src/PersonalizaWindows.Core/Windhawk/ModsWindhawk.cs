using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Windhawk;

/// <summary>Un mod de Windhawk y los ajustes con que se deja (clave plana → valor), tal como los acepta windhawk-cli.</summary>
public sealed record ModWindhawk(string Id, IReadOnlyDictionary<string, string> Ajustes)
{
    public ModWindhawk(string id) : this(id, new Dictionary<string, string>()) { }
}

/// <summary>
/// Un "estilo" listo para aplicar con un clic: uno o varios mods con su tema.
/// <paramref name="Zona"/> agrupa los estilos que cambian la misma parte de Windows (solo uno por zona).
/// </summary>
public sealed record EstiloWindhawk(
    string Clave, string Nombre, string Descripcion, string Zona,
    IReadOnlyList<ModWindhawk> Mods, string Autor, string? Vista = null, bool NecesitaTransparencia = false);

/// <summary>Estilos curados de Windhawk. Los mods son de código abierto (MIT salvo que digan otra cosa) y se bajan del catálogo oficial.</summary>
public static partial class CatalogoWindhawk
{
    /// <summary>Windhawk 2.0 trae windhawk-cli, que permite instalar mods sin abrir Windhawk. Versión fijada y verificada por huella.</summary>
    public const string VersionCli = "2.0.0-beta.1";
    public const string UrlInstalador = "https://github.com/ramensoftware/windhawk/releases/download/2.0.0-beta.1/windhawk_setup.exe";
    public const string Sha256Instalador = "c1b437e0a4684966aafa19a61f74994d069f72d602df273d7ebf7b6bc0fce4f4";
    public const long TamanoInstalador = 18_638_520;

    public const string Explorador = "Explorador de archivos";
    public const string Barra = "Barra de tareas";
    public const string Inicio = "Menú Inicio";
    public const string Extras = "Extras";

    private const string Guia = "https://raw.githubusercontent.com/ramensoftware/";
    private static string VistaTema(string guia, string tema) => $"{Guia}{guia}/main/Themes/{Uri.EscapeDataString(tema)}/screenshot.png";

    private static ModWindhawk Tema(string mod, string tema) => new(mod, new Dictionary<string, string> { ["theme"] = tema });

    public static IReadOnlyList<EstiloWindhawk> Estilos { get; } =
    [
        new("explorador-translucido", "Explorador translúcido",
            "Ventanas del Explorador con fondo de vidrio difuminado, también en menús y cuadros de diálogo.",
            Explorador, [new("translucent-windows"), Tema("windows-11-file-explorer-styler", "Translucent Explorer11")],
            "Undisputed00x y m417z", VistaTema("windows-11-file-explorer-styling-guide", "Translucent Explorer11"), NecesitaTransparencia: true),
        new("explorador-liquid-glass", "Explorador Liquid Glass",
            "Barra de direcciones y pestañas flotantes con efecto de cristal líquido.",
            Explorador, [Tema("windows-11-file-explorer-styler", "LiquidGlass")],
            "m417z y colaboradores", VistaTema("windows-11-file-explorer-styling-guide", "LiquidGlass"), NecesitaTransparencia: true),
        new("explorador-windowglass", "Explorador WindowGlass",
            "Explorador de vidrio con bordes suaves, a juego con la barra WindowGlass.",
            Explorador, [Tema("windows-11-file-explorer-styler", "WindowGlass")],
            "m417z y colaboradores", VistaTema("windows-11-file-explorer-styling-guide", "WindowGlass"), NecesitaTransparencia: true),

        new("barra-translucida", "Barra translúcida",
            "La barra de tareas se vuelve transparente y deja ver el fondo.",
            Barra, [Tema("windows-11-taskbar-styler", "TranslucentTaskbar")],
            "m417z y colaboradores", VistaTema("windows-11-taskbar-styling-guide", "TranslucentTaskbar")),
        new("barra-dock", "Barra estilo dock",
            "Barra flotante y centrada, como el dock de macOS.",
            Barra, [Tema("windows-11-taskbar-styler", "DockLike")],
            "m417z y colaboradores", VistaTema("windows-11-taskbar-styling-guide", "DockLike")),
        new("barra-windowglass", "Barra WindowGlass",
            "Barra de vidrio con iconos en una cápsula.",
            Barra, [Tema("windows-11-taskbar-styler", "WindowGlass")],
            "m417z y colaboradores", VistaTema("windows-11-taskbar-styling-guide", "WindowGlass")),

        new("inicio-translucido", "Inicio translúcido",
            "Menú Inicio de vidrio, a juego con la barra translúcida.",
            Inicio, [Tema("windows-11-start-menu-styler", "TranslucentStartMenu")],
            "m417z y colaboradores", VistaTema("windows-11-start-menu-styling-guide", "TranslucentStartMenu")),
        new("inicio-limpio", "Inicio sin recomendaciones",
            "Quita la sección Recomendado: solo tus apps ancladas.",
            Inicio, [Tema("windows-11-start-menu-styler", "NoRecommendedSection")],
            "m417z y colaboradores", VistaTema("windows-11-start-menu-styling-guide", "NoRecommendedSection")),
        new("inicio-liquid-glass", "Inicio Liquid Glass",
            "Menú Inicio con efecto de cristal líquido.",
            Inicio, [Tema("windows-11-start-menu-styler", "LiquidGlass2")],
            "m417z y colaboradores", VistaTema("windows-11-start-menu-styling-guide", "LiquidGlass2")),
        new("inicio-windows10", "Inicio estilo Windows 10",
            "El menú Inicio con mosaicos de Windows 10.",
            Inicio, [Tema("windows-11-start-menu-styler", "Windows10")],
            "m417z y colaboradores", VistaTema("windows-11-start-menu-styling-guide", "Windows10")),

        new("reloj-rendimiento", "Reloj con rendimiento",
            "El reloj de la barra muestra también CPU, RAM y velocidad de red.",
            Extras, [new("taskbar-clock-customization")], "m417z"),
        new("tamanos-carpetas", "Tamaño de las carpetas",
            "El Explorador muestra cuánto ocupa cada carpeta, en MB y GB.",
            Extras, [new("explorer-details-better-file-sizes")], "m417z"),
        new("barra-oculta-al-maximizar", "Barra que se oculta al maximizar",
            "La barra se esconde sola solo cuando una ventana la tapa.",
            Extras, [new("taskbar-auto-hide-when-maximized")], "m417z"),
    ];

    public static EstiloWindhawk? Buscar(string clave) => Estilos.FirstOrDefault(e => e.Clave == clave);

    /// <summary>Los Extras se combinan libremente; en las demás zonas solo puede haber un estilo a la vez.</summary>
    public static bool Excluyentes(EstiloWindhawk a, EstiloWindhawk b) =>
        a.Clave != b.Clave && a.Zona == b.Zona && a.Zona != Extras;

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{1,79}$")]
    private static partial Regex PatronId();

    [GeneratedRegex(@"^[A-Za-z0-9_.\[\]]{1,80}$")]
    private static partial Regex PatronClave();

    /// <summary>Solo ids y valores seguros pasan a la línea de comandos (sin comillas ni saltos de línea).</summary>
    public static bool Valido(ModWindhawk m) =>
        PatronId().IsMatch(m.Id) && m.Ajustes.All(a => PatronClave().IsMatch(a.Key) && a.Value.Length <= 120 &&
            a.Value.All(c => !char.IsControl(c) && c != '"'));
}

/// <summary>Resultado de aplicar o quitar un estilo.</summary>
public sealed record ResultadoWindhawk(bool Exito, string Mensaje);

/// <summary>Instala, activa y configura mods de Windhawk con windhawk-cli, sin abrir Windhawk.</summary>
public sealed class ControlWindhawk(IEjecutorProcesos ejecutor, HttpClient http)
{
    private static readonly TimeSpan LimiteMod = TimeSpan.FromMinutes(4);

    /// <summary>Ruta de windhawk-cli.exe; se puede cambiar en pruebas.</summary>
    public string RutaCli { get; init; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Windhawk", "windhawk-cli.exe");

    public bool TieneCli => File.Exists(RutaCli);

    /// <summary>Lo último que dijo windhawk-cli (para el registro de la app).</summary>
    public string UltimaSalida { get; private set; } = "";

    /// <summary>Baja el instalador de Windhawk 2.0, comprueba su huella SHA-256 y lo instala en silencio (pide permiso de administrador).</summary>
    public async Task<ResultadoWindhawk> InstalarWindhawkAsync(IProgress<double>? progreso = null, CancellationToken cancelacion = default)
    {
        var carpeta = Path.Combine(Path.GetTempPath(), "WolfCore", "windhawk-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(carpeta);
        var ruta = Path.Combine(carpeta, "windhawk_setup.exe");
        try
        {
            using (var respuesta = await http.GetAsync(CatalogoWindhawk.UrlInstalador, HttpCompletionOption.ResponseHeadersRead, cancelacion).ConfigureAwait(false))
            {
                respuesta.EnsureSuccessStatusCode();
                var total = respuesta.Content.Headers.ContentLength ?? CatalogoWindhawk.TamanoInstalador;
                await using var origen = await respuesta.Content.ReadAsStreamAsync(cancelacion).ConfigureAwait(false);
                await using var destino = File.Create(ruta);
                var bufer = new byte[81920];
                long leidos = 0;
                int n;
                while ((n = await origen.ReadAsync(bufer, cancelacion).ConfigureAwait(false)) > 0)
                {
                    leidos += n;
                    if (leidos > CatalogoWindhawk.TamanoInstalador * 2)
                        return new(false, "La descarga de Windhawk es más grande de lo esperado y se canceló.");
                    await destino.WriteAsync(bufer.AsMemory(0, n), cancelacion).ConfigureAwait(false);
                    progreso?.Report(Math.Min(1, (double)leidos / total));
                }
            }
            await using (var f = File.OpenRead(ruta))
            {
                var huella = Convert.ToHexStringLower(await SHA256.HashDataAsync(f, cancelacion).ConfigureAwait(false));
                if (huella != CatalogoWindhawk.Sha256Instalador)
                    return new(false, "El instalador de Windhawk no coincide con la versión verificada y no se ejecutó.");
            }
            var codigo = await ejecutor.EjecutarComoAdminAsync(ruta, "/S /STANDARD", cancelacion).ConfigureAwait(false);
            if (codigo == 2)
            {
                // Código 2 = el instalador se canceló, casi siempre porque otro instalador estaba en marcha: se espera y se reintenta una vez.
                await Task.Delay(TimeSpan.FromSeconds(20), cancelacion).ConfigureAwait(false);
                codigo = await ejecutor.EjecutarComoAdminAsync(ruta, "/S /STANDARD", cancelacion).ConfigureAwait(false);
            }
            if (codigo == 2)
                return new(false, "El instalador de Windhawk se canceló (¿hay otra instalación en curso o Windhawk abierto?). Ciérralo y vuelve a intentarlo.");
            if (codigo != 0)
                return new(false, codigo == ResultadoProceso.NoEncontrado
                    ? "No se dio permiso de administrador para instalar Windhawk."
                    : $"El instalador de Windhawk terminó con el código {codigo}.");
            // El servicio tarda unos segundos en dejar listo windhawk-cli.
            for (var i = 0; i < 20 && !TieneCli; i++) await Task.Delay(500, cancelacion).ConfigureAwait(false);
            return TieneCli
                ? new(true, $"Windhawk {CatalogoWindhawk.VersionCli} instalado.")
                : new(false, "Windhawk se instaló, pero no aparece windhawk-cli.exe.");
        }
        catch (HttpRequestException ex)
        {
            return new(false, "No se pudo descargar Windhawk: " + ex.Message);
        }
        finally
        {
            try { Directory.Delete(carpeta, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    private async Task<ResultadoProceso> CliAsync(string argumentos, CancellationToken cancelacion)
    {
        var r = await ejecutor.EjecutarAsync(RutaCli, argumentos + " --yes --quiet", LimiteMod, cancelacion).ConfigureAwait(false);
        UltimaSalida = (r.Salida + "\n" + r.Errores).Trim();
        return r;
    }

    /// <summary>Ids de los mods instalados y si están activados.</summary>
    public async Task<IReadOnlyDictionary<string, bool>> InstaladosAsync(CancellationToken cancelacion = default)
    {
        if (!TieneCli) return new Dictionary<string, bool>();
        var r = await CliAsync("mod list --json", cancelacion).ConfigureAwait(false);
        return r.Exito ? LeerLista(r.Salida) : new Dictionary<string, bool>();
    }

    /// <summary>Lee la salida JSON de "mod list": acepta una lista de objetos con id y enabled/disabled, en la raíz o dentro de un objeto.</summary>
    public static IReadOnlyDictionary<string, bool> LeerLista(string json)
    {
        var mods = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var doc = JsonDocument.Parse(json);
            Recorrer(doc.RootElement);
        }
        catch (JsonException) { }
        return mods;

        void Recorrer(JsonElement e)
        {
            if (e.ValueKind == JsonValueKind.Array) { foreach (var x in e.EnumerateArray()) Recorrer(x); return; }
            if (e.ValueKind != JsonValueKind.Object) return;
            string? id = null;
            bool? activo = null;
            foreach (var p in e.EnumerateObject())
            {
                var n = p.Name.ToLowerInvariant();
                if (n is "id" or "modid" && p.Value.ValueKind == JsonValueKind.String) id = p.Value.GetString();
                else if (n == "enabled" && p.Value.ValueKind is JsonValueKind.True or JsonValueKind.False) activo = p.Value.GetBoolean();
                else if (n == "disabled" && p.Value.ValueKind is JsonValueKind.True or JsonValueKind.False) activo = !p.Value.GetBoolean();
                else if (p.Value.ValueKind is JsonValueKind.Array or JsonValueKind.Object) Recorrer(p.Value);
            }
            if (id is not null) mods[id] = activo ?? true;
        }
    }

    /// <summary>Instala (o activa) cada mod del estilo y le pone sus ajustes.</summary>
    public async Task<ResultadoWindhawk> AplicarAsync(EstiloWindhawk estilo, CancellationToken cancelacion = default)
    {
        if (!TieneCli) return new(false, "Falta Windhawk 2.0 (con windhawk-cli).");
        if (!estilo.Mods.All(CatalogoWindhawk.Valido)) return new(false, "El estilo tiene datos no válidos.");
        var instalados = await InstaladosAsync(cancelacion).ConfigureAwait(false);
        foreach (var mod in estilo.Mods)
        {
            var r = instalados.ContainsKey(mod.Id)
                ? await CliAsync($"mod enable {mod.Id}", cancelacion).ConfigureAwait(false)
                : await CliAsync($"mod install {mod.Id}", cancelacion).ConfigureAwait(false);
            if (!r.Exito) return new(false, $"No se pudo instalar el mod {mod.Id}: {Resumen(r)}");
            if (mod.Ajustes.Count > 0)
            {
                var pares = string.Join(' ', mod.Ajustes.Select(a => $"\"{a.Key}={a.Value}\""));
                r = await CliAsync($"mod settings set {mod.Id} {pares}", cancelacion).ConfigureAwait(false);
                if (!r.Exito) return new(false, $"El mod {mod.Id} se instaló, pero no se pudo ajustar: {Resumen(r)}");
            }
        }
        if (estilo.NecesitaTransparencia)
            await ejecutor.EjecutarAsync("reg.exe",
                @"add HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize /v EnableTransparency /t REG_DWORD /d 1 /f",
                TimeSpan.FromSeconds(20), cancelacion).ConfigureAwait(false);
        return new(true, $"{estilo.Nombre} aplicado.");
    }

    /// <summary>Desactiva los mods del estilo (quedan instalados para volver a activarlos).</summary>
    public async Task<ResultadoWindhawk> QuitarAsync(EstiloWindhawk estilo, IEnumerable<EstiloWindhawk> quedan, CancellationToken cancelacion = default)
    {
        if (!TieneCli) return new(false, "Falta Windhawk 2.0 (con windhawk-cli).");
        // Un mod que otro estilo activo sigue usando no se apaga.
        var enUso = quedan.Where(e => e.Clave != estilo.Clave).SelectMany(e => e.Mods).Select(m => m.Id).ToHashSet();
        foreach (var mod in estilo.Mods.Where(m => !enUso.Contains(m.Id) && CatalogoWindhawk.Valido(m)))
        {
            var r = await CliAsync($"mod disable {mod.Id}", cancelacion).ConfigureAwait(false);
            if (!r.Exito) return new(false, $"No se pudo desactivar {mod.Id}: {Resumen(r)}");
        }
        return new(true, $"{estilo.Nombre} quitado.");
    }

    /// <summary>Estilos cuyos mods están instalados y activos (y, si llevan tema, con ese tema).</summary>
    public async Task<IReadOnlySet<string>> EstilosActivosAsync(CancellationToken cancelacion = default)
    {
        var activos = new HashSet<string>();
        var instalados = await InstaladosAsync(cancelacion).ConfigureAwait(false);
        var temas = new Dictionary<string, string?>();
        foreach (var e in CatalogoWindhawk.Estilos)
        {
            var ok = true;
            foreach (var m in e.Mods)
            {
                if (!instalados.TryGetValue(m.Id, out var on) || !on) { ok = false; break; }
                if (m.Ajustes.TryGetValue("theme", out var tema))
                {
                    if (!temas.TryGetValue(m.Id, out var actual))
                    {
                        var r = await CliAsync($"mod settings get {m.Id} theme --json", cancelacion).ConfigureAwait(false);
                        temas[m.Id] = actual = r.Exito ? LeerValor(r.Salida) : null;
                    }
                    if (actual != tema) { ok = false; break; }
                }
            }
            if (ok) activos.Add(e.Clave);
        }
        return activos;
    }

    /// <summary>Lee el campo "value" de la salida JSON de "mod settings get id clave".</summary>
    public static string? LeerValor(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return Buscar(doc.RootElement);
        }
        catch (JsonException) { return null; }

        static string? Buscar(JsonElement e)
        {
            if (e.ValueKind != JsonValueKind.Object) return null;
            foreach (var p in e.EnumerateObject())
            {
                if (p.Name == "value") return p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : p.Value.ToString();
                if (p.Value.ValueKind == JsonValueKind.Object && Buscar(p.Value) is { } v) return v;
            }
            return null;
        }
    }

    private static string Resumen(ResultadoProceso r)
    {
        var t = (string.IsNullOrWhiteSpace(r.Errores) ? r.Salida : r.Errores).Trim();
        return t.Length > 200 ? t[..200] + "…" : t.Length == 0 ? $"código {r.CodigoSalida}" : t;
    }
}
