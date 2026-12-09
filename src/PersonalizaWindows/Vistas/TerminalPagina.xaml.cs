using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using PersonalizaWindows.Core.Terminal;
using Windows.UI;

namespace PersonalizaWindows.Vistas;

/// <summary>Paso 6: terminal bonita y útil. Muestra una vista previa que cambia con las opciones.</summary>
public sealed partial class TerminalPagina : Page
{
    private readonly OpcionesTerminal _o = Servicios.OpcionesTerminal;
    private readonly AcrylicBrush _vidrio = new()
    {
        TintColor = Color.FromArgb(255, 12, 12, 24),
        FallbackColor = Color.FromArgb(255, 12, 12, 24),
    };
    private readonly RichTextBlock _vista = new() { FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 13 };
    private readonly StackPanel _resultados = new() { Spacing = 6 };

    public TerminalPagina()
    {
        InitializeComponent();
        Cuerpo.Children.Add(Ui.Titulo("Terminal"));
        Cuerpo.Children.Add(Ui.Parrafo("Deja Windows Terminal con efecto vidrio, PowerShell 7 con colores e iconos, " +
            "sugerencias del historial mientras escribes y comandos al estilo Linux."));

        // Vista previa con acrílico real
        var marco = new Border
        {
            Background = _vidrio,
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)),
            Child = _vista,
        };
        // Debajo, un "escritorio" oscuro: el acrílico deja ver lo que hay detrás, y en un tema claro de la app se veía
        // gris claro con el texto blanco encima (ilegible con poca opacidad). Así se ve como en el escritorio real.
        Cuerpo.Children.Add(new Border
        {
            Background = Ui.Degradado("#1B2A4A", "#4A1F5C"),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14),
            Child = marco,
        });

        var opciones = new StackPanel { Spacing = 2 };
        opciones.Children.Add(Ui.Interruptor("Windows Terminal (instalar o actualizar)", _o.InstalarWindowsTerminal, v => _o.InstalarWindowsTerminal = v));
        opciones.Children.Add(Ui.Interruptor("PowerShell 7 como terminal por defecto", _o.InstalarPowerShell7, v => _o.InstalarPowerShell7 = v));
        opciones.Children.Add(Ui.Interruptor("Efecto acrílico (vidrio) en la terminal", _o.Acrilico, v => { _o.Acrilico = v; Actualizar(); }));

        var opacidad = new Slider { Header = "Opacidad del fondo", Minimum = 30, Maximum = 100, StepFrequency = 5, Value = _o.Opacidad, MaxWidth = 360, HorizontalAlignment = HorizontalAlignment.Left };
        opacidad.ValueChanged += (_, e) => { _o.Opacidad = (int)e.NewValue; Actualizar(); };
        opciones.Children.Add(opacidad);

        opciones.Children.Add(Ui.Interruptor("Oh My Posh: prompt con colores, git y hora", _o.OhMyPosh, v => { _o.OhMyPosh = v; Actualizar(); }));
        var temas = new ComboBox { Header = "Tema de Oh My Posh", MinWidth = 280 };
        foreach (var t in TemasOhMyPosh.Todos) temas.Items.Add($"{t.Nombre} · {t.Descripcion}");
        temas.SelectedIndex = Math.Max(0, TemasOhMyPosh.Todos.ToList().FindIndex(t => t.Id == _o.TemaOhMyPosh));
        var vistaTema = Ui.Marco(new Grid(), 150);
        vistaTema.MaxWidth = 720;
        vistaTema.HorizontalAlignment = HorizontalAlignment.Left;
        void MostrarTema()
        {
            var imagen = Ui.ImagenLocal(Path.Combine(Servicios.CarpetaAssets, "VistasPrevias", "omp", _o.TemaOhMyPosh + ".png"), 1100);
            imagen.Stretch = Stretch.Uniform;
            imagen.HorizontalAlignment = HorizontalAlignment.Left;
            vistaTema.Child = imagen;
        }
        temas.SelectionChanged += (_, _) => { _o.TemaOhMyPosh = TemasOhMyPosh.Todos[temas.SelectedIndex].Id; Actualizar(); MostrarTema(); };
        opciones.Children.Add(temas);
        opciones.Children.Add(Ui.Parrafo("Así se ve el tema (vista previa oficial de ohmyposh.dev):"));
        opciones.Children.Add(vistaTema);
        MostrarTema();

        opciones.Children.Add(Ui.Interruptor("Iconos de carpetas y archivos al listar (Terminal-Icons)", _o.Iconos, v => { _o.Iconos = v; Actualizar(); }));
        opciones.Children.Add(Ui.Interruptor("Autocompletar con el historial mientras escribes", _o.Autocompletado, v => { _o.Autocompletado = v; Actualizar(); }));
        opciones.Children.Add(Ui.Interruptor("Logo ASCII y datos del equipo al abrir (fastfetch)", _o.Fastfetch, v => { _o.Fastfetch = v; Actualizar(); }));
        opciones.Children.Add(Ui.Interruptor("Comandos al estilo Linux (ll, touch, which, grep)", _o.ComandosLinux, v => _o.ComandosLinux = v));
        Cuerpo.Children.Add(Ui.Tarjeta(opciones));

        // Fuentes con iconos: se instalan aquí mismo y se elige cuál usará la terminal.
        Cuerpo.Children.Add(Ui.Subtitulo("Fuente de la terminal"));
        Cuerpo.Children.Add(Ui.Parrafo("Oh My Posh y los iconos de archivos necesitan una \"Nerd Font\" (fuente con iconos). " +
            "Elige la que más te guste: se instala para tu usuario al aplicar, o ahora mismo con su botón."));
        Cuerpo.Children.Add(Ui.Interruptor("Instalar y usar la fuente elegida en la terminal", _o.FuenteNerd, v => _o.FuenteNerd = v));
        Cuerpo.Children.Add(new GaleriaFuentes(Core.Fuentes.TipoFuente.Terminal, _o.FuenteTerminal, id => _o.FuenteTerminal = id));

        var aplicar = new Button { Content = "Aplicar ahora", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
        aplicar.Click += async (_, _) =>
        {
            aplicar.IsEnabled = false;
            await AplicarAsync(_resultados);
            aplicar.IsEnabled = true;
        };
        Cuerpo.Children.Add(aplicar);
        Cuerpo.Children.Add(Ui.Parrafo("Antes de cambiar tu perfil o los ajustes de la terminal se guarda una copia. " +
            "También puedes dejarlo para el Resumen y aplicar todo junto."));
        Cuerpo.Children.Add(_resultados);

        Actualizar();
    }

    /// <summary>Ejecuta el configurador y va listando cada tarea con ✓ o ⚠.</summary>
    internal static async Task AplicarAsync(StackPanel lista)
    {
        lista.Children.Clear();
        var anillo = new ProgressRing { IsActive = true, Width = 24, Height = 24, HorizontalAlignment = HorizontalAlignment.Left };
        lista.Children.Add(anillo);
        var progreso = new Progress<TareaTerminal>(t =>
            lista.Children.Insert(lista.Children.Count - 1, Ui.Parrafo($"{(t.Exito ? "✓" : "⚠")} {t.Nombre}: {t.Detalle}")));
        try
        {
            await Servicios.AsegurarOriginalAsync();
            await Servicios.Terminal.AplicarAsync(Servicios.OpcionesTerminal, progreso);
            Servicios.Avisar("Terminal lista. Abre Windows Terminal para verla.");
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

    /// <summary>Redibuja la vista previa: transparencia, prompt y fastfetch según las opciones.</summary>
    private void Actualizar()
    {
        _vidrio.TintOpacity = _o.Acrilico ? _o.Opacidad / 100.0 : 1.0;
        _vidrio.TintLuminosityOpacity = _o.Acrilico ? _o.Opacidad / 100.0 : 1.0;

        var p = new Paragraph();
        void T(string texto, Color color, bool negrita = false) =>
            p.Inlines.Add(new Run { Text = texto, Foreground = new SolidColorBrush(color), FontWeight = negrita ? FontWeights.Bold : FontWeights.Normal });
        void Salto() => p.Inlines.Add(new LineBreak());

        var celeste = Color.FromArgb(255, 97, 214, 214);
        var gris = Color.FromArgb(255, 200, 200, 210);
        var tenue = Color.FromArgb(255, 120, 120, 140);

        if (_o.Fastfetch)
        {
            T("  ▄▄▄▄▄▄▄ ▄▄▄▄▄▄▄   ", celeste); T("tu@PC", celeste, true); Salto();
            T("  ███████ ███████   ", celeste); T("OS: Windows 11  ·  Shell: pwsh 7", gris); Salto();
            T("  ▀▀▀▀▀▀▀ ▀▀▀▀▀▀▀   ", celeste); T("CPU · GPU · RAM · Tema", gris); Salto();
            Salto();
        }

        if (_o.OhMyPosh)
        {
            var (fondo1, fondo2) = _o.TemaOhMyPosh switch
            {
                "catppuccin_mocha" => (Color.FromArgb(255, 203, 166, 247), Color.FromArgb(255, 137, 180, 250)),
                "tokyonight_storm" => (Color.FromArgb(255, 122, 162, 247), Color.FromArgb(255, 187, 154, 247)),
                "night-owl" => (Color.FromArgb(255, 130, 170, 255), Color.FromArgb(255, 199, 146, 234)),
                _ => (Color.FromArgb(255, 255, 160, 60), Color.FromArgb(255, 80, 200, 120)),
            };
            T("  ~/proyectos ", fondo1, true); T(" main ✓ ", fondo2, true); T(" 10:42 ", tenue); Salto();
            T("❯ ", fondo2, true);
        }
        else
        {
            T("PS C:\\Users\\tu> ", gris);
        }

        T("git st", Colors.White);
        if (_o.Autocompletado) T("atus  ← del historial", tenue);
        Salto();

        if (_o.Iconos)
        {
            T("  📁 Documentos   📁 Proyectos   🖼 fondo.png   📄 notas.md", gris);
            Salto();
        }

        _vista.Blocks.Clear();
        _vista.Blocks.Add(p);
    }
}
