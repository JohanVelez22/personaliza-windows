using PersonalizaWindows.Core.Sistema;
using PersonalizaWindows.Core.Windhawk;
using Xunit.Abstractions;

namespace PersonalizaWindows.Core.Tests;

public class WindhawkTests
{
    private static (ControlWindhawk Control, ProcesosFalsos Procesos, string Cli) Crear()
    {
        var cli = Path.Combine(Path.GetTempPath(), "wh-" + Guid.NewGuid().ToString("N"), "windhawk-cli.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(cli)!);
        File.WriteAllText(cli, "");
        var procesos = new ProcesosFalsos();
        return (new ControlWindhawk(procesos, new HttpClient()) { RutaCli = cli }, procesos, cli);
    }

    [Fact]
    public void Todos_los_estilos_tienen_ids_y_valores_seguros()
    {
        Assert.Equal(CatalogoWindhawk.Estilos.Count, CatalogoWindhawk.Estilos.Select(e => e.Clave).Distinct().Count());
        Assert.All(CatalogoWindhawk.Estilos, e =>
        {
            Assert.NotEmpty(e.Mods);
            Assert.All(e.Mods, m => Assert.True(CatalogoWindhawk.Valido(m), m.Id));
            if (e.Vista is { } v) Assert.StartsWith("https://raw.githubusercontent.com/ramensoftware/", v);
        });
    }

    [Theory]
    [InlineData("mod\" & del", "theme", "x")]
    [InlineData("translucent-windows", "theme", "a\"b")]
    [InlineData("translucent-windows", "the me", "x")]
    public void Rechaza_ids_y_ajustes_que_podrian_inyectar_comandos(string id, string clave, string valor)
    {
        Assert.False(CatalogoWindhawk.Valido(new ModWindhawk(id, new Dictionary<string, string> { [clave] = valor })));
    }

    [Fact]
    public void Solo_un_estilo_por_zona_salvo_los_extras()
    {
        var a = CatalogoWindhawk.Buscar("barra-translucida")!;
        var b = CatalogoWindhawk.Buscar("barra-dock")!;
        var r = CatalogoWindhawk.Buscar("reloj-rendimiento")!;
        var t = CatalogoWindhawk.Buscar("tamanos-carpetas")!;
        Assert.True(CatalogoWindhawk.Excluyentes(a, b));
        Assert.False(CatalogoWindhawk.Excluyentes(a, r));
        Assert.False(CatalogoWindhawk.Excluyentes(r, t));
    }

    [Fact]
    public void Lee_la_lista_de_mods_de_windhawk_cli()
    {
        var mods = ControlWindhawk.LeerLista("""{"mods":[{"id":"translucent-windows","version":"1.8.2","enabled":true},{"id":"taskbar-vertical","enabled":false}]}""");
        Assert.True(mods["translucent-windows"]);
        Assert.False(mods["taskbar-vertical"]);
        Assert.Empty(ControlWindhawk.LeerLista("no es json"));
        Assert.Equal("DockLike", ControlWindhawk.LeerValor("""{"id":"x","key":"theme","value":"DockLike"}"""));
        Assert.Equal("DockLike", ControlWindhawk.LeerValor("""{"ok":true,"data":{"value":"DockLike"}}"""));
    }

    [Fact]
    public async Task Aplicar_instala_los_mods_que_faltan_y_les_pone_el_tema()
    {
        var (control, procesos, cli) = Crear();
        procesos.Responder = (_, a) => a.StartsWith("mod list")
            ? new(0, """{"mods":[{"id":"translucent-windows","enabled":false}]}""", "")
            : new(0, "", "");

        var r = await control.AplicarAsync(CatalogoWindhawk.Buscar("explorador-translucido")!);

        Assert.True(r.Exito, r.Mensaje);
        var args = procesos.Llamadas.Where(l => l.Programa == cli).Select(l => l.Argumentos).ToList();
        Assert.Contains(args, a => a.StartsWith("mod enable translucent-windows"));
        Assert.Contains(args, a => a.StartsWith("mod install windows-11-file-explorer-styler"));
        Assert.Contains(args, a => a.StartsWith("mod settings set windows-11-file-explorer-styler \"theme=Translucent Explorer11\""));
        Assert.All(args, a => Assert.EndsWith("--yes --quiet", a));
        // El Explorador translúcido necesita los efectos de transparencia de Windows.
        Assert.Contains(procesos.Llamadas, l => l.Programa == "reg.exe" && l.Argumentos.Contains("EnableTransparency"));
    }

    [Fact]
    public async Task Si_falla_un_mod_lo_dice_y_no_sigue()
    {
        var (control, procesos, _) = Crear();
        procesos.Responder = (_, a) => a.StartsWith("mod install") ? new(5, "", "network error") : new(0, "{}", "");

        var r = await control.AplicarAsync(CatalogoWindhawk.Buscar("barra-dock")!);

        Assert.False(r.Exito);
        Assert.Contains("network error", r.Mensaje);
        Assert.DoesNotContain(procesos.Llamadas, l => l.Argumentos.StartsWith("mod settings set"));
    }

    [Fact]
    public async Task Quitar_no_apaga_un_mod_que_otro_estilo_activo_sigue_usando()
    {
        var (control, procesos, _) = Crear();
        var liquid = CatalogoWindhawk.Buscar("explorador-liquid-glass")!;
        var translucido = CatalogoWindhawk.Buscar("explorador-translucido")!;

        await control.QuitarAsync(translucido, [liquid]);

        Assert.Contains(procesos.Llamadas, l => l.Argumentos.StartsWith("mod disable translucent-windows"));
        Assert.DoesNotContain(procesos.Llamadas, l => l.Argumentos.StartsWith("mod disable windows-11-file-explorer-styler"));
    }

    [Fact]
    public async Task Estilos_activos_mira_que_el_tema_coincida()
    {
        var (control, procesos, _) = Crear();
        procesos.Responder = (_, a) =>
            a.StartsWith("mod list") ? new(0, """{"mods":[{"id":"windows-11-taskbar-styler","enabled":true},{"id":"taskbar-clock-customization","enabled":true}]}""", "")
            : a.StartsWith("mod settings get windows-11-taskbar-styler") ? new(0, """{"value":"DockLike"}""", "")
            : new(1, "", "");

        var activos = await control.EstilosActivosAsync();

        Assert.Contains("barra-dock", activos);
        Assert.Contains("reloj-rendimiento", activos);
        Assert.DoesNotContain("barra-translucida", activos);
        Assert.DoesNotContain("explorador-translucido", activos);
    }

    [Fact]
    public async Task Sin_windhawk_cli_no_ejecuta_nada()
    {
        var procesos = new ProcesosFalsos();
        var control = new ControlWindhawk(procesos, new HttpClient()) { RutaCli = Path.Combine(Path.GetTempPath(), "no-existe", "windhawk-cli.exe") };

        var r = await control.AplicarAsync(CatalogoWindhawk.Estilos[0]);

        Assert.False(r.Exito);
        Assert.Empty(procesos.Llamadas);
    }
}

/// <summary>Comprueba en internet que cada mod existe en el catálogo oficial, que tiene el tema elegido y que la vista previa sigue publicada.</summary>
[Trait("Category", "Red")]
public class WindhawkEnLineaTests
{
    private static readonly HttpClient Http = new();

    public static TheoryData<string> Estilos()
    {
        var d = new TheoryData<string>();
        foreach (var e in CatalogoWindhawk.Estilos) d.Add(e.Clave);
        return d;
    }

    [Theory]
    [MemberData(nameof(Estilos))]
    public async Task Cada_mod_y_tema_existe(string clave)
    {
        var e = CatalogoWindhawk.Buscar(clave)!;
        foreach (var m in e.Mods)
        {
            var fuente = await Http.GetStringAsync($"https://raw.githubusercontent.com/ramensoftware/windhawk-mods/main/mods/{m.Id}.wh.cpp");
            Assert.Matches(new System.Text.RegularExpressions.Regex($@"@id\s+{System.Text.RegularExpressions.Regex.Escape(m.Id)}\s"), fuente);
            if (m.Ajustes.TryGetValue("theme", out var tema)) Assert.Contains($"- {tema}:", fuente);
        }
        if (e.Vista is { } vista)
        {
            using var r = await Http.GetAsync(vista, HttpCompletionOption.ResponseHeadersRead);
            Assert.True(r.IsSuccessStatusCode, $"{vista} → {(int)r.StatusCode}");
        }
    }

    [Fact]
    public async Task El_instalador_fijado_de_windhawk_sigue_publicado()
    {
        using var r = await Http.GetAsync(CatalogoWindhawk.UrlInstalador, HttpCompletionOption.ResponseHeadersRead);
        Assert.True(r.IsSuccessStatusCode);
        Assert.Equal(CatalogoWindhawk.TamanoInstalador, r.Content.Headers.ContentLength);
    }
}

/// <summary>En un Windows real: instala Windhawk 2.0, aplica dos estilos con windhawk-cli y los quita.</summary>
[Trait("Category", "Integracion")]
[Collection("Instaladores")]
public class WindhawkRealTests(ITestOutputHelper salida)
{
    [Fact]
    public async Task Aplica_y_quita_estilos_con_windhawk_cli()
    {
        if (!OperatingSystem.IsWindows()) return;
        var control = new ControlWindhawk(new EjecutorProcesos(), new HttpClient());
        if (!control.TieneCli)
        {
            var i = await control.InstalarWindhawkAsync();
            salida.WriteLine(i.Mensaje);
            Assert.True(i.Exito, i.Mensaje);
        }
        var barra = CatalogoWindhawk.Buscar("barra-translucida")!;
        var explorador = CatalogoWindhawk.Buscar("explorador-translucido")!;

        foreach (var e in new[] { barra, explorador })
        {
            var r = await control.AplicarAsync(e);
            salida.WriteLine($"{r.Mensaje} · {control.UltimaSalida}");
            Assert.True(r.Exito, r.Mensaje + " · " + control.UltimaSalida);
        }
        var activos = await control.EstilosActivosAsync();
        salida.WriteLine("Activos: " + string.Join(", ", activos));
        Assert.Contains(barra.Clave, activos);
        Assert.Contains(explorador.Clave, activos);

        var q = await control.QuitarAsync(barra, [explorador]);
        Assert.True(q.Exito, q.Mensaje);
        Assert.DoesNotContain(barra.Clave, await control.EstilosActivosAsync());
    }
}
