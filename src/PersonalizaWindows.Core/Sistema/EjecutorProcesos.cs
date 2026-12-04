using System.Diagnostics;
using System.Text;

namespace PersonalizaWindows.Core.Sistema;

public sealed record ResultadoProceso(int CodigoSalida, string Salida, string Errores)
{
    /// <summary>Código propio cuando el programa no se pudo iniciar (no existe).</summary>
    public const int NoEncontrado = -1;

    /// <summary>Código propio cuando se agotó el tiempo y se cerró el proceso.</summary>
    public const int TiempoAgotado = -2;

    public bool Exito => CodigoSalida == 0;
}

/// <summary>Ejecuta programas externos (winget, instaladores). Se abstrae para poder probarlo.</summary>
public interface IEjecutorProcesos
{
    /// <param name="limite">Tiempo máximo; al agotarse se cierra el proceso y se devuelve <see cref="ResultadoProceso.TiempoAgotado"/>.</param>
    Task<ResultadoProceso> EjecutarAsync(string programa, string argumentos, TimeSpan? limite = null,
        CancellationToken cancelacion = default);
}

public sealed class EjecutorProcesos : IEjecutorProcesos
{
    public async Task<ResultadoProceso> EjecutarAsync(string programa, string argumentos, TimeSpan? limite = null,
        CancellationToken cancelacion = default)
    {
        var inicio = new ProcessStartInfo(programa, argumentos)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        using var proceso = new Process { StartInfo = inicio };
        try
        {
            proceso.Start();
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            return new ResultadoProceso(ResultadoProceso.NoEncontrado, string.Empty, ex.Message);
        }

        using var reloj = limite is { } l ? new CancellationTokenSource(l) : new CancellationTokenSource();
        using var combinado = CancellationTokenSource.CreateLinkedTokenSource(cancelacion, reloj.Token);

        // Se leen ambas salidas a la vez para que el proceso no se bloquee con el búfer lleno.
        var salida = proceso.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var errores = proceso.StandardError.ReadToEndAsync(CancellationToken.None);
        try
        {
            await proceso.WaitForExitAsync(combinado.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Nunca dejar procesos huérfanos: se cierra el proceso y sus hijos.
            try { proceso.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            cancelacion.ThrowIfCancellationRequested();
            return new ResultadoProceso(ResultadoProceso.TiempoAgotado, string.Empty,
                $"{Path.GetFileName(programa)} no respondió en {limite?.TotalMinutes:0.#} min y se cerró.");
        }

        return new ResultadoProceso(proceso.ExitCode, await salida.ConfigureAwait(false), await errores.ConfigureAwait(false));
    }
}
