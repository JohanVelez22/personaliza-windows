using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Instalacion;

/// <summary>Habla con winget, el gestor de paquetes que trae Windows 10/11.</summary>
public sealed class WingetCliente(IEjecutorProcesos procesos)
{
    public const string Programa = "winget";

    // Código de winget "no hay actualización / ya instalado" (APPINSTALLER_CLI_ERROR_UPDATE_NOT_APPLICABLE).
    internal const int CodigoYaInstalado = unchecked((int)0x8A15002B);
    // Código de winget "paquete ya instalado" (APPINSTALLER_CLI_ERROR_PACKAGE_ALREADY_INSTALLED).
    internal const int CodigoPaqueteYaInstalado = unchecked((int)0x8A150061);

    internal static readonly TimeSpan LimiteConsulta = TimeSpan.FromMinutes(2);
    internal static readonly TimeSpan LimiteInstalacion = TimeSpan.FromMinutes(20);

    public static string ArgumentosInstalar(string id) =>
        $"install -e --id {ValidarId(id)} --silent --accept-package-agreements --accept-source-agreements --disable-interactivity";

    public static string ArgumentosListar(string id) =>
        $"list -e --id {ValidarId(id)} --accept-source-agreements --disable-interactivity";

    /// <summary>Un ID de winget solo lleva letras, números, puntos, guiones y '_'. Evita inyectar argumentos.</summary>
    internal static string ValidarId(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || !id.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_'))
            throw new ArgumentException($"ID de winget no válido: '{id}'.", nameof(id));
        return id;
    }

    public async Task<bool> EstaDisponibleAsync(CancellationToken cancelacion = default)
    {
        var r = await procesos.EjecutarAsync(Programa, "--version", LimiteConsulta, cancelacion).ConfigureAwait(false);
        return r.Exito;
    }

    public async Task<bool> EstaInstaladoAsync(string id, CancellationToken cancelacion = default)
    {
        var r = await procesos.EjecutarAsync(Programa, ArgumentosListar(id), LimiteConsulta, cancelacion).ConfigureAwait(false);
        return r.Exito && r.Salida.Contains(id, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<ResultadoProceso> InstalarAsync(string id, CancellationToken cancelacion = default)
    {
        var r = await procesos.EjecutarAsync(Programa, ArgumentosInstalar(id), LimiteInstalacion, cancelacion).ConfigureAwait(false);
        return r.CodigoSalida is CodigoYaInstalado or CodigoPaqueteYaInstalado ? r with { CodigoSalida = 0 } : r;
    }
}
