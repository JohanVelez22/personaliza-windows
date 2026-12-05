namespace PersonalizaWindows.Core.Avanzado;

/// <summary>Familia de la distro: decide el gestor de paquetes y qué herramientas hay.</summary>
public enum FamiliaLinux { Debian, Fedora, Arch, Suse, Otra }

/// <param name="Id">Nombre que usa wsl.exe (p. ej. "Ubuntu-24.04", "kali-linux").</param>
public sealed record DistroLinux(string Id, string Nombre, string Descripcion, FamiliaLinux Familia)
{
    /// <summary>Las herramientas de terminal se instalan en todas menos en "Otra" (gestor de paquetes desconocido).</summary>
    public bool AdmiteHerramientas => Familia != FamiliaLinux.Otra;

    public string NotaHerramientas => Familia switch
    {
        FamiliaLinux.Debian => "Todas las herramientas de terminal disponibles.",
        FamiliaLinux.Otra => "Las herramientas de terminal no se pueden instalar solas en esta distro.",
        _ => "Casi todas las herramientas de terminal (hollywood solo existe en Ubuntu, Debian y Kali).",
    };
}

/// <summary>Distribuciones de WSL: la lista oficial se lee en vivo con "wsl --list --online"; esta es la de respaldo.</summary>
public static class CatalogoDistros
{
    public const string PorDefecto = "Ubuntu";

    private static readonly Dictionary<string, string> Descripciones = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ubuntu"] = "La más usada y la más fácil. Recomendada si es tu primera vez.",
        ["Debian"] = "Estable y ligera; la base de Ubuntu.",
        ["kali-linux"] = "Para seguridad informática y hacking ético; trae su propio repositorio de herramientas.",
        ["archlinux"] = "Siempre a la última, para usuarios avanzados.",
        ["openSUSE-Tumbleweed"] = "Actualización continua con herramientas de administración muy completas.",
        ["openSUSE-Leap"] = "Estable, de la familia SUSE.",
        ["FedoraLinux"] = "Moderna, con lo último de GNOME y de Red Hat.",
        ["AlmaLinux"] = "Compatible con Red Hat Enterprise; para servidores.",
        ["OracleLinux"] = "Compatible con Red Hat Enterprise, de Oracle.",
        ["SUSE-Linux-Enterprise"] = "SUSE para empresas.",
    };

    public static IReadOnlyList<DistroLinux> Respaldo { get; } =
    [
        Crear("Ubuntu", "Ubuntu"),
        Crear("Ubuntu-24.04", "Ubuntu 24.04 LTS"),
        Crear("Debian", "Debian GNU/Linux"),
        Crear("kali-linux", "Kali Linux Rolling"),
        Crear("archlinux", "Arch Linux"),
        Crear("FedoraLinux-43", "Fedora Linux 43"),
        Crear("openSUSE-Tumbleweed", "openSUSE Tumbleweed"),
        Crear("AlmaLinux-10", "AlmaLinux OS 10"),
    ];

    public static FamiliaLinux Familia(string id)
    {
        var i = id.ToLowerInvariant();
        if (i.StartsWith("ubuntu") || i.StartsWith("debian") || i.StartsWith("kali") || i.StartsWith("pengwin")) return FamiliaLinux.Debian;
        if (i.StartsWith("fedora") || i.StartsWith("alma") || i.StartsWith("oracle") || i.StartsWith("rocky") || i.StartsWith("centos")) return FamiliaLinux.Fedora;
        if (i.StartsWith("arch")) return FamiliaLinux.Arch;
        if (i.Contains("suse")) return FamiliaLinux.Suse;
        return FamiliaLinux.Otra;
    }

    public static DistroLinux Crear(string id, string nombre)
    {
        var descripcion = Descripciones.FirstOrDefault(d => id.StartsWith(d.Key, StringComparison.OrdinalIgnoreCase)).Value
                          ?? "Distribución oficial de la tienda de WSL.";
        return new DistroLinux(id, nombre, descripcion, Familia(id));
    }

    /// <summary>Un nombre de distro solo lleva letras, números, '.', '-' y '_' (evita inyectar argumentos a wsl.exe).</summary>
    public static bool EsValido(string id) =>
        !string.IsNullOrWhiteSpace(id) && id.Length <= 64 && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_');

    public static string Validar(string id)
    {
        if (!EsValido(id))
            throw new ArgumentException($"Nombre de distribución no válido: '{id}'.", nameof(id));
        return id;
    }

    /// <summary>
    /// Lee la tabla de "wsl --list --online" (en UTF-16, con caracteres nulos):
    /// unas líneas de explicación, luego "NAME   FRIENDLY NAME" y una fila por distro.
    /// </summary>
    public static IReadOnlyList<DistroLinux> LeerEnLinea(string salida)
    {
        var lineas = salida.Replace("\0", string.Empty).Replace("\r", string.Empty).Split('\n');
        var r = new List<DistroLinux>();
        var enTabla = false;
        foreach (var linea in lineas)
        {
            var t = linea.Trim();
            if (!enTabla)
            {
                // La cabecera está traducida según el idioma de Windows ("NAME", "NOMBRE"…): es la primera línea
                // seguida de filas con el formato "id   nombre"; se detecta por las dos columnas en mayúsculas.
                enTabla = t.Length > 0 && t == t.ToUpperInvariant() && t.Contains("  ") && t.Any(char.IsLetter);
                continue;
            }
            if (t.Length == 0) continue;
            var corte = t.IndexOf("  ", StringComparison.Ordinal);
            if (corte <= 0) continue;
            var id = t[..corte].Trim().TrimStart('*').Trim();
            var nombre = t[corte..].Trim();
            if (EsValido(id)) r.Add(Crear(id, nombre));
        }
        return r;
    }

    /// <summary>Lee "wsl --list --quiet": una distro instalada por línea.</summary>
    public static IReadOnlyList<string> LeerInstaladas(string salida) =>
        salida.Replace("\0", string.Empty).Replace("\r", string.Empty).Split('\n')
            .Select(l => l.Trim()).Where(l => EsValido(l) && !l.StartsWith("docker-desktop", StringComparison.OrdinalIgnoreCase)).ToList();
}
