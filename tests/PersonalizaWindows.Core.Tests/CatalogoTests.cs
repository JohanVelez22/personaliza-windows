using System.Text.RegularExpressions;
using PersonalizaWindows.Core.Instalacion;
using PersonalizaWindows.Core.Modelos;

namespace PersonalizaWindows.Core.Tests;

public class CatalogoTests
{
    [Theory]
    [InlineData("lively", "rocksdanister.LivelyWallpaper")]
    [InlineData("rainmeter", "Rainmeter.Rainmeter")]
    [InlineData("windhawk", "RamenSoftware.Windhawk")]
    public void Cada_herramienta_tiene_su_id_de_winget(string clave, string id) =>
        Assert.Equal(id, CatalogoHerramientas.Buscar(clave).WingetId);

    [Fact]
    public void Clave_desconocida_lanza_error() =>
        Assert.Throws<ArgumentException>(() => CatalogoHerramientas.Buscar("nada"));

    [Fact]
    public void Los_patrones_de_respaldo_son_regex_validas()
    {
        foreach (var h in CatalogoHerramientas.Todas)
            Assert.NotNull(new Regex(h.Respaldo!.PatronArchivo));
    }

    [Theory]
    [InlineData("rainmeter", "Rainmeter-4.5.23.exe", true)]
    [InlineData("rainmeter", "Rainmeter-4.5.23.zip", false)]
    [InlineData("windhawk", "windhawk_setup.exe", true)]
    [InlineData("lively", "lively_setup_x86_full_v2100.exe", true)]
    [InlineData("lively", "lively_portable_v2100.zip", false)]
    public void El_patron_elige_el_archivo_correcto(string clave, string archivo, bool esperado)
    {
        var instalador = CatalogoHerramientas.Buscar(clave).Respaldo!;
        var version = new BuscadorInstaladorGitHub.VersionGitHub("v1", [new(archivo, "https://x/" + archivo, 1)]);
        Assert.Equal(esperado, BuscadorInstaladorGitHub.Elegir(version, instalador) is not null);
    }

    [Fact]
    public void Los_argumentos_de_winget_son_silenciosos()
    {
        var args = WingetCliente.ArgumentosInstalar("Rainmeter.Rainmeter");
        Assert.Contains("--silent", args);
        Assert.Contains("--accept-package-agreements", args);
        Assert.Contains("-e --id Rainmeter.Rainmeter", args);
    }
}
