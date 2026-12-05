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
        Assert.Contains("compilar https://github.com/AngelJumbo/lavat", script);
        Assert.Contains("alguno fortune-mod fortune", script);
        foreach (var gestor in new[] { "apt-get install", "dnf install", "pacman -S", "zypper --non-interactive install" })
            Assert.Contains(gestor, script);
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
    public async Task Instala_las_herramientas_en_la_distro()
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
        // En Ubuntu, Debian y Kali deben estar todas; en las demás, todas menos hollywood (solo existe en apt).
        var esperadas = File.Exists("/usr/bin/apt-get") ? faltan : faltan.Where(id => id != "hollywood").ToList();
        Assert.Empty(esperadas);
        Assert.True(File.Exists("/etc/profile.d/personaliza-windows.sh"));
    }

    [Theory]
    [InlineData(ShellLinux.OhMyZsh)]
    [InlineData(ShellLinux.OhMyBash)]
    [InlineData(ShellLinux.OhMyPosh)]
    public async Task Instala_cada_shell_para_el_usuario_de_Linux(ShellLinux shell)
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("PW_PRUEBA_LINUX") != "1") return;
        var procesos = new EjecutorProcesos();
        // WSL crea el usuario 1000 al abrir la distro por primera vez: aquí se crea a mano.
        var u = await procesos.EjecutarAsync("bash", "-c \"getent passwd 1000 || useradd -m -u 1000 -s /bin/bash lobo\"", TimeSpan.FromMinutes(1));
        salida.WriteLine($"usuario: {u.CodigoSalida} {u.Salida} {u.Errores}");

        var ruta = Path.Combine(Path.GetTempPath(), $"pw-shell-{shell}.sh");
        await File.WriteAllTextAsync(ruta, ScriptLinux.Generar([], false, CatalogoShells.Script(shell, shell == ShellLinux.OhMyBash ? "powerline" : "agnoster", "atomic")));
        var r = await procesos.EjecutarAsync("bash", ruta, TimeSpan.FromMinutes(10));
        salida.WriteLine(r.Salida);
        salida.WriteLine(r.Errores);
        Assert.Equal("ok", ScriptLinux.LeerEstado(r.Salida, "shell"));

        var casa = (await procesos.EjecutarAsync("bash", "-c \"getent passwd 1000 | cut -d: -f6\"")).Salida.Trim();
        switch (shell)
        {
            case ShellLinux.OhMyZsh:
                Assert.Contains("ZSH_THEME=\"agnoster\"", await File.ReadAllTextAsync(Path.Combine(casa, ".zshrc")));
                Assert.True(Directory.Exists(Path.Combine(casa, ".oh-my-zsh", "custom", "plugins", "zsh-autosuggestions")));
                break;
            case ShellLinux.OhMyBash:
                Assert.Contains("OSH_THEME=\"powerline\"", await File.ReadAllTextAsync(Path.Combine(casa, ".bashrc")));
                break;
            case ShellLinux.OhMyPosh:
                Assert.Contains("oh-my-posh init bash", await File.ReadAllTextAsync(Path.Combine(casa, ".bashrc")));
                break;
        }
    }

    [Fact]
    public void Lee_la_lista_de_distros_de_wsl_en_UTF16()
    {
        const string texto = "The following is a list of valid distributions that can be installed.\r\n" +
                             "Install using 'wsl.exe --install <Distro>'.\r\n\r\n" +
                             "NAME                            FRIENDLY NAME\r\n" +
                             "* Ubuntu                        Ubuntu\r\n" +
                             "Debian                          Debian GNU/Linux\r\n" +
                             "kali-linux                      Kali Linux Rolling\r\n" +
                             "archlinux                       Arch Linux\r\n" +
                             "FedoraLinux-43                  Fedora Linux 43\r\n" +
                             "openSUSE-Tumbleweed             openSUSE Tumbleweed\r\n";
        var utf16 = string.Join("\0", texto.ToCharArray());
        var lista = CatalogoDistros.LeerEnLinea(utf16);
        Assert.Equal(new[] { "Ubuntu", "Debian", "kali-linux", "archlinux", "FedoraLinux-43", "openSUSE-Tumbleweed" }, lista.Select(d => d.Id));
        Assert.Equal("Kali Linux Rolling", lista[2].Nombre);
        Assert.Equal(new[] { FamiliaLinux.Debian, FamiliaLinux.Debian, FamiliaLinux.Debian, FamiliaLinux.Arch, FamiliaLinux.Fedora, FamiliaLinux.Suse },
            lista.Select(d => d.Familia));
    }

    [Fact]
    public void La_cabecera_traducida_tambien_se_reconoce()
    {
        var lista = CatalogoDistros.LeerEnLinea("Lista de distribuciones válidas.\nNOMBRE      NOMBRE DESCRIPTIVO\nUbuntu      Ubuntu\n");
        Assert.Equal("Ubuntu", Assert.Single(lista).Id);
    }

    [Fact]
    public void Lee_las_distros_instaladas_sin_docker()
    {
        var lista = CatalogoDistros.LeerInstaladas("Ubuntu\r\ndocker-desktop\r\nkali-linux\r\n");
        Assert.Equal(new[] { "Ubuntu", "kali-linux" }, lista);
    }

    [Theory]
    [InlineData("Ubuntu-24.04")]
    [InlineData("openSUSE-Tumbleweed")]
    [InlineData("kali_linux")]
    public void Acepta_nombres_de_distro_validos(string id) => Assert.Equal(id, CatalogoDistros.Validar(id));

    [Theory]
    [InlineData("Ubuntu; rm -rf /")]
    [InlineData("Ubuntu --exec calc")]
    [InlineData("")]
    public void Rechaza_nombres_de_distro_peligrosos(string id) =>
        Assert.Throws<ArgumentException>(() => CatalogoDistros.Validar(id));

    [Fact]
    public void Instala_la_distro_elegida()
    {
        var s = ConfiguradorAvanzado.ScriptAdministrador(false, true, "r", "kali-linux");
        Assert.Contains("wsl.exe --install -d kali-linux --no-launch", s);
        Assert.Throws<ArgumentException>(() => ConfiguradorAvanzado.ScriptAdministrador(false, true, "r", "x & calc"));
    }

    [Fact]
    public async Task Sin_internet_usa_la_lista_de_respaldo()
    {
        var procesos = new ProcesosFalsos { Responder = (_, _) => new ResultadoProceso(1, "", "sin red") };
        var lista = await new ConfiguradorAvanzado(procesos, new ArchivosFalsos()).DistrosDisponiblesAsync();
        Assert.Equal(CatalogoDistros.Respaldo, lista);
    }

    [Fact]
    public async Task Las_herramientas_van_a_la_distro_elegida()
    {
        var procesos = new ProcesosFalsos { Responder = (_, _) => new ResultadoProceso(0, "RESULTADO cmatrix ok\nRESULTADO fin ok\n", "") };
        var o = new OpcionesAvanzadas { Distro = "Debian", Shell = ShellLinux.Ninguno };
        o.HerramientasLinux.Clear();
        o.HerramientasLinux.Add("cmatrix");
        var tareas = await new ConfiguradorAvanzado(procesos, new ArchivosFalsos { Temporal = @"C:\Temp" }).InstalarHerramientasAsync(o);
        Assert.True(Assert.Single(tareas).Exito);
        Assert.StartsWith("-d Debian -u root -- bash ", Assert.Single(procesos.Llamadas).Argumentos);
    }
}
