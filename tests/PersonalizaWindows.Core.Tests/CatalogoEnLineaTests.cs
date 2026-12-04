using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using PersonalizaWindows.Core.Instalacion;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Rainmeter;
using PersonalizaWindows.Core.Terminal;

namespace PersonalizaWindows.Core.Tests;

/// <summary>
/// Comprueba en internet que cada enlace del catálogo sigue vivo. Se ejecutan aparte (Category=Red),
/// en GitHub Actions, porque dependen de la red: dotnet test --filter Category=Red
/// </summary>
[Trait("Category", "Red")]
public class CatalogoEnLineaTests
{
    private static readonly HttpClient Http = CrearCliente();

    private static HttpClient CrearCliente()
    {
        var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("PersonalizaWindows-pruebas");
        var token = Environment.GetEnvironmentVariable("GITHUB_TOKEN");
        if (!string.IsNullOrEmpty(token)) http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    public static TheoryData<string> Descargas()
    {
        var datos = new TheoryData<string>();
        foreach (var h in CatalogoHerramientas.Catalogo.Where(h => h.Respaldo is not null)) datos.Add("h:" + h.Clave);
        foreach (var s in CatalogoSkins.Todas.Where(s => s.DescargaDirecta)) datos.Add("s:" + s.Clave);
        return datos;
    }

    [Theory]
    [MemberData(nameof(Descargas))]
    public async Task La_ultima_version_tiene_el_archivo_esperado(string id)
    {
        var instalador = id.StartsWith("h:")
            ? CatalogoHerramientas.Buscar(id[2..]).Respaldo!
            : CatalogoSkins.Buscar(id[2..]).Descarga!;

        var version = await ConReintentosAsync(() => Http.GetFromJsonAsync<BuscadorInstaladorGitHub.VersionGitHub>(
            $"https://api.github.com/repos/{instalador.RepositorioGitHub}/releases/latest"));

        var archivo = BuscadorInstaladorGitHub.Elegir(version!, instalador);
        Assert.True(archivo is not null,
            $"{instalador.RepositorioGitHub}: ningún archivo coincide con {instalador.PatronArchivo}. Hay: {string.Join(", ", version!.Archivos.Select(a => a.Nombre))}");
        Assert.True(BuscadorInstaladorGitHub.UrlConfiable(archivo.Url, instalador.RepositorioGitHub), archivo.Url);
    }

    /// <summary>La API de GitHub a veces responde 403/429 por límite de peticiones: se espera y se reintenta.</summary>
    private static async Task<T> ConReintentosAsync<T>(Func<Task<T>> accion)
    {
        for (var intento = 1; ; intento++)
        {
            try { return await accion(); }
            catch (HttpRequestException ex) when (intento < 4 && ex.StatusCode is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.TooManyRequests)
            {
                await Task.Delay(TimeSpan.FromSeconds(10 * intento));
            }
        }
    }

    public static TheoryData<string> Temas() => new(TemasOhMyPosh.Todos.Select(t => t.Id));

    [Theory]
    [MemberData(nameof(Temas))]
    public async Task El_tema_de_Oh_My_Posh_existe(string id)
    {
        using var r = await Http.GetAsync(TemasOhMyPosh.UrlTema(id), HttpCompletionOption.ResponseHeadersRead);
        Assert.True(r.IsSuccessStatusCode, $"{id}: {(int)r.StatusCode}");
    }
}

/// <summary>Los videos de fondo siguen en la NASA y caben en el límite de descarga.</summary>
[Trait("Category", "Red")]
public class FondosEnLineaTests
{
    public static TheoryData<string> Urls()
    {
        var d = new TheoryData<string>();
        foreach (var f in PersonalizaWindows.Core.Fondos.CatalogoFondos.Todos.Where(f => f.UrlVideo is not null))
        {
            d.Add(f.UrlVideo!.ToString());
            d.Add(f.UrlVistaPrevia!.ToString());
            d.Add(f.UrlPortada!.ToString());
        }
        return d;
    }

    [Theory]
    [MemberData(nameof(Urls))]
    public async Task Sigue_disponible(string url)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(1) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("PersonalizaWindows-pruebas");
        HttpResponseMessage? r = null;
        for (var intento = 0; intento < 3; intento++)
        {
            r = await http.SendAsync(new HttpRequestMessage(HttpMethod.Head, url));
            if (r.IsSuccessStatusCode) break;
            await Task.Delay(TimeSpan.FromSeconds(5));
        }
        Assert.True(r!.IsSuccessStatusCode, $"{url}: {(int)r.StatusCode}");
        Assert.True(r.Content.Headers.ContentLength is null or <= PersonalizaWindows.Core.Fondos.DescargadorFondos.TamanoMaximo);
    }
}
