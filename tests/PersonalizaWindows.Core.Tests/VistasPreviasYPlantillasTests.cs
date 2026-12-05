using System.Net;
using System.Text.Json;
using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Fondos;
using PersonalizaWindows.Core.Gestion;
using PersonalizaWindows.Core.Instalacion;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Plantillas;
using PersonalizaWindows.Core.Rainmeter;
using PersonalizaWindows.Core.Sistema;
using PersonalizaWindows.Core.Terminal;
using PersonalizaWindows.Core.Windows;

namespace PersonalizaWindows.Core.Tests;

public class CatalogoFondosTests
{
    [Fact]
    public void Claves_unicas_y_cada_tipo_tiene_lo_que_necesita()
    {
        Assert.Equal(CatalogoFondos.Todos.Count, CatalogoFondos.Todos.Select(f => f.Clave).Distinct().Count());
        foreach (var f in CatalogoFondos.Todos)
        {
            Assert.False(string.IsNullOrWhiteSpace(f.Licencia));
            if (f.Tipo == TipoFondo.Generativo)
            {
                Assert.NotNull(f.Carpeta);
            }
            else
            {
                Assert.True(DescargadorFondos.UrlPermitida(f.UrlVideo!), f.Clave);
                Assert.True(DescargadorFondos.UrlPermitida(f.UrlVistaPrevia!), f.Clave);
                Assert.True(DescargadorFondos.UrlPermitida(f.UrlPortada!), f.Clave);
                Assert.InRange(f.TamanoMb, 1, 600);
            }
        }
    }

    [Fact]
    public void Los_archivos_de_las_vistas_previas_estan_en_la_app()
    {
        var assets = Repositorio.Assets();
        foreach (var f in CatalogoFondos.Todos.Where(f => f.Tipo == TipoFondo.Generativo))
        {
            Assert.True(File.Exists(Path.Combine(assets, "Fondos", f.Carpeta!, "index.html")), f.Clave);
            Assert.True(File.Exists(Path.Combine(assets, "VistasPrevias", "fondos", f.Clave + ".jpg")), f.Clave);
        }
        foreach (var t in TemasOhMyPosh.Todos)
            Assert.True(File.Exists(Path.Combine(assets, "VistasPrevias", "omp", t.Id + ".png")), t.Id);
    }

    [Fact]
    public void Los_fondos_propios_no_cargan_nada_de_internet()
    {
        foreach (var html in Directory.GetFiles(Path.Combine(Repositorio.Assets(), "Fondos"), "*.html", SearchOption.AllDirectories))
        {
            var texto = File.ReadAllText(html);
            Assert.DoesNotContain("http://", texto.Replace("http://www.w3.org/2000/svg", ""));
            Assert.DoesNotContain("https://", texto);
        }
    }
}

internal static class Repositorio
{
    public static string Assets()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PersonalizaWindows.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "PersonalizaWindows", "Assets");
    }
}

public class DescargadorFondosTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "pw-fondos-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_carpeta)) Directory.Delete(_carpeta, recursive: true);
    }

    private sealed class Manejador(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public int Pedidos { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Pedidos++;
            var r = responder(request);
            r.RequestMessage ??= request;
            return Task.FromResult(r);
        }
    }

    private static FondoAnimado Video(string url) => CatalogoFondos.Buscar("tierra-noche") with { UrlVideo = new Uri(url) };

    [Fact]
    public async Task Descarga_el_video_y_no_lo_repite()
    {
        var datos = new byte[300_000];
        Random.Shared.NextBytes(datos);
        var m = new Manejador(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(datos) });
        var d = new DescargadorFondos(new HttpClient(m));
        var ruta = await d.DescargarAsync(CatalogoFondos.Buscar("tierra-noche"), _carpeta);
        Assert.Equal(datos, await File.ReadAllBytesAsync(ruta));
        Assert.Equal("viirs_dnb_night_lights_rotating_earth_2304p.mp4", Path.GetFileName(ruta));
        Assert.Empty(Directory.GetFiles(_carpeta, "*.descargando"));

        await d.DescargarAsync(CatalogoFondos.Buscar("tierra-noche"), _carpeta);
        Assert.Equal(1, m.Pedidos);
    }

    [Theory]
    [InlineData("http://svs.gsfc.nasa.gov/a.mp4")]
    [InlineData("https://ejemplo.com/a.mp4")]
    [InlineData("https://svs.gsfc.nasa.gov.ejemplo.com/a.mp4")]
    public async Task Rechaza_fuentes_no_permitidas(string url)
    {
        var m = new Manejador(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var d = new DescargadorFondos(new HttpClient(m));
        await Assert.ThrowsAsync<InvalidOperationException>(() => d.DescargarAsync(Video(url), _carpeta));
        Assert.Equal(0, m.Pedidos);
    }

    [Fact]
    public async Task Rechaza_redireccion_a_otra_fuente()
    {
        var m = new Manejador(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent([1, 2, 3]),
            RequestMessage = new HttpRequestMessage(HttpMethod.Get, "https://malicioso.ejemplo/a.mp4"),
        });
        var d = new DescargadorFondos(new HttpClient(m));
        await Assert.ThrowsAsync<InvalidOperationException>(() => d.DescargarAsync(CatalogoFondos.Buscar("tierra-noche"), _carpeta));
        Assert.False(Directory.Exists(_carpeta) && Directory.GetFiles(_carpeta).Length > 0);
    }

    [Fact]
    public async Task Rechaza_videos_demasiado_grandes()
    {
        var contenido = new ByteArrayContent([1]);
        contenido.Headers.ContentLength = DescargadorFondos.TamanoMaximo + 1;
        var d = new DescargadorFondos(new HttpClient(new Manejador(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = contenido })));
        await Assert.ThrowsAsync<InvalidOperationException>(() => d.DescargarAsync(CatalogoFondos.Buscar("tierra-noche"), _carpeta));
    }

    [Fact]
    public async Task Un_fondo_generativo_no_se_descarga()
    {
        var d = new DescargadorFondos(new HttpClient(new Manejador(_ => new HttpResponseMessage(HttpStatusCode.OK))));
        await Assert.ThrowsAsync<ArgumentException>(() => d.DescargarAsync(CatalogoFondos.Buscar("aurora"), _carpeta));
    }
}

public class ControlLivelyTests
{
    [Fact]
    public void La_ficha_de_Lively_es_un_fondo_web()
    {
        using var json = JsonDocument.Parse(ControlLively.InfoLively(CatalogoFondos.Buscar("aurora")));
        Assert.Equal(1, json.RootElement.GetProperty("Type").GetInt32());
        Assert.Equal("index.html", json.RootElement.GetProperty("FileName").GetString());
        Assert.Equal("Aurora boreal", json.RootElement.GetProperty("Title").GetString());
    }

    [Fact]
    public void Copia_el_fondo_a_la_biblioteca_de_Lively()
    {
        var archivos = new ArchivosFalsos();
        var c = new ControlLively(new ProcesosFalsos(), archivos);
        var destino = c.PrepararGenerativo(CatalogoFondos.Buscar("synthwave"), "Assets");
        Assert.Equal(Path.Combine(ControlLively.Biblioteca, "personaliza-synthwave"), destino);
        Assert.Contains((Path.Combine("Assets", "Fondos", "synthwave"), destino), archivos.Copias);
        Assert.True(archivos.Contenidos.ContainsKey(Path.Combine(destino, "LivelyInfo.json")));
    }

    [Fact]
    public void Los_comandos_son_los_oficiales_y_no_aceptan_comillas()
    {
        Assert.Equal("setwp --file \"C:\\v\\a.mp4\"", ControlLively.ArgumentosPoner("C:\\v\\a.mp4"));
        Assert.Throws<ArgumentException>(() => ControlLively.ArgumentosPoner("a\" --shutdown true \""));
        Assert.Equal("closewp --monitor -1", ControlLively.ArgumentosQuitar);
        Assert.Equal("--play false", ControlLively.ArgumentosReproducir(false));
    }

    [Fact]
    public async Task Sin_Lively_no_ejecuta_nada()
    {
        var procesos = new ProcesosFalsos();
        var r = await new ControlLively(procesos, new ArchivosFalsos()).QuitarAsync();
        Assert.Equal(ResultadoProceso.NoEncontrado, r.CodigoSalida);
        Assert.Empty(procesos.Llamadas);
    }

    [Fact]
    public async Task Con_Lively_abierto_envia_el_comando()
    {
        var procesos = new ProcesosFalsos { Corriendo = true };
        var archivos = new ArchivosFalsos();
        var lively = CatalogoHerramientas.Lively.RutasEjecutable[0];
        archivos.Existentes.Add(lively);
        await new ControlLively(procesos, archivos).ReproducirAsync(true);
        Assert.Equal((lively, "--play true"), Assert.Single(procesos.Llamadas));
    }
}

public class GestorProgramasTests
{
    [Fact]
    public void Lee_la_version_instalada_y_la_disponible()
    {
        const string salida = "\r-\r\\\rName              Id                         Version  Available Source\n" +
                              "-----------------------------------------------------------------------\n" +
                              "Lively Wallpaper  rocksdanister.LivelyWallpaper  2.1.0.8  2.2.0.0   winget\n";
        Assert.Equal(new VersionPrograma("2.1.0.8", "2.2.0.0"), WingetCliente.LeerVersion(salida, "rocksdanister.LivelyWallpaper"));
    }

    [Fact]
    public void Sin_actualizacion_la_disponible_es_null()
    {
        const string salida = "Name       Id                  Version Source\n---\nRainmeter  Rainmeter.Rainmeter 4.5.23  winget\n";
        Assert.Equal(new VersionPrograma("4.5.23", null), WingetCliente.LeerVersion(salida, "Rainmeter.Rainmeter"));
        Assert.Null(WingetCliente.LeerVersion("No installed package found matching input criteria.", "Rainmeter.Rainmeter"));
    }

    [Fact]
    public void Los_comandos_de_winget_validan_el_id()
    {
        Assert.StartsWith("upgrade -e --id Rainmeter.Rainmeter --silent", WingetCliente.ArgumentosActualizar("Rainmeter.Rainmeter"));
        Assert.StartsWith("uninstall -e --id Rainmeter.Rainmeter --silent", WingetCliente.ArgumentosDesinstalar("Rainmeter.Rainmeter"));
        Assert.Throws<ArgumentException>(() => WingetCliente.ArgumentosDesinstalar("x & del C:\\"));
    }

    [Fact]
    public async Task Estado_combina_winget_y_la_carpeta()
    {
        var procesos = new ProcesosFalsos
        {
            Corriendo = false,
            Responder = (_, a) => a.StartsWith("list")
                ? new ResultadoProceso(0, "Name Id Version Source\nRainmeter Rainmeter.Rainmeter 4.5.23 winget\n", "")
                : new ResultadoProceso(0, "", ""),
        };
        var archivos = new ArchivosFalsos();
        var g = new GestorProgramas(new WingetCliente(procesos), procesos, archivos);
        var e = await g.EstadoAsync(CatalogoHerramientas.Rainmeter);
        Assert.True(e.Instalado);
        Assert.Equal("4.5.23", e.Version);
        Assert.Null(e.Actualizacion);
        Assert.False(e.EnEjecucion);
    }

    [Fact]
    public async Task Abre_por_su_ruta_o_por_la_terminal()
    {
        var procesos = new ProcesosFalsos();
        var archivos = new ArchivosFalsos();
        var g = new GestorProgramas(new WingetCliente(procesos), procesos, archivos);
        Assert.False(g.PuedeAbrirse(CatalogoHerramientas.Windhawk));
        archivos.Existentes.Add(CatalogoHerramientas.Windhawk.RutasEjecutable[0]);
        Assert.True(await g.AbrirAsync(CatalogoHerramientas.Windhawk));
        Assert.True(await g.AbrirAsync(CatalogoHerramientas.PowerShell));
        Assert.Equal(new[] { CatalogoHerramientas.Windhawk.RutasEjecutable[0], "wt.exe" }, procesos.Iniciados);
        Assert.False(g.PuedeAbrirse(CatalogoHerramientas.OhMyPosh));
    }
}

public class SkinsInstaladasTests
{
    [Fact]
    public void Lista_las_skins_y_cuales_estan_activas()
    {
        var archivos = new ArchivosFalsos();
        var skins = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Rainmeter", "Skins");
        archivos.Carpetas.Add(Path.Combine(skins, "Sonder"));
        archivos.Carpetas.Add(Path.Combine(skins, "Sonder", "Clock"));
        archivos.Carpetas.Add(Path.Combine(skins, "@Backup"));
        archivos.Existentes.Add(Path.Combine(skins, "Sonder", "Clock", "Clock.ini"));
        archivos.Existentes.Add(Path.Combine(skins, "Sonder", "Clock", "Clock24.ini"));
        archivos.Contenidos[InstaladorSkins.IniRainmeter] = "[Rainmeter]\nSkinPath=" + skins + "\n[Sonder\\Clock]\nActive=2\n";

        var procesos = new ProcesosFalsos();
        var lista = new InstaladorSkins(new DescargadorFalso(), procesos, archivos).Instaladas();

        var sonder = Assert.Single(lista);
        Assert.Equal("Sonder", sonder.Nombre);
        Assert.True(sonder.Activa);
        Assert.Equal(new VarianteSkin("Sonder\\Clock", "Clock24.ini", true), sonder.Variantes.Single(v => v.Activa));
        Assert.Equal(2, sonder.Variantes.Count);
    }

    [Fact]
    public void Desactivar_no_acepta_comillas()
    {
        Assert.Equal("!DeactivateConfig \"Sonder\\Clock\"", InstaladorSkins.ArgumentosDesactivar("Sonder\\Clock\""));
    }
}

public class PlantillasTests
{
    [Fact]
    public void Cada_plantilla_usa_cosas_que_existen()
    {
        Assert.InRange(CatalogoPlantillas.Todas.Count, 6, 12);
        foreach (var p in CatalogoPlantillas.Todas)
        {
            if (p.Fondo is { } f) CatalogoFondos.Buscar(f); else Assert.NotNull(p.SugerenciaFondo);
            foreach (var s in p.Skins) CatalogoSkins.Buscar(s);
            Assert.Contains(TemasOhMyPosh.Todos, t => t.Id == p.TemaOhMyPosh);
            foreach (var h in p.HerramientasLinux ?? []) CatalogoLinux.Buscar(h);
            Assert.Matches("^#[0-9A-F]{6}$", p.ColorDesde);
            Assert.Matches("^#[0-9A-F]{6}$", p.ColorHasta);
        }
    }

    [Fact]
    public void Aplicar_rellena_todos_los_pasos()
    {
        var terminal = new OpcionesTerminal { OhMyPosh = false };
        var windows = new OpcionesWindows();
        var skins = new HashSet<string> { "mond" };
        var avanzadas = new OpcionesAvanzadas();

        var fondo = CatalogoPlantillas.Aplicar(CatalogoPlantillas.Buscar("Estilo macOS"), terminal, windows, skins, avanzadas);

        Assert.Equal("vidrio-liquido", fondo);
        Assert.Equal(new[] { "monterey" }, skins);
        Assert.True(terminal.OhMyPosh);
        Assert.Equal("catppuccin_mocha", terminal.TemaOhMyPosh);
        Assert.False(windows.ModoOscuro);

        CatalogoPlantillas.Aplicar(CatalogoPlantillas.Buscar("Hacker / Cyberpunk"), terminal, windows, skins, avanzadas);
        Assert.Contains("hollywood", avanzadas.HerramientasLinux);
    }
}
