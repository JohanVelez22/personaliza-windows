using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Terminal;

namespace PersonalizaWindows.Vistas;

/// <summary>Paso 7: Windows Sandbox para probar sin máquinas virtuales, WSL con Ubuntu y herramientas vistosas de Linux.</summary>
public sealed partial class AvanzadoPagina : Page
{
    private readonly OpcionesAvanzadas _o = Servicios.OpcionesAvanzadas;
    private readonly InfoBar _estadoSandbox = Ui.Aviso("Comprobando…");
    private readonly InfoBar _estadoWsl = Ui.Aviso("Comprobando…");
    private ToggleSwitch? _interruptorSandbox;
    private readonly StackPanel _resultados = new() { Spacing = 4 };
    private readonly Button _abrirSandbox = new() { Content = "Abrir Windows Sandbox", Visibility = Visibility.Collapsed };
    private readonly Button _instalarLinux = new() { Content = "Instalar herramientas", IsEnabled = false };
    private readonly Button _activarSandbox = new() { Content = "Activar Windows Sandbox", IsEnabled = false };

    public AvanzadoPagina()
    {
        InitializeComponent();
        Cuerpo.Children.Add(Ui.Titulo("Sandbox y Linux"));
        Cuerpo.Children.Add(Ui.Parrafo("Herramientas para probar programas sin riesgo y para usar Linux (Ubuntu, Debian, Kali, Fedora, Arch…) dentro de Windows. " +
            "Ambas necesitan un permiso de administrador y reiniciar una vez."));

        Cuerpo.Children.Add(Ui.Tarjeta(CrearSandbox()));
        var edicion = new TarjetaEdicion();
        if (edicion.Visibility == Visibility.Visible) Cuerpo.Children.Add(Ui.Tarjeta(edicion));
        Cuerpo.Children.Add(Ui.Tarjeta(CrearWsl()));
        Cuerpo.Children.Add(Ui.Tarjeta(CrearHerramientas()));
        Cuerpo.Children.Add(_resultados);

        Loaded += async (_, _) => await RevisarAsync();
    }

    private StackPanel CrearSandbox()
    {
        var p = new StackPanel { Spacing = 8 };
        p.Children.Add(Ui.Interruptor("Windows Sandbox: entorno de pruebas aislado para programas y juegos", _o.Sandbox, v => _o.Sandbox = v, out var interruptorSandbox));
        _interruptorSandbox = interruptorSandbox;
        p.Children.Add(Ui.Parrafo("Se abre en una ventana con un Windows limpio y aislado de tu equipo: ideal para probar programas, instaladores o juegos sin riesgo. Al cerrarla, todo vuelve a quedar como nuevo (los juegos muy exigentes pueden ir lentos, porque la gráfica es virtual). " +
            "No hace falta crear máquinas virtuales. Requiere Windows Pro, Enterprise o Education y la virtualización activada en la BIOS."));
        p.Children.Add(_estadoSandbox);

        var activar = _activarSandbox;
        ToolTipService.SetToolTip(activar, "Lo activa con PowerShell como administrador; después hay que reiniciar.");
        activar.Click += async (_, _) => { activar.IsEnabled = false; await ActivarAsync(sandbox: true, wsl: false); };
        var caracteristicas = new Button { Content = "Abrir Características de Windows" };
        caracteristicas.Click += (_, _) => Servicios.Abrir("optionalfeatures.exe");
        _abrirSandbox.Click += (_, _) => Servicios.Abrir(Environment.ExpandEnvironmentVariables(ConfiguradorAvanzado.EjecutableSandboxPublico));

        var botones = new PanelFlujo();
        botones.Children.Add(activar);
        botones.Children.Add(caracteristicas);
        botones.Children.Add(_abrirSandbox);
        p.Children.Add(botones);
        p.Children.Add(Ui.Parrafo("Si prefieres hacerlo a mano: en Características de Windows marca \"Espacio aislado de Windows\" " +
            "(en inglés \"Windows Sandbox\"), pulsa Aceptar y reinicia."));
        return p;
    }

    private readonly ComboBox _distros = new() { Header = "Distribución", MinWidth = 320 };
    private readonly TextBlock _notaDistro = Ui.Parrafo(string.Empty);
    private readonly Button _instalarWsl = new() { Content = "Instalar WSL y Ubuntu" };
    private readonly Button _abrirDistro = new() { Content = "Abrir Ubuntu" };
    private List<DistroLinux> _lista = [.. CatalogoDistros.Respaldo];
    private EstadoAvanzado? _estado;

    private StackPanel CrearWsl()
    {
        var p = new StackPanel { Spacing = 8 };
        p.Children.Add(Ui.Interruptor("WSL: Linux de verdad dentro de Windows", _o.Wsl, v => _o.Wsl = v));
        p.Children.Add(Ui.Parrafo("Elige la distribución. La lista es la oficial de Microsoft (wsl --list --online). " +
            "Después de reiniciar, ábrela una vez desde Inicio para crear tu usuario y contraseña."));
        LlenarDistros();
        _distros.SelectionChanged += (_, _) =>
        {
            if (_distros.SelectedIndex < 0) return;
            _o.Distro = _lista[_distros.SelectedIndex].Id;
            ActualizarDistro();
        };
        p.Children.Add(_distros);
        p.Children.Add(_notaDistro);
        p.Children.Add(_estadoWsl);
        _instalarWsl.Click += async (_, _) => { _instalarWsl.IsEnabled = false; await ActivarAsync(sandbox: false, wsl: true); _instalarWsl.IsEnabled = true; };
        _abrirDistro.Click += (_, _) =>
        {
            try { Servicios.Abrir("wsl.exe", $"-d {CatalogoDistros.Validar(_o.Distro)}"); }
            catch (ArgumentException ex) { Servicios.Avisar("⚠ " + ex.Message); }
        };
        var botones = new PanelFlujo();
        botones.Children.Add(_instalarWsl);
        botones.Children.Add(_abrirDistro);
        p.Children.Add(botones);
        return p;
    }

    private void LlenarDistros()
    {
        _distros.Items.Clear();
        foreach (var d in _lista)
        {
            var instalada = _estado?.Tiene(d.Id) == true ? "  ✓ instalada" : string.Empty;
            _distros.Items.Add($"{d.Nombre}{instalada}");
        }
        var i = _lista.FindIndex(d => d.Id == _o.Distro);
        _distros.SelectedIndex = i >= 0 ? i : 0;
    }

    private void ActualizarDistro()
    {
        var d = _lista.FirstOrDefault(x => x.Id == _o.Distro) ?? CatalogoDistros.Crear(_o.Distro, _o.Distro);
        _notaDistro.Text = $"{d.Descripcion} {d.NotaHerramientas}";
        _instalarWsl.Content = $"Instalar WSL y {d.Nombre}";
        _abrirDistro.Content = $"Abrir {d.Nombre}";
        var instalada = _estado?.Tiene(d.Id) == true;
        _abrirDistro.IsEnabled = instalada;
        if (_estado is not null)
            Ui.Estado(_estadoWsl, instalada ? $"✓ {d.Nombre} ya está instalada."
                : _estado.WslInstalado ? $"WSL está instalado, pero falta {d.Nombre}." : "WSL sin instalar.");
        _instalarLinux.IsEnabled = instalada && d.AdmiteHerramientas;
        _instalarLinux.Content = $"Instalar en {d.Nombre}";
        ToolTipService.SetToolTip(_instalarLinux, instalada ? null : $"Primero instala {d.Nombre}, reinicia y ábrela una vez.");
    }

    private StackPanel CrearHerramientas()
    {
        var p = new StackPanel { Spacing = 6 };
        p.Children.Add(Ui.Subtitulo("Aspecto de la terminal de Linux"));
        p.Children.Add(Ui.Parrafo("Se instala para tu usuario de Linux, con autocompletado y colores de sintaxis en zsh. " +
            "Usa la fuente con iconos que elijas en el paso Terminal."));
        var shells = new RadioButtons { MaxColumns = 2 };
        (ShellLinux Tipo, string Texto)[] opciones =
        [
            (ShellLinux.OhMyZsh, "Oh My Zsh (zsh con temas y plugins)"),
            (ShellLinux.OhMyBash, "Oh My Bash (bash con temas)"),
            (ShellLinux.OhMyPosh, "Oh My Posh (el mismo tema que en Windows)"),
            (ShellLinux.Ninguno, "Dejarla como está"),
        ];
        foreach (var (_, texto) in opciones) shells.Items.Add(texto);
        shells.SelectedIndex = Array.FindIndex(opciones, x => x.Tipo == _o.Shell);
        var temas = new ComboBox { Header = "Tema", MinWidth = 320 };
        var notaTema = Ui.Parrafo(string.Empty);
        void LlenarTemas()
        {
            temas.SelectionChanged -= AlElegirTema;
            temas.Items.Clear();
            var lista = CatalogoShells.Temas(_o.Shell);
            foreach (var t in lista) temas.Items.Add($"{t.Nombre} · {t.Descripcion}");
            temas.Visibility = lista.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            temas.SelectedIndex = Math.Max(0, lista.ToList().FindIndex(t => t.Id == _o.TemaShell));
            notaTema.Text = _o.Shell switch
            {
                ShellLinux.OhMyPosh => $"Tema: {Servicios.OpcionesTerminal.TemaOhMyPosh} (se cambia en el paso Terminal, con su vista previa).",
                ShellLinux.Ninguno => "No se toca la configuración de tu shell.",
                _ => string.Empty,
            };
            temas.SelectionChanged += AlElegirTema;
        }
        void AlElegirTema(object? _, SelectionChangedEventArgs __)
        {
            var lista = CatalogoShells.Temas(_o.Shell);
            if (temas.SelectedIndex < 0 || temas.SelectedIndex >= lista.Count) return;
            if (_o.Shell == ShellLinux.OhMyBash) _o.TemaBash = lista[temas.SelectedIndex].Id;
            else _o.TemaZsh = lista[temas.SelectedIndex].Id;
        }
        shells.SelectionChanged += (_, _) =>
        {
            if (shells.SelectedIndex < 0) return;
            _o.Shell = opciones[shells.SelectedIndex].Tipo;
            LlenarTemas();
        };
        LlenarTemas();
        p.Children.Add(shells);
        p.Children.Add(temas);
        p.Children.Add(notaTema);
        p.Children.Add(Ui.Subtitulo("Herramientas vistosas para Linux"));
        p.Children.Add(Ui.Parrafo("Las más populares para presumir la terminal. Se instalan dentro de la distribución elegida y quedan con atajos: " +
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
        p.Children.Add(Ui.Casilla("Mostrar el logo (fastfetch) al abrir Linux", _o.LogoAlAbrirLinux, v => _o.LogoAlAbrirLinux = v));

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
        try
        {
            await RevisarSinErroresAsync();
        }
        catch (Exception ex)
        {
            Servicios.Registrar("Avanzado: " + ex);
            Ui.Estado(_estadoSandbox, $"⚠ No se pudo comprobar: {ex.Message}");
            Ui.Estado(_estadoWsl, $"⚠ No se pudo comprobar: {ex.Message}");
        }
    }

    private async Task RevisarSinErroresAsync()
    {
        var e = await Servicios.Avanzado.RevisarAsync(Servicios.Edicion);
        _activarSandbox.IsEnabled = e.EdicionPermiteSandbox && !e.SandboxActivo;
        Ui.Estado(_estadoSandbox, !e.EdicionPermiteSandbox
            ? $"⚠ Tu Windows es {Servicios.Edicion ?? "desconocido"}: Sandbox solo existe en Pro, Enterprise y Education. Abajo puedes pasar a Pro."
            : e.SandboxActivo ? "✓ Windows Sandbox ya está activado." : "Sin activar.");
        // Si tu edición no tiene Sandbox, el interruptor queda apagado y desactivado (no promete algo imposible).
        if (_interruptorSandbox is { } t)
        {
            if (!e.EdicionPermiteSandbox) t.IsOn = false;
            t.IsEnabled = e.EdicionPermiteSandbox;
        }
        _abrirSandbox.Visibility = e.SandboxActivo ? Visibility.Visible : Visibility.Collapsed;
        _estado = e;
        if (!Servicios.ModoCaptura)
        {
            var enLinea = await Servicios.Avanzado.DistrosDisponiblesAsync();
            // Las instaladas que no salen en la lista (p. ej. importadas a mano) también se pueden elegir.
            _lista = [.. enLinea, .. e.Instaladas.Where(x => enLinea.All(d => !string.Equals(d.Id, x, StringComparison.OrdinalIgnoreCase)))
                .Select(x => CatalogoDistros.Crear(x, x))];
        }
        LlenarDistros();
        ActualizarDistro();
    }

    private async Task ActivarAsync(bool sandbox, bool wsl)
    {
        _resultados.Children.Clear();
        _resultados.Children.Add(Ui.Parrafo("Windows te pedirá permiso de administrador…"));
        try
        {
            var tareas = await Servicios.Avanzado.ActivarAsync(sandbox, wsl, _o.Distro);
            _resultados.Children.Clear();
            foreach (var t in tareas) _resultados.Children.Add(Ui.Parrafo($"{(t.Exito ? "✓" : "⚠")} {t.Nombre}: {t.Detalle}"));
        }
        catch (Exception ex)
        {
            Servicios.Registrar("Activar: " + ex);
            _resultados.Children.Clear();
            _resultados.Children.Add(Ui.Parrafo($"⚠ No se pudo activar: {ex.Message}"));
        }
        await RevisarAsync();
    }

    internal static async Task InstalarHerramientasAsync(StackPanel lista)
    {
        lista.Children.Clear();
        Servicios.OpcionesAvanzadas.TemaOhMyPosh = Servicios.OpcionesTerminal.TemaOhMyPosh; // el mismo tema en Windows y en Linux
        var anillo = new ProgressRing { IsActive = true, Width = 24, Height = 24, HorizontalAlignment = HorizontalAlignment.Left };
        lista.Children.Add(Ui.Parrafo($"Instalando dentro de {Servicios.OpcionesAvanzadas.Distro} (puede tardar unos minutos)…"));
        lista.Children.Add(anillo);
        var progreso = new Progress<TareaTerminal>(t =>
            lista.Children.Insert(lista.Children.Count - 1, Ui.Parrafo($"{(t.Exito ? "✓" : "⚠")} {t.Nombre}: {t.Detalle}")));
        try
        {
            await Servicios.Avanzado.InstalarHerramientasAsync(Servicios.OpcionesAvanzadas, progreso);
            Servicios.Avisar($"Herramientas de Linux listas. Abre {Servicios.OpcionesAvanzadas.Distro} y escribe: matrix, reloj, lava o bonsai.");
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
