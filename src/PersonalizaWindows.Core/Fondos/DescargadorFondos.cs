namespace PersonalizaWindows.Core.Fondos;

/// <summary>
/// Descarga los videos del catálogo a la carpeta del usuario (Videos\Personaliza Windows).
/// Solo acepta https y las fuentes permitidas, limita el tamaño y escribe primero a un archivo temporal.
/// </summary>
public sealed class DescargadorFondos(HttpClient http)
{
    public const long TamanoMaximo = 600L * 1024 * 1024;

    public static bool UrlPermitida(Uri url) =>
        url.Scheme == Uri.UriSchemeHttps && CatalogoFondos.HostsPermitidos.Contains(url.Host, StringComparer.OrdinalIgnoreCase);

    /// <summary>Devuelve la ruta del video. Si ya estaba descargado, no lo vuelve a bajar.</summary>
    public async Task<string> DescargarAsync(FondoAnimado fondo, string carpeta, IProgress<double>? progreso = null,
        CancellationToken cancelacion = default)
    {
        if (fondo.Tipo != TipoFondo.Video || fondo.UrlVideo is null)
            throw new ArgumentException("Ese fondo no es un video.", nameof(fondo));
        if (!UrlPermitida(fondo.UrlVideo))
            throw new InvalidOperationException($"Fuente no permitida: {fondo.UrlVideo.Host}");

        var nombre = Path.GetFileName(fondo.UrlVideo.AbsolutePath);
        if (string.IsNullOrWhiteSpace(nombre) || nombre.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || nombre.Contains(".."))
            throw new InvalidOperationException("Nombre de archivo no válido.");

        Directory.CreateDirectory(carpeta);
        var destino = Path.Combine(carpeta, nombre);
        if (File.Exists(destino) && new FileInfo(destino).Length > 0) { progreso?.Report(1); return destino; }

        using var respuesta = await http.GetAsync(fondo.UrlVideo, HttpCompletionOption.ResponseHeadersRead, cancelacion).ConfigureAwait(false);
        respuesta.EnsureSuccessStatusCode();
        // Tras redirecciones, el destino final también debe ser una fuente permitida.
        if (respuesta.RequestMessage?.RequestUri is { } final && !UrlPermitida(final))
            throw new InvalidOperationException($"La descarga redirigió a una fuente no permitida: {final.Host}");
        var total = respuesta.Content.Headers.ContentLength;
        if (total > TamanoMaximo) throw new InvalidOperationException("El video es demasiado grande.");

        var temporal = destino + ".descargando";
        try
        {
            await using (var origen = await respuesta.Content.ReadAsStreamAsync(cancelacion).ConfigureAwait(false))
            await using (var archivo = File.Create(temporal))
            {
                var bufer = new byte[1 << 16];
                long leidos = 0;
                int n;
                while ((n = await origen.ReadAsync(bufer, cancelacion).ConfigureAwait(false)) > 0)
                {
                    leidos += n;
                    if (leidos > TamanoMaximo) throw new InvalidOperationException("El video es demasiado grande.");
                    await archivo.WriteAsync(bufer.AsMemory(0, n), cancelacion).ConfigureAwait(false);
                    if (total > 0) progreso?.Report((double)leidos / total.Value);
                }
                if (total is { } esperado && leidos != esperado)
                    throw new IOException("La descarga quedó incompleta.");
            }
            File.Move(temporal, destino, overwrite: true);
            progreso?.Report(1);
            return destino;
        }
        finally
        {
            if (File.Exists(temporal)) File.Delete(temporal);
        }
    }
}
