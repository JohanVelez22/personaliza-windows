using PersonalizaWindows.Core.Asistente;
using PersonalizaWindows.Core.Equipo;
using PersonalizaWindows.Core.Plantillas;
using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Fondos;
using PersonalizaWindows.Core.Gestion;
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

    /// <summary>Fuentes (Nerd Fonts y Google Fonts) instaladas para el usuario, sin administrador.</summary>
    public static Core.Fuentes.InstaladorFuentes Fuentes { get; } = new(Http, Procesos, new Core.Fuentes.RegistroFuentesWindows());

    public static ConfiguradorTerminal Terminal { get; } = new(Instalador, Procesos, Archivos)
    {
        InstalarCompartido = h => InstalarAsync(h),
        InstaladorFuentes = Fuentes,
    };

    public static AjustesWindows Windows { get; } = new(new RegistroWindows(), Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PersonalizaWindows", "respaldo-windows.json"));

    public static ConfiguradorAvanzado Avanzado { get; } = new(Procesos, Archivos);

    public static ControlLively Lively { get; } = new(Procesos, Archivos);

    /// <summary>Mods de Windhawk con un clic (windhawk-cli).</summary>
    public static Core.Windhawk.ControlWindhawk Windhawk { get; } = new(Procesos, Http);

    public static DescargadorFondos Fondos { get; } = new(Http);

    public static GestorProgramas Gestor { get; } = new(new WingetCliente(Procesos), Procesos, Archivos);

    /// <summary>Carpeta de datos de la app (se mantiene el nombre antiguo para no perder ajustes al renombrarla).</summary>
    public static string CarpetaDatos { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PersonalizaWindows");

    public static AlmacenPlantillas Plantillas { get; } = new(Path.Combine(CarpetaDatos, "plantillas.json"));

    /// <summary>Cursores para el usuario (sin administrador) y su copia para deshacer.</summary>
    public static Core.Cursores.InstaladorCursores Cursores { get; } = new(Http, new Core.Cursores.RegistroCursoresWindows(), CarpetaDatos);
    public static Core.Cursores.TamanoCursor TamanoCursores { get; set; } = Core.Cursores.TamanoCursor.Normal;

    /// <summary>Cursores y estilos de Windhawk que trae una configuración importada; se aplican con "Aplicar todo".</summary>
    public static string? CursoresPendientes { get; set; }
    public static HashSet<string> WindhawkPendientes { get; } = [];

    /// <summary>Estilos de Windhawk activos (los anota la galería), para exportar la configuración.</summary>
    public static HashSet<string> EstilosWindhawkActivos { get; } = [];

    /// <summary>Paquete de cursores activo según el registro, o null.</summary>
    public static Core.Cursores.PaqueteCursores? CursoresActivos =>
        Core.Cursores.CatalogoCursores.Paquetes.FirstOrDefault(Cursores.EstaActivo);

    /// <summary>Crea un punto de restauración con lo que hay ahora (programas del catálogo instalados y mods activos).</summary>
    public static async Task<Core.Respaldo.PuntoRestauracion?> CrearPuntoAsync(string nombre)
    {
        try
        {
            // Se comprueba de verdad qué hay instalado y qué estilos están activos: los estados de las tarjetas pueden no
            // estar listos (o no haberse mirado nunca), y un programa que el usuario ya tenía no debe quedar como
            // "instalado por WolfCore" (al restaurar con "quitar programas" se desinstalaría).
            var programas = new List<string>();
            foreach (var h in CatalogoHerramientas.Todas)
            {
                var conocido = Estados.TryGetValue(h.Clave, out var e) && e.Fase is FaseInstalacion.YaInstalada or FaseInstalacion.Completada;
                if (conocido || await Instalador.EstaInstaladaAsync(h)) programas.Add(h.Clave);
            }
            var estilos = new HashSet<string>(EstilosWindhawkActivos);
            if (Windhawk.TieneCli)
                try { estilos.UnionWith(await Windhawk.EstilosActivosAsync()); }
                catch (Exception ex) { Registrar("Estilos activos: " + ex.Message); }
            return await Puntos.CrearAsync(nombre, programas, estilos);
        }
        catch (Exception ex)
        {
            Registrar("Punto de restauración: " + ex.Message);
            return null;
        }
    }

    private static Task? _original;

    /// <summary>
    /// Guarda el punto "Original" (cómo estaba el equipo antes de WolfCore) si aún no existe. Se llama antes de cualquier
    /// botón que cambie algo (Aplicar ahora en Windows, cursores, terminal, estilos, skins o fondo), no solo con
    /// "Aplicar todo": si no, el punto original se guardaba ya con esos cambios hechos y no servía para volver atrás.
    /// </summary>
    public static Task AsegurarOriginalAsync()
    {
        if (ModoCaptura) return Task.CompletedTask;
        try
        {
            if (Puntos.Original is not null) return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            Registrar("Punto original: " + ex.Message);
            return Task.CompletedTask;
        }
        return _original is { IsCompleted: false } enCurso ? enCurso : _original = CrearPuntoAsync("Original");
    }

    /// <summary>
    /// Vuelve a un punto: ajustes (registro y archivos), estilos de Windhawk que no había y programas
    /// del catálogo que no estaban instalados. Lo usan la pantalla "Mis programas" y el desinstalador.
    /// </summary>
    public static async Task<List<string>> RestaurarAsync(Core.Respaldo.PuntoRestauracion punto,
        bool ajustes, bool quitarEstilos, bool quitarProgramas)
    {
        var avisos = new List<string>();
        if (ajustes)
            avisos.AddRange((await Puntos.RestaurarAsync(punto)).Fallos);
        if (quitarEstilos && Windhawk.TieneCli)
        {
            var antes = punto.Manifiesto.ModsWindhawkActivos.ToHashSet();
            var activos = await Windhawk.EstilosActivosAsync();
            foreach (var clave in activos.Where(a => !antes.Contains(a)))
                if (Core.Windhawk.CatalogoWindhawk.Buscar(clave) is { } estilo)
                {
                    var q = await Windhawk.QuitarAsync(estilo, []);
                    if (q.Exito) EstilosWindhawkActivos.Remove(clave); else avisos.Add(q.Mensaje);
                }
        }
        if (quitarProgramas)
        {
            var antes = punto.Manifiesto.ProgramasPrevios.ToHashSet();
            foreach (var h in CatalogoHerramientas.Todas.Where(h => !antes.Contains(h.Clave)))
            {
                var estado = await Gestor.EstadoAsync(h);
                if (!estado.Instalado) continue;
                var d = await Gestor.DesinstalarAsync(h);
                if (!d.Exito) avisos.Add($"{h.Nombre}: {Vistas.Ui.TextoError(d)}");
            }
        }
        if (ajustes)
        {
            new RegistroWindows().NotificarCambioDeTema();
            new Core.Cursores.RegistroCursoresWindows().Recargar();
        }
        return avisos;
    }

    /// <summary>Puntos de restauración: lo que la app puede cambiar, guardado antes de aplicar.</summary>
    public static Core.Respaldo.PuntosRestauracion Puntos { get; } = new(Procesos, Path.Combine(CarpetaDatos, "respaldos"));

    public static AnalizadorEquipo Equipo { get; } = new(Procesos);

    public static CambioEdicion CambioEdicion { get; } = new(Procesos);

    /// <summary>Lectura del equipo compartida entre pantallas (se hace una sola vez, tarda unos segundos).</summary>
    private static Task<InfoEquipo?>? _infoEquipo;
    public static async Task<InfoEquipo?> InfoEquipoAsync()
    {
        _infoEquipo ??= Equipo.LeerAsync();
        try
        {
            var info = await _infoEquipo;
            if (info is null) _infoEquipo = null; // si falló la lectura, la próxima página lo intenta otra vez
            return info;
        }
        catch (Exception ex)
        {
            _infoEquipo = null;
            Registrar("Equipo: " + ex.Message);
            return null;
        }
    }

    /// <summary>Carpeta Assets junto al .exe (fondos propios y vistas previas).</summary>
    public static string CarpetaAssets { get; } = Path.Combine(AppContext.BaseDirectory, "Assets");

    /// <summary>Dónde se guardan los videos descargados: Videos\WolfCore Engine.</summary>
    public static string CarpetaVideos { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "WolfCore Engine");

    /// <summary>La app se abrió con --capturas (las vistas en vivo no salen en las imágenes).</summary>
    public static bool ModoCaptura { get; } = Environment.GetCommandLineArgs().Contains("--capturas");

    /// <summary>Opciones de diagnóstico para las capturas (p. ej. --sin-equipo, --sin-tema, --rapido).</summary>
    public static bool Opcion(string nombre) => Environment.GetCommandLineArgs().Contains(nombre);

    /// <summary>Fondo elegido en el paso Fondos o por una plantilla; el Resumen lo aplica.</summary>
    public static string? FondoElegido { get; set; }

    /// <summary>EditionID de Windows (Professional, Core…), para saber si hay Sandbox.</summary>
    public static string? Edicion { get; } = LeerEdicion();

    private static string? LeerEdicion()
    {
        using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        return k?.GetValue("EditionID") as string;
    }

    public static async void Abrir(string programa, string argumentos = "")
    {
        if (!await Procesos.IniciarAsync(programa, argumentos))
            Avisar($"No se pudo abrir {Path.GetFileName(programa)}. Puede que no esté instalado en este equipo.");
    }

    /// <summary>"Aplicar todo" en marcha (una sola vez aunque se vuelva a la página del Resumen).</summary>
    public static Task? AplicandoTodo { get; set; }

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

    /// <summary>Anota un error inesperado en %TEMP%\PersonalizaWindows-error.txt (el mismo archivo que usa App).</summary>
    public static void Registrar(string texto)
    {
        try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "PersonalizaWindows-error.txt"), $"{DateTime.Now:O} {texto}{Environment.NewLine}"); }
        catch (IOException) { }
    }

    /// <summary>Plantilla elegida en el paso 2 (del catálogo o propia, por su nombre).</summary>
    public static string? EstiloElegido { get; set; }

    /// <summary>Si la plantilla elegida es propia, su Id.</summary>
    public static string? PlantillaPropiaElegida { get; set; }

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
            await AsegurarOriginalAsync();
            return await Instalador.InstalarAsync(herramienta, progreso);
        }
        finally
        {
            EnCurso.Remove(herramienta.Clave);
        }
    }
}
