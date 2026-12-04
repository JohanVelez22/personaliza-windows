using System.Security.Cryptography;
using PersonalizaWindows.Core.Instalacion;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Sistema;
using Archivo = PersonalizaWindows.Core.Instalacion.BuscadorInstaladorGitHub.Archivo;

namespace PersonalizaWindows.Core.Tests;

public class SeguridadTests
{
    [Theory]
    [InlineData("Rainmeter.Rainmeter")]
    [InlineData("Microsoft.PowerShell")]
    [InlineData("Fastfetch-cli.Fastfetch")]
    public void Acepta_ids_de_winget_normales(string id) => Assert.Equal(id, WingetCliente.ValidarId(id));

    [Theory]
    [InlineData("Rainmeter --override \"/D=C:\\\"")]
    [InlineData("a & calc")]
    [InlineData("")]
    public void Rechaza_ids_que_inyectan_argumentos(string id) =>
        Assert.Throws<ArgumentException>(() => WingetCliente.ArgumentosInstalar(id));

    [Theory]
    [InlineData("https://github.com/rainmeter/rainmeter/releases/download/v4.5/Rainmeter-4.5.exe", true)]
    [InlineData("http://github.com/rainmeter/rainmeter/releases/download/v4.5/Rainmeter-4.5.exe", false)]
    [InlineData("https://github.com/otro/rainmeter/releases/download/v4.5/Rainmeter-4.5.exe", false)]
    [InlineData("https://evil.example/rainmeter/rainmeter/releases/download/x.exe", false)]
    public void Solo_confia_en_descargas_del_repositorio_oficial(string url, bool esperado) =>
        Assert.Equal(esperado, BuscadorInstaladorGitHub.UrlConfiable(url, "rainmeter/rainmeter"));

    [Theory]
    [InlineData("setup.exe", "setup.exe")]
    [InlineData("../../Windows/setup.exe", "setup.exe")]
    [InlineData("..\\..\\setup.exe", "setup.exe")]
    public void El_nombre_del_archivo_no_puede_salir_de_la_carpeta(string nombre, string esperado) =>
        Assert.Equal(esperado, BuscadorInstaladorGitHub.NombreSeguro(nombre));

    [Fact]
    public void Nombre_vacio_o_punto_punto_se_rechaza()
    {
        Assert.Throws<InvalidOperationException>(() => BuscadorInstaladorGitHub.NombreSeguro("../"));
        Assert.Throws<InvalidOperationException>(() => BuscadorInstaladorGitHub.NombreSeguro(".."));
    }

    [Fact]
    public void Huella_correcta_pasa_la_verificacion()
    {
        var datos = "instalador"u8.ToArray();
        var hash = SHA256.HashData(datos);
        var archivo = new Archivo("a.exe", "u", datos.Length, "sha256:" + Convert.ToHexString(hash).ToLowerInvariant());
        Assert.Null(BuscadorInstaladorGitHub.Verificar(datos.Length, hash, archivo));
    }

    [Fact]
    public void Huella_distinta_bloquea_el_instalador()
    {
        var archivo = new Archivo("a.exe", "u", 10, "sha256:" + new string('0', 64));
        var error = BuscadorInstaladorGitHub.Verificar(10, SHA256.HashData("otro"u8), archivo);
        Assert.Contains("no coincide", error);
    }

    [Fact]
    public void Descarga_incompleta_se_rechaza()
    {
        var archivo = new Archivo("a.exe", "u", 100);
        Assert.Contains("incompleta", BuscadorInstaladorGitHub.Verificar(50, new byte[32], archivo));
    }

    [Fact]
    public void Sin_huella_publicada_basta_con_el_tamano()
    {
        var archivo = new Archivo("a.exe", "u", 10);
        Assert.Null(BuscadorInstaladorGitHub.Verificar(10, new byte[32], archivo));
    }

    [Fact]
    public async Task Las_llamadas_a_winget_tienen_limite_de_tiempo()
    {
        var procesos = new ProcesosFalsos { Responder = (_, a) => a.StartsWith("list") ? new(1, "", "") : new(0, "", "") };
        var instalador = new InstaladorHerramientas(new WingetCliente(procesos), new DescargadorFalso(), procesos, new ArchivosFalsos());

        await instalador.InstalarAsync(CatalogoHerramientas.Rainmeter);

        Assert.All(procesos.Limites, l => Assert.NotNull(l));
    }

    [Fact]
    public async Task Si_winget_se_cuelga_se_informa_y_se_prueba_el_respaldo()
    {
        var procesos = new ProcesosFalsos
        {
            Responder = (p, a) => p == "winget" && a.StartsWith("install")
                ? new(ResultadoProceso.TiempoAgotado, "", "winget no respondió")
                : p == "winget" && a.StartsWith("list") ? new(1, "", "") : new(0, "", ""),
        };
        var descargador = new DescargadorFalso();
        var instalador = new InstaladorHerramientas(new WingetCliente(procesos), descargador, procesos, new ArchivosFalsos());

        var estado = await instalador.InstalarAsync(CatalogoHerramientas.Windhawk);

        Assert.Equal(FaseInstalacion.Completada, estado.Fase);
        Assert.Single(descargador.Pedidos);
    }
}
