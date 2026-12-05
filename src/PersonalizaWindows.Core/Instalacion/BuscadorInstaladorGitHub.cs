using System.Net.Http.Json;
using System.Security.Cryptography;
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

/// <summary>
/// Encuentra y descarga el instalador oficial más reciente desde GitHub Releases.
/// Seguridad: solo acepta URLs del propio repositorio, comprueba el tamaño y la huella SHA-256
/// que publica GitHub, y guarda cada descarga en una carpeta nueva para que nada la reemplace.
/// </summary>
public sealed class BuscadorInstaladorGitHub(HttpClient http) : IDescargadorInstaladores
{
    internal const long TamanoMaximo = 500L * 1024 * 1024;

    internal sealed record VersionGitHub([property: JsonPropertyName("tag_name")] string Etiqueta,
                                         [property: JsonPropertyName("assets")] List<Archivo> Archivos);

    internal sealed record Archivo([property: JsonPropertyName("name")] string Nombre,
                                   [property: JsonPropertyName("browser_download_url")] string Url,
                                   [property: JsonPropertyName("size")] long Tamano,
                                   [property: JsonPropertyName("digest")] string? Huella = null);

    /// <summary>Devuelve el archivo de la versión que coincide con el patrón, o null.</summary>
    internal static Archivo? Elegir(VersionGitHub version, InstaladorOficial instalador)
    {
        var patron = new Regex(instalador.PatronArchivo, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return version.Archivos.FirstOrDefault(a => patron.IsMatch(a.Nombre));
    }

    /// <summary>El enlace debe apuntar a las descargas del mismo repositorio, por HTTPS.</summary>
    internal static bool UrlConfiable(string url, string repositorio) =>
        url.StartsWith($"https://github.com/{repositorio}/releases/download/", StringComparison.OrdinalIgnoreCase);

    /// <summary>Convierte "sha256:abc…" en bytes; null si no hay huella o no es SHA-256.</summary>
    internal static byte[]? LeerHuella(string? huella)
    {
        const string prefijo = "sha256:";
        if (huella is null || !huella.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase)) return null;
        try { return Convert.FromHexString(huella[prefijo.Length..]); }
        catch (FormatException) { return null; }
    }

    /// <summary>Quita cualquier ruta del nombre que da el servidor para no escribir fuera de la carpeta.</summary>
    internal static string NombreSeguro(string nombre)
    {
        var limpio = Path.GetFileName(nombre.Replace('\\', '/').Split('/').Last());
        if (string.IsNullOrWhiteSpace(limpio) || limpio.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || limpio is "." or "..")
            throw new InvalidOperationException($"Nombre de archivo no válido: '{nombre}'.");
        return limpio;
    }

    public async Task<string> DescargarAsync(InstaladorOficial instalador, string carpetaDestino,
        IProgress<double>? progreso = null, CancellationToken cancelacion = default)
    {
        var url = $"https://api.github.com/repos/{instalador.RepositorioGitHub}/releases/latest";
        using var pedido = new HttpRequestMessage(HttpMethod.Get, url);
        pedido.Headers.UserAgent.ParseAdd("PersonalizaWindows/0.2");
        using var respuesta = await http.SendAsync(pedido, cancelacion).ConfigureAwait(false);
        respuesta.EnsureSuccessStatusCode();

        var version = await respuesta.Content.ReadFromJsonAsync<VersionGitHub>(cancelacion).ConfigureAwait(false)
            ?? throw new InvalidOperationException("GitHub devolvió una respuesta vacía.");
        var archivo = Elegir(version, instalador)
            ?? throw new InvalidOperationException(
                $"No se encontró el instalador en {instalador.RepositorioGitHub} {version.Etiqueta}.");

        if (!UrlConfiable(archivo.Url, instalador.RepositorioGitHub))
            throw new InvalidOperationException($"El enlace del instalador no es del repositorio oficial: {archivo.Url}");
        if (archivo.Tamano is <= 0 or > TamanoMaximo)
            throw new InvalidOperationException($"Tamaño del instalador fuera de lo esperado ({archivo.Tamano} bytes).");

        var carpeta = Path.Combine(carpetaDestino, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(carpeta);
        var destino = Path.Combine(carpeta, NombreSeguro(archivo.Nombre));

        using var descarga = await http.GetAsync(archivo.Url, HttpCompletionOption.ResponseHeadersRead, cancelacion)
            .ConfigureAwait(false);
        descarga.EnsureSuccessStatusCode();

        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long leidos = 0;
        await using (var origen = await descarga.Content.ReadAsStreamAsync(cancelacion).ConfigureAwait(false))
        await using (var salida = File.Create(destino))
        {
            var bufer = new byte[81920];
            int n;
            while ((n = await origen.ReadAsync(bufer, cancelacion).ConfigureAwait(false)) > 0)
            {
                leidos += n;
                if (leidos > TamanoMaximo) throw new InvalidOperationException("La descarga es más grande de lo esperado.");
                sha.AppendData(bufer, 0, n);
                await salida.WriteAsync(bufer.AsMemory(0, n), cancelacion).ConfigureAwait(false);
                progreso?.Report(100.0 * leidos / archivo.Tamano);
            }
        }

        var error = Verificar(leidos, sha.GetHashAndReset(), archivo);
        if (error is not null)
        {
            File.Delete(destino);
            throw new InvalidOperationException(error);
        }
        return destino;
    }

    /// <summary>Devuelve un mensaje de error si el archivo descargado no coincide con lo publicado.</summary>
    internal static string? Verificar(long bytes, byte[] hash, Archivo archivo)
    {
        if (bytes != archivo.Tamano)
            return $"La descarga quedó incompleta ({bytes} de {archivo.Tamano} bytes).";
        var esperado = LeerHuella(archivo.Huella);
        if (esperado is not null && !CryptographicOperations.FixedTimeEquals(esperado, hash))
            return "La huella SHA-256 del instalador no coincide con la publicada. No se ejecutó por seguridad.";
        return null;
    }
}
