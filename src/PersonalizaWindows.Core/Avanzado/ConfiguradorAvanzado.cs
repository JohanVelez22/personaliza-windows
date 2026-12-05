using System.Text;
using PersonalizaWindows.Core.Sistema;
using PersonalizaWindows.Core.Terminal;

namespace PersonalizaWindows.Core.Avanzado;

/// <summary>Lo que el usuario elige en el paso "Herramientas avanzadas".</summary>
public sealed class OpcionesAvanzadas
{
    public bool Sandbox { get; set; } = true;
    public bool Wsl { get; set; } = true;
    public HashSet<string> HerramientasLinux { get; } = [.. CatalogoLinux.Recomendadas];
    public bool LogoAlAbrirLinux { get; set; } = true;

    /// <summary>Distribución de WSL elegida (nombre de wsl.exe).</summary>
    public string Distro { get; set; } = CatalogoDistros.PorDefecto;

    /// <summary>Aspecto de la terminal de Linux: Oh My Zsh (por defecto), Oh My Bash, Oh My Posh o nada.</summary>
    public ShellLinux Shell { get; set; } = ShellLinux.OhMyZsh;
    public string TemaZsh { get; set; } = "agnoster";
    public string TemaBash { get; set; } = "powerline";

    /// <summary>Tema de Oh My Posh para Linux (el mismo que el de Windows si se elige en el paso Terminal).</summary>
    public string TemaOhMyPosh { get; set; } = "atomic";

    public string TemaShell => Shell == ShellLinux.OhMyBash ? TemaBash : TemaZsh;
}

public sealed record EstadoAvanzado(bool EdicionPermiteSandbox, bool SandboxActivo, bool WslInstalado, IReadOnlyList<string> Instaladas)
{
    public bool Tiene(string distro) => Instaladas.Any(d => string.Equals(d, distro, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// Activa Windows Sandbox y WSL con un solo aviso de administrador, e instala herramientas de Linux dentro de Ubuntu.
/// </summary>
public sealed class ConfiguradorAvanzado(IEjecutorProcesos procesos, ISistemaArchivos archivos)
{
    public const string Distro = CatalogoDistros.PorDefecto;
    public const string CaracteristicaSandbox = "Containers-DisposableClientVM";
    internal const string EjecutableSandbox = @"%windir%\System32\WindowsSandbox.exe";
    public const string EjecutableSandboxPublico = EjecutableSandbox;

    /// <summary>Windows Sandbox existe en Pro, Enterprise y Education; no en Home.</summary>
    public static bool EdicionPermiteSandbox(string? edicion) => edicion is not null &&
        (edicion.StartsWith("Professional", StringComparison.OrdinalIgnoreCase)
         || edicion.StartsWith("Enterprise", StringComparison.OrdinalIgnoreCase)
         || edicion.StartsWith("Education", StringComparison.OrdinalIgnoreCase)
         || edicion.StartsWith("IoTEnterprise", StringComparison.OrdinalIgnoreCase));

    /// <param name="edicion">Valor EditionID del registro (p. ej. "Professional", "Core").</param>
    public async Task<EstadoAvanzado> RevisarAsync(string? edicion, CancellationToken cancelacion = default)
    {
        var sandbox = archivos.ExisteArchivo(archivos.ExpandirVariables(EjecutableSandbox));
        var estado = await procesos.EjecutarAsync("wsl.exe", "--status", TimeSpan.FromSeconds(30), cancelacion).ConfigureAwait(false);
        var lista = await procesos.EjecutarAsync("wsl.exe", "--list --quiet", TimeSpan.FromSeconds(30), cancelacion).ConfigureAwait(false);
        return new EstadoAvanzado(EdicionPermiteSandbox(edicion), sandbox, estado.Exito,
            lista.Exito ? CatalogoDistros.LeerInstaladas(lista.Salida) : []);
    }

    /// <summary>Distribuciones que ofrece Microsoft ahora mismo; si no hay internet, la lista de respaldo.</summary>
    public async Task<IReadOnlyList<DistroLinux>> DistrosDisponiblesAsync(CancellationToken cancelacion = default)
    {
        var r = await procesos.EjecutarAsync("wsl.exe", "--list --online", TimeSpan.FromSeconds(45), cancelacion).ConfigureAwait(false);
        var lista = r.Exito ? CatalogoDistros.LeerEnLinea(r.Salida) : [];
        return lista.Count > 0 ? lista : CatalogoDistros.Respaldo;
    }

    /// <summary>wsl.exe escribe en UTF-16: se quitan los caracteres nulos antes de buscar la distro.</summary>
    internal static bool TieneDistro(string salida, string distro = Distro) =>
        CatalogoDistros.LeerInstaladas(salida).Any(l => l.StartsWith(distro, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Script de PowerShell que se ejecuta como administrador. Va codificado en la línea de comandos
    /// (no en un archivo) para que nadie pueda cambiarlo entre que se escribe y se ejecuta.
    /// </summary>
    internal static string ScriptAdministrador(bool sandbox, bool wsl, string rutaResultado, string distro = Distro)
    {
        var b = new StringBuilder();
        b.AppendLine("$ErrorActionPreference = 'Continue'");
        b.AppendLine($"$salida = '{rutaResultado.Replace("'", "''")}'");
        b.AppendLine("function Anotar([string]$t) { Add-Content -LiteralPath $salida -Value $t -Encoding utf8 }");
        if (sandbox)
        {
            b.AppendLine("try {");
            b.AppendLine($"  $r = Enable-WindowsOptionalFeature -Online -FeatureName {CaracteristicaSandbox} -All -NoRestart -ErrorAction Stop");
            b.AppendLine("  Anotar \"sandbox ok $($r.RestartNeeded)\"");
            b.AppendLine("} catch { Anotar \"sandbox error $($_.Exception.Message)\" }");
        }
        if (wsl)
        {
            b.AppendLine($"wsl.exe --install -d {CatalogoDistros.Validar(distro)} --no-launch | Out-Null");
            b.AppendLine("Anotar \"wsl $LASTEXITCODE\"");
        }
        b.AppendLine("Anotar 'fin'");
        return b.ToString();
    }

    internal static string Codificar(string script) => Convert.ToBase64String(Encoding.Unicode.GetBytes(script));

    /// <summary>Activa Sandbox y/o WSL. Devuelve una tarea por cada cosa pedida.</summary>
    public async Task<IReadOnlyList<TareaTerminal>> ActivarAsync(bool sandbox, bool wsl, string distro = Distro,
        CancellationToken cancelacion = default)
    {
        var tareas = new List<TareaTerminal>();
        if (!sandbox && !wsl) return tareas;

        var carpeta = Path.Combine(archivos.CarpetaTemporal(), Guid.NewGuid().ToString("N"));
        archivos.CrearCarpeta(carpeta);
        var resultado = Path.Combine(carpeta, "resultado.txt");
        var codigo = await procesos.EjecutarComoAdminAsync("powershell.exe",
            $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand {Codificar(ScriptAdministrador(sandbox, wsl, resultado, distro))}",
            cancelacion).ConfigureAwait(false);

        var texto = archivos.LeerTexto(resultado);
        if (codigo == ResultadoProceso.NoEncontrado || texto is null)
        {
            tareas.Add(new("Permiso de administrador", false, "No se dio el permiso, así que no se activó nada."));
            return tareas;
        }
        tareas.AddRange(InterpretarResultado(texto, sandbox, wsl, distro));
        return tareas;
    }

    internal static IEnumerable<TareaTerminal> InterpretarResultado(string texto, bool sandbox, bool wsl, string distro = Distro)
    {
        var lineas = texto.Split('\n').Select(l => l.Trim().TrimStart('\uFEFF')).ToList();
        if (sandbox)
        {
            var l = lineas.FirstOrDefault(x => x.StartsWith("sandbox ")) ?? "sandbox error sin respuesta";
            yield return l.StartsWith("sandbox ok")
                ? new("Windows Sandbox", true, "Activado. Reinicia el equipo y búscalo en Inicio como \"Windows Sandbox\".")
                : new("Windows Sandbox", false, l["sandbox error ".Length..]);
        }
        if (wsl)
        {
            var l = lineas.FirstOrDefault(x => x.StartsWith("wsl ")) ?? "wsl -1";
            var ok = int.TryParse(l[4..], out var c) && c == 0;
            yield return new($"WSL con {distro}", ok, ok
                ? $"Instalado. Reinicia, abre {distro} una vez desde Inicio para crear tu usuario y vuelve aquí para las herramientas."
                : $"wsl --install terminó con código {l[4..]}.");
        }
    }

    /// <summary>Instala las herramientas elegidas dentro de la distribución elegida, como root.</summary>
    public async Task<IReadOnlyList<TareaTerminal>> InstalarHerramientasAsync(OpcionesAvanzadas o,
        IProgress<TareaTerminal>? progreso = null, CancellationToken cancelacion = default)
    {
        var elegidas = CatalogoLinux.Todas.Where(h => o.HerramientasLinux.Contains(h.Id)).ToList();
        var tareas = new List<TareaTerminal>();
        if (elegidas.Count == 0 && o.Shell == ShellLinux.Ninguno) return tareas;

        var carpeta = Path.Combine(archivos.CarpetaTemporal(), Guid.NewGuid().ToString("N"));
        archivos.CrearCarpeta(carpeta);
        var script = Path.Combine(carpeta, "instalar.sh");
        archivos.EscribirConRespaldo(script, ScriptLinux.Generar(elegidas, o.LogoAlAbrirLinux,
            CatalogoShells.Script(o.Shell, o.TemaShell, o.TemaOhMyPosh)));

        var r = await procesos.EjecutarAsync("wsl.exe", $"-d {CatalogoDistros.Validar(o.Distro)} -u root -- bash \"{RutaWsl(script)}\"",
            TimeSpan.FromMinutes(30), cancelacion).ConfigureAwait(false);

        var resultados = ScriptLinux.LeerResultados(r.Salida.Replace("\0", string.Empty));
        if (!resultados.ContainsKey("fin"))
        {
            var t = new TareaTerminal("Herramientas de Linux", false,
                $"{o.Distro} no respondió. Si es la primera vez, ábrelo desde Inicio para crear tu usuario y vuelve a intentarlo.");
            tareas.Add(t); progreso?.Report(t);
            return tareas;
        }
        foreach (var h in elegidas)
        {
            var ok = resultados.GetValueOrDefault(h.Id);
            var t = new TareaTerminal(h.Nombre, ok, ok ? $"Listo. Pruébalo con: {h.Comando}" : $"No está disponible en {o.Distro}.");
            tareas.Add(t); progreso?.Report(t);
        }
        if (o.Shell != ShellLinux.Ninguno)
        {
            var nombre = o.Shell switch { ShellLinux.OhMyZsh => "Oh My Zsh", ShellLinux.OhMyBash => "Oh My Bash", _ => "Oh My Posh" };
            var estado = ScriptLinux.LeerEstado(r.Salida.Replace("\0", string.Empty), "shell");
            var t = estado switch
            {
                "ok" => new TareaTerminal(nombre, true, $"Listo: abre {o.Distro} y verás la terminal nueva" +
                    (o.Shell == ShellLinux.OhMyPosh ? "." : $" con el tema {o.TemaShell}.")),
                "sinusuario" => new TareaTerminal(nombre, false, $"Primero abre {o.Distro} una vez y crea tu usuario; después vuelve a aplicar."),
                _ => new TareaTerminal(nombre, false, "No se pudo instalar (revisa la conexión a internet de Linux)."),
            };
            tareas.Add(t); progreso?.Report(t);
        }
        return tareas;
    }

    /// <summary>Ruta de Windows → ruta dentro de WSL (C:\a\b → /mnt/c/a/b).</summary>
    internal static string RutaWsl(string ruta)
    {
        if (ruta.Length < 3 || ruta[1] != ':') throw new ArgumentException($"Ruta no válida: {ruta}", nameof(ruta));
        return $"/mnt/{char.ToLowerInvariant(ruta[0])}{ruta[2..].Replace('\\', '/')}";
    }
}
