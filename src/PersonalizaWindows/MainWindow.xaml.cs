using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PersonalizaWindows.Core.Apariencia;
using PersonalizaWindows.Core.Asistente;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Vistas;

namespace PersonalizaWindows;

public sealed partial class MainWindow : Window
{
    private readonly AsistenteGuiado _asistente = Servicios.Asistente;
    private readonly Preferencias _preferencias = Preferencias.Cargar();

    public MainWindow()
    {
        PrepararPinceles();
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(BarraTitulo);
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1280, 860));
        AppWindow.SetIcon("Assets/icono.ico");

        Servicios.Ventana = this;
        AplicarTema(_preferencias.Tema);
        AplicarFondo(_preferencias.Fondo);
        AplicarTemaVisual(_preferencias.TemaVisual, guardar: false);
        var logo = Ui.ImagenLocal(Path.Combine(Servicios.CarpetaAssets, "logo.png"), 64);
        logo.Stretch = Stretch.Uniform;
        MarcoLogo.Child = logo;
        Raiz.ActualThemeChanged += (_, _) =>
        {
            AjustarBotonesVentana();
            if (_temaVisual is null) PintarAcentoDelSistema(); // con el acento de Windows, los tonos cambian con el modo
        };

        foreach (var paso in _asistente.Pasos)
            ListaPasos.Items.Add(CrearElementoPaso(paso));
        _asistente.Cambio += (_, _) => MostrarPasoActual();

        // La barra inferior solo informa de lo que está pasando ahora (descargas, instalaciones, errores).
        // Ventana estrecha (portátil pequeño o media pantalla): la barra de pasos queda solo con los números.
        Raiz.SizeChanged += (_, e) => AjustarBarraPasos(e.NewSize.Width);

        Servicios.EstadoCambio += (_, estado) =>
        {
            if (estado.Fase is not (FaseInstalacion.Pendiente or FaseInstalacion.Comprobando or FaseInstalacion.YaInstalada))
                TextoEstado.Text = estado.Mensaje;
        };
        Servicios.Aviso += (_, texto) => TextoEstado.Text = texto;

        VigilarDescargas();
        MostrarPasoActual();
    }

    private void MostrarPasoActual()
    {
        var paso = _asistente.Actual;
        ListaPasos.SelectedIndex = _asistente.Indice;

        var pagina = paso.Tipo switch
        {
            TipoPaso.Bienvenida => typeof(BienvenidaPagina),
            TipoPaso.Estilo => typeof(EstiloPagina),
            TipoPaso.Fondos => typeof(FondosPagina),
            TipoPaso.BarraYVentanas => typeof(HerramientaPagina),
            TipoPaso.Widgets => typeof(WidgetsPagina),
            TipoPaso.Terminal => typeof(TerminalPagina),
            TipoPaso.Avanzado => typeof(AvanzadoPagina),
            TipoPaso.WindowsYDetalles => typeof(WindowsPagina),
            _ => typeof(ResumenPagina),
        };
        Contenido.Navigate(pagina, paso);

        BotonAtras.IsEnabled = _asistente.PuedeRetroceder;
        BotonSaltar.IsEnabled = !_asistente.EsUltimo;
        BotonSiguiente.IsEnabled = !_asistente.EsUltimo;
    }

    private void BotonAtras_Click(object sender, RoutedEventArgs e) => _asistente.Atras();
    private void BotonSaltar_Click(object sender, RoutedEventArgs e) => _asistente.Saltar();
    private void BotonSiguiente_Click(object sender, RoutedEventArgs e) => _asistente.Siguiente();

    private void ListaPasos_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not FrameworkElement { Tag: PasoAsistente paso }) return;
        if (_asistente.Indice == paso.Numero - 1) MostrarPasoActual(); // volver desde "Mis programas"
        else _asistente.Ir(paso.Numero - 1);
    }

    /// <summary>"Mis programas": gestiona lo instalado sin salir de la app. Se puede abrir desde cualquier paso.</summary>
    private void BotonProgramas_Click(object sender, RoutedEventArgs e) => MostrarProgramas();

    internal void MostrarProgramas() => MostrarAparte(typeof(GestionPagina));

    private void BotonApariencia_Click(object sender, RoutedEventArgs e) => MostrarApariencia();

    internal void MostrarApariencia() => MostrarAparte(typeof(AparienciaPagina));

    /// <summary>Páginas fuera del asistente (Mis programas, Apariencia): se vuelve con cualquier paso de la izquierda.</summary>
    private void MostrarAparte(Type pagina)
    {
        ListaPasos.SelectedIndex = -1;
        Contenido.Navigate(pagina);
        BotonAtras.IsEnabled = false;
        BotonSaltar.IsEnabled = false;
        BotonSiguiente.IsEnabled = false;
    }

    // ---------- Apariencia ----------

    internal Preferencias Preferencias => _preferencias;

    /// <summary>Modo claro/oscuro/sistema (solo manda cuando el tema de colores es "sistema").</summary>
    internal void ElegirModo(TemaApp tema)
    {
        _preferencias.Tema = tema;
        _preferencias.Guardar();
        if (CatalogoTemas.Buscar(_preferencias.TemaVisual) is null) AplicarTema(tema);
    }

    internal void ElegirFondo(FondoVentana fondo)
    {
        AplicarFondo(fondo);
        _preferencias.Fondo = fondo;
        _preferencias.Guardar();
    }

    internal void ElegirIntensidad(double intensidad)
    {
        _preferencias.Intensidad = Math.Clamp(intensidad, 0.3, 1);
        CapaDegradado.Opacity = _preferencias.Intensidad;
        _preferencias.Guardar();
    }

    // ---------- Tema de colores ----------

    private enum Papel { Relleno, RellenoHover, RellenoPulsado, TextoRelleno, TextoRellenoSuave, TextoAcento }

    /// <summary>
    /// Pinceles propios para cada recurso de acento de WinUI. Se crean una vez y al cambiar de tema solo se cambia su color:
    /// así se actualizan al instante botones, interruptores, casillas, deslizadores y la selección, incluidos los recursos
    /// que WinUI define como alias (p. ej. AccentButtonBackground) y que no ven un reemplazo hecho después.
    /// </summary>
    private static readonly (string Clave, Papel Papel)[] RecursosAcento =
    [
        ("AccentFillColorDefaultBrush", Papel.Relleno), ("AccentFillColorSecondaryBrush", Papel.RellenoHover), ("AccentFillColorTertiaryBrush", Papel.RellenoPulsado),
        ("AccentTextFillColorPrimaryBrush", Papel.TextoAcento), ("AccentTextFillColorSecondaryBrush", Papel.TextoAcento), ("AccentTextFillColorTertiaryBrush", Papel.TextoAcento),
        ("TextOnAccentFillColorPrimaryBrush", Papel.TextoRelleno), ("TextOnAccentFillColorSecondaryBrush", Papel.TextoRellenoSuave),
        ("AccentButtonBackground", Papel.Relleno), ("AccentButtonBackgroundPointerOver", Papel.RellenoHover), ("AccentButtonBackgroundPressed", Papel.RellenoPulsado),
        ("AccentButtonForeground", Papel.TextoRelleno), ("AccentButtonForegroundPointerOver", Papel.TextoRelleno), ("AccentButtonForegroundPressed", Papel.TextoRellenoSuave),
        ("ToggleSwitchFillOn", Papel.Relleno), ("ToggleSwitchFillOnPointerOver", Papel.RellenoHover), ("ToggleSwitchFillOnPressed", Papel.RellenoPulsado),
        ("ToggleSwitchStrokeOn", Papel.Relleno), ("ToggleSwitchStrokeOnPointerOver", Papel.RellenoHover), ("ToggleSwitchStrokeOnPressed", Papel.RellenoPulsado),
        ("ToggleSwitchKnobFillOn", Papel.TextoRelleno), ("ToggleSwitchKnobFillOnPointerOver", Papel.TextoRelleno), ("ToggleSwitchKnobFillOnPressed", Papel.TextoRelleno),
        ("RadioButtonOuterEllipseCheckedFill", Papel.Relleno), ("RadioButtonOuterEllipseCheckedFillPointerOver", Papel.RellenoHover), ("RadioButtonOuterEllipseCheckedFillPressed", Papel.RellenoPulsado),
        ("RadioButtonOuterEllipseCheckedStroke", Papel.Relleno), ("RadioButtonOuterEllipseCheckedStrokePointerOver", Papel.RellenoHover), ("RadioButtonOuterEllipseCheckedStrokePressed", Papel.RellenoPulsado),
        ("RadioButtonCheckGlyphFill", Papel.TextoRelleno), ("RadioButtonCheckGlyphFillPointerOver", Papel.TextoRelleno), ("RadioButtonCheckGlyphFillPressed", Papel.TextoRellenoSuave),
        ("CheckBoxCheckBackgroundFillChecked", Papel.Relleno), ("CheckBoxCheckBackgroundFillCheckedPointerOver", Papel.RellenoHover), ("CheckBoxCheckBackgroundFillCheckedPressed", Papel.RellenoPulsado),
        ("CheckBoxCheckBackgroundStrokeChecked", Papel.Relleno), ("CheckBoxCheckBackgroundStrokeCheckedPointerOver", Papel.RellenoHover), ("CheckBoxCheckBackgroundStrokeCheckedPressed", Papel.RellenoPulsado),
        ("CheckBoxCheckGlyphForegroundChecked", Papel.TextoRelleno), ("CheckBoxCheckGlyphForegroundCheckedPointerOver", Papel.TextoRelleno), ("CheckBoxCheckGlyphForegroundCheckedPressed", Papel.TextoRellenoSuave),
        ("SliderThumbBackground", Papel.Relleno), ("SliderThumbBackgroundPointerOver", Papel.RellenoHover), ("SliderThumbBackgroundPressed", Papel.RellenoPulsado),
        ("SliderTrackValueFill", Papel.Relleno), ("SliderTrackValueFillPointerOver", Papel.RellenoHover), ("SliderTrackValueFillPressed", Papel.RellenoPulsado),
        ("ListViewItemSelectionIndicatorBrush", Papel.Relleno), ("ListViewItemSelectionIndicatorPointerOverBrush", Papel.RellenoHover), ("ListViewItemSelectionIndicatorPressedBrush", Papel.RellenoPulsado),
        ("GridViewItemSelectedBorderBrush", Papel.Relleno), ("ProgressRingForeground", Papel.Relleno), ("ProgressBarForeground", Papel.Relleno),
        ("HyperlinkButtonForeground", Papel.TextoAcento), ("HyperlinkButtonForegroundPointerOver", Papel.TextoAcento), ("HyperlinkButtonForegroundPressed", Papel.TextoAcento),
    ];

    private static readonly Dictionary<Papel, SolidColorBrush> Pinceles = Enum.GetValues<Papel>().ToDictionary(p => p, _ => new SolidColorBrush());

    /// <summary>Pone los pinceles en los recursos de la app. Debe llamarse antes de crear cualquier control.</summary>
    private static void PrepararPinceles()
    {
        var recursos = Application.Current.Resources;
        foreach (var (clave, papel) in RecursosAcento) recursos[clave] = Pinceles[papel];
    }

    private void PintarAcento(ColorRgb relleno, ColorRgb textoRelleno, ColorRgb textoAcento, ColorRgb acento)
    {
        Pinceles[Papel.Relleno].Color = Color(relleno);
        Pinceles[Papel.RellenoHover].Color = Color(relleno, 230);
        Pinceles[Papel.RellenoPulsado].Color = Color(relleno, 204);
        Pinceles[Papel.TextoRelleno].Color = Color(textoRelleno);
        Pinceles[Papel.TextoRellenoSuave].Color = Color(textoRelleno, 179);
        Pinceles[Papel.TextoAcento].Color = Color(textoAcento);

        var recursos = Application.Current.Resources;
        recursos["SystemAccentColor"] = Color(acento);
        recursos["SystemAccentColorLight1"] = Color(acento.Aclarar(0.2));
        recursos["SystemAccentColorLight2"] = Color(acento.Aclarar(0.4));
        recursos["SystemAccentColorLight3"] = Color(acento.Aclarar(0.6));
        recursos["SystemAccentColorDark1"] = Color(acento.Oscurecer(0.2));
        recursos["SystemAccentColorDark2"] = Color(acento.Oscurecer(0.4));
        recursos["SystemAccentColorDark3"] = Color(acento.Oscurecer(0.6));
    }

    /// <summary>Acento de Windows con los mismos tonos que usa WinUI en modo claro u oscuro.</summary>
    private void PintarAcentoDelSistema()
    {
        var ui = new global::Windows.UI.ViewManagement.UISettings();
        ColorRgb Leer(global::Windows.UI.ViewManagement.UIColorType t) { var c = ui.GetColorValue(t); return new(c.R, c.G, c.B); }
        var oscuro = Raiz.ActualTheme == ElementTheme.Dark;
        var acento = Leer(global::Windows.UI.ViewManagement.UIColorType.Accent);
        PintarAcento(
            Leer(oscuro ? global::Windows.UI.ViewManagement.UIColorType.AccentLight2 : global::Windows.UI.ViewManagement.UIColorType.AccentDark1),
            oscuro ? ColorRgb.Negro : ColorRgb.Blanco,
            Leer(oscuro ? global::Windows.UI.ViewManagement.UIColorType.AccentLight3 : global::Windows.UI.ViewManagement.UIColorType.AccentDark2),
            acento);
    }

    private TemaVisual? _temaVisual;

    /// <summary>
    /// Viste la app con un tema: acento (con contraste comprobado), degradado de fondo y modo claro u oscuro.
    /// "sistema" vuelve al acento y al modo de Windows.
    /// </summary>
    internal void AplicarTemaVisual(string? clave, bool guardar = true)
    {
        var tema = _temaVisual = CatalogoTemas.Buscar(clave);
        if (tema is null)
        {
            CapaDegradado.Background = null;
            AplicarTema(_preferencias.Tema);
            PintarAcentoDelSistema();
        }
        else
        {
            PintarAcento(tema.Relleno, tema.TextoRelleno, tema.TextoAcento, tema.ColorAcento);
            var degradado = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, 1) };
            var colores = tema.ColoresDegradado;
            for (var i = 0; i < colores.Count; i++)
                degradado.GradientStops.Add(new GradientStop { Color = Color(colores[i]), Offset = colores.Count == 1 ? 0 : i / (double)(colores.Count - 1) });
            CapaDegradado.Background = degradado;
            CapaDegradado.Opacity = _preferencias.Intensidad;
            Raiz.RequestedTheme = tema.Oscuro ? ElementTheme.Dark : ElementTheme.Light;
        }

        // Los {ThemeResource} de colores (SystemAccentColor…) solo se releen al cambiar de tema: se alterna un instante.
        var actual = Raiz.RequestedTheme;
        Raiz.RequestedTheme = Raiz.ActualTheme == ElementTheme.Dark ? ElementTheme.Light : ElementTheme.Dark;
        Raiz.RequestedTheme = actual;
        AjustarBotonesVentana();

        if (guardar)
        {
            _preferencias.TemaVisual = tema?.Clave ?? CatalogoTemas.ClaveSistema;
            _preferencias.Guardar();
        }
    }

    private static Windows.UI.Color Color(ColorRgb c, byte alfa = 255) => Windows.UI.Color.FromArgb(alfa, c.R, c.G, c.B);

    internal void AplicarTema(TemaApp tema)
    {
        Raiz.RequestedTheme = tema switch
        {
            TemaApp.Claro => ElementTheme.Light,
            TemaApp.Oscuro => ElementTheme.Dark,
            _ => ElementTheme.Default,
        };
        AjustarBotonesVentana();
    }

    private void AplicarFondo(FondoVentana fondo)
    {
        SystemBackdrop = fondo switch
        {
            FondoVentana.Acrilico => new DesktopAcrylicBackdrop(),
            FondoVentana.MicaAlt => new MicaBackdrop { Kind = MicaKind.BaseAlt },
            _ => new MicaBackdrop(),
        };
    }

    /// <summary>Los botones minimizar/maximizar/cerrar no siguen el tema solos cuando la barra es propia.</summary>
    private void AjustarBotonesVentana()
    {
        var oscuro = Raiz.ActualTheme == ElementTheme.Dark;
        var barra = AppWindow.TitleBar;
        barra.ButtonBackgroundColor = Colors.Transparent;
        barra.ButtonInactiveBackgroundColor = Colors.Transparent;
        barra.ButtonForegroundColor = oscuro ? Colors.White : Colors.Black;
        barra.ButtonHoverBackgroundColor = oscuro ? Windows.UI.Color.FromArgb(0x20, 0xFF, 0xFF, 0xFF) : Windows.UI.Color.FromArgb(0x20, 0, 0, 0);
        barra.ButtonHoverForegroundColor = barra.ButtonForegroundColor;
    }

    private bool _barraCompacta;

    private void AjustarBarraPasos(double ancho)
    {
        var compacta = ancho < 1000;
        if (compacta == _barraCompacta) return;
        _barraCompacta = compacta;
        ColumnaPasos.Width = new GridLength(compacta ? 64 : 260);
        foreach (var item in ListaPasos.Items.OfType<StackPanel>())
            if (item.Children.Count > 1) item.Children[1].Visibility = compacta ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>Círculo con el número del paso y su título.</summary>
    private static StackPanel CrearElementoPaso(PasoAsistente paso)
    {
        var circulo = new Border
        {
            Style = (Style)Application.Current.Resources["EstiloCirculoPaso"],
            Child = new TextBlock { Text = paso.Numero.ToString(), Style = (Style)Application.Current.Resources["EstiloNumeroPaso"] },
        };
        var fila = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Padding = new Thickness(0, 8, 0, 8), Tag = paso };
        fila.Children.Add(circulo);
        fila.Children.Add(new TextBlock { Text = paso.Titulo, VerticalAlignment = VerticalAlignment.Center });
        AutomationPropertiesHelper.Nombre(fila, $"Paso {paso.Numero}: {paso.Titulo}");
        ToolTipService.SetToolTip(fila, paso.Titulo); // se ve cuando la barra está compacta
        return fila;
    }
}

internal static class AutomationPropertiesHelper
{
    public static void Nombre(DependencyObject elemento, string nombre) =>
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(elemento, nombre);
}
