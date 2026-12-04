using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Terminal;

namespace PersonalizaWindows.Vistas;

/// <summary>Paso 7: Windows Sandbox para probar sin máquinas virtuales, WSL con Ubuntu y herramientas vistosas de Linux.</summary>
public sealed partial class AvanzadoPagina : Page
{
    private readonly OpcionesAvanzadas _o = Servicios.OpcionesAvanzadas;
    private readonly TextBlock _estadoSandbox = Ui.Parrafo("Comprobando…");
    private readonly TextBlock _estadoWsl = Ui.Parrafo("Comprobando…");
    private readonly StackPanel _resultados = new() { Spacing = 4 };
    private readonly Button _abrirSandbox = new() { Content = "Abrir Windows Sandbox", Visibility = Visibility.Collapsed };
    private readonly Button _instalarLinux = new() { Content = "Instalar herramientas en Ubuntu", IsEnabled = false };

    public AvanzadoPagina()
    {
        InitializeComponent();
        Cuerpo.Children.Add(Ui.Titulo("Sandbox y Linux"));
        Cuerpo.Children.Add(Ui.Parrafo("Herramientas para probar programas sin riesgo y para usar Linux dentro de Windows. " +
            "Ambas necesitan un permiso de administrador y reiniciar una vez."));

        Cuerpo.Children.Add(Ui.Tarjeta(CrearSandbox()));
        Cuerpo.Children.Add(Ui.Tarjeta(CrearWsl()));
        Cuerpo.Children.Add(Ui.Tarjeta(CrearHerramientas()));
        Cuerpo.Children.Add(_resultados);

        Loaded += async (_, _) => await RevisarAsync();
    }

    private StackPanel CrearSandbox()
    {
        var p = new StackPanel { Spacing = 8 };
        p.Children.Add(Ui.Interruptor("Windows Sandbox: un Windows desechable para probar programas", _o.Sandbox, v => _o.Sandbox = v));
        p.Children.Add(Ui.Parrafo("Se abre como una ventana con un Windows limpio. Lo que instales ahí no toca tu PC y se borra al cerrarla. " +
            "No hace falta crear máquinas virtuales. Requiere Windows Pro, Enterprise o Education y la virtualización activada en la BIOS."));
        p.Children.Add(_estadoSandbox);

        var activar = new Button { Content = "Activar con PowerShell", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
        activar.Click += async (_, _) => { activar.IsEnabled = false; await ActivarAsync(sandbox: true, wsl: false); activar.IsEnabled = true; };
        var caracteristicas = new Button { Content = "Abrir Características de Windows" };
        caracteristicas.Click += (_, _) => Servicios.Abrir("optionalfeatures.exe");
        _abrirSandbox.Click += (_, _) => Servicios.Abrir(Environment.ExpandEnvironmentVariables(ConfiguradorAvanzado.EjecutableSandboxPublico));

        var botones = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        botones.Children.Add(activar);
        botones.Children.Add(caracteristicas);
        botones.Children.Add(_abrirSandbox);
        p.Children.Add(botones);
        p.Children.Add(Ui.Parrafo("Si prefieres hacerlo a mano: en Características de Windows marca \"Espacio aislado de Windows\" " +
            "(en inglés \"Windows Sandbox\"), pulsa Aceptar y reinicia."));
        return p;
    }

    private StackPanel CrearWsl()
    {
        var p = new StackPanel { Spacing = 8 };
        p.Children.Add(Ui.Interruptor("WSL con Ubuntu: Linux de verdad dentro de Windows", _o.Wsl, v => _o.Wsl = v));
        p.Children.Add(Ui.Parrafo("Instala el Subsistema de Windows para Linux con Ubuntu usando \"wsl --install\". " +
            "Después de reiniciar, abre Ubuntu una vez desde Inicio para crear tu usuario y contraseña."));
        p.Children.Add(_estadoWsl);
        var instalar = new Button { Content = "Instalar WSL y Ubuntu", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
        instalar.Click += async (_, _) => { instalar.IsEnabled = false; await ActivarAsync(sandbox: false, wsl: true); instalar.IsEnabled = true; };
        var abrir = new Button { Content = "Abrir Ubuntu" };
        abrir.Click += (_, _) => Servicios.Abrir("wsl.exe", $"-d {ConfiguradorAvanzado.Distro}");
        var botones = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        botones.Children.Add(instalar);
        botones.Children.Add(abrir);
        p.Children.Add(botones);
        return p;
    }

    private StackPanel CrearHerramientas()
    {
        var p = new StackPanel { Spacing = 6 };
        p.Children.Add(Ui.Subtitulo("Herramientas de terminal para Ubuntu"));
        p.Children.Add(Ui.Parrafo("Las más populares para presumir la terminal. Se instalan dentro de Ubuntu y quedan con atajos: " +
            "matrix, reloj, lava, bonsai, acuario y tuberias."));

        var rejilla = new VariableSizedWrapGrid { Orientation = Orientation.Horizontal, ItemWidth = 300 };
        foreach (var h in CatalogoLinux.Todas)
        {
            var casilla = Ui.Casilla($"{h.Nombre}: {h.Descripcion}", _o.HerramientasLinux.Contains(h.Id), v =>
            {
                if (v) _o.HerramientasLinux.Add(h.Id); else _o.HerramientasLinux.Remove(h.Id);
            });
            ToolTipService.SetToolTip(casilla, $"Para verlo escribe: {h.Comando}");
            casilla.Margin = new Thickness(0, 0, 12, 4);
            rejilla.Children.Add(casilla);
        }
        p.Children.Add(rejilla);
        p.Children.Add(Ui.Casilla("Mostrar el logo (fastfetch) al abrir Ubuntu", _o.LogoAlAbrirLinux, v => _o.LogoAlAbrirLinux = v));

        _instalarLinux.Style = (Style)Application.Current.Resources["AccentButtonStyle"];
        _instalarLinux.Click += async (_, _) =>
        {
            _instalarLinux.IsEnabled = false;
            await InstalarHerramientasAsync(_resultados);
            _instalarLinux.IsEnabled = true;
        };
        p.Children.Add(_instalarLinux);
        return p;
    }

    private async Task RevisarAsync()
    {
        var e = await Servicios.Avanzado.RevisarAsync(Servicios.Edicion);
        _estadoSandbox.Text = !e.EdicionPermiteSandbox
            ? $"⚠ Tu Windows es {Servicios.Edicion ?? "desconocido"}: Sandbox solo existe en Pro, Enterprise y Education."
            : e.SandboxActivo ? "✓ Windows Sandbox ya está activado." : "Sin activar.";
        _abrirSandbox.Visibility = e.SandboxActivo ? Visibility.Visible : Visibility.Collapsed;
        _estadoWsl.Text = e.UbuntuInstalado ? "✓ WSL y Ubuntu ya están instalados."
            : e.WslInstalado ? "WSL está instalado, pero falta Ubuntu." : "Sin instalar.";
        _instalarLinux.IsEnabled = e.UbuntuInstalado;
        if (!e.UbuntuInstalado)
            ToolTipService.SetToolTip(_instalarLinux, "Primero instala WSL y Ubuntu, reinicia y abre Ubuntu una vez.");
    }

    private async Task ActivarAsync(bool sandbox, bool wsl)
    {
        _resultados.Children.Clear();
        _resultados.Children.Add(Ui.Parrafo("Windows te pedirá permiso de administrador…"));
        var tareas = await Servicios.Avanzado.ActivarAsync(sandbox, wsl);
        _resultados.Children.Clear();
        foreach (var t in tareas) _resultados.Children.Add(Ui.Parrafo($"{(t.Exito ? "✓" : "⚠")} {t.Nombre}: {t.Detalle}"));
        await RevisarAsync();
    }

    internal static async Task InstalarHerramientasAsync(StackPanel lista)
    {
        lista.Children.Clear();
        var anillo = new ProgressRing { IsActive = true, Width = 24, Height = 24, HorizontalAlignment = HorizontalAlignment.Left };
        lista.Children.Add(Ui.Parrafo("Instalando dentro de Ubuntu (puede tardar unos minutos)…"));
        lista.Children.Add(anillo);
        var progreso = new Progress<TareaTerminal>(t =>
            lista.Children.Insert(lista.Children.Count - 1, Ui.Parrafo($"{(t.Exito ? "✓" : "⚠")} {t.Nombre}: {t.Detalle}")));
        try
        {
            await Servicios.Avanzado.InstalarHerramientasAsync(Servicios.OpcionesAvanzadas, progreso);
            Servicios.Avisar("Herramientas de Linux listas. Abre Ubuntu y escribe: matrix, reloj, lava o bonsai.");
        }
        catch (Exception ex)
        {
            lista.Children.Add(Ui.Parrafo($"⚠ {ex.Message}"));
        }
        finally
        {
            lista.Children.Remove(anillo);
        }
    }
}
