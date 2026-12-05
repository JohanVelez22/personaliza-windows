using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Fuentes;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Tests;

public class FuentesTests
{
    [Fact]
    public void De_un_paquete_de_Nerd_Fonts_solo_instala_los_cuatro_estilos_basicos()
    {
        string[] nombres =
        [
            "HackNerdFont-Bold.ttf", "HackNerdFont-BoldItalic.ttf", "HackNerdFont-Italic.ttf", "HackNerdFont-Regular.ttf",
            "HackNerdFontMono-Regular.ttf", "HackNerdFontPropo-Regular.ttf", "LICENSE.md", "carpeta/HackNerdFont-Thin.ttf",
        ];
        var elegidos = CatalogoFuentes.ElegirArchivos(nombres, "HackNerdFont");
        Assert.Equal(["HackNerdFont-Bold.ttf", "HackNerdFont-BoldItalic.ttf", "HackNerdFont-Italic.ttf", "HackNerdFont-Regular.ttf"], elegidos);
    }

    [Fact]
    public void Acepta_fuentes_otf()
    {
        Assert.Single(CatalogoFuentes.ElegirArchivos(["GeistMonoNerdFont-Regular.otf", "GeistMonoNerdFontMono-Regular.otf"], "GeistMonoNerdFont"));
    }

    [Theory]
    [InlineData("hack", "HackNerdFont-BoldItalic.ttf", "Hack Nerd Font Bold Italic (TrueType)")]
    [InlineData("hack", "HackNerdFont-Regular.ttf", "Hack Nerd Font (TrueType)")]
    [InlineData("geist", "GeistMonoNerdFont-Bold.otf", "GeistMono Nerd Font Bold (OpenType)")]
    [InlineData("inter", "Inter[opsz,wght].ttf", "Inter (TrueType)")]
    [InlineData("inter", "Inter-Italic[opsz,wght].ttf", "Inter Italic (TrueType)")]
    [InlineData("poppins", "Poppins-SemiBold.ttf", "Poppins Semi Bold (TrueType)")]
    public void Nombre_en_el_registro_de_Windows(string id, string archivo, string esperado) =>
        Assert.Equal(esperado, CatalogoFuentes.NombreRegistro(CatalogoFuentes.Buscar(id)!, archivo));

    [Fact]
    public void Todas_descargan_de_origenes_permitidos_y_las_Nerd_Fonts_tienen_tar_y_zip()
    {
        foreach (var f in CatalogoFuentes.Todas)
        {
            Assert.All(f.Archivos, u => Assert.True(CatalogoFuentes.UrlPermitida(u), u.ToString()));
            if (f.EsNerdFont)
            {
                Assert.EndsWith(".tar.xz", f.Archivos[0].AbsolutePath);
                Assert.EndsWith(".zip", f.Archivos[1].AbsolutePath);
            }
        }
        Assert.False(CatalogoFuentes.UrlPermitida(new Uri("https://ejemplo.com/fuente.ttf")));
        Assert.False(CatalogoFuentes.UrlPermitida(new Uri("http://github.com/x.zip")));
    }

    [Fact]
    public void Hay_fuentes_de_terminal_y_de_texto_con_ids_unicos()
    {
        Assert.True(CatalogoFuentes.DeTipo(TipoFuente.Terminal).Count() >= 8);
        Assert.True(CatalogoFuentes.DeTipo(TipoFuente.Texto).Count() >= 5);
        Assert.Equal(CatalogoFuentes.Todas.Count, CatalogoFuentes.Todas.Select(f => f.Id).Distinct().Count());
        Assert.NotNull(CatalogoFuentes.Buscar(CatalogoFuentes.IdPorDefecto));
    }

    [Fact]
    public void Detecta_una_fuente_ya_instalada_por_su_familia()
    {
        var registro = new RegistroFuentesFalso { Nombres = { "Hack Nerd Font Bold (TrueType)", "Arial (TrueType)" } };
        var i = new InstaladorFuentes(new HttpClient(), new ProcesosFalsos(), registro);
        Assert.True(i.EstaInstalada(CatalogoFuentes.Buscar("hack")!));
        Assert.False(i.EstaInstalada(CatalogoFuentes.Buscar("meslo")!));
    }

    [Fact]
    public void La_terminal_usa_la_familia_de_la_fuente_elegida()
    {
        var json = System.Text.Json.Nodes.JsonNode.Parse(Terminal.AjustesWindowsTerminal.Aplicar(null,
            new Terminal.OpcionesTerminal { FuenteTerminal = "firacode" }, false))!;
        Assert.Equal("FiraCode Nerd Font", json["profiles"]!["defaults"]!["font"]!["face"]!.GetValue<string>());
    }
}

internal sealed class RegistroFuentesFalso : IRegistroFuentes
{
    public HashSet<string> Nombres { get; } = new(StringComparer.OrdinalIgnoreCase);
    public string Carpeta { get; set; } = Path.Combine(Path.GetTempPath(), "fuentes-falsas");
    public IReadOnlyCollection<string> Instaladas() => Nombres;
    public void Registrar(string nombre, string ruta) => Nombres.Add(nombre);
    public void Notificar() { }
}

public class ShellsLinuxTests
{
    [Theory]
    [InlineData(ShellLinux.OhMyZsh, "ohmyzsh/ohmyzsh", "ZSH_THEME=\"agnoster\"")]
    [InlineData(ShellLinux.OhMyBash, "ohmybash/oh-my-bash", "OSH_THEME=\"agnoster\"")]
    [InlineData(ShellLinux.OhMyPosh, "ohmyposh.dev/install.sh", "themes/atomic.omp.json")]
    public void Genera_la_instalacion_de_cada_shell(ShellLinux shell, string origen, string tema)
    {
        var s = CatalogoShells.Script(shell, "agnoster", "atomic");
        Assert.Contains(origen, s);
        Assert.Contains(tema, s);
        Assert.Contains("RESULTADO shell ok", s);
        Assert.Contains("getent passwd 1000", s); // se instala para el usuario de Linux, no para root
    }

    [Fact]
    public void Sin_shell_no_anade_nada() => Assert.Empty(CatalogoShells.Script(ShellLinux.Ninguno, "x", "y"));

    [Theory]
    [InlineData("agnoster\"; rm -rf /")]
    [InlineData("a/b")]
    [InlineData("")]
    public void Rechaza_temas_que_podrian_inyectar_comandos(string tema) =>
        Assert.Throws<ArgumentException>(() => CatalogoShells.Script(ShellLinux.OhMyZsh, tema, "atomic"));

    [Fact]
    public void Lee_el_estado_del_shell()
    {
        Assert.Equal("sinusuario", ScriptLinux.LeerEstado("x\nRESULTADO shell sinusuario\nRESULTADO fin ok\n", "shell"));
        Assert.Null(ScriptLinux.LeerEstado("RESULTADO fin ok", "shell"));
    }

    [Fact]
    public void Todos_los_temas_son_validos()
    {
        foreach (var t in CatalogoShells.TemasZsh.Concat(CatalogoShells.TemasBash)) CatalogoShells.Validar(t.Id);
    }

    [Fact]
    public async Task Solo_con_el_shell_tambien_ejecuta_el_script()
    {
        var procesos = new ProcesosFalsos { Responder = (_, _) => new(0, "RESULTADO shell ok\nRESULTADO fin ok\n", "") };
        var archivos = new ArchivosFalsos { Temporal = @"C:\Temp" };
        var o = new OpcionesAvanzadas { Shell = ShellLinux.OhMyZsh };
        o.HerramientasLinux.Clear();
        var tareas = await new ConfiguradorAvanzado(procesos, archivos).InstalarHerramientasAsync(o);
        var t = Assert.Single(tareas);
        Assert.True(t.Exito);
        Assert.Equal("Oh My Zsh", t.Nombre);
    }
}
