using System.Text.RegularExpressions;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Avanzado;

public enum FamiliaEdicion { Home, HomeUnIdioma, HomeChina, Pro, Empresa, Desconocida }

/// <summary>Estado de la licencia de Windows (Win32 SoftwareLicensingProduct.LicenseStatus).</summary>
public enum EstadoLicencia { Desconocido, Activada, SinActivar, PeriodoDeGracia }

/// <summary>
/// Pasar de Windows Home a Pro sin reinstalar (changepk.exe). Desbloquea Windows Sandbox, Hyper-V,
/// BitLocker, directivas de grupo y Escritorio remoto.
/// La licencia de Home NO se convierte: tras reiniciar, Pro queda sin activar hasta poner una clave de Pro válida.
/// </summary>
public sealed class CambioEdicion(IEjecutorProcesos procesos)
{
    /// <summary>
    /// Claves genéricas que publica Microsoft para instalar o cambiar de edición. No activan Windows:
    /// solo cambian la edición. Home → Pro y Home N → Pro N.
    /// </summary>
    public const string ClaveGenericaPro = "VK7JG-NPHTM-C97JM-9MPGT-3V66T";
    public const string ClaveGenericaProN = "2B87N-8KFHP-DKV6R-YKQYG-DPBQM";

    /// <summary>Configuración → Sistema → Activación.</summary>
    public const string AjustesActivacion = "ms-settings:activation";

    public static FamiliaEdicion Familia(string? edicionId) => edicionId switch
    {
        null or "" => FamiliaEdicion.Desconocida,
        "Core" or "CoreN" => FamiliaEdicion.Home,
        "CoreSingleLanguage" => FamiliaEdicion.HomeUnIdioma,
        "CoreCountrySpecific" => FamiliaEdicion.HomeChina,
        _ when edicionId.StartsWith("Professional", StringComparison.OrdinalIgnoreCase) => FamiliaEdicion.Pro,
        _ when edicionId.StartsWith("Enterprise", StringComparison.OrdinalIgnoreCase)
            || edicionId.StartsWith("Education", StringComparison.OrdinalIgnoreCase)
            || edicionId.StartsWith("IoTEnterprise", StringComparison.OrdinalIgnoreCase) => FamiliaEdicion.Empresa,
        _ => FamiliaEdicion.Desconocida,
    };

    public static bool EsEdicionN(string? edicionId) => edicionId?.EndsWith('N') == true;

    /// <summary>Solo Home normal (y Home N) pasa a Pro con este método.</summary>
    public static bool PuedePasarAPro(string? edicionId) => Familia(edicionId) == FamiliaEdicion.Home;

    /// <summary>Por qué no se puede, o null si sí se puede.</summary>
    public static string? MotivoNoDisponible(string? edicionId) => Familia(edicionId) switch
    {
        FamiliaEdicion.Home => null,
        FamiliaEdicion.Pro => "Ya tienes Windows Pro.",
        FamiliaEdicion.Empresa => "Tu edición (Enterprise o Education) ya incluye todo lo de Pro.",
        FamiliaEdicion.HomeUnIdioma =>
            "Tu Windows es \"Home un solo idioma\", que viene así de fábrica y no admite el cambio directo a Pro. " +
            "Hace falta comprar Pro en Configuración → Activación o reinstalar Windows con una clave de Pro.",
        FamiliaEdicion.HomeChina => "La edición Home para China no admite el cambio directo a Pro.",
        _ => "No se pudo saber qué edición de Windows tienes.",
    };

    public static string ClaveGenerica(string? edicionId) => EsEdicionN(edicionId) ? ClaveGenericaProN : ClaveGenericaPro;

    private static readonly Regex FormatoClave = new("^[A-Z0-9]{5}(-[A-Z0-9]{5}){4}$", RegexOptions.CultureInvariant);

    /// <summary>Normaliza una clave escrita por el usuario (mayúsculas, sin espacios). Null si no tiene el formato XXXXX-XXXXX-XXXXX-XXXXX-XXXXX.</summary>
    public static string? NormalizarClave(string? clave)
    {
        if (string.IsNullOrWhiteSpace(clave)) return null;
        var c = Regex.Replace(clave.Trim().ToUpperInvariant(), @"\s+", "");
        if (c.Length == 25 && !c.Contains('-')) c = string.Join('-', Enumerable.Range(0, 5).Select(i => c.Substring(i * 5, 5)));
        return FormatoClave.IsMatch(c) ? c : null;
    }

    /// <summary>Lo que el usuario debe leer y aceptar antes de cambiar.</summary>
    public static IReadOnlyList<string> Advertencias(bool conClaveGenerica) =>
    [
        "Tu licencia de Home no pasa a Pro: Pro necesita su propia licencia (clave de Pro o compra en Microsoft Store).",
        conClaveGenerica
            ? "Con la clave genérica de Microsoft, Windows cambia a Pro pero queda SIN ACTIVAR. Tendrás que activarlo con una clave de Pro después de reiniciar."
            : "Si la clave de Pro no es válida para este equipo, Windows quedará en Pro sin activar hasta que pongas una válida.",
        "Mientras Pro esté sin activar verás la marca de agua \"Activar Windows\" y Windows bloquea Configuración → Personalización (fondo, colores y temas).",
        "El equipo se reinicia para terminar el cambio. Guarda tu trabajo antes de seguir.",
        "Tus archivos, programas y ajustes se conservan. Para volver a Home hay que reinstalar Windows.",
        "Al volver a abrir la app te mostraremos cómo activar Pro y qué funciones nuevas puedes encender (Windows Sandbox, Hyper-V, BitLocker).",
    ];

    /// <summary>Funciones que Pro añade y que esta app puede encender después.</summary>
    public static IReadOnlyList<(string Nombre, string Para)> FuncionesPro { get; } =
    [
        ("Windows Sandbox", "Entorno de pruebas aislado para programas y juegos."),
        ("Hyper-V", "Máquinas virtuales completas."),
        ("BitLocker", "Cifrar el disco."),
        ("Directivas de grupo (gpedit)", "Ajustes avanzados de Windows."),
        ("Escritorio remoto", "Controlar este equipo desde otro."),
    ];

    /// <summary>changepk.exe necesita permisos de administrador; Windows pide confirmar y luego reinicia solo.</summary>
    public static string Argumentos(string clave) =>
        $"/ProductKey {NormalizarClave(clave) ?? throw new ArgumentException("Clave con formato no válido.", nameof(clave))}";

    /// <summary>Cambia a Pro. Devuelve el código de changepk (0 = aceptado; Windows reinicia para terminar).</summary>
    public async Task<ResultadoCambio> PasarAProAsync(string? edicionId, string clave, CancellationToken cancelacion = default)
    {
        if (!PuedePasarAPro(edicionId)) return new(false, MotivoNoDisponible(edicionId)!);
        if (NormalizarClave(clave) is null) return new(false, "La clave debe tener el formato XXXXX-XXXXX-XXXXX-XXXXX-XXXXX.");
        var codigo = await procesos.EjecutarComoAdminAsync(Path.Combine(Environment.SystemDirectory, "changepk.exe"), Argumentos(clave), cancelacion).ConfigureAwait(false);
        return codigo switch
        {
            0 => new(true, "Windows aceptó el cambio. Se reiniciará para terminar de pasar a Pro."),
            ResultadoProceso.NoEncontrado => new(false, "No se dio el permiso de administrador, así que no se cambió nada."),
            _ => new(false, $"Windows no aceptó el cambio (código 0x{codigo:X8}). Prueba desde Configuración → Activación → Cambiar clave de producto."),
        };
    }

    /// <summary>Consulta si Windows está activado (solo lectura).</summary>
    public async Task<EstadoLicencia> LicenciaAsync(CancellationToken cancelacion = default)
    {
        const string script = "(Get-CimInstance SoftwareLicensingProduct -Filter \"ApplicationID='55c92734-d682-4d71-983e-d6ec3f16059f' AND PartialProductKey IS NOT NULL\" | Select-Object -First 1).LicenseStatus";
        var r = await procesos.EjecutarAsync("powershell.exe",
            $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {ConfiguradorAvanzado.Codificar(script)}",
            TimeSpan.FromSeconds(60), cancelacion).ConfigureAwait(false);
        return r.Exito ? LeerLicencia(r.Salida) : EstadoLicencia.Desconocido;
    }

    /// <summary>LicenseStatus: 1 activada; 0 sin licencia; 2-4 y 6 periodos de gracia; 5 notificación (sin activar).</summary>
    internal static EstadoLicencia LeerLicencia(string salida) => int.TryParse(salida.Trim(), out var s)
        ? s switch
        {
            1 => EstadoLicencia.Activada,
            0 or 5 => EstadoLicencia.SinActivar,
            2 or 3 or 4 or 6 => EstadoLicencia.PeriodoDeGracia,
            _ => EstadoLicencia.Desconocido,
        }
        : EstadoLicencia.Desconocido;
}

public sealed record ResultadoCambio(bool Exito, string Mensaje);
