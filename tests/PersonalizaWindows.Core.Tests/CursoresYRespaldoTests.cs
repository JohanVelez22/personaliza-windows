using System.IO.Compression;
using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Cursores;
using PersonalizaWindows.Core.Plantillas;
using PersonalizaWindows.Core.Respaldo;
using PersonalizaWindows.Core.Sistema;
using PersonalizaWindows.Core.Terminal;
using PersonalizaWindows.Core.Windows;
using Xunit.Abstractions;

namespace PersonalizaWindows.Core.Tests;

internal sealed class RegistroCursoresFalso : IRegistroCursores
{
    public Dictionary<string, string> Valores { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Esquemas { get; } = new();
    public int Recargas { get; private set; }
    public string? Leer(string nombre) => Valores.GetValueOrDefault(nombre);
    public void Escribir(string nombre, string valor) => Valores[nombre] = valor;
    public void RegistrarEsquema(string nombre, string valor) => Esquemas[nombre] = valor;
    public void Recargar() => Recargas++;
}

public class CursoresTests
{
    [Fact]
    public void Reconoce_los_cursores_por_su_nombre()
    {
        var r = CatalogoCursores.PorNombre(["Normal Select.cur", "Link Select.cur", "Busy.ani", "Working.ani", "Text.cur",
            "Move.cur", "Unavailable.cur", "Vert.cur", "Horz.cur", "Dgn1.cur", "Dgn2.cur", "Alternate.cur", "readme.txt"]);
        Assert.Equal("Normal Select.cur", r["Arrow"]);
        Assert.Equal("Link Select.cur", r["Hand"]);
        Assert.Equal("Busy.ani", r["Wait"]);
        Assert.Equal("Working.ani", r["AppStarting"]);
        Assert.Equal("Dgn2.cur", r["SizeNESW"]);
        Assert.Equal("Alternate.cur", r["UpArrow"]);
        Assert.DoesNotContain("readme.txt", r.Values);
    }

    [Fact]
    public void Importa_un_zip_sin_install_inf_y_se_puede_deshacer()
    {
        var datos = Path.Combine(Path.GetTempPath(), "wc-imp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(datos);
        var ruta = Path.Combine(datos, "Mis Cursores.zip");
        using (var zip = ZipFile.Open(ruta, ZipArchiveMode.Create))
            foreach (var n in new[] { "pack/arrow.cur", "pack/link.cur", "pack/busy.ani", "pack/text.cur", "pack/move.cur", "pack/../../malo.cur", "otro/x.txt" })
                using (var w = new StreamWriter(zip.CreateEntry(n).Open())) w.Write("cur");
        var registro = new RegistroCursoresFalso();
        var instalador = new InstaladorCursores(new HttpClient(), registro, datos);

        var r = instalador.Importar(ruta);

        Assert.True(r.Exito, r.Mensaje);
        Assert.Equal("Mis Cursores (WolfCore)", registro.Valores[""]);
        Assert.EndsWith("arrow.cur", registro.Valores["Arrow"]);
        Assert.StartsWith(Path.Combine(datos, "Cursores"), registro.Valores["Arrow"]);
        Assert.False(File.Exists(Path.Combine(datos, "..", "malo.cur")));
        Assert.True(instalador.Deshacer().Exito);
    }

    [Fact]
    public void Un_paquete_activo_no_se_confunde_con_su_variante_para_zurdos()
    {
        var registro = new RegistroCursoresFalso();
        var instalador = new InstaladorCursores(new HttpClient(), registro, Path.GetTempPath());
        var clasico = CatalogoCursores.Buscar("bibata-classic")!;
        var zurdo = CatalogoCursores.Buscar("bibata-classic-zurdo")!;
        registro.Valores[""] = InstaladorCursores.NombreEsquema(zurdo, TamanoCursor.Normal);
        Assert.True(instalador.EstaActivo(zurdo));
        Assert.False(instalador.EstaActivo(clasico));
    }

    private const string InfNuevo = """
        [Scheme.Reg]
        HKCU,"Control Panel\Cursors\Schemes","%SCHEME_NAME%",,"%10%\%CUR_DIR%\%pointer%,%10%\%CUR_DIR%\%help%,%10%\%CUR_DIR%\%move%"
        [Wreg]
        HKCU,"Control Panel\Cursors",,0x00020000,"%SCHEME_NAME%"
        HKCU,"Control Panel\Cursors",Arrow,0x00020000,"%10%\%CUR_DIR%\%pointer%"
        HKCU,"Control Panel\Cursors",Help,0x00020000,"%10%\%CUR_DIR%\%help%"
        HKCU,"Control Panel\Cursors",Wait,0x00020000,"%10%\%CUR_DIR%\%busy%"
        HKCU,"Control Panel\Cursors",SizeAll,0x00020000,"%10%\%CUR_DIR%\%move%"
        HKCU,"Control Panel\Cursors",Hand,0x00020000,"%10%\%CUR_DIR%\%link%"
        [Strings]
        CUR_DIR = "Cursors\Prueba"
        pointer = "Pointer.cur"
        help = "Help.cur"
        busy = "Busy.ani"
        move = "Move.cur"
        link = "Link.cur"
        """;

    [Fact]
    public void Lee_el_inf_con_una_linea_por_papel()
    {
        var p = CatalogoCursores.LeerInf(InfNuevo);
        Assert.Equal("Pointer.cur", p["Arrow"]);
        Assert.Equal("Busy.ani", p["Wait"]);
        Assert.Equal("Move.cur", p["SizeAll"]);
        Assert.Equal("Link.cur", p["Hand"]);
    }

    [Fact]
    public void Lee_el_inf_antiguo_por_posicion_en_el_esquema()
    {
        const string inf = """
            [Scheme.Reg]
            HKCU,"Control Panel\Cursors\Schemes","%SCHEME_NAME%",,"%10%\%CUR_DIR%\%pointer%,%10%\%CUR_DIR%\%help%,%10%\%CUR_DIR%\%work%,%10%\%CUR_DIR%\%busy%,%10%\%CUR_DIR%\%Cross%,%10%\%CUR_DIR%\%Text%"
            [Strings]
            pointer = "Default.cur"
            help = "Help.cur"
            work = "Work.ani"
            busy = "Busy.ani"
            cross = "Cross.cur"
            text = "IBeam.cur"
            """;
        var p = CatalogoCursores.LeerInf(inf);
        Assert.Equal("Default.cur", p["Arrow"]);
        Assert.Equal("Work.ani", p["AppStarting"]);
        Assert.Equal("IBeam.cur", p["IBeam"]);
    }

    [Theory]
    [InlineData(@"..\..\evil.cur")]
    [InlineData("a/b.cur")]
    [InlineData("script.bat")]
    public void Rechaza_nombres_que_no_son_cursores_simples(string nombre) => Assert.Null(CatalogoCursores.NombreSeguro(nombre));

    [Fact]
    public void El_catalogo_esta_fijado_por_huella_y_viene_de_github()
    {
        Assert.Equal(CatalogoCursores.Paquetes.Count, CatalogoCursores.Paquetes.Select(p => p.Id).Distinct().Count());
        Assert.All(CatalogoCursores.Paquetes, p =>
        {
            Assert.True(p.Url.StartsWith("https://github.com/ful1e5/") || p.Url.StartsWith("https://github.com/alvatip/"), p.Url);
            Assert.Matches("^[0-9a-f]{64}$", p.Sha256);
            Assert.True(p.Tamano > 0);
        });
        Assert.Equal(17, CatalogoCursores.Papeles.Count);
        Assert.All(CatalogoCursores.Papeles, p => Assert.True(CatalogoCursores.PorDefecto.ContainsKey(p)));
    }

    private static string ZipDePrueba(string prefijo)
    {
        var ruta = Path.Combine(Path.GetTempPath(), "cur-" + Guid.NewGuid().ToString("N") + ".zip");
        using var zip = ZipFile.Open(ruta, ZipArchiveMode.Create);
        void Poner(string nombre, string contenido)
        {
            using var w = new StreamWriter(zip.CreateEntry(nombre).Open());
            w.Write(contenido);
        }
        var carpeta = prefijo + "-Regular-Windows/";
        Poner(carpeta + "install.inf", InfNuevo.Replace("[Wreg]", "[Wreg]\nHKCU,\"Control Panel\\Cursors\",IBeam,0x00020000,\"%10%\\%CUR_DIR%\\%text%\"\n" +
            string.Join('\n', new[] { "No", "SizeNS", "SizeWE", "NWPen", "UpArrow" }.Select(r => $"HKCU,\"Control Panel\\Cursors\",{r},0x00020000,\"%10%\\%CUR_DIR%\\%pointer%\""))) + "\ntext = \"Text.cur\"\n");
        foreach (var f in new[] { "Pointer.cur", "Help.cur", "Busy.ani", "Move.cur", "Link.cur", "Text.cur" }) Poner(carpeta + f, "x");
        Poner(carpeta + "uninstall.bat", "del *");
        Poner("../fuera.cur", "x");
        return ruta;
    }

    [Fact]
    public void Instala_para_el_usuario_y_se_puede_deshacer()
    {
        var datos = Path.Combine(Path.GetTempPath(), "wc-" + Guid.NewGuid().ToString("N"));
        var registro = new RegistroCursoresFalso();
        registro.Valores[""] = "Mis cursores";
        registro.Valores["Arrow"] = @"C:\viejo\flecha.cur";
        var instalador = new InstaladorCursores(new HttpClient(), registro, datos);
        var p = CatalogoCursores.Buscar("bibata-classic")!;

        var r = instalador.Instalar(p, TamanoCursor.Normal, ZipDePrueba(p.Prefijo));

        Assert.True(r.Exito, r.Mensaje);
        Assert.StartsWith(Path.Combine(datos, "Cursores", "bibata-classic-normal"), registro.Valores["Arrow"]);
        Assert.EndsWith("Pointer.cur", registro.Valores["Arrow"]);
        Assert.True(instalador.EstaActivo(p));
        Assert.Single(registro.Esquemas);
        Assert.Equal(1, registro.Recargas);
        // Solo se extraen cursores: ni el .bat ni rutas fuera de la carpeta.
        var archivos = Directory.GetFiles(Path.Combine(datos, "Cursores", "bibata-classic-normal")).Select(Path.GetFileName).ToList();
        Assert.DoesNotContain("uninstall.bat", archivos);
        Assert.False(File.Exists(Path.Combine(datos, "fuera.cur")));

        // Aplicar otro paquete no pisa la copia original.
        instalador.PonerPorDefecto();
        Assert.Equal(CatalogoCursores.NombrePorDefecto, registro.Valores[""]);

        var d = instalador.Deshacer();
        Assert.True(d.Exito);
        Assert.Equal("Mis cursores", registro.Valores[""]);
        Assert.Equal(@"C:\viejo\flecha.cur", registro.Valores["Arrow"]);
        Assert.False(instalador.PuedeDeshacer);
    }

    [Fact]
    public void Un_paquete_sin_la_carpeta_del_tamano_no_toca_el_registro()
    {
        var registro = new RegistroCursoresFalso();
        var instalador = new InstaladorCursores(new HttpClient(), registro, Path.Combine(Path.GetTempPath(), "wc-" + Guid.NewGuid().ToString("N")));
        var p = CatalogoCursores.Buscar("macos")!;

        var r = instalador.Instalar(p, TamanoCursor.MuyGrande, ZipDePrueba(p.Prefijo));

        Assert.False(r.Exito);
        Assert.Empty(registro.Valores);
    }
}

public class PuntosRestauracionTests
{
    [Fact]
    public async Task Guarda_y_restaura_archivos_y_registro()
    {
        var raiz = Path.Combine(Path.GetTempPath(), "pr-" + Guid.NewGuid().ToString("N"));
        var perfil = Path.Combine(raiz, "usuario");
        Directory.CreateDirectory(Path.Combine(perfil, @"Documents\PowerShell".Replace('\\', Path.DirectorySeparatorChar)));
        var procesos = new ProcesosFalsos();
        var puntos = new PuntosRestauracion(procesos, Path.Combine(raiz, "respaldos"))
        {
            Expandir = r => r.Replace("%USERPROFILE%", perfil).Replace("%LOCALAPPDATA%", Path.Combine(raiz, "local"))
                             .Replace("%APPDATA%", Path.Combine(raiz, "roaming")).Replace('\\', Path.DirectorySeparatorChar),
        };
        var rutaPerfil = puntos.Expandir(PuntosRestauracion.Archivos[2]);
        File.WriteAllText(rutaPerfil, "original");

        var p = await puntos.CrearAsync("x", ["lively"], ["barra-dock"]);
        Assert.True(p.Manifiesto.Original);
        Assert.Equal(PuntosRestauracion.ClavesRegistro.Count, procesos.Llamadas.Count(l => l.Programa == "reg.exe" && l.Argumentos.StartsWith("export")));

        // El ejecutor falso no escribe los .reg que haría reg.exe: se crean aquí.
        foreach (var reg in p.Manifiesto.Registro)
            File.WriteAllText(Path.Combine(p.Carpeta, "registro", reg), "Windows Registry Editor Version 5.00");
        File.WriteAllText(rutaPerfil, "cambiado por WolfCore");
        var r = await puntos.RestaurarAsync(p);

        Assert.True(r.Exito, string.Join(" ", r.Fallos));
        Assert.Equal("original", File.ReadAllText(rutaPerfil));
        Assert.Contains(procesos.Llamadas, l => l.Argumentos.StartsWith("import"));
        Assert.Equal(["lively"], p.Manifiesto.ProgramasPrevios);

        // El segundo punto ya no es el original, y el original nunca se borra.
        var p2 = await puntos.CrearAsync("Antes de aplicar", [], [], maximo: 0);
        Assert.False(p2.Manifiesto.Original);
        Assert.NotNull(puntos.Original);
    }

    [Fact]
    public async Task Un_manifiesto_editado_no_puede_escribir_fuera_de_las_rutas_conocidas()
    {
        var raiz = Path.Combine(Path.GetTempPath(), "pr-" + Guid.NewGuid().ToString("N"));
        var puntos = new PuntosRestauracion(new ProcesosFalsos(), raiz) { Expandir = r => Path.Combine(raiz, "x") };
        var carpeta = Path.Combine(raiz, "malo");
        Directory.CreateDirectory(Path.Combine(carpeta, "archivos"));
        File.WriteAllText(Path.Combine(carpeta, "archivos", "a"), "x");
        var victima = Path.Combine(raiz, "victima.txt");
        var m = new Manifiesto("malo", DateTime.Now, [], [new ArchivoGuardado(victima, "a")], [], []);

        var r = await puntos.RestaurarAsync(new PuntoRestauracion(carpeta, m));

        Assert.False(r.Exito);
        Assert.False(File.Exists(victima));
    }
}

public class ConfiguracionCompletaTests
{
    [Fact]
    public void La_configuracion_exportada_lleva_fuentes_shell_cursores_y_estilos()
    {
        var t = new OpcionesTerminal { FuenteTerminal = "hack" };
        var a = new OpcionesAvanzadas { Shell = ShellLinux.OhMyBash, TemaBash = "brainy" };
        var p = PlantillaPropia.Desde("Mi equipo", t, new OpcionesWindows(), [], a, null, null, null,
            "macos", "Grande", ["barra-dock", "explorador-translucido"]);

        Assert.Empty(p.Validar());
        var t2 = new OpcionesTerminal();
        var a2 = new OpcionesAvanzadas();
        p.Aplicar(t2, new OpcionesWindows(), new HashSet<string>(), a2);
        Assert.Equal("hack", t2.FuenteTerminal);
        Assert.Equal(ShellLinux.OhMyBash, a2.Shell);
        Assert.Equal("brainy", a2.TemaBash);
        Assert.Equal("macos", p.Cursores);
        Assert.Equal(2, p.EstilosWindhawk!.Count);
    }

    [Fact]
    public void Rechaza_cursores_o_estilos_que_no_existen()
    {
        var p = new PlantillaPropia { Nombre = "x", Cursores = "virus", EstilosWindhawk = ["nada"], FuenteTerminal = "comic" };
        Assert.Equal(3, p.Validar().Count);
    }
}

/// <summary>En Windows real: instala un paquete de cursores de verdad, comprueba el registro y vuelve a los de antes.</summary>
[Trait("Category", "Integracion")]
public class CursoresRealTests(ITestOutputHelper salida)
{
    [Fact]
    public async Task Instala_cursores_y_los_deshace()
    {
        if (!OperatingSystem.IsWindows()) return;
        var registro = new RegistroCursoresWindows();
        var antes = registro.Leer("Arrow");
        var datos = Path.Combine(Path.GetTempPath(), "wc-cursores-" + Guid.NewGuid().ToString("N"));
        var instalador = new InstaladorCursores(new HttpClient(), registro, datos);
        var p = CatalogoCursores.Buscar("googledot-azul")!;

        var r = await instalador.InstalarAsync(p, TamanoCursor.Grande);
        salida.WriteLine(r.Mensaje + " · " + registro.Leer("Arrow"));

        Assert.True(r.Exito, r.Mensaje);
        Assert.True(File.Exists(Environment.ExpandEnvironmentVariables(registro.Leer("Arrow")!)));
        Assert.True(instalador.EstaActivo(p));
        Assert.True(instalador.Deshacer().Exito);
        Assert.Equal(antes ?? "", registro.Leer("Arrow") ?? "");
    }
}
