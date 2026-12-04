using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Equipo;
using PersonalizaWindows.Core.Sistema;
using PersonalizaWindows.Core.Terminal;
using PersonalizaWindows.Core.Windows;
using Xunit.Abstractions;

namespace PersonalizaWindows.Core.Tests;

public class EquipoTests
{
    // Respuesta real de PowerShell (recortada) en un portátil con gráfica NVIDIA e Intel integrada.
    private const string JsonPortatil = """
        {"Sistema":"Microsoft Windows 11 Home","Build":26100,"Arquitectura":"AMD64",
         "Procesador":"13th Gen Intel(R) Core(TM) i7-13700H  ","Nucleos":14,"Hilos":20,
         "RamBytes":17014587392,"Fabricante":"ASUSTeK","Modelo":"ROG Strix G16",
         "Virtualizacion":true,"Hipervisor":false,"Portatil":true,
         "DiscoLibre":214748364800,"DiscoTotal":1022202216448,
         "Graficas":[{"Nombre":"Intel(R) UHD Graphics","Memoria":1073741824,"Ancho":0,"Alto":0},
                     {"Nombre":"NVIDIA GeForce RTX 4060 Laptop GPU","Memoria":4293918720,"Ancho":2560,"Alto":1600}],
         "Vram":[134217728,8585740288]}
        """;

    // PowerShell convierte las listas de un solo elemento en un objeto suelto.
    private const string JsonModesto = """
        {"Sistema":"Microsoft Windows 10 Home","Build":19045,"Arquitectura":"AMD64","Procesador":"Intel(R) Celeron(R) N4020",
         "Nucleos":2,"Hilos":2,"RamBytes":4194304000,"Virtualizacion":false,"Hipervisor":false,"Portatil":false,
         "DiscoLibre":6442450944,"DiscoTotal":64424509440,
         "Graficas":{"Nombre":"Intel(R) UHD Graphics 600","Memoria":1073741824,"Ancho":1366,"Alto":768},
         "Vram":null}
        """;

    [Fact]
    public void Lee_el_json_del_equipo()
    {
        var e = AnalizadorEquipo.Leer(JsonPortatil)!;
        Assert.Equal("13th Gen Intel(R) Core(TM) i7-13700H", e.Procesador);
        Assert.Equal(26100, e.Build);
        Assert.True(e.EsWindows11);
        Assert.Equal(20, e.Hilos);
        Assert.Equal(15.8, e.RamGb);
        Assert.Equal(2, e.Graficas.Count);
        Assert.Equal(8.0, e.Graficas[1].MemoriaGb); // del registro, no el tope de 4 GB de AdapterRAM
        Assert.Equal(2560, e.AnchoPantalla);
        Assert.True(e.Portatil);
        Assert.True(e.TieneGraficaDedicada);
        Assert.True(e.VirtualizacionLista);
        Assert.False(e.EsMaquinaVirtual);
    }

    [Fact]
    public void Acepta_una_sola_grafica_como_objeto_y_campos_nulos()
    {
        var e = AnalizadorEquipo.Leer(JsonModesto)!;
        var g = Assert.Single(e.Graficas);
        Assert.True(g.Integrada);
        Assert.False(e.EsWindows11);
        Assert.Equal(1366, e.AnchoPantalla);
        Assert.False(e.VirtualizacionLista);
    }

    [Theory]
    [InlineData("{no es json")]
    [InlineData("")]
    public void Json_roto_no_rompe(string json) => Assert.Null(AnalizadorEquipo.Leer(json));

    [Theory]
    [InlineData("Intel(R) UHD Graphics 770", true)]
    [InlineData("Intel(R) Iris(R) Xe Graphics", true)]
    [InlineData("Intel(R) Arc(TM) A770 Graphics", false)]
    [InlineData("Intel(R) Arc(TM) B580 Graphics", false)]
    [InlineData("AMD Radeon(TM) Graphics", true)]
    [InlineData("AMD Radeon 780M Graphics", true)]
    [InlineData("AMD Radeon RX 7800 XT", false)]
    [InlineData("NVIDIA GeForce RTX 4070", false)]
    [InlineData("Microsoft Basic Display Adapter", true)]
    public void Distingue_graficas_integradas_y_dedicadas(string nombre, bool integrada) =>
        Assert.Equal(integrada, new TarjetaGrafica(nombre, null).Integrada);

    [Fact]
    public void Detecta_maquina_virtual()
    {
        var e = new InfoEquipo { Graficas = [new("Microsoft Hyper-V Video", null)], Modelo = "Virtual Machine" };
        Assert.True(e.EsMaquinaVirtual);
        var d = Recomendador.Analizar(e with { RamGb = 16, Hilos = 8, HipervisorActivo = true, DiscoLibreGb = 100 }, "Professional");
        Assert.False(d.SandboxViable);
        Assert.False(d.WslViable);
        Assert.Contains(d.Consejos, c => c.Titulo.Contains("máquina virtual"));
    }

    [Fact]
    public void Equipo_potente_va_a_Gamer_con_videos_4K_y_todo_viable()
    {
        var d = Recomendador.Analizar(AnalizadorEquipo.Leer(JsonPortatil)!, "Professional");
        Assert.Equal(Potencia.Alta, d.Potencia);
        Assert.Equal("Gamer / Neón", d.Plantilla);
        Assert.True(d.Videos4K);
        Assert.True(d.SandboxViable);
        Assert.True(d.WslViable);
        Assert.Contains(d.Consejos, c => c.Titulo == "Es un portátil");
    }

    [Fact]
    public void Equipo_modesto_va_a_Minimalista_con_fondo_ligero_y_avisos()
    {
        var d = Recomendador.Analizar(AnalizadorEquipo.Leer(JsonModesto)!, "Core");
        Assert.Equal(Potencia.Basica, d.Potencia);
        Assert.Equal("Minimalista", d.Plantilla);
        Assert.Equal("ondas", d.Fondo);
        Assert.False(d.Videos4K);
        Assert.False(d.SandboxViable);
        Assert.False(d.WslViable);
        var titulos = d.Consejos.Select(c => c.Titulo).ToList();
        Assert.Contains("Virtualización apagada en la BIOS", titulos);
        Assert.Contains("Sin Windows Sandbox", titulos);
        Assert.Contains("Poco espacio libre", titulos);
        Assert.Contains("Windows 10", titulos);
    }

    [Fact]
    public void Equipo_medio_sin_grafica_dedicada_no_sugiere_videos_de_la_NASA()
    {
        var e = new InfoEquipo
        {
            Build = 22631, RamGb = 8, Hilos = 8, Portatil = true, DiscoLibreGb = 50, VirtualizacionFirmware = true,
            Graficas = [new("Intel(R) Iris(R) Xe Graphics", 0.1)],
        };
        var d = Recomendador.Analizar(e, "Core");
        Assert.Equal(Potencia.Media, d.Potencia);
        Assert.Equal("Estudiante", d.Plantilla);
        Assert.False(d.Videos4K);
        Assert.DoesNotContain(d.Fondo, new[] { "iss-tierra", "tierra-noche" });
        Assert.Contains(d.Consejos, c => c.Titulo == "Gráficos integrados");
    }

    [Fact]
    public void Aplicar_no_enciende_lo_que_el_equipo_no_puede()
    {
        var d = Recomendador.Analizar(AnalizadorEquipo.Leer(JsonModesto)!, "Core");
        var terminal = new OpcionesTerminal();
        var windows = new OpcionesWindows();
        var skins = new HashSet<string>();
        var avanzadas = new OpcionesAvanzadas();
        var fondo = Recomendador.Aplicar(d, terminal, windows, skins, avanzadas);
        Assert.Equal("ondas", fondo);
        Assert.False(avanzadas.Sandbox);
        Assert.False(avanzadas.Wsl);
        Assert.True(skins.Count <= 1);
    }

    [Fact]
    public async Task Lee_con_powershell_sin_ventana_de_administrador()
    {
        var procesos = new ProcesosFalsos { Responder = (_, _) => new ResultadoProceso(0, JsonPortatil, "") };
        var e = await new AnalizadorEquipo(procesos).LeerAsync();
        Assert.NotNull(e);
        var (programa, argumentos) = Assert.Single(procesos.Llamadas);
        Assert.Equal("powershell.exe", programa);
        Assert.Contains("-EncodedCommand", argumentos);
        Assert.Empty(procesos.LlamadasAdmin);
    }

    [Fact]
    public async Task Si_powershell_falla_devuelve_null()
    {
        var procesos = new ProcesosFalsos { Responder = (_, _) => new ResultadoProceso(1, "", "error") };
        Assert.Null(await new AnalizadorEquipo(procesos).LeerAsync());
    }
}

/// <summary>Lee el equipo de verdad (runner de GitHub con Windows).</summary>
[Trait("Category", "Integracion")]
public class EquipoRealTests(ITestOutputHelper salida)
{
    [Fact]
    public async Task Lee_el_equipo_real()
    {
        if (!OperatingSystem.IsWindows()) return;
        var e = await new AnalizadorEquipo(new EjecutorProcesos()).LeerAsync();
        Assert.NotNull(e);
        salida.WriteLine($"{e.Sistema} build {e.Build} · {e.Procesador} · {e.Hilos} hilos · {e.RamGb} GB · " +
                         $"{string.Join(", ", e.Graficas.Select(g => g.Nombre))} · {e.DiscoLibreGb} GB libres · VM={e.EsMaquinaVirtual}");
        Assert.True(e.RamGb > 1);
        Assert.False(string.IsNullOrWhiteSpace(e.Procesador));
        Assert.True(e.Build >= 17763);
        var d = Recomendador.Analizar(e, null);
        salida.WriteLine($"{d.Potencia}: {d.Plantilla}, fondo {d.Fondo}; {string.Join(" | ", d.Consejos.Select(c => c.Titulo))}");
        Assert.NotEmpty(d.Consejos);
    }
}
