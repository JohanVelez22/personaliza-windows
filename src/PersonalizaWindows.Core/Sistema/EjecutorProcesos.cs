using System.Diagnostics;
using System.Text;

namespace PersonalizaWindows.Core.Sistema;

public sealed record ResultadoProceso(int CodigoSalida, string Salida, string Errores)
{
    public bool Exito => CodigoSalida == 0;
}

/// <summary>Ejecuta programas externos (winget, instaladores). Se abstrae para poder probarlo.</summary>
public interface IEjecutorProcesos
{
    Task<ResultadoProceso> EjecutarAsync(string programa, string argumentos, CancellationToken cancelacion = default);
}

public sealed class EjecutorProcesos : IEjecutorProcesos
{
    public async Task<ResultadoProceso> EjecutarAsync(string programa, string argumentos, CancellationToken cancelacion = default)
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
            // El programa no existe (p. ej. winget no está instalado).
            return new ResultadoProceso(-1, string.Empty, ex.Message);
        }

        var salida = proceso.StandardOutput.ReadToEndAsync(cancelacion);
        var errores = proceso.StandardError.ReadToEndAsync(cancelacion);
        await proceso.WaitForExitAsync(cancelacion).ConfigureAwait(false);
        return new ResultadoProceso(proceso.ExitCode, await salida.ConfigureAwait(false), await errores.ConfigureAwait(false));
    }
}
