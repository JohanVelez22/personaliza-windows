using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Instalacion;

/// <summary>Habla con winget, el gestor de paquetes que trae Windows 10/11.</summary>
public sealed class WingetCliente(IEjecutorProcesos procesos)
{
    public const string Programa = "winget";

    // Código de winget "no hay actualización / ya instalado" (APPINSTALLER_CLI_ERROR_UPDATE_NOT_APPLICABLE).
    internal const int CodigoYaInstalado = unchecked((int)0x8A15002B);

    public static string ArgumentosInstalar(string id) =>
        $"install -e --id {id} --silent --accept-package-agreements --accept-source-agreements --disable-interactivity";

    public static string ArgumentosListar(string id) =>
        $"list -e --id {id} --accept-source-agreements --disable-interactivity";

    public async Task<bool> EstaDisponibleAsync(CancellationToken cancelacion = default)
    {
        var r = await procesos.EjecutarAsync(Programa, "--version", cancelacion).ConfigureAwait(false);
        return r.Exito;
    }

    public async Task<bool> EstaInstaladoAsync(string id, CancellationToken cancelacion = default)
    {
        var r = await procesos.EjecutarAsync(Programa, ArgumentosListar(id), cancelacion).ConfigureAwait(false);
        return r.Exito && r.Salida.Contains(id, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<ResultadoProceso> InstalarAsync(string id, CancellationToken cancelacion = default)
    {
        var r = await procesos.EjecutarAsync(Programa, ArgumentosInstalar(id), cancelacion).ConfigureAwait(false);
        return r.CodigoSalida == CodigoYaInstalado ? r with { CodigoSalida = 0 } : r;
    }
}
