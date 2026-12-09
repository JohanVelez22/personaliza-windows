using Microsoft.UI.Xaml;

namespace PersonalizaWindows;

public partial class App : Application
{
    private Window? _ventana;

    public App()
    {
        // En modo capturas se fuerza el tema pedido; solo se puede elegir antes de cargar recursos.
        var argumentos = Environment.GetCommandLineArgs();
        if (argumentos.Contains("--capturas"))
            RequestedTheme = argumentos.Contains("oscuro") ? ApplicationTheme.Dark : ApplicationTheme.Light;
        else if (ModoGuardado() is { } modo)
            RequestedTheme = modo; // así diálogos, menús y el vidrio de la ventana nacen ya con el modo del tema elegido

        // WebView2 (vistas previas y navegador integrado) guarda sus datos aquí y no junto al .exe,
        // que puede estar en una carpeta sin permiso de escritura.
        Environment.SetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER", Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PersonalizaWindows", "WebView2"));

        InitializeComponent();
        var registro = Path.Combine(Path.GetTempPath(), "PersonalizaWindows-error.txt");
        // Un error inesperado en un botón no debe cerrar la app: se anota, se avisa abajo y se sigue.
        UnhandledException += (_, e) =>
        {
            e.Handled = true;
            Servicios.Registrar(e.Exception.ToString());
            Servicios.Avisar($"⚠ Algo falló: {e.Exception.Message} (detalles en %TEMP%\\PersonalizaWindows-error.txt)");
        };
        DebugSettings.IsXamlResourceReferenceTracingEnabled = true;
        DebugSettings.XamlResourceReferenceFailed += (_, e) => File.AppendAllText(registro, "Recurso: " + e.Message + Environment.NewLine);
        DebugSettings.BindingFailed += (_, e) => File.AppendAllText(registro, "Binding: " + e.Message + Environment.NewLine);
    }

    /// <summary>
    /// Modo claro u oscuro que pide el tema guardado (o el modo elegido en Apariencia). Null: el de Windows.
    /// Solo se puede fijar antes de cargar los recursos; si luego se cambia de tema, la ventana lo sigue igual.
    /// </summary>
    private static ApplicationTheme? ModoGuardado()
    {
        var p = Preferencias.Cargar();
        if (Core.Apariencia.CatalogoTemas.Buscar(p.TemaVisual) is { } tema)
            return tema.Oscuro ? ApplicationTheme.Dark : ApplicationTheme.Light;
        return p.Tema switch
        {
            TemaApp.Claro => ApplicationTheme.Light,
            TemaApp.Oscuro => ApplicationTheme.Dark,
            _ => null,
        };
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        if (Environment.GetCommandLineArgs().Contains("--desinstalar"))
        {
            // Sin ventana: lo llama el desinstalador y espera a que termine.
            var parametros = Environment.GetCommandLineArgs();
            _ = Task.Run(async () => Environment.Exit(await Desinstalacion.EjecutarAsync(parametros)));
            return;
        }

        var ventana = new MainWindow();
        _ventana = ventana;
        ventana.Activate();

        // Modo para documentación: PersonalizaWindows.exe --capturas <carpeta> [--tema oscuro]
        var argumentos = Environment.GetCommandLineArgs();
        var i = Array.IndexOf(argumentos, "--capturas");
        if (i >= 0 && i + 1 < argumentos.Length)
        {
            var oscuro = argumentos.Contains("oscuro");
            _ = ventana.CapturarPasosAsync(argumentos[i + 1], oscuro);
        }
    }
}
