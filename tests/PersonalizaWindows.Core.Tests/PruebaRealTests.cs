using PersonalizaWindows.Core.Fondos;
using PersonalizaWindows.Core.Gestion;
using PersonalizaWindows.Core.Instalacion;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Rainmeter;
using PersonalizaWindows.Core.Sistema;
using PersonalizaWindows.Core.Terminal;
using Xunit.Abstractions;

namespace PersonalizaWindows.Core.Tests;

/// <summary>
/// Prueba de punta a punta en un Windows real: instala de verdad con winget, descarga una skin y
/// configura la terminal. Cambia el equipo, por eso solo corre en GitHub Actions (Category=Integracion).
/// </summary>
[Trait("Category", "Integracion")]
[Collection("Instaladores")] // dos instaladores a la vez se bloquean entre sí
public class PruebaRealTests(ITestOutputHelper salida)
{
    private static readonly HttpClient Http = new();
    private static readonly EjecutorProcesos Procesos = new();
    private static readonly SistemaArchivos Archivos = new();
    private static readonly BuscadorInstaladorGitHub Descargador = new(Http);
    private static readonly InstaladorHerramientas Instalador = new(new WingetCliente(Procesos), Descargador, Procesos, Archivos);

    private void Anotar(EstadoInstalacion e) => salida.WriteLine($"[{e.Clave}] {e.Fase}: {e.Mensaje}");

    [Theory]
    [InlineData("rainmeter")]
    [InlineData("lively")]
    [InlineData("windhawk")]
    public async Task Instala_cada_programa_principal(string clave)
    {
        if (!OperatingSystem.IsWindows()) return;
        var h = CatalogoHerramientas.Buscar(clave);

        var estado = await Instalador.InstalarAsync(h, new ProgresoInmediato(Anotar));

        Assert.True(estado.Fase is FaseInstalacion.Completada or FaseInstalacion.YaInstalada, estado.Mensaje);
        Assert.True(await Instalador.EstaInstaladaAsync(h), $"{h.Nombre} no aparece instalado después de instalar.");
    }

    [Fact]
    public async Task Pone_un_fondo_animado_propio_con_Lively()
    {
        if (!OperatingSystem.IsWindows()) return;
        await Instalador.InstalarAsync(CatalogoHerramientas.Lively, new ProgresoInmediato(Anotar));
        var lively = new ControlLively(Procesos, Archivos);
        Assert.NotNull(lively.RutaLively());

        var carpeta = lively.PrepararGenerativo(CatalogoFondos.Buscar("aurora"), Repositorio.Assets());
        Assert.True(File.Exists(Path.Combine(carpeta, "index.html")));
        Assert.True(File.Exists(Path.Combine(carpeta, "LivelyInfo.json")));

        var r = await lively.PonerAsync(carpeta);
        salida.WriteLine($"setwp: {r.CodigoSalida} {r.Salida} {r.Errores}");
        await Task.Delay(TimeSpan.FromSeconds(10));
        var disposicion = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Lively Wallpaper", "WallpaperLayout.json");
        var contenido = File.Exists(disposicion) ? await File.ReadAllTextAsync(disposicion) : "(no existe)";
        salida.WriteLine($"WallpaperLayout.json: {contenido}");
        Assert.True(r.Exito, $"Lively devolvió {r.CodigoSalida}");
        Assert.Contains("personaliza-aurora", contenido);
    }

    [Fact]
    public async Task Mis_programas_ve_la_version_de_Rainmeter()
    {
        if (!OperatingSystem.IsWindows()) return;
        await Instalador.InstalarAsync(CatalogoHerramientas.Rainmeter, new ProgresoInmediato(Anotar));
        var gestor = new GestorProgramas(new WingetCliente(Procesos), Procesos, Archivos);
        var e = await gestor.EstadoAsync(CatalogoHerramientas.Rainmeter);
        salida.WriteLine($"Rainmeter: instalado={e.Instalado} versión={e.Version} nueva={e.Actualizacion}");
        Assert.True(e.Instalado);
        Assert.False(string.IsNullOrEmpty(e.Version));
    }

    [Fact]
    public async Task Descarga_instala_y_activa_una_skin_de_Rainmeter()
    {
        if (!OperatingSystem.IsWindows()) return;
        await Instalador.InstalarAsync(CatalogoHerramientas.Rainmeter, new ProgresoInmediato(Anotar));
        var skins = new InstaladorSkins(Descargador, Procesos, Archivos);

        var r = await skins.InstalarDelCatalogoAsync(CatalogoSkins.Buscar("elementary"));

        salida.WriteLine($"Instalada {r.Info.Nombre} {r.Info.Version} en {skins.Rutas().Skins}: {string.Join(", ", r.Carpetas)}");
        Assert.NotEmpty(r.Carpetas);
        Assert.All(r.Carpetas, c => Assert.True(Directory.Exists(Path.Combine(skins.Rutas().Skins, c)), c));
    }

    [Fact]
    public async Task Configura_PowerShell_7_con_Oh_My_Posh_iconos_y_autocompletado()
    {
        if (!OperatingSystem.IsWindows()) return;
        var terminal = new ConfiguradorTerminal(Instalador, Procesos, Archivos);
        var opciones = new OpcionesTerminal { InstalarWindowsTerminal = false };

        var tareas = await terminal.AplicarAsync(opciones);
        foreach (var t in tareas) salida.WriteLine($"{(t.Exito ? "OK " : "ERR")} {t.Nombre}: {t.Detalle}");

        Assert.Contains(tareas, t => t.Nombre == "PowerShell 7" && t.Exito);
        Assert.Contains(tareas, t => t.Nombre == "Oh My Posh" && t.Exito);
        Assert.Contains(tareas, t => t.Nombre.StartsWith("Iconos") && t.Exito);
        Assert.Contains(tareas, t => t.Nombre == "Perfil de PowerShell" && t.Exito);

        // El perfil debe cargar sin errores en un PowerShell 7 nuevo y dejar los iconos activos.
        // (La lista de sugerencias solo se activa en una consola visible, no con la salida redirigida como aquí.)
        var pwsh = Environment.ExpandEnvironmentVariables(CatalogoHerramientas.PowerShell.RutasEjecutable[0]);
        var r = await Procesos.EjecutarAsync(pwsh,
            "-NonInteractive -Command \"Get-Module Terminal-Icons | Select-Object -Expand Name; Get-Command ll, touch, which | Select-Object -Expand Name\"",
            TimeSpan.FromMinutes(2));
        salida.WriteLine(r.Salida);
        salida.WriteLine(r.Errores);
        Assert.True(r.Exito, r.Errores);
        Assert.True(string.IsNullOrWhiteSpace(r.Errores), $"El perfil mostró errores: {r.Errores}");
        Assert.Contains("Terminal-Icons", r.Salida);
        Assert.Contains("touch", r.Salida);

        var perfil = await File.ReadAllTextAsync(tareas.First(t => t.Nombre == "Perfil de PowerShell").Detalle.Split(": ")[1].Split(" (")[0]);
        Assert.Contains("-PredictionViewStyle ListView", perfil);
    }

    private sealed class ProgresoInmediato(Action<EstadoInstalacion> accion) : IProgress<EstadoInstalacion>
    {
        public void Report(EstadoInstalacion value) => accion(value);
    }
}

/// <summary>Instala de verdad fuentes para el usuario en un Windows limpio (Nerd Font con tar.xz y una de Google Fonts).</summary>
[Trait("Category", "Integracion")]
public class FuentesRealTests(ITestOutputHelper salida)
{
    [Theory]
    [InlineData("hack")]
    [InlineData("outfit")]
    public async Task Instala_la_fuente_para_el_usuario(string id)
    {
        if (!OperatingSystem.IsWindows()) return;
        var registro = new PersonalizaWindows.Core.Fuentes.RegistroFuentesWindows();
        var instalador = new PersonalizaWindows.Core.Fuentes.InstaladorFuentes(new HttpClient(), new EjecutorProcesos(), registro);
        var f = PersonalizaWindows.Core.Fuentes.CatalogoFuentes.Buscar(id)!;

        var r = await instalador.InstalarAsync(f);
        salida.WriteLine($"{r.Mensaje} (vía: {instalador.UltimaVia ?? "archivos sueltos"})");

        Assert.True(r.Exito, r.Mensaje);
        Assert.True(instalador.EstaInstalada(f));
        Assert.Contains(registro.Instaladas(), n => n.StartsWith(f.Familia));
        Assert.NotEmpty(Directory.EnumerateFiles(registro.Carpeta, "*.?tf"));
    }
}
