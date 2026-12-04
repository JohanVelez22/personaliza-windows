using System.Text;
using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Tests;

public class AvanzadoTests
{
    [Theory]
    [InlineData("Professional", true)]
    [InlineData("Enterprise", true)]
    [InlineData("Education", true)]
    [InlineData("ProfessionalWorkstation", true)]
    [InlineData("Core", false)]
    [InlineData("CoreSingleLanguage", false)]
    [InlineData(null, false)]
    public void Sandbox_solo_en_Pro_Enterprise_o_Education(string? edicion, bool esperado) =>
        Assert.Equal(esperado, ConfiguradorAvanzado.EdicionPermiteSandbox(edicion));

    [Fact]
    public void El_script_de_administrador_activa_lo_pedido()
    {
        var s = ConfiguradorAvanzado.ScriptAdministrador(sandbox: true, wsl: true, @"C:\Temp\r.txt");
        Assert.Contains("Enable-WindowsOptionalFeature -Online -FeatureName Containers-DisposableClientVM -All -NoRestart", s);
        Assert.Contains("wsl.exe --install -d Ubuntu --no-launch", s);

        var soloSandbox = ConfiguradorAvanzado.ScriptAdministrador(true, false, "r");
        Assert.DoesNotContain("wsl.exe", soloSandbox);
    }

    [Fact]
    public void El_script_se_codifica_en_UTF16_base64_como_pide_PowerShell()
    {
        var codificado = ConfiguradorAvanzado.Codificar("Write-Output 'á'");
        Assert.Equal("Write-Output 'á'", Encoding.Unicode.GetString(Convert.FromBase64String(codificado)));
    }

    [Fact]
    public void Lee_el_resultado_del_script_de_administrador()
    {
        var tareas = ConfiguradorAvanzado.InterpretarResultado("\uFEFFsandbox ok True\r\nwsl 0\r\nfin\r\n", true, true).ToList();
        Assert.All(tareas, t => Assert.True(t.Exito));

        var error = ConfiguradorAvanzado.InterpretarResultado("sandbox error La característica no existe\nwsl 1\n", true, true).ToList();
        Assert.False(error[0].Exito);
        Assert.Contains("no existe", error[0].Detalle);
        Assert.False(error[1].Exito);
    }

    [Fact]
    public void Detecta_Ubuntu_en_la_salida_UTF16_de_wsl()
    {
        var utf16ComoUtf8 = string.Join("\0", "Ubuntu\r\n".ToCharArray()) + "\0";
        Assert.True(ConfiguradorAvanzado.TieneDistro(utf16ComoUtf8));
        Assert.False(ConfiguradorAvanzado.TieneDistro("docker-desktop\n"));
    }

    [Theory]
    [InlineData(@"C:\Users\Ana\AppData\Local\Temp\x\instalar.sh", "/mnt/c/Users/Ana/AppData/Local/Temp/x/instalar.sh")]
    [InlineData(@"D:\a.sh", "/mnt/d/a.sh")]
    public void Convierte_rutas_a_WSL(string windows, string linux) => Assert.Equal(linux, ConfiguradorAvanzado.RutaWsl(windows));

    [Fact]
    public async Task Sin_permiso_de_administrador_no_activa_nada()
    {
        var procesos = new ProcesosFalsos { CodigoAdmin = ResultadoProceso.NoEncontrado };
        var c = new ConfiguradorAvanzado(procesos, new ArchivosFalsos());

        var tareas = await c.ActivarAsync(true, true);

        Assert.Single(tareas);
        Assert.False(tareas[0].Exito);
        Assert.Contains(procesos.LlamadasAdmin, l => l.Programa == "powershell.exe" && l.Argumentos.Contains("-EncodedCommand"));
    }

    [Fact]
    public void El_script_de_Linux_instala_cada_herramienta_por_separado()
    {
        var script = ScriptLinux.Generar(CatalogoLinux.Todas, fastfetchAlAbrir: true);
        foreach (var h in CatalogoLinux.Todas)
            Assert.Contains($"RESULTADO {h.Id} ok", script);
        Assert.Contains("instalar_git https://github.com/AngelJumbo/lavat", script);
        Assert.Contains("alias matrix=", script);
        Assert.DoesNotContain("\r", script);
    }

    [Fact]
    public void Lee_los_resultados_del_script_de_Linux()
    {
        var r = ScriptLinux.LeerResultados("Instalando…\nRESULTADO cmatrix ok\nRESULTADO lavat falta\nRESULTADO fin ok\n");
        Assert.True(r["cmatrix"]);
        Assert.False(r["lavat"]);
        Assert.True(r.ContainsKey("fin"));
    }

    [Fact]
    public void Hollywood_no_viene_marcado_por_ser_pesado() =>
        Assert.DoesNotContain("hollywood", new OpcionesAvanzadas().HerramientasLinux);
}

/// <summary>
/// Ejecuta de verdad el script en un Ubuntu (contenedor en GitHub Actions) como root, igual que lo hará WSL.
/// Solo corre si PW_PRUEBA_LINUX=1.
/// </summary>
[Trait("Category", "Linux")]
public class ScriptLinuxRealTests(Xunit.Abstractions.ITestOutputHelper salida)
{
    [Fact]
    public async Task Instala_las_herramientas_en_Ubuntu()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("PW_PRUEBA_LINUX") != "1") return;

        var ruta = Path.Combine(Path.GetTempPath(), "pw-instalar.sh");
        await File.WriteAllTextAsync(ruta, ScriptLinux.Generar(CatalogoLinux.Todas, true));
        var r = await new EjecutorProcesos().EjecutarAsync("bash", ruta, TimeSpan.FromMinutes(25));
        salida.WriteLine(r.Salida);
        salida.WriteLine(r.Errores);

        var resultados = ScriptLinux.LeerResultados(r.Salida);
        Assert.True(resultados.ContainsKey("fin"), "El script no terminó.");
        var faltan = CatalogoLinux.Todas.Where(h => !resultados.GetValueOrDefault(h.Id)).Select(h => h.Id).ToList();
        salida.WriteLine("Faltan: " + string.Join(", ", faltan));
        Assert.Empty(faltan);
        Assert.True(File.Exists("/etc/profile.d/personaliza-windows.sh"));
    }
}
