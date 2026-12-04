using System.IO.Compression;
using System.Text;
using PersonalizaWindows.Core.Rainmeter;
using PersonalizaWindows.Core.Windows;

namespace PersonalizaWindows.Core.Tests;

public sealed class PaqueteRmskinTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "pw-pruebas-" + Guid.NewGuid().ToString("N"));
    private RutasRainmeter Rutas => new(Path.Combine(_carpeta, "Skins"), Path.Combine(_carpeta, "Layouts"), Path.Combine(_carpeta, "Plugins"));

    public void Dispose()
    {
        if (Directory.Exists(_carpeta)) Directory.Delete(_carpeta, recursive: true);
    }

    /// <summary>Construye un .rmskin de verdad: ZIP + pie de 16 bytes.</summary>
    private static byte[] CrearRmskin(Dictionary<string, string> archivos, bool conPie = true)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            foreach (var (nombre, contenido) in archivos)
            {
                using var w = new StreamWriter(zip.CreateEntry(nombre).Open(), Encoding.UTF8);
                w.Write(contenido);
            }
        var tamanoZip = ms.Length;
        if (conPie)
        {
            ms.Write(BitConverter.GetBytes(tamanoZip));
            ms.Write("RMSKIN\0\0"u8);
        }
        return ms.ToArray();
    }

    private const string Ini = "[rmskin]\nName=Reloj\nAuthor=Ana\nVersion=1.0\nLoadType=Skin\nLoad=Reloj\\Grande\\Reloj.ini\n";

    [Fact]
    public void Instala_skins_y_lee_que_cargar()
    {
        var datos = CrearRmskin(new()
        {
            ["RMSKIN.ini"] = Ini,
            ["Skins/Reloj/Grande/Reloj.ini"] = "[Rainmeter]",
            ["Skins/Reloj/@Resources/fuente.txt"] = "x",
        });

        var r = PaqueteRmskin.Instalar(datos, Rutas, incluirPlugins: false);

        Assert.True(File.Exists(Path.Combine(_carpeta, "Skins", "Reloj", "Grande", "Reloj.ini")));
        Assert.Equal(new[] { "Reloj" }, r.Carpetas);
        Assert.Equal("Reloj", r.Info.Nombre);
        Assert.Equal(("Reloj\\Grande", "Reloj.ini"), r.Info.SkinACargar!.Value);
    }

    [Fact]
    public void Funciona_tambien_sin_el_pie_RMSKIN()
    {
        var datos = CrearRmskin(new() { ["RMSKIN.ini"] = Ini, ["Skins/A/a.ini"] = "" }, conPie: false);
        Assert.Equal(new[] { "A" }, PaqueteRmskin.Instalar(datos, Rutas, false).Carpetas);
    }

    [Fact]
    public void Sin_RMSKIN_ini_no_es_valido()
    {
        var datos = CrearRmskin(new() { ["Skins/A/a.ini"] = "" });
        Assert.Throws<InvalidDataException>(() => PaqueteRmskin.Instalar(datos, Rutas, false));
    }

    [Fact]
    public void Plugins_solo_si_se_permiten()
    {
        var archivos = new Dictionary<string, string>
        {
            ["RMSKIN.ini"] = Ini, ["Skins/A/a.ini"] = "", ["Plugins/64bit/Audio.dll"] = "MZ", ["Plugins/32bit/Audio.dll"] = "MZ",
        };

        var sin = PaqueteRmskin.Instalar(CrearRmskin(archivos), Rutas, incluirPlugins: false);
        Assert.True(sin.TraiaPlugins);
        Assert.False(sin.PluginsInstalados);
        Assert.False(File.Exists(Path.Combine(_carpeta, "Plugins", "Audio.dll")));

        var con = PaqueteRmskin.Instalar(CrearRmskin(archivos), Rutas, incluirPlugins: true);
        Assert.True(con.PluginsInstalados);
        Assert.True(File.Exists(Path.Combine(_carpeta, "Plugins", "Audio.dll")));
    }

    [Theory]
    [InlineData("Skins/../../Windows/malo.dll")]
    [InlineData("Skins/A/../../../malo.ini")]
    [InlineData("Otros/archivo.txt")]
    [InlineData("RMSKIN.bmp")]
    public void Rutas_peligrosas_o_ajenas_se_ignoran(string entrada) =>
        Assert.Null(PaqueteRmskin.Destino(entrada, new RutasRainmeter("C:/R/Skins", "C:/R/Layouts", "C:/R/Plugins"), true));

    [Fact]
    public void Disposicion_se_detecta()
    {
        var info = new InfoRmskin("X", "Y", "1", "Layout", "MiEscritorio");
        Assert.Null(info.SkinACargar);
        Assert.Equal("MiEscritorio", info.DisposicionACargar);
    }

    [Fact]
    public void Las_comillas_no_pueden_inyectar_otros_comandos()
    {
        var args = InstaladorSkins.ArgumentosActivar("A\" !Quit \"", "b.ini");
        Assert.Equal("!ActivateConfig \"A !Quit \" \"b.ini\"", args);
    }

    [Fact]
    public void El_catalogo_tiene_patron_valido_y_licencia()
    {
        foreach (var s in CatalogoSkins.Todas)
        {
            Assert.False(string.IsNullOrWhiteSpace(s.Licencia));
            Assert.StartsWith("https://", s.Pagina);
            if (s.Descarga is { } d) Assert.NotNull(new System.Text.RegularExpressions.Regex(d.PatronArchivo));
        }
        Assert.Equal(CatalogoSkins.Todas.Count, CatalogoSkins.Todas.Select(s => s.Clave).Distinct().Count());
    }

    [Theory]
    [InlineData("Fountain.of.Colors_3.8.4.15.Jan.2019.rmskin", true)]
    [InlineData("Fountain.of.Colors_3.8.4.15.Jan.2019.Reset.Settings.rmskin", false)]
    public void Fountain_of_Colors_evita_la_version_que_borra_ajustes(string archivo, bool esperado)
    {
        var patron = CatalogoSkins.Buscar("fountain").Descarga!.PatronArchivo;
        Assert.Equal(esperado, System.Text.RegularExpressions.Regex.IsMatch(archivo, patron, System.Text.RegularExpressions.RegexOptions.IgnoreCase));
    }
}

public sealed class AjustesWindowsTests : IDisposable
{
    private readonly string _respaldo = Path.Combine(Path.GetTempPath(), "pw-respaldo-" + Guid.NewGuid().ToString("N") + ".json");
    private readonly RegistroFalso _registro = new();

    public void Dispose() => File.Delete(_respaldo);

    [Fact]
    public void Modo_oscuro_pone_ceros_en_tema_claro()
    {
        new AjustesWindows(_registro, _respaldo).Aplicar(new OpcionesWindows { ModoOscuro = true });
        Assert.Equal(0, _registro.LeerDword(AjustesWindows.Personalizar, "AppsUseLightTheme"));
        Assert.Equal(0, _registro.LeerDword(AjustesWindows.Personalizar, "SystemUsesLightTheme"));
        Assert.Equal(1, _registro.Notificaciones);
    }

    [Fact]
    public void Volver_a_como_estaba_restaura_y_borra_lo_que_no_existia()
    {
        _registro.EscribirDword(AjustesWindows.Personalizar, "AppsUseLightTheme", 1);
        var ajustes = new AjustesWindows(_registro, _respaldo);

        ajustes.Aplicar(new OpcionesWindows());
        ajustes.Aplicar(new OpcionesWindows { Transparencias = false }); // la segunda vez no pisa el respaldo
        Assert.True(ajustes.Restaurar());

        Assert.Equal(1, _registro.LeerDword(AjustesWindows.Personalizar, "AppsUseLightTheme"));
        Assert.Null(_registro.LeerDword(AjustesWindows.Escritorio, "AutoColorization"));
        Assert.False(ajustes.HayRespaldo);
    }

    [Fact]
    public void Sin_respaldo_no_hay_nada_que_restaurar() =>
        Assert.False(new AjustesWindows(_registro, _respaldo).Restaurar());
}
