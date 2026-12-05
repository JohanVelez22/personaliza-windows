using System.Diagnostics;
using System.Text;

namespace PersonalizaWindows.Core.Sistema;

public sealed record ResultadoProceso(int CodigoSalida, string Salida, string Errores)
{
    /// <summary>Código propio cuando el programa no se pudo iniciar (no existe).</summary>
    public const int NoEncontrado = -1;

    /// <summary>Código propio cuando se agotó el tiempo y se cerró el proceso.</summary>
    public const int TiempoAgotado = -2;

    /// <summary>Código propio cuando Windows pide permisos de administrador para abrirlo (ERROR_ELEVATION_REQUIRED).</summary>
    public const int RequiereAdmin = -3;

    /// <summary>Límite para lo que se ejecuta como administrador (p. ej. activar WSL descarga componentes).</summary>
    public static readonly TimeSpan LimiteAdmin = TimeSpan.FromMinutes(45);

    public bool Exito => CodigoSalida == 0;
}

/// <summary>Ejecuta programas externos (winget, instaladores). Se abstrae para poder probarlo.</summary>
public interface IEjecutorProcesos
{
    /// <param name="limite">Tiempo máximo; al agotarse se cierra el proceso y se devuelve <see cref="ResultadoProceso.TiempoAgotado"/>.</param>
    Task<ResultadoProceso> EjecutarAsync(string programa, string argumentos, TimeSpan? limite = null,
        CancellationToken cancelacion = default);

    /// <summary>Ejecuta con permisos de administrador (Windows muestra el aviso UAC). Devuelve el código de salida.</summary>
    Task<int> EjecutarComoAdminAsync(string programa, string argumentos, CancellationToken cancelacion = default);

    /// <summary>Abre un programa que se queda abierto (p. ej. Rainmeter) sin esperar a que termine.</summary>
    Task<bool> IniciarAsync(string programa, string argumentos = "");

    bool EstaEnEjecucion(string nombreProceso);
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
            // Se arranca fuera del hilo de la interfaz: Process.Start usa un bloqueo interno y, si otro hilo lo tiene,
            // el hilo de la interfaz espera bombeando mensajes y WinUI se cierra por reentrada (8000FFFF, visto en un volcado).
            await Task.Run(proceso.Start, CancellationToken.None).ConfigureAwait(false);
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 740)
        {
            return new ResultadoProceso(ResultadoProceso.RequiereAdmin, string.Empty, ex.Message);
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

    // Process.Start siempre fuera del hilo de la interfaz (ver EjecutarAsync).
    public Task<bool> IniciarAsync(string programa, string argumentos = "") => Task.Run(() =>
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(programa, argumentos) { UseShellExecute = false });
            return p is not null;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    });

    public bool EstaEnEjecucion(string nombreProceso)
    {
        var procesos = Process.GetProcessesByName(nombreProceso);
        foreach (var p in procesos) p.Dispose();
        return procesos.Length > 0;
    }

    public async Task<int> EjecutarComoAdminAsync(string programa, string argumentos, CancellationToken cancelacion = default)
    {
        var inicio = new ProcessStartInfo(programa, argumentos) { UseShellExecute = true, Verb = "runas" };
        try
        {
            using var proceso = await Task.Run(() => Process.Start(inicio), CancellationToken.None).ConfigureAwait(false);
            if (proceso is null) return ResultadoProceso.NoEncontrado;
            using var reloj = new CancellationTokenSource(ResultadoProceso.LimiteAdmin);
            using var combinado = CancellationTokenSource.CreateLinkedTokenSource(cancelacion, reloj.Token);
            try
            {
                await proceso.WaitForExitAsync(combinado.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancelacion.IsCancellationRequested)
            {
                // Un proceso elevado no se puede cerrar desde aquí: se deja de esperar y se informa.
                return ResultadoProceso.TiempoAgotado;
            }
            return proceso.ExitCode;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // El usuario dijo "No" en el aviso de permisos, o el programa no existe.
            return ResultadoProceso.NoEncontrado;
        }
    }
}
