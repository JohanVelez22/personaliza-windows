using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Configuracion;
using PersonalizaWindows.Core.Localizacion;
using PersonalizaWindows.Core.Terminal;

namespace PersonalizaWindows.Core.Tests;

public class ConfiguracionWolfCoreTests
{
    private static ConfiguracionWolfCore Completa() => new()
    {
        Plantilla = "gamer",
        Fondo = "aurora",
        EstilosWindhawk = ["windows-11-taskbar-styler"],
        Skins = ["mond"],
        Cursores = new ConfigCursores("bibata-modern-classic", "Grande"),
        Terminal = new OpcionesTerminal { Opacidad = 55, Fastfetch = false },
        Avanzado = ConfigAvanzado.Desde(new OpcionesAvanzadas { Wsl = false }),
    };

    [Fact]
    public void Ida_y_vuelta_conserva_todo()
    {
        var c = ConfiguracionWolfCore.DesdeTexto(Completa().ATexto());

        Assert.Equal("gamer", c.Plantilla);
        Assert.Equal("aurora", c.Fondo);
        Assert.Equal(["windows-11-taskbar-styler"], c.EstilosWindhawk);
        Assert.Equal(["mond"], c.Skins);
        Assert.Equal(new ConfigCursores("bibata-modern-classic", "Grande"), c.Cursores);
        Assert.Equal(55, c.Terminal!.Opacidad);
        Assert.False(c.Terminal.Fastfetch);
        Assert.False(c.Avanzado!.Wsl);
        Assert.Contains(SeccionConfig.Cursores, c.Secciones);
        Assert.DoesNotContain(SeccionConfig.Windows, c.Secciones);
    }

    [Fact]
    public void Solo_deja_una_seccion()
    {
        var c = Completa().Solo(SeccionConfig.Cursores);

        Assert.Equal([SeccionConfig.Cursores], c.Secciones);
        var texto = c.ATexto();
        Assert.DoesNotContain("aurora", texto);
        Assert.Contains("bibata-modern-classic", texto);
    }

    [Fact]
    public void Rechaza_un_archivo_que_no_es_de_WolfCore()
    {
        Assert.Throws<ArgumentException>(() => ConfiguracionWolfCore.DesdeTexto("{\"tipo\":\"otra-cosa\",\"version\":1}"));
        Assert.Throws<ArgumentException>(() => ConfiguracionWolfCore.DesdeTexto("no es json"));
    }

    [Fact]
    public void Rechaza_una_version_mas_nueva()
    {
        var texto = Completa().ATexto().Replace("\"version\": 1", "\"version\": 99");
        Assert.Throws<ArgumentException>(() => ConfiguracionWolfCore.DesdeTexto(texto));
    }

    [Theory]
    [InlineData("gamer\"; rm -rf /")]
    [InlineData("../../Windows")]
    public void Rechaza_valores_peligrosos(string valor)
    {
        var c = Completa();
        c.Skins = [valor];
        Assert.Throws<ArgumentException>(() => ConfiguracionWolfCore.DesdeTexto(c.ATexto()));
    }

    [Fact]
    public void Avanzado_ignora_distros_y_herramientas_desconocidas()
    {
        var o = new OpcionesAvanzadas();
        var distroAntes = o.Distro;
        var config = ConfigAvanzado.Desde(o) with { Distro = "Ubuntu; rm -rf /", HerramientasLinux = ["no-existe"] };

        config.Aplicar(o);

        Assert.Equal(distroAntes, o.Distro);
        Assert.Empty(o.HerramientasLinux);
    }

    [Fact]
    public void Guardar_y_leer_un_archivo()
    {
        var ruta = Path.Combine(Path.GetTempPath(), $"wolfcore-{Guid.NewGuid():N}{ConfiguracionWolfCore.Extension}");
        try
        {
            Completa().Guardar(ruta);
            Assert.Equal("gamer", ConfiguracionWolfCore.Leer(ruta).Plantilla);
        }
        finally { File.Delete(ruta); }
    }
}

public class IdiomasTests
{
    [Fact]
    public void Hay_los_cinco_idiomas_esenciales()
    {
        Assert.Equal(["es", "en", "pt", "fr", "de"], Idiomas.Todos.Select(i => i.Codigo));
    }

    [Fact]
    public void Cada_texto_tiene_las_cuatro_traducciones()
    {
        var faltan = Idiomas.Claves.Where(k => !Idiomas.TieneTraduccion(k)).ToList();
        Assert.Empty(faltan);
    }

    [Fact]
    public void Los_pasos_del_asistente_estan_traducidos()
    {
        foreach (var p in new Asistente.AsistenteGuiado().Pasos)
        {
            Assert.True(Idiomas.TieneTraduccion(p.Titulo), p.Titulo);
            Assert.True(Idiomas.TieneTraduccion(p.Subtitulo), p.Subtitulo);
        }
    }

    [Theory]
    [InlineData("en", "Next")]
    [InlineData("pt", "Próximo")]
    [InlineData("fr", "Suivant")]
    [InlineData("de", "Weiter")]
    [InlineData("es", "Siguiente")]
    public void Traduce_al_idioma_pedido(string idioma, string esperado)
    {
        Assert.Equal(esperado, Idiomas.T("Siguiente", idioma));
    }

    [Fact]
    public void Sin_traduccion_se_queda_en_espanol()
    {
        Assert.Equal("Texto que no existe", Idiomas.T("Texto que no existe", "de"));
    }

    [Theory]
    [InlineData("en-US", "en")]
    [InlineData("pt-BR", "pt")]
    [InlineData("es-CO", "es")]
    [InlineData("ja-JP", "es")]
    [InlineData("", "es")]
    public void Sugiere_el_idioma_de_Windows(string cultura, string esperado)
    {
        Assert.Equal(esperado, Idiomas.Sugerido(cultura));
    }
}
