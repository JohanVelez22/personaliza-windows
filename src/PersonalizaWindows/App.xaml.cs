using Microsoft.UI.Xaml;

namespace PersonalizaWindows;

public partial class App : Application
{
    private Window? _ventana;

    public App()
    {
        InitializeComponent();
        UnhandledException += (_, e) =>
        {
            var registro = Path.Combine(Path.GetTempPath(), "PersonalizaWindows-error.txt");
            File.AppendAllText(registro, e.Exception + Environment.NewLine);
        };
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
