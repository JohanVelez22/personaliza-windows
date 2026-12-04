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

        InitializeComponent();
        var registro = Path.Combine(Path.GetTempPath(), "PersonalizaWindows-error.txt");
        UnhandledException += (_, e) => File.AppendAllText(registro, e.Exception + Environment.NewLine);
        DebugSettings.IsXamlResourceReferenceTracingEnabled = true;
        DebugSettings.XamlResourceReferenceFailed += (_, e) => File.AppendAllText(registro, "Recurso: " + e.Message + Environment.NewLine);
        DebugSettings.BindingFailed += (_, e) => File.AppendAllText(registro, "Binding: " + e.Message + Environment.NewLine);
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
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
