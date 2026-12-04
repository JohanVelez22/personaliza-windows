using PersonalizaWindows.Core.Asistente;
using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Instalacion;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Rainmeter;
using PersonalizaWindows.Core.Sistema;
using PersonalizaWindows.Core.Terminal;
using PersonalizaWindows.Core.Windows;

namespace PersonalizaWindows;

/// <summary>Objetos compartidos por todas las pantallas. Un prototipo no necesita inyección de dependencias.</summary>
internal static class Servicios
{
    private static readonly HttpClient Http = new();
    private static readonly EjecutorProcesos Procesos = new();
    private static readonly SistemaArchivos Archivos = new();
    private static readonly BuscadorInstaladorGitHub Descargador = new(Http);

    public static AsistenteGuiado Asistente { get; } = new();

    public static InstaladorHerramientas Instalador { get; } = new(new WingetCliente(Procesos), Descargador, Procesos, Archivos);

    public static InstaladorSkins Skins { get; } = new(Descargador, Procesos, Archivos);

    public static ConfiguradorTerminal Terminal { get; } = new(Instalador, Procesos, Archivos);

    public static AjustesWindows Windows { get; } = new(new RegistroWindows(), Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PersonalizaWindows", "respaldo-windows.json"));

    public static ConfiguradorAvanzado Avanzado { get; } = new(Procesos, Archivos);

    /// <summary>EditionID de Windows (Professional, Core…), para saber si hay Sandbox.</summary>
    public static string? Edicion { get; } = LeerEdicion();

    private static string? LeerEdicion()
    {
        using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        return k?.GetValue("EditionID") as string;
    }

    public static void Abrir(string programa, string argumentos = "") => Procesos.Iniciar(programa, argumentos);

    /// <summary>Lo elegido en cada paso; el Resumen lo aplica todo junto.</summary>
    public static OpcionesAvanzadas OpcionesAvanzadas { get; } = new();
    public static OpcionesTerminal OpcionesTerminal { get; } = new();
    public static OpcionesWindows OpcionesWindows { get; } = new();
    public static HashSet<string> SkinsElegidas { get; } = [];

    /// <summary>Ventana principal, necesaria para abrir el selector de archivos.</summary>
    public static MainWindow? Ventana { get; set; }

    /// <summary>Último estado conocido de cada herramienta, para que se vea igual en todas las pantallas.</summary>
    public static Dictionary<string, EstadoInstalacion> Estados { get; } = new();

    public static event EventHandler<EstadoInstalacion>? EstadoCambio;

    /// <summary>Mensaje corto para la barra inferior (p. ej. "Skin instalada").</summary>
    public static event EventHandler<string>? Aviso;

    public static void Avisar(string texto) => Aviso?.Invoke(null, texto);

    /// <summary>Estilo elegido en el paso 2 (aún no preselecciona nada: llega en v1).</summary>
    public static string? EstiloElegido { get; set; }

    public static void Anotar(EstadoInstalacion estado)
    {
        Estados[estado.Clave] = estado;
        EstadoCambio?.Invoke(null, estado);
    }

    private static readonly Dictionary<string, Task<EstadoInstalacion>> EnCurso = new();

    /// <summary>
    /// Instala una herramienta y reparte el progreso a todas las pantallas.
    /// Si ya se está instalando (p. ej. desde otra tarjeta), devuelve esa misma tarea en vez de lanzar otra.
    /// Se llama siempre desde el hilo de la interfaz, así que el diccionario no necesita bloqueo.
    /// </summary>
    public static Task<EstadoInstalacion> InstalarAsync(Herramienta herramienta)
    {
        if (EnCurso.TryGetValue(herramienta.Clave, out var tarea)) return tarea;

        // Progress<T> se crea aquí, en el hilo de la interfaz, así los avisos llegan a ese hilo.
        var progreso = new Progress<EstadoInstalacion>(Anotar);
        tarea = InstalarYLimpiarAsync(herramienta, progreso);
        EnCurso[herramienta.Clave] = tarea;
        return tarea;
    }

    private static async Task<EstadoInstalacion> InstalarYLimpiarAsync(Herramienta herramienta, IProgress<EstadoInstalacion> progreso)
    {
        try
        {
            return await Instalador.InstalarAsync(herramienta, progreso);
        }
        finally
        {
            EnCurso.Remove(herramienta.Clave);
        }
    }
}
