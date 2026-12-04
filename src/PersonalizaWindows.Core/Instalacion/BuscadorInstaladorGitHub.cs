using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using PersonalizaWindows.Core.Modelos;

namespace PersonalizaWindows.Core.Instalacion;

/// <summary>Descarga el instalador oficial de una herramienta y devuelve la ruta del archivo.</summary>
public interface IDescargadorInstaladores
{
    Task<string> DescargarAsync(InstaladorOficial instalador, string carpetaDestino,
        IProgress<double>? progreso = null, CancellationToken cancelacion = default);
}

/// <summary>Encuentra y descarga el instalador oficial más reciente desde GitHub Releases.</summary>
public sealed class BuscadorInstaladorGitHub(HttpClient http) : IDescargadorInstaladores
{
    internal sealed record VersionGitHub([property: JsonPropertyName("tag_name")] string Etiqueta,
                                   [property: JsonPropertyName("assets")] List<Archivo> Archivos);

    internal sealed record Archivo([property: JsonPropertyName("name")] string Nombre,
                                   [property: JsonPropertyName("browser_download_url")] string Url,
                                   [property: JsonPropertyName("size")] long Tamano);

    /// <summary>Devuelve el archivo de la versión que coincide con el patrón, o null.</summary>
    internal static Archivo? Elegir(VersionGitHub version, InstaladorOficial instalador)
    {
        var patron = new Regex(instalador.PatronArchivo, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return version.Archivos.FirstOrDefault(a => patron.IsMatch(a.Nombre));
    }

    public async Task<string> DescargarAsync(InstaladorOficial instalador, string carpetaDestino,
        IProgress<double>? progreso = null, CancellationToken cancelacion = default)
    {
        var url = $"https://api.github.com/repos/{instalador.RepositorioGitHub}/releases/latest";
        using var pedido = new HttpRequestMessage(HttpMethod.Get, url);
        pedido.Headers.UserAgent.ParseAdd("PersonalizaWindows/0.1");
        using var respuesta = await http.SendAsync(pedido, cancelacion).ConfigureAwait(false);
        respuesta.EnsureSuccessStatusCode();

        var version = await respuesta.Content.ReadFromJsonAsync<VersionGitHub>(cancelacion).ConfigureAwait(false)
            ?? throw new InvalidOperationException("GitHub devolvió una respuesta vacía.");
        var archivo = Elegir(version, instalador)
            ?? throw new InvalidOperationException(
                $"No encontré el instalador en {instalador.RepositorioGitHub} {version.Etiqueta}.");

        var destino = Path.Combine(carpetaDestino, archivo.Nombre);
        using var descarga = await http.GetAsync(archivo.Url, HttpCompletionOption.ResponseHeadersRead, cancelacion)
            .ConfigureAwait(false);
        descarga.EnsureSuccessStatusCode();
        var total = descarga.Content.Headers.ContentLength ?? archivo.Tamano;

        await using var origen = await descarga.Content.ReadAsStreamAsync(cancelacion).ConfigureAwait(false);
        await using var salida = File.Create(destino);
        var bufer = new byte[81920];
        long leidos = 0;
        int n;
        while ((n = await origen.ReadAsync(bufer, cancelacion).ConfigureAwait(false)) > 0)
        {
            await salida.WriteAsync(bufer.AsMemory(0, n), cancelacion).ConfigureAwait(false);
            leidos += n;
            if (total > 0) progreso?.Report(100.0 * leidos / total);
        }
        return destino;
    }
}
