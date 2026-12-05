using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using PersonalizaWindows.Core.Modelos;

namespace PersonalizaWindows.Core.Cursores;

/// <summary>Tamaño de los cursores (cada paquete trae carpetas Regular, Large y Extra-Large).</summary>
public enum TamanoCursor { Normal, Grande, MuyGrande }

/// <summary>Un paquete de cursores con descarga oficial para Windows, fijado por versión y huella.</summary>
/// <param name="Prefijo">Inicio de las carpetas dentro del zip, p. ej. "Bibata-Modern-Classic".</param>
/// <param name="Descargas">Descargas del paquete para Windows en GitHub (dic. 2026), para ordenar por popularidad.</param>
public sealed record PaqueteCursores(
    string Id, string Nombre, string Descripcion, string Autor, string Licencia, string Url, string Sha256, long Tamano,
    string Prefijo, int Descargas, string Repositorio, bool OscuroSobreClaro);

/// <summary>Cursores populares de código abierto. Los de ful1e5 son de los más descargados de GitHub y publican versiones para Windows.</summary>
public static class CatalogoCursores
{
    private const string Gpl = "GPL-3.0";
    private const string F = "https://github.com/ful1e5/";

    private static PaqueteCursores P(string id, string nombre, string descripcion, string repo, string ruta, string sha, long tamano,
        string prefijo, int descargas, bool oscuro) =>
        new(id, nombre, descripcion, "ful1e5 (Abdulkaiz Khatri)", Gpl, F + repo + "/releases/download/" + ruta, sha, tamano, prefijo, descargas,
            "https://github.com/ful1e5/" + repo, oscuro);

    public static IReadOnlyList<PaqueteCursores> Paquetes { get; } =
    [
        P("bibata-classic", "Bibata Modern Classic", "El más popular: negro, redondeado y animado.", "Bibata_Cursor",
            "v2.0.7/Bibata-Modern-Classic-Windows.zip", "b98eca4077d6e7796ff7e710e4d220ca13439f1118160d1e7b3db9e91fdec2be", 11_131_753,
            "Bibata-Modern-Classic", 46_136, true),
        P("bibata-ice", "Bibata Modern Ice", "Bibata en blanco: se ve muy bien sobre fondos oscuros.", "Bibata_Cursor",
            "v2.0.7/Bibata-Modern-Ice-Windows.zip", "0045e40324da5b540b3bee260f53d0792df62be9cdef91655a024ae9f151bd04", 10_277_542,
            "Bibata-Modern-Ice", 34_049, false),
        P("macos", "macOS", "Los cursores de Mac, con la ruedita de colores al cargar.", "apple_cursor",
            "v2.0.1/macOS-Windows.zip", "64a2c74780908954a2ec497f67919709280ebb8ebdf3e3b9336bac071589c9de", 2_813_335,
            "macOS", 32_732, true),
        P("bibata-amber", "Bibata Modern Amber", "Bibata en ámbar, cálido y llamativo.", "Bibata_Cursor",
            "v2.0.7/Bibata-Modern-Amber-Windows.zip", "5151e0f8648d00fb734fea501def12b5cc1fbc65ba12a6e28db2e1295ebf8961", 11_979_435,
            "Bibata-Modern-Amber", 16_151, true),
        P("macos-blanco", "macOS blanco", "Los de Mac en blanco, para escritorios oscuros.", "apple_cursor",
            "v2.0.1/macOS-White-Windows.zip", "241585cf0f2476fc89b1fc6f6a773e06749ae35cff55f6a0daed5722a3b1c794", 2_640_363,
            "macOS-White", 14_031, false),
        P("bibata-original", "Bibata Original Classic", "Bibata con puntas afiladas en vez de redondeadas.", "Bibata_Cursor",
            "v2.0.7/Bibata-Original-Classic-Windows.zip", "5b1d47004039f5c844f0e21fa3498f6396790e9133ea7f8396e6487a3000a34e", 11_075_566,
            "Bibata-Original-Classic", 9_843, true),
        P("breezex-negro", "BreezeX Black", "Inspirado en KDE Plasma, negro y nítido.", "BreezeX_Cursor",
            "v2.0.1/BreezeX-Black-Windows.zip", "6f9428a29ca73f66710ea26a1c8c6b80f6ad4bda628af1aef889e9c6335005e1", 9_025_526,
            "BreezeX-Black", 4_567, true),
        P("breezex-claro", "BreezeX Light", "BreezeX en blanco.", "BreezeX_Cursor",
            "v2.0.1/BreezeX-Light-Windows.zip", "743ef8050af98730fa370a40ff2040c3c4524e250b8e1642e4d09d7c9fc784ba", 10_957_095,
            "BreezeX-Light", 3_682, false),
        P("googledot-negro", "Google Dot Black", "Estilo Google: flecha con un punto, minimalista.", "Google_Cursor",
            "v2.0.0/GoogleDot-Black-Windows.zip", "10876e7c232e19e0805aba1aa2ca4393d047e8091cf3fe0266db567078bf2a71", 897_098,
            "GoogleDot-Black", 3_711, true),
        P("googledot-azul", "Google Dot Blue", "Google Dot en azul, a juego con WolfCore.", "Google_Cursor",
            "v2.0.0/GoogleDot-Blue-Windows.zip", "0fbecb1659e2c01ff6f5028aff29b0696e2b01b39a81f084f7e713b92443baf3", 906_807,
            "GoogleDot-Blue", 1_921, true),
        P("fuchsia-pop", "Fuchsia Pop", "Inspirado en Fuchsia de Google, con color.", "fuchsia-cursor",
            "v2.0.1/Fuchsia-Pop-Windows.zip", "7b1064c600f1fa7a843ef1348f8f0b9eb60ce4bd4926d9a604812a54a7b3a052", 9_376_935,
            "Fuchsia-Pop", 433, true),
        P("banana", "Banana", "Divertido: el cursor es un plátano.", "banana-cursor",
            "v2.0.0/Banana-Windows.zip", "854c66d43ae6783ebad9c240f1dee187791d05a5920248acdd642c864159f2f9", 11_536_355,
            "Banana", 2_318, true),
    ];

    /// <summary>Otros muy populares que solo se bajan a mano desde su página (sin licencia para descargarlos por la app).</summary>
    public static IReadOnlyList<SitioRecomendado> Sitios { get; } =
    [
        new("Windows 11 Cursors Concept", "El pack más descargado de DeviantArt (claro y oscuro)",
            "https://www.deviantart.com/jepricreations/art/Windows-11-Cursors-Concept-v2-886489356"),
        new("Posy's Cursor", "Clásicos y muy precisos", "https://www.michieldb.nl/other/cursors/"),
        new("RW Designer", "Miles de cursores de la comunidad", "https://www.rw-designer.com/cursor-library"),
    ];

    public static PaqueteCursores? Buscar(string id) => Paquetes.FirstOrDefault(p => p.Id == id);

    public static IReadOnlyList<string> HostsPermitidos { get; } =
        ["github.com", "objects.githubusercontent.com", "release-assets.githubusercontent.com"];

    public static string Sufijo(TamanoCursor t) => t switch
    {
        TamanoCursor.Grande => "-Large-Windows/",
        TamanoCursor.MuyGrande => "-Extra-Large-Windows/",
        _ => "-Regular-Windows/",
    };

    /// <summary>Los 17 papeles de cursor de Windows en el orden en que los guarda un esquema (Control Panel\Cursors\Schemes).</summary>
    public static IReadOnlyList<string> Papeles { get; } =
        ["Arrow", "Help", "AppStarting", "Wait", "Crosshair", "IBeam", "NWPen", "No", "SizeNS", "SizeWE",
         "SizeNWSE", "SizeNESW", "SizeAll", "UpArrow", "Hand", "Pin", "Person"];

    /// <summary>El esquema "Predeterminado de Windows" (Aero), tal como lo deja Windows en una instalación limpia.</summary>
    public static IReadOnlyDictionary<string, string> PorDefecto { get; } = new Dictionary<string, string>
    {
        ["Arrow"] = @"%SystemRoot%\cursors\aero_arrow.cur", ["Help"] = @"%SystemRoot%\cursors\aero_helpsel.cur",
        ["AppStarting"] = @"%SystemRoot%\cursors\aero_working.ani", ["Wait"] = @"%SystemRoot%\cursors\aero_busy.ani",
        ["Crosshair"] = "", ["IBeam"] = "", ["NWPen"] = @"%SystemRoot%\cursors\aero_pen.cur",
        ["No"] = @"%SystemRoot%\cursors\aero_unavail.cur", ["SizeNS"] = @"%SystemRoot%\cursors\aero_ns.cur",
        ["SizeWE"] = @"%SystemRoot%\cursors\aero_ew.cur", ["SizeNWSE"] = @"%SystemRoot%\cursors\aero_nwse.cur",
        ["SizeNESW"] = @"%SystemRoot%\cursors\aero_nesw.cur", ["SizeAll"] = @"%SystemRoot%\cursors\aero_move.cur",
        ["UpArrow"] = @"%SystemRoot%\cursors\aero_up.cur", ["Hand"] = @"%SystemRoot%\cursors\aero_link.cur",
        ["Pin"] = @"%SystemRoot%\cursors\aero_pin.cur", ["Person"] = @"%SystemRoot%\cursors\aero_person.cur",
    };

    public const string NombrePorDefecto = "Windows Default";

    /// <summary>
    /// Lee el install.inf de un paquete y devuelve qué archivo va en cada papel. Usa la lista del esquema
    /// (HKCU,"Control Panel\Cursors\Schemes") y la sección [Strings]; así sirve para los dos formatos de clickgen.
    /// </summary>
    public static IReadOnlyDictionary<string, string> LeerInf(string inf)
    {
        var cadenas = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var enStrings = false;
        string? esquema = null;
        var directos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var bruta in inf.Split('\n'))
        {
            var linea = bruta.Trim();
            if (linea.StartsWith('[')) { enStrings = linea.Equals("[Strings]", StringComparison.OrdinalIgnoreCase); continue; }
            if (enStrings && linea.Split('=', 2) is [var k, var v]) cadenas[k.Trim()] = v.Trim().Trim('"');
            if (linea.StartsWith(@"HKCU,""Control Panel\Cursors\Schemes""", StringComparison.OrdinalIgnoreCase))
                esquema = linea.Split(",,", 2) is [_, var lista] ? lista.Trim().Trim('"') : null;
            // Formato nuevo: una línea por papel, p. ej. HKCU,"Control Panel\Cursors",Arrow,0x00020000,"%10%\%CUR_DIR%\%pointer%"
            else if (Regex.Match(linea, @"^HKCU,""Control Panel\\Cursors"",([A-Za-z-]+),0x[0-9A-Fa-f]+,""(.*)""$", RegexOptions.IgnoreCase) is { Success: true } m)
                directos[m.Groups[1].Value] = m.Groups[2].Value;
        }
        string? Archivo(string valor) =>
            Regex.Matches(valor, "%([^%]+)%").Select(x => x.Groups[1].Value).LastOrDefault() is { } clave &&
            cadenas.TryGetValue(clave, out var archivo) ? NombreSeguro(archivo) : null;

        var papeles = new Dictionary<string, string>();
        if (directos.Count > 0)
        {
            foreach (var papel in Papeles)
                if (directos.TryGetValue(papel, out var valor) && Archivo(valor) is { } a) papeles[papel] = a;
            return papeles;
        }
        if (esquema is null) return papeles;
        // Formato antiguo: solo la lista del esquema, en el orden fijo de Windows.
        var partes = esquema.Split(',');
        for (var i = 0; i < partes.Length && i < Papeles.Count; i++)
            if (Archivo(partes[i]) is { } a) papeles[Papeles[i]] = a;
        return papeles;
    }

    /// <summary>Solo nombres simples de .cur o .ani (nada de rutas).</summary>
    public static string? NombreSeguro(string nombre)
    {
        var n = Path.GetFileName(nombre.Replace('\\', '/'));
        return n.Length is > 0 and < 80 && n == nombre && n.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
               (n.EndsWith(".cur", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".ani", StringComparison.OrdinalIgnoreCase))
            ? n : null;
    }
}

/// <summary>Acceso a HKCU\Control Panel\Cursors (abstraído para las pruebas).</summary>
public interface IRegistroCursores
{
    string? Leer(string nombre);
    void Escribir(string nombre, string valor);
    void RegistrarEsquema(string nombre, string valor);
    /// <summary>Pide a Windows que recargue los cursores (sin cerrar sesión).</summary>
    void Recargar();
}

public sealed record ResultadoCursores(bool Exito, string Mensaje);

/// <summary>Descarga, verifica e instala paquetes de cursores para el usuario (sin administrador), y los deshace.</summary>
public sealed class InstaladorCursores(HttpClient http, IRegistroCursores registro, string carpetaDatos)
{
    private string CarpetaCursores => Path.Combine(carpetaDatos, "Cursores");
    private string RutaAnterior => Path.Combine(carpetaDatos, "cursores-anteriores.json");

    /// <summary>Esquema activo (nombre que muestra Windows), o null.</summary>
    public string? Actual => registro.Leer("");

    public bool EstaActivo(PaqueteCursores p) => Actual?.StartsWith(p.Prefijo + "-", StringComparison.OrdinalIgnoreCase) == true;

    public bool PuedeDeshacer => File.Exists(RutaAnterior);

    public async Task<ResultadoCursores> InstalarAsync(PaqueteCursores p, TamanoCursor tamano,
        IProgress<double>? progreso = null, CancellationToken cancelacion = default)
    {
        var temporal = Path.Combine(Path.GetTempPath(), "WolfCore", "cursores-" + Guid.NewGuid().ToString("N") + ".zip");
        Directory.CreateDirectory(Path.GetDirectoryName(temporal)!);
        try
        {
            using (var r = await http.GetAsync(p.Url, HttpCompletionOption.ResponseHeadersRead, cancelacion).ConfigureAwait(false))
            {
                r.EnsureSuccessStatusCode();
                var host = r.RequestMessage?.RequestUri?.Host ?? "";
                if (!CatalogoCursores.HostsPermitidos.Contains(host, StringComparer.OrdinalIgnoreCase))
                    return new(false, $"La descarga terminó en un sitio no esperado ({host}).");
                await using var origen = await r.Content.ReadAsStreamAsync(cancelacion).ConfigureAwait(false);
                await using var destino = File.Create(temporal);
                var bufer = new byte[81920];
                long leidos = 0;
                int n;
                while ((n = await origen.ReadAsync(bufer, cancelacion).ConfigureAwait(false)) > 0)
                {
                    leidos += n;
                    if (leidos > p.Tamano * 2) return new(false, "La descarga es más grande de lo esperado y se canceló.");
                    await destino.WriteAsync(bufer.AsMemory(0, n), cancelacion).ConfigureAwait(false);
                    progreso?.Report(Math.Min(1, (double)leidos / p.Tamano));
                }
            }
            await using (var f = File.OpenRead(temporal))
            {
                var huella = Convert.ToHexStringLower(await SHA256.HashDataAsync(f, cancelacion).ConfigureAwait(false));
                if (huella != p.Sha256) return new(false, "El paquete descargado no coincide con la versión verificada y no se instaló.");
            }
            return Instalar(p, tamano, temporal);
        }
        catch (HttpRequestException ex)
        {
            return new(false, "No se pudo descargar: " + ex.Message);
        }
        finally
        {
            try { File.Delete(temporal); } catch (IOException) { }
        }
    }

    /// <summary>Extrae la carpeta del tamaño elegido y la aplica (separado de la descarga para poder probarlo).</summary>
    public ResultadoCursores Instalar(PaqueteCursores p, TamanoCursor tamano, string zip)
    {
        var carpetaZip = p.Prefijo + CatalogoCursores.Sufijo(tamano);
        var destino = Path.Combine(CarpetaCursores, $"{p.Id}-{tamano.ToString().ToLowerInvariant()}");
        if (Directory.Exists(destino)) Directory.Delete(destino, recursive: true);
        Directory.CreateDirectory(destino);
        string? inf = null;
        using (var paquete = ZipFile.OpenRead(zip))
        {
            foreach (var e in paquete.Entries.Where(e => e.FullName.StartsWith(carpetaZip, StringComparison.OrdinalIgnoreCase)))
            {
                var nombre = e.FullName[carpetaZip.Length..];
                if (nombre.Equals("install.inf", StringComparison.OrdinalIgnoreCase))
                {
                    using var lector = new StreamReader(e.Open());
                    inf = lector.ReadToEnd();
                }
                else if (CatalogoCursores.NombreSeguro(nombre) is { } seguro && e.Length < 8_000_000)
                {
                    e.ExtractToFile(Path.Combine(destino, seguro), overwrite: true);
                }
            }
        }
        if (inf is null) return new(false, $"El paquete no trae la carpeta {carpetaZip.TrimEnd('/')}.");
        var papeles = CatalogoCursores.LeerInf(inf);
        var faltan = papeles.Where(kv => !File.Exists(Path.Combine(destino, kv.Value))).Select(kv => kv.Key).ToList();
        if (papeles.Count < 10 || faltan.Count > 0) return new(false, "El paquete está incompleto: " + string.Join(", ", faltan));

        GuardarAnterior();
        var esquema = $"{p.Prefijo}-{tamano} (WolfCore)";
        var valores = CatalogoCursores.Papeles.Select(papel => papeles.TryGetValue(papel, out var a) ? Path.Combine(destino, a) : "").ToList();
        registro.RegistrarEsquema(esquema, string.Join(',', valores));
        for (var i = 0; i < CatalogoCursores.Papeles.Count; i++) registro.Escribir(CatalogoCursores.Papeles[i], valores[i]);
        registro.Escribir("", esquema);
        registro.Escribir("Scheme Source", "1");
        registro.Recargar();
        return new(true, $"Cursores {p.Nombre} aplicados.");
    }

    /// <summary>Guarda los cursores que había antes (solo si aún no hay copia, para volver siempre al estado anterior a WolfCore).</summary>
    private void GuardarAnterior()
    {
        if (PuedeDeshacer) return;
        var antes = new Dictionary<string, string?> { [""] = registro.Leer(""), ["Scheme Source"] = registro.Leer("Scheme Source") };
        foreach (var papel in CatalogoCursores.Papeles) antes[papel] = registro.Leer(papel);
        Directory.CreateDirectory(carpetaDatos);
        File.WriteAllText(RutaAnterior, JsonSerializer.Serialize(antes));
    }

    /// <summary>Vuelve a los cursores que había antes de usar WolfCore.</summary>
    public ResultadoCursores Deshacer()
    {
        if (!PuedeDeshacer) return new(false, "No hay cursores anteriores guardados.");
        var antes = JsonSerializer.Deserialize<Dictionary<string, string?>>(File.ReadAllText(RutaAnterior)) ?? [];
        foreach (var (nombre, valor) in antes) registro.Escribir(nombre, valor ?? "");
        registro.Recargar();
        File.Delete(RutaAnterior);
        return new(true, "Volviste a tus cursores de antes.");
    }

    /// <summary>Pone el esquema "Predeterminado de Windows".</summary>
    public ResultadoCursores PonerPorDefecto()
    {
        GuardarAnterior();
        foreach (var (papel, valor) in CatalogoCursores.PorDefecto) registro.Escribir(papel, valor);
        registro.Escribir("", CatalogoCursores.NombrePorDefecto);
        registro.Escribir("Scheme Source", "2");
        registro.Recargar();
        return new(true, "Cursores de Windows restaurados.");
    }
}

/// <summary>Registro real: HKCU\Control Panel\Cursors y SystemParametersInfo(SPI_SETCURSORS).</summary>
[SupportedOSPlatform("windows")]
public sealed class RegistroCursoresWindows : IRegistroCursores
{
    private const string Clave = @"Control Panel\Cursors";

    public string? Leer(string nombre)
    {
        using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Clave);
        return k?.GetValue(nombre, null, Microsoft.Win32.RegistryValueOptions.DoNotExpandEnvironmentNames)?.ToString();
    }

    public void Escribir(string nombre, string valor)
    {
        using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Clave);
        if (nombre == "Scheme Source" && valor.Length == 0) { k.DeleteValue(nombre, throwOnMissingValue: false); return; }
        if (nombre == "Scheme Source" && int.TryParse(valor, out var n))
            k.SetValue(nombre, n, Microsoft.Win32.RegistryValueKind.DWord);
        else
            k.SetValue(nombre, valor, nombre.Length == 0 ? Microsoft.Win32.RegistryValueKind.String : Microsoft.Win32.RegistryValueKind.ExpandString);
    }

    public void RegistrarEsquema(string nombre, string valor)
    {
        using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Clave + @"\Schemes");
        k.SetValue(nombre, valor, Microsoft.Win32.RegistryValueKind.ExpandString);
    }

    public void Recargar() => SystemParametersInfoW(0x0057 /* SPI_SETCURSORS */, 0, 0, 0x01 | 0x02);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfoW(uint accion, uint param, nint datos, uint flags);
}
