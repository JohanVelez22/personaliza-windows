using PersonalizaWindows.Core.Instalacion;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Tests;

internal sealed class ProcesosFalsos : IEjecutorProcesos
{
    public List<(string Programa, string Argumentos)> Llamadas { get; } = [];
    public List<TimeSpan?> Limites { get; } = [];
    public Func<string, string, ResultadoProceso> Responder { get; set; } = (_, _) => new(0, "", "");

    public Task<ResultadoProceso> EjecutarAsync(string programa, string argumentos, TimeSpan? limite = null,
        CancellationToken cancelacion = default)
    {
        Llamadas.Add((programa, argumentos));
        Limites.Add(limite);
        return Task.FromResult(Responder(programa, argumentos));
    }
}

internal sealed class ArchivosFalsos : ISistemaArchivos
{
    public HashSet<string> Existentes { get; } = new(StringComparer.OrdinalIgnoreCase);
    public bool ExisteArchivo(string ruta) => Existentes.Contains(ruta);
    public string ExpandirVariables(string ruta) => ruta;
    public string CarpetaTemporal() => "TEMP";
}

internal sealed class DescargadorFalso : IDescargadorInstaladores
{
    public List<InstaladorOficial> Pedidos { get; } = [];

    public Task<string> DescargarAsync(InstaladorOficial instalador, string carpetaDestino,
        IProgress<double>? progreso = null, CancellationToken cancelacion = default)
    {
        Pedidos.Add(instalador);
        progreso?.Report(100);
        return Task.FromResult(Path.Combine(carpetaDestino, "setup.exe"));
    }
}
