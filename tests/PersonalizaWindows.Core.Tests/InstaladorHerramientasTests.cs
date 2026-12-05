using PersonalizaWindows.Core.Instalacion;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Tests;

public class InstaladorHerramientasTests
{
    private readonly ProcesosFalsos _procesos = new();
    private readonly ArchivosFalsos _archivos = new();
    private readonly DescargadorFalso _descargador = new();

    private InstaladorHerramientas Crear() =>
        new(new WingetCliente(_procesos), _descargador, _procesos, _archivos);

    [Fact]
    public async Task Si_ya_existe_el_ejecutable_no_instala_nada()
    {
        _archivos.Existentes.Add(CatalogoHerramientas.Rainmeter.RutasEjecutable[0]);

        var estado = await Crear().InstalarAsync(CatalogoHerramientas.Rainmeter);

        Assert.Equal(FaseInstalacion.YaInstalada, estado.Fase);
        Assert.Empty(_procesos.Llamadas);
    }

    [Fact]
    public async Task Instala_con_winget_en_modo_silencioso()
    {
        _procesos.Responder = (_, args) => args.StartsWith("list") ? new(1, "", "") : new(0, "", "");

        var estado = await Crear().InstalarAsync(CatalogoHerramientas.Windhawk);

        Assert.Equal(FaseInstalacion.Completada, estado.Fase);
        Assert.Contains(_procesos.Llamadas, l =>
            l.Programa == "winget" && l.Argumentos == WingetCliente.ArgumentosInstalar("RamenSoftware.Windhawk"));
        Assert.Empty(_descargador.Pedidos);
    }

    [Fact]
    public async Task Detecta_instalacion_previa_por_winget_list()
    {
        _procesos.Responder = (_, args) => args.StartsWith("list")
            ? new(0, "Lively Wallpaper  rocksdanister.LivelyWallpaper  2.1.0", "")
            : new(0, "", "");

        var estado = await Crear().InstalarAsync(CatalogoHerramientas.Lively);

        Assert.Equal(FaseInstalacion.YaInstalada, estado.Fase);
        Assert.DoesNotContain(_procesos.Llamadas, l => l.Argumentos.StartsWith("install"));
    }

    [Fact]
    public async Task Sin_winget_usa_el_instalador_oficial()
    {
        _procesos.Responder = (programa, _) => programa == "winget" ? new(-1, "", "no existe") : new(0, "", "");
        var avisos = new List<EstadoInstalacion>();

        var estado = await Crear().InstalarAsync(CatalogoHerramientas.Rainmeter, new ProgresoSincrono(avisos));

        Assert.Equal(FaseInstalacion.Completada, estado.Fase);
        Assert.Single(_descargador.Pedidos);
        Assert.Contains(_procesos.Llamadas, l => l.Programa == Path.Combine("TEMP", "setup.exe") && l.Argumentos == "/S /AUTOSTARTUP=1");
        Assert.Contains(avisos, a => a.Fase == FaseInstalacion.Descargando);
    }

    [Fact]
    public async Task Si_el_instalador_pide_administrador_lo_vuelve_a_abrir_con_permiso()
    {
        _procesos.Responder = (programa, _) => programa == "winget" ? new(-1, "", "no existe") : new(ResultadoProceso.RequiereAdmin, "", "740");

        var estado = await Crear().InstalarAsync(CatalogoHerramientas.Rainmeter);

        Assert.Equal(FaseInstalacion.Completada, estado.Fase);
        Assert.Contains(_procesos.LlamadasAdmin, l => l.Programa == Path.Combine("TEMP", "setup.exe") && l.Argumentos == "/S /AUTOSTARTUP=1");
    }

    [Fact]
    public async Task Si_no_da_el_permiso_de_administrador_lo_explica()
    {
        _procesos.Responder = (programa, _) => programa == "winget" ? new(-1, "", "no existe") : new(ResultadoProceso.RequiereAdmin, "", "740");
        _procesos.CodigoAdmin = ResultadoProceso.NoEncontrado;

        var estado = await Crear().InstalarAsync(CatalogoHerramientas.Rainmeter);

        Assert.Equal(FaseInstalacion.Error, estado.Fase);
        Assert.Contains("permiso de administrador", estado.Mensaje);
    }

    [Fact]
    public async Task Si_winget_falla_tambien_prueba_el_respaldo()
    {
        _procesos.Responder = (programa, args) => programa == "winget" && args.StartsWith("install")
            ? new(5, "", "falló")
            : programa == "winget" && args.StartsWith("list") ? new(1, "", "") : new(0, "", "");

        var estado = await Crear().InstalarAsync(CatalogoHerramientas.Lively);

        Assert.Equal(FaseInstalacion.Completada, estado.Fase);
        Assert.Single(_descargador.Pedidos);
    }

    [Fact]
    public async Task Informa_error_si_el_instalador_oficial_falla()
    {
        _procesos.Responder = (programa, _) => programa == "winget" ? new(-1, "", "") : new(2, "", "");

        var estado = await Crear().InstalarAsync(CatalogoHerramientas.Windhawk);

        Assert.Equal(FaseInstalacion.Error, estado.Fase);
        Assert.Contains("código 2", estado.Mensaje);
    }

    [Fact]
    public async Task Codigo_ya_instalado_de_winget_cuenta_como_exito()
    {
        _procesos.Responder = (_, args) => args.StartsWith("list") ? new(1, "", "")
            : args.StartsWith("install") ? new(WingetCliente.CodigoYaInstalado, "", "") : new(0, "", "");

        var estado = await Crear().InstalarAsync(CatalogoHerramientas.Rainmeter);

        Assert.Equal(FaseInstalacion.Completada, estado.Fase);
    }

    /// <summary>Progress&lt;T&gt; publica en otro hilo; este anota en el acto.</summary>
    private sealed class ProgresoSincrono(List<EstadoInstalacion> lista) : IProgress<EstadoInstalacion>
    {
        public void Report(EstadoInstalacion value) => lista.Add(value);
    }
}
