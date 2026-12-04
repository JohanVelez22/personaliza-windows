using PersonalizaWindows.Core.Asistente;
using PersonalizaWindows.Core.Instalacion;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows;

/// <summary>Objetos compartidos por todas las pantallas. Un prototipo no necesita inyección de dependencias.</summary>
internal static class Servicios
{
    private static readonly HttpClient Http = new();
    private static readonly EjecutorProcesos Procesos = new();

    public static AsistenteGuiado Asistente { get; } = new();

    public static InstaladorHerramientas Instalador { get; } = new(
        new WingetCliente(Procesos),
        new BuscadorInstaladorGitHub(Http),
        Procesos,
        new SistemaArchivos());

    /// <summary>Último estado conocido de cada herramienta, para que se vea igual en todas las pantallas.</summary>
    public static Dictionary<string, EstadoInstalacion> Estados { get; } = new();

    public static event EventHandler<EstadoInstalacion>? EstadoCambio;

    /// <summary>Estilo elegido en el paso 2 (aún no preselecciona nada: llega en v1).</summary>
    public static string? EstiloElegido { get; set; }

    public static void Anotar(EstadoInstalacion estado)
    {
        Estados[estado.Clave] = estado;
        EstadoCambio?.Invoke(null, estado);
    }

    /// <summary>Instala una herramienta y reparte el progreso a todas las pantallas.</summary>
    public static Task<EstadoInstalacion> InstalarAsync(Herramienta herramienta)
    {
        // Progress<T> se crea aquí, en el hilo de la interfaz, así los avisos llegan a ese hilo.
        var progreso = new Progress<EstadoInstalacion>(Anotar);
        return Instalador.InstalarAsync(herramienta, progreso);
    }
}
