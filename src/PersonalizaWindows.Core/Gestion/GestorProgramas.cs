using PersonalizaWindows.Core.Instalacion;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Gestion;

/// <param name="Instalado">Se encontró con winget o en su carpeta.</param>
/// <param name="Version">Versión instalada, si winget la conoce.</param>
/// <param name="Actualizacion">Versión nueva disponible, o null.</param>
/// <param name="EnEjecucion">El programa está abierto ahora.</param>
public sealed record EstadoPrograma(Herramienta Herramienta, bool Instalado, string? Version, string? Actualizacion, bool EnEjecucion);

/// <summary>"Mis programas": ver, abrir, actualizar y desinstalar lo que instaló la app sin salir de ella.</summary>
public sealed class GestorProgramas(WingetCliente winget, IEjecutorProcesos procesos, ISistemaArchivos archivos)
{
    /// <summary>Cómo se abre cada programa (los que no tienen ventana propia no se abren).</summary>
    public static (string Programa, string Argumentos)? ComoAbrir(Herramienta h) => h.Clave switch
    {
        "terminal" => ("wt.exe", string.Empty),
        "pwsh" => ("wt.exe", "-p \"PowerShell\""),
        "fastfetch" => ("wt.exe", "pwsh -NoExit -Command fastfetch"),
        "ohmyposh" => null,
        _ => null,
    };

    public string? RutaEjecutable(Herramienta h) =>
        h.RutasEjecutable.Select(archivos.ExpandirVariables).FirstOrDefault(archivos.ExisteArchivo);

    public async Task<EstadoPrograma> EstadoAsync(Herramienta h, CancellationToken cancelacion = default)
    {
        var version = await winget.VersionAsync(h.WingetId, cancelacion).ConfigureAwait(false);
        var ruta = RutaEjecutable(h);
        var instalado = version is not null || ruta is not null;
        var proceso = ruta is null ? null : Path.GetFileNameWithoutExtension(ruta);
        return new EstadoPrograma(h, instalado, version?.Instalada, version?.Disponible,
            proceso is not null && procesos.EstaEnEjecucion(proceso));
    }

    public bool PuedeAbrirse(Herramienta h) => RutaEjecutable(h) is not null || ComoAbrir(h) is not null;

    public async Task<bool> AbrirAsync(Herramienta h)
    {
        if (RutaEjecutable(h) is { } ruta) return await procesos.IniciarAsync(ruta).ConfigureAwait(false);
        return ComoAbrir(h) is { } c && await procesos.IniciarAsync(c.Programa, c.Argumentos).ConfigureAwait(false);
    }

    public Task<ResultadoProceso> ActualizarAsync(Herramienta h, CancellationToken cancelacion = default) =>
        winget.ActualizarAsync(h.WingetId, cancelacion);

    public Task<ResultadoProceso> DesinstalarAsync(Herramienta h, CancellationToken cancelacion = default) =>
        winget.DesinstalarAsync(h.WingetId, cancelacion);
}
