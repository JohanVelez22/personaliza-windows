using PersonalizaWindows.Core.Instalacion;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Tests;

internal sealed class ProcesosFalsos : IEjecutorProcesos
{
    public List<(string Programa, string Argumentos)> Llamadas { get; } = [];
    public List<TimeSpan?> Limites { get; } = [];
    public Func<string, string, ResultadoProceso> Responder { get; set; } = (_, _) => new(0, "", "");

    public List<string> Iniciados { get; } = [];
    public bool Corriendo { get; set; } = true;
    public Task<bool> IniciarAsync(string programa, string argumentos = "") { Iniciados.Add(programa); return Task.FromResult(true); }
    public bool EstaEnEjecucion(string nombreProceso) => Corriendo;

    public List<(string Programa, string Argumentos)> LlamadasAdmin { get; } = [];
    public int CodigoAdmin { get; set; }

    public Task<int> EjecutarComoAdminAsync(string programa, string argumentos, CancellationToken cancelacion = default)
    {
        LlamadasAdmin.Add((programa, argumentos));
        return Task.FromResult(CodigoAdmin);
    }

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
    public HashSet<string> Carpetas { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Contenidos { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Respaldos { get; } = [];

    public bool ExisteArchivo(string ruta) => Existentes.Contains(ruta) || Contenidos.ContainsKey(ruta);
    public bool ExisteCarpeta(string ruta) => Carpetas.Contains(ruta);
    public string ExpandirVariables(string ruta) => ruta;
    public string Temporal { get; set; } = "TEMP";
    public string CarpetaTemporal() => Temporal;
    public void CrearCarpeta(string ruta) => Carpetas.Add(ruta);
    public string? LeerTexto(string ruta) => Contenidos.GetValueOrDefault(ruta);

    public void EscribirConRespaldo(string ruta, string contenido)
    {
        if (Contenidos.ContainsKey(ruta)) Respaldos.Add(ruta);
        Contenidos[ruta] = contenido;
    }

    public List<(string Origen, string Destino)> Copias { get; } = [];

    public IReadOnlyList<string> ListarCarpetas(string ruta) =>
        Carpetas.Where(c => string.Equals(Path.GetDirectoryName(c), ruta, StringComparison.OrdinalIgnoreCase)).Order().ToList();

    public IReadOnlyList<string> ListarArchivos(string ruta, string patron)
    {
        var extension = patron.TrimStart('*');
        return Existentes.Concat(Contenidos.Keys)
            .Where(a => string.Equals(Path.GetDirectoryName(a), ruta, StringComparison.OrdinalIgnoreCase)
                        && a.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            .Distinct().Order().ToList();
    }

    public void CopiarCarpeta(string origen, string destino)
    {
        Copias.Add((origen, destino));
        Carpetas.Add(destino);
    }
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

internal sealed class RegistroFalso : PersonalizaWindows.Core.Windows.IRegistro
{
    public Dictionary<(string, string), int> Valores { get; } = new();
    public int Notificaciones { get; private set; }

    public int? LeerDword(string clave, string nombre) => Valores.TryGetValue((clave, nombre), out var v) ? v : null;
    public void EscribirDword(string clave, string nombre, int valor) => Valores[(clave, nombre)] = valor;
    public void Borrar(string clave, string nombre) => Valores.Remove((clave, nombre));
    public void NotificarCambioDeTema() => Notificaciones++;
}
