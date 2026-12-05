using System.Text.Json;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Fondos;

/// <summary>
/// Controla Lively Wallpaper con sus comandos oficiales (Lively.exe setwp/closewp/--play…),
/// para cambiar, pausar o quitar el fondo sin abrir la ventana de Lively.
/// </summary>
public sealed class ControlLively(IEjecutorProcesos procesos, ISistemaArchivos archivos)
{
    /// <summary>Biblioteca de Lively: los fondos web deben estar aquí con su LivelyInfo.json.</summary>
    public const string Biblioteca = @"%LOCALAPPDATA%\Lively Wallpaper\Library\wallpapers";

    private static readonly TimeSpan Limite = TimeSpan.FromSeconds(60);

    public string? RutaLively() =>
        CatalogoHerramientas.Lively.RutasEjecutable.Select(archivos.ExpandirVariables).FirstOrDefault(archivos.ExisteArchivo);

    /// <summary>LivelyInfo.json de un fondo generativo (tipo web = 1 en Lively).</summary>
    public static string InfoLively(FondoAnimado f) => JsonSerializer.Serialize(new Dictionary<string, object?>
    {
        ["AppVersion"] = "2.0.0.0",
        ["Title"] = f.Nombre,
        ["Thumbnail"] = "vista.jpg",
        ["Preview"] = null,
        ["Desc"] = f.Descripcion,
        ["Author"] = f.Autor,
        ["License"] = f.Licencia,
        ["Contact"] = f.Pagina,
        ["Type"] = 1,
        ["FileName"] = "index.html",
        ["Arguments"] = null,
        ["IsAbsolutePath"] = false,
    }, new JsonSerializerOptions { WriteIndented = true });

    /// <summary>
    /// Copia un fondo generativo a la biblioteca de Lively (con su ficha y miniatura) y devuelve la carpeta.
    /// Lively solo importa solos los videos e imágenes; los fondos web necesitan estar en su biblioteca.
    /// </summary>
    public string PrepararGenerativo(FondoAnimado f, string carpetaAssets)
    {
        if (f.Tipo != TipoFondo.Generativo || f.Carpeta is null) throw new ArgumentException("No es un fondo generativo.", nameof(f));
        var destino = Path.Combine(archivos.ExpandirVariables(Biblioteca), "personaliza-" + f.Clave);
        archivos.CopiarCarpeta(Path.Combine(carpetaAssets, "Fondos", f.Carpeta), destino);
        var miniatura = Path.Combine(carpetaAssets, "VistasPrevias", "fondos", f.Clave + ".jpg");
        if (archivos.ExisteArchivo(miniatura)) File.Copy(miniatura, Path.Combine(destino, "vista.jpg"), overwrite: true);
        archivos.EscribirConRespaldo(Path.Combine(destino, "LivelyInfo.json"), InfoLively(f));
        return destino;
    }

    public static string ArgumentosPoner(string ruta)
    {
        if (ruta.Contains('"')) throw new ArgumentException("Ruta no válida.", nameof(ruta));
        return $"setwp --file \"{ruta}\"";
    }

    public const string ArgumentosQuitar = "closewp --monitor -1";
    public static string ArgumentosReproducir(bool reproducir) => $"--play {(reproducir ? "true" : "false")}";
    public const string ArgumentosAbrir = "--showApp true";

    private async Task<ResultadoProceso> EnviarAsync(string argumentos, CancellationToken cancelacion)
    {
        var lively = RutaLively();
        if (lively is null) return new ResultadoProceso(ResultadoProceso.NoEncontrado, string.Empty, "Lively Wallpaper no está instalado.");
        if (!procesos.EstaEnEjecucion("Lively"))
        {
            await procesos.IniciarAsync(lively).ConfigureAwait(false);
            await Task.Delay(TimeSpan.FromSeconds(6), cancelacion).ConfigureAwait(false);
        }
        return await procesos.EjecutarAsync(lively, argumentos, Limite, cancelacion).ConfigureAwait(false);
    }

    public Task<ResultadoProceso> PonerAsync(string ruta, CancellationToken cancelacion = default) =>
        EnviarAsync(ArgumentosPoner(ruta), cancelacion);

    public Task<ResultadoProceso> QuitarAsync(CancellationToken cancelacion = default) => EnviarAsync(ArgumentosQuitar, cancelacion);

    public Task<ResultadoProceso> ReproducirAsync(bool reproducir, CancellationToken cancelacion = default) =>
        EnviarAsync(ArgumentosReproducir(reproducir), cancelacion);

    public Task<ResultadoProceso> AbrirAsync(CancellationToken cancelacion = default) => EnviarAsync(ArgumentosAbrir, cancelacion);
}
