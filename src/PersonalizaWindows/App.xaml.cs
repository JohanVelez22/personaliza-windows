using Microsoft.UI.Xaml;

namespace PersonalizaWindows;

public partial class App : Application
{
    private Window? _ventana;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _ventana = new MainWindow();
        _ventana.Activate();
    }
}
