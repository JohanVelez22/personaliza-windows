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
    string Prefijo, int Descargas, string Repositorio, bool OscuroSobreClaro, string? CarpetaUnica = null)
{
    /// <summary>Los paquetes con <see cref="CarpetaUnica"/> traen un solo tamaño.</summary>
    public bool TieneTamanos => CarpetaUnica is null;
}

/// <summary>Cursores populares de código abierto. Los de ful1e5 son de los más descargados de GitHub y publican versiones para Windows.</summary>
public static class CatalogoCursores
{
    private const string Gpl = "GPL-3.0";
    private const string F = "https://github.com/ful1e5/";

    private static PaqueteCursores P(string id, string nombre, string descripcion, string repo, string ruta, string sha, long tamano,
        string prefijo, int descargas, bool oscuro, string? carpetaUnica = null) =>
        new(id, nombre, descripcion, "ful1e5 (Abdulkaiz Khatri)", Gpl, F + repo + "/releases/download/" + ruta, sha, tamano, prefijo, descargas,
            "https://github.com/ful1e5/" + repo, oscuro, carpetaUnica);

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
        P("bibata-classic-zurdo", "Bibata Modern Classic (zurdos)", "El Bibata más popular, con la flecha hacia la derecha para zurdos.", "Bibata_Cursor",
            "v2.0.7/Bibata-Modern-Classic-Right-Windows.zip", "0949d0857d614bbbea79350b823a5cc7203b4220a716350918ef40f647d450bc", 11_104_412,
            "Bibata-Modern-Classic-Right", 10_835, true),
        P("bibata-ice-zurdo", "Bibata Modern Ice (zurdos)", "Bibata blanco para zurdos.", "Bibata_Cursor",
            "v2.0.7/Bibata-Modern-Ice-Right-Windows.zip", "6adec5b9db0e3c5ec218821a1c1f62ccd83f43fd2257a0e31b1a99d815f7e9c3", 10_232_040,
            "Bibata-Modern-Ice-Right", 12_295, false),
        P("bibata-amber-zurdo", "Bibata Modern Amber (zurdos)", "Bibata ámbar para zurdos.", "Bibata_Cursor",
            "v2.0.7/Bibata-Modern-Amber-Right-Windows.zip", "6a68cfefaa082445dcc2cb647ee4f4d17d8f4c858fc3d5d0165cd44561ac78cc", 11_993_526,
            "Bibata-Modern-Amber-Right", 13_427, true),
        P("bibata-original-ice", "Bibata Original Ice", "Bibata de puntas afiladas, en blanco.", "Bibata_Cursor",
            "v2.0.7/Bibata-Original-Ice-Windows.zip", "868f2afc0fd91d334ec71962c339606defa5d85ce58fccc04485d54a4ac71aa2", 10_184_464,
            "Bibata-Original-Ice", 9_729, false),
        P("bibata-original-amber", "Bibata Original Amber", "Bibata de puntas afiladas, en ámbar.", "Bibata_Cursor",
            "v2.0.7/Bibata-Original-Amber-Windows.zip", "cdae96d74c55e11142a72a1d8cc9a2a2c4a9efd3e792623dd1033043f319e4e5", 11_894_568,
            "Bibata-Original-Amber", 4_301, true),
        P("breezex-oscuro", "BreezeX Dark", "BreezeX gris oscuro, sobrio.", "BreezeX_Cursor",
            "v2.0.1/BreezeX-Dark-Windows.zip", "b678c0650257a3286a02ab73d0e2c10c05fa5e81fcd9b9b9c7e006306f1dabd7", 10_045_710,
            "BreezeX-Dark", 3_291, true),
        P("googledot-blanco", "Google Dot White", "Google Dot en blanco, para fondos oscuros.", "Google_Cursor",
            "v2.0.0/GoogleDot-White-Windows.zip", "e020a52418d0b321d8e905841d16414236424b2d80a338319382daaabda8e025", 883_522,
            "GoogleDot-White", 2_515, false),
        P("googledot-rojo", "Google Dot Red", "Google Dot en rojo, llamativo.", "Google_Cursor",
            "v2.0.0/GoogleDot-Red-Windows.zip", "650736629eeccf5a8ec8bb4466243e90e077a24a0e6fca6ca77da1a183f94edd", 801_323,
            "GoogleDot-Red", 1_196, true),
        P("xcursor-pro-oscuro", "XCursor Pro Dark", "Moderno y redondeado, estilo macOS, en negro.", "XCursor-pro",
            "v2.0.2/XCursor-Pro-Dark-Windows.zip", "8b3235a6700017934f9092907ead683faf2e25de5d7934f773c44e04de6d8cc0", 7_803_589,
            "XCursor-Pro-Dark", 879, true),
        P("xcursor-pro-claro", "XCursor Pro Light", "XCursor Pro en blanco.", "XCursor-pro",
            "v2.0.2/XCursor-Pro-Light-Windows.zip", "39c2074727bd6f1f3a6e4f1faf5f4bb3a08a314db91e020c5a405cfc94a356d1", 8_239_072,
            "XCursor-Pro-Light", 672, false),
        P("xcursor-pro-rojo", "XCursor Pro Red", "XCursor Pro en rojo.", "XCursor-pro",
            "v2.0.2/XCursor-Pro-Red-Windows.zip", "4938ebcf5fc71279bc2335ab2ae4692fa6febb63bcf514d08ff911c396f21a26", 7_848_357,
            "XCursor-Pro-Red", 395, true),
        P("fuchsia", "Fuchsia", "El de Fuchsia de Google: puntos de color, minimalista.", "fuchsia-cursor",
            "v2.0.1/Fuchsia-Windows.zip", "4abdbadb36e0a24410792a8f372a3eaacf9b08f63c4a0ad29170c89e8e435c68", 9_102_015,
            "Fuchsia", 458, false),
        P("fuchsia-amber", "Fuchsia Amber", "Fuchsia en ámbar.", "fuchsia-cursor",
            "v2.0.1/Fuchsia-Amber-Windows.zip", "203aeeb2122f638f70b5afc569de89be3d9f3037b3fbd47c39e58088f345e997", 8_268_989,
            "Fuchsia-Amber", 359, true),
        P("fuchsia-rojo", "Fuchsia Red", "Fuchsia en rojo.", "fuchsia-cursor",
            "v2.0.1/Fuchsia-Red-Windows.zip", "f9a4e06d3d9ac5b3958872cf88753b05a2d1697866e6b49755d97276e71993c4", 6_088_905,
            "Fuchsia-Red", 315, true),
        P("banana-azul", "Banana Blue", "El plátano, en azul.", "banana-cursor",
            "v2.0.0/Banana-Blue-Windows.zip", "274f9a1754ef4cc0df7c203ce54d3c1cd1bf070cbcee7e558766e5fc8a2008c5", 11_782_152,
            "Banana-Blue", 425, true),
        P("banana-verde", "Banana Green", "El plátano, en verde.", "banana-cursor",
            "v2.0.0/Banana-Green-Windows.zip", "3f55651f52ef156262f9fa72905ab4a313c84adaf19ea275ed16f3afe64d9051", 11_709_768,
            "Banana-Green", 258, true),
        P("banana-rojo", "Banana Red", "El plátano, en rojo.", "banana-cursor",
            "v2.0.0/Banana-Red-Windows.zip", "235530322beea7d8c582d8f4018bf2aae69d1d92f0c7eba69f5a9df15509055c", 11_678_950,
            "Banana-Red", 212, true),
        P("bibata-dodgerblue", "Bibata Modern DodgerBlue", "Bibata en azul intenso (un solo tamaño).", "Bibata_Extra_Cursor",
            "v1.0.1/Bibata-Modern-DodgerBlue-Windows.zip", "840aa39672bad81d9d9c09b62789de340f32d7abce1f52b14cfab6035570bdfa", 258_432,
            "Bibata-Modern-DodgerBlue", 343, true, "Bibata-Modern-DodgerBlue-Windows/"),
        P("bibata-rosa", "Bibata Modern Pink", "Bibata en rosa (un solo tamaño).", "Bibata_Extra_Cursor",
            "v1.0.1/Bibata-Modern-Pink-Windows.zip", "155670c39fdb72682bb85ef51b6b4963ef797d9eac0ef494b82d63df5219ee2b", 238_755,
            "Bibata-Modern-Pink", 289, true, "Bibata-Modern-Pink-Windows/"),
        P("bibata-turquesa", "Bibata Modern Turquoise", "Bibata en turquesa (un solo tamaño).", "Bibata_Extra_Cursor",
            "v1.0.1/Bibata-Modern-Turquoise-Windows.zip", "8327537896e96dd2d60f2baeb26c4518ead220ac8b1a87546a407fa117ae0548", 238_309,
            "Bibata-Modern-Turquoise", 286, true, "Bibata-Modern-Turquoise-Windows/"),
        P("bibata-rojo", "Bibata Modern DarkRed", "Bibata en rojo oscuro (un solo tamaño).", "Bibata_Extra_Cursor",
            "v1.0.1/Bibata-Modern-DarkRed-Windows.zip", "3f9e8ab64b4eedbb48331659b7ee9ae89ff50202f62592a4b064e40d14cdbf50", 271_628,
            "Bibata-Modern-DarkRed", 340, true, "Bibata-Modern-DarkRed-Windows/"),
        new("nordzy", "Nordzy", "Inspirado en la paleta Nord: oscuro y elegante (un solo tamaño).", "alvatip", Gpl,
            "https://github.com/alvatip/Nordzy-cursors/releases/download/v2.4.0/Nordzy-cursors_windows.zip", "1396ed4e6777a9965682abe4a2475b53c0de70f938612141943705b804f7f28b", 2_684_885,
            "Nordzy-cursors", 692, "https://github.com/alvatip/Nordzy-cursors", true, "Nordzy-cursors/"),
        new("nordzy-blanco", "Nordzy White", "Nordzy en blanco (un solo tamaño).", "alvatip", Gpl,
            "https://github.com/alvatip/Nordzy-cursors/releases/download/v2.4.0/Nordzy-cursors-white_windows.zip", "83b9f9bb22887b275008591b9300bf5baa518a264d967c059a7ba9f8506e254c", 2_685_095,
            "Nordzy-cursors-white", 410, "https://github.com/alvatip/Nordzy-cursors", false, "Nordzy-cursors-white/"),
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

    private static readonly (string Papel, string[] Claves)[] Pistas =
    [
        ("Hand", ["link", "hand", "linkselect", "pointinghand"]),
        ("Arrow", ["arrow", "normal", "normalselect", "pointer", "default", "leftptr"]),
        ("Help", ["help", "helpselect"]),
        ("AppStarting", ["working", "appstarting", "workinginbackground", "work", "progress", "background"]),
        ("Wait", ["busy", "wait"]),
        ("Crosshair", ["cross", "crosshair", "precision", "precisionselect"]),
        ("IBeam", ["text", "ibeam", "beam", "textselect"]),
        ("NWPen", ["handwriting", "pen", "nwpen"]),
        ("No", ["unavailable", "no", "notallowed", "forbidden"]),
        ("SizeNS", ["vert", "ns", "sizens", "verticalresize", "nsresize"]),
        ("SizeWE", ["horz", "ew", "sizewe", "horizontalresize", "ewresize"]),
        ("SizeNWSE", ["dgn1", "nwse", "sizenwse", "diagonalresize1", "diagonal1"]),
        ("SizeNESW", ["dgn2", "nesw", "sizenesw", "diagonalresize2", "diagonal2"]),
        ("SizeAll", ["move", "sizeall", "allscroll"]),
        ("UpArrow", ["alternate", "up", "uparrow", "altselect"]),
        ("Pin", ["pin", "locationselect"]),
        ("Person", ["person", "personselect"]),
    ];

    /// <summary>Asigna cada archivo a un papel de Windows por su nombre (para paquetes sin install.inf).</summary>
    public static IReadOnlyDictionary<string, string> PorNombre(IEnumerable<string> archivos)
    {
        static string Normal(string n) => new(Path.GetFileNameWithoutExtension(n).ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        var lista = archivos.Where(a => NombreSeguro(a) is not null).ToList();
        var r = new Dictionary<string, string>();
        var usados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var exacto in new[] { true, false })
            foreach (var (papel, claves) in Pistas)
            {
                if (r.ContainsKey(papel)) continue;
                var a = lista.FirstOrDefault(x => !usados.Contains(x) && claves.Any(c => exacto ? Normal(x) == c : c.Length >= 4 && Normal(x).Contains(c)));
                if (a is not null) { r[papel] = a; usados.Add(a); }
            }
        return r;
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

    public bool EstaActivo(PaqueteCursores p) =>
        Enum.GetValues<TamanoCursor>().Any(t => string.Equals(Actual, NombreEsquema(p, t), StringComparison.OrdinalIgnoreCase));

    /// <summary>Nombre del esquema en Windows (exacto: "Bibata-Modern-Classic" no confunde con "…-Classic-Right").</summary>
    public static string NombreEsquema(PaqueteCursores p, TamanoCursor t) => $"{p.Prefijo}-{t} (WolfCore)";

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
        var carpetaZip = p.CarpetaUnica ?? p.Prefijo + CatalogoCursores.Sufijo(tamano);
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

        Aplicar(NombreEsquema(p, tamano), destino, papeles);
        return new(true, $"Cursores {p.Nombre} aplicados.");
    }

    private void Aplicar(string esquema, string carpeta, IReadOnlyDictionary<string, string> papeles)
    {
        GuardarAnterior();
        var valores = CatalogoCursores.Papeles.Select(papel => papeles.TryGetValue(papel, out var a) ? Path.Combine(carpeta, a) : "").ToList();
        registro.RegistrarEsquema(esquema, string.Join(',', valores));
        for (var i = 0; i < CatalogoCursores.Papeles.Count; i++) registro.Escribir(CatalogoCursores.Papeles[i], valores[i]);
        registro.Escribir("", esquema);
        registro.Escribir("Scheme Source", "1");
        registro.Recargar();
    }

    /// <summary>
    /// Importa cursores bajados de cualquier sitio (DeviantArt, RW Designer…): un .zip, un install.inf o una
    /// carpeta con archivos .cur/.ani. Usa el install.inf si lo trae (eligiendo el del tamaño pedido cuando
    /// hay varios) y, si no, reconoce cada cursor por su nombre (arrow, busy, link, move…).
    /// Solo copia archivos .cur/.ani a la carpeta de la app; nada se ejecuta.
    /// </summary>
    public ResultadoCursores Importar(string ruta, TamanoCursor tamano = TamanoCursor.Normal)
    {
        var trabajo = Path.Combine(Path.GetTempPath(), "WolfCore", "importar-" + Guid.NewGuid().ToString("N"));
        try
        {
            // Todo se lleva a una carpeta de trabajo como (ruta relativa → contenido), sin rutas peligrosas.
            var archivos = new Dictionary<string, Func<Stream>>(StringComparer.OrdinalIgnoreCase);
            ZipArchive? zip = null;
            try
            {
                if (File.Exists(ruta) && ruta.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    if (new FileInfo(ruta).Length > 200_000_000) return new(false, "El archivo es demasiado grande.");
                    zip = ZipFile.OpenRead(ruta);
                    foreach (var e in zip.Entries.Where(e => e.Length is > 0 and < 8_000_000))
                        archivos[e.FullName.Replace('\\', '/')] = e.Open;
                }
                else
                {
                    var carpeta = Directory.Exists(ruta) ? ruta : Path.GetDirectoryName(ruta) ?? ruta;
                    if (!Directory.Exists(carpeta)) return new(false, "No se encontró la carpeta o el archivo.");
                    foreach (var f in Directory.EnumerateFiles(carpeta, "*", SearchOption.AllDirectories).Take(2000))
                        if (new FileInfo(f).Length < 8_000_000)
                            archivos[Path.GetRelativePath(carpeta, f).Replace('\\', '/')] = () => File.OpenRead(f);
                }

                var infs = archivos.Keys.Where(k => k.EndsWith(".inf", StringComparison.OrdinalIgnoreCase)).ToList();
                var marca = tamano switch { TamanoCursor.Grande => "-large", TamanoCursor.MuyGrande => "extra-large", _ => "regular" };
                var inf = infs.FirstOrDefault(i => i.Contains(marca, StringComparison.OrdinalIgnoreCase)
                                                   && !(tamano == TamanoCursor.Grande && i.Contains("extra-large", StringComparison.OrdinalIgnoreCase)))
                          ?? infs.OrderBy(i => i.Length).FirstOrDefault();
                string carpetaBase;
                IReadOnlyDictionary<string, string> papeles;
                string? nombre = null;
                if (inf is not null)
                {
                    using var lector = new StreamReader(archivos[inf]());
                    var texto = lector.ReadToEnd();
                    carpetaBase = inf.Contains('/') ? inf[..(inf.LastIndexOf('/') + 1)] : "";
                    papeles = CatalogoCursores.LeerInf(texto);
                    nombre = Regex.Match(texto, @"^\s*SCHEME_NAME\s*=\s*""?([^""\r\n]+)", RegexOptions.Multiline) is { Success: true } m ? m.Groups[1].Value.Trim() : null;
                }
                else
                {
                    // Sin install.inf: la carpeta con más cursores, y cada papel por el nombre del archivo.
                    carpetaBase = archivos.Keys.Where(EsCursor)
                        .GroupBy(k => k.Contains('/') ? k[..(k.LastIndexOf('/') + 1)] : "")
                        .OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "";
                    var nombres = archivos.Keys.Where(k => EsCursor(k) && (k.Contains('/') ? k[..(k.LastIndexOf('/') + 1)] : "") == carpetaBase)
                        .Select(k => k[carpetaBase.Length..]).ToList();
                    papeles = CatalogoCursores.PorNombre(nombres);
                }
                if (!papeles.ContainsKey("Arrow") || papeles.Count < 5)
                    return new(false, "No se reconocieron los cursores (falta install.inf o la flecha normal).");

                nombre = Limpiar(nombre ?? Path.GetFileNameWithoutExtension(ruta.TrimEnd('/', '\\')));
                var destino = Path.Combine(CarpetaCursores, "importado-" + nombre.ToLowerInvariant().Replace(' ', '-'));
                if (Directory.Exists(destino)) Directory.Delete(destino, recursive: true);
                Directory.CreateDirectory(destino);
                var copiados = new Dictionary<string, string>();
                foreach (var (papel, archivo) in papeles)
                {
                    if (CatalogoCursores.NombreSeguro(archivo) is not { } seguro) continue;
                    var clave = archivos.Keys.FirstOrDefault(k => k.Equals(carpetaBase + archivo, StringComparison.OrdinalIgnoreCase));
                    if (clave is null) continue;
                    using (var origen = archivos[clave]()) using (var salida = File.Create(Path.Combine(destino, seguro))) origen.CopyTo(salida);
                    copiados[papel] = seguro;
                }
                if (!copiados.ContainsKey("Arrow")) return new(false, "El paquete no trae la flecha normal.");
                Aplicar(nombre + " (WolfCore)", destino, copiados);
                return new(true, $"Cursores «{nombre}» importados y aplicados ({copiados.Count} de {CatalogoCursores.Papeles.Count}).");
            }
            finally
            {
                zip?.Dispose();
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return new(false, "No se pudo importar: " + ex.Message);
        }
        finally
        {
            try { if (Directory.Exists(trabajo)) Directory.Delete(trabajo, true); } catch (IOException) { }
        }

        static bool EsCursor(string k) => k.EndsWith(".cur", StringComparison.OrdinalIgnoreCase) || k.EndsWith(".ani", StringComparison.OrdinalIgnoreCase);
        static string Limpiar(string n)
        {
            var limpio = new string(n.Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_').ToArray()).Trim();
            return limpio.Length == 0 ? "Importados" : limpio[..Math.Min(limpio.Length, 40)];
        }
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
