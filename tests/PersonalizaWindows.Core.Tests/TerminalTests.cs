using System.Text.Json.Nodes;
using PersonalizaWindows.Core.Instalacion;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Sistema;
using PersonalizaWindows.Core.Terminal;

namespace PersonalizaWindows.Core.Tests;

public class PerfilPowerShellTests
{
    [Fact]
    public void Con_todo_activado_incluye_cada_pieza()
    {
        var bloque = PerfilPowerShell.GenerarBloque(new OpcionesTerminal(), @"C:\tema.omp.json");

        Assert.StartsWith(PerfilPowerShell.Inicio, bloque);
        Assert.Contains("-PredictionViewStyle ListView", bloque);
        Assert.Contains("Import-Module Terminal-Icons", bloque);
        Assert.Contains(@"oh-my-posh init pwsh --config 'C:\tema.omp.json'", bloque);
        Assert.Contains("fastfetch", bloque);
        Assert.Contains("function ll", bloque);
        Assert.EndsWith(PerfilPowerShell.Fin + "\r\n", bloque);
    }

    [Fact]
    public void Lo_desactivado_no_aparece()
    {
        var o = new OpcionesTerminal { Fastfetch = false, Iconos = false, OhMyPosh = false, ComandosLinux = false };
        var bloque = PerfilPowerShell.GenerarBloque(o, null);
        Assert.DoesNotContain("fastfetch", bloque);
        Assert.DoesNotContain("Terminal-Icons", bloque);
        Assert.DoesNotContain("oh-my-posh", bloque);
        Assert.DoesNotContain("function ll", bloque);
    }

    [Fact]
    public void Las_comillas_de_la_ruta_se_escapan()
    {
        var bloque = PerfilPowerShell.GenerarBloque(new OpcionesTerminal(), @"C:\Users\O'Neil\t.json");
        Assert.Contains(@"--config 'C:\Users\O''Neil\t.json'", bloque);
    }

    [Fact]
    public void Se_anade_al_final_sin_borrar_lo_del_usuario()
    {
        var resultado = PerfilPowerShell.Aplicar("Set-Location C:\\proyectos", "BLOQUE");
        Assert.Equal("Set-Location C:\\proyectos\r\n\r\nBLOQUE", resultado);
    }

    [Fact]
    public void Aplicar_dos_veces_reemplaza_el_bloque_en_vez_de_duplicarlo()
    {
        var o = new OpcionesTerminal();
        var primero = PerfilPowerShell.Aplicar("# mío\r\n", PerfilPowerShell.GenerarBloque(o, "a"));
        o.Fastfetch = false;
        var segundo = PerfilPowerShell.Aplicar(primero, PerfilPowerShell.GenerarBloque(o, "a"));

        Assert.Single(System.Text.RegularExpressions.Regex.Matches(segundo, System.Text.RegularExpressions.Regex.Escape(PerfilPowerShell.Inicio)));
        Assert.DoesNotContain("fastfetch", segundo);
        Assert.StartsWith("# mío", segundo);
    }

    [Fact]
    public void El_signo_dolar_del_bloque_no_se_pierde_al_reemplazar()
    {
        var bloque = PerfilPowerShell.GenerarBloque(new OpcionesTerminal(), "a");
        var dos = PerfilPowerShell.Aplicar(PerfilPowerShell.Aplicar(null, bloque), bloque);
        Assert.Contains("$Host.Name", dos);
    }

    [Fact]
    public void Quitar_deja_el_perfil_como_estaba()
    {
        var original = "# mío\r\n";
        var con = PerfilPowerShell.Aplicar(original, PerfilPowerShell.GenerarBloque(new OpcionesTerminal(), "a"));
        Assert.Equal(original + "\r\n", PerfilPowerShell.Quitar(con));
    }
}

public class AjustesWindowsTerminalTests
{
    private const string Ejemplo = """
        // Este archivo tiene comentarios, como el de verdad
        {
            "$schema": "https://aka.ms/terminal-profiles-schema",
            "defaultProfile": "{61c54bbd-c2c6-5271-96e7-009a87ff44bf}",
            "profiles": {
                "defaults": { "fontSize": 13 },
                "list": [ { "name": "Windows PowerShell" }, ],
            },
            "schemes": []
        }
        """;

    [Fact]
    public void Activa_acrilico_y_conserva_lo_demas()
    {
        var json = JsonNode.Parse(AjustesWindowsTerminal.Aplicar(Ejemplo, new OpcionesTerminal { Opacidad = 70 }, true))!;

        var d = json["profiles"]!["defaults"]!;
        Assert.Equal(70, d["opacity"]!.GetValue<int>());
        Assert.True(d["useAcrylic"]!.GetValue<bool>());
        Assert.Equal(13, d["fontSize"]!.GetValue<int>());
        Assert.Equal(AjustesWindowsTerminal.FuenteNerd, d["font"]!["face"]!.GetValue<string>());
        Assert.Equal("Windows PowerShell", json["profiles"]!["list"]![0]!["name"]!.GetValue<string>());
        Assert.Equal(AjustesWindowsTerminal.GuidPowerShell7, json["defaultProfile"]!.GetValue<string>());
        Assert.True(json["useAcrylicInTabRow"]!.GetValue<bool>());
    }

    [Fact]
    public void Sin_PowerShell_7_no_cambia_el_perfil_por_defecto()
    {
        var json = JsonNode.Parse(AjustesWindowsTerminal.Aplicar(Ejemplo, new OpcionesTerminal(), hayPowerShell7: false))!;
        Assert.Equal("{61c54bbd-c2c6-5271-96e7-009a87ff44bf}", json["defaultProfile"]!.GetValue<string>());
    }

    [Theory]
    [InlineData(5, 30)]
    [InlineData(150, 100)]
    public void La_opacidad_se_limita_a_un_rango_legible(int pedida, int esperada)
    {
        var json = JsonNode.Parse(AjustesWindowsTerminal.Aplicar(null, new OpcionesTerminal { Opacidad = pedida }, false))!;
        Assert.Equal(esperada, json["profiles"]!["defaults"]!["opacity"]!.GetValue<int>());
    }

    [Fact]
    public void Formato_antiguo_con_lista_directa_se_convierte()
    {
        var json = JsonNode.Parse(AjustesWindowsTerminal.Aplicar("""{ "profiles": [ { "name": "cmd" } ] }""", new OpcionesTerminal(), false))!;
        Assert.Equal("cmd", json["profiles"]!["list"]![0]!["name"]!.GetValue<string>());
        Assert.NotNull(json["profiles"]!["defaults"]!["opacity"]);
    }

    [Fact]
    public void Sin_acrilico_quita_la_transparencia()
    {
        var con = AjustesWindowsTerminal.Aplicar(null, new OpcionesTerminal(), false);
        var sin = JsonNode.Parse(AjustesWindowsTerminal.Aplicar(con, new OpcionesTerminal { Acrilico = false }, false))!;
        Assert.Null(sin["profiles"]!["defaults"]!["useAcrylic"]);
        Assert.Equal(100, sin["profiles"]!["defaults"]!["opacity"]!.GetValue<int>());
    }
}

public class ConfiguradorTerminalTests
{
    private readonly ProcesosFalsos _procesos = new();
    private readonly ArchivosFalsos _archivos = new();

    private ConfiguradorTerminal Crear()
    {
        // Todo "ya está instalado" para centrarse en la configuración.
        foreach (var h in CatalogoHerramientas.Catalogo)
            foreach (var r in h.RutasEjecutable) _archivos.Existentes.Add(r);
        _procesos.Responder = (_, a) => a.Contains("$PROFILE") ? new(0, @"C:\Docs\PowerShell\Microsoft.PowerShell_profile.ps1", "") : new(0, "", "");
        var instalador = new InstaladorHerramientas(new WingetCliente(_procesos), new DescargadorFalso(), _procesos, _archivos);
        return new ConfiguradorTerminal(instalador, _procesos, _archivos);
    }

    [Fact]
    public async Task Escribe_el_perfil_y_los_ajustes_de_la_terminal()
    {
        var c = Crear();
        var ajustes = AjustesWindowsTerminal.RutasPosibles[0];
        _archivos.Contenidos[ajustes] = "{}";

        var tareas = await c.AplicarAsync(new OpcionesTerminal());

        Assert.All(tareas, t => Assert.True(t.Exito, $"{t.Nombre}: {t.Detalle}"));
        Assert.Contains(PerfilPowerShell.Inicio, _archivos.Contenidos[@"C:\Docs\PowerShell\Microsoft.PowerShell_profile.ps1"]);
        Assert.Contains("useAcrylic", _archivos.Contenidos[ajustes]);
        Assert.Contains(ajustes, _archivos.Respaldos);
    }

    [Fact]
    public async Task Instala_iconos_y_fuente_y_exporta_el_tema()
    {
        await Crear().AplicarAsync(new OpcionesTerminal { TemaOhMyPosh = "atomic" });

        Assert.Contains(_procesos.Llamadas, l => l.Argumentos.Contains("Terminal-Icons"));
        Assert.Contains(_procesos.Llamadas, l => l.Argumentos.StartsWith("font install meslo"));
        Assert.Contains(_procesos.Llamadas, l => l.Argumentos.Contains("config export") && l.Argumentos.Contains("atomic.omp.json"));
    }

    [Fact]
    public async Task WSL_solo_se_instala_si_se_pide_y_como_administrador()
    {
        await Crear().AplicarAsync(new OpcionesTerminal());
        Assert.Empty(_procesos.LlamadasAdmin);

        await Crear().AplicarAsync(new OpcionesTerminal { Wsl = true });
        Assert.Contains(_procesos.LlamadasAdmin, l => l.Programa == "wsl.exe" && l.Argumentos.StartsWith("--install"));
    }

    [Fact]
    public async Task Si_rechazan_el_permiso_de_WSL_se_informa_sin_romper()
    {
        _procesos.CodigoAdmin = ResultadoProceso.NoEncontrado;
        var tareas = await Crear().AplicarAsync(new OpcionesTerminal { Wsl = true });
        Assert.Contains(tareas, t => t.Nombre.StartsWith("WSL") && !t.Exito);
    }

    [Fact]
    public async Task Sin_Windows_Terminal_instalado_lo_informa()
    {
        var tareas = await Crear().AplicarAsync(new OpcionesTerminal { InstalarWindowsTerminal = false });
        Assert.Contains(tareas, t => t.Nombre == "Ajustes de Windows Terminal" && !t.Exito);
    }
}
