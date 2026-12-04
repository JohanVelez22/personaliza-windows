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
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(BarraTitulo);
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1280, 860));
        AppWindow.SetIcon("Assets/icono.ico");

        Servicios.Ventana = this;
        AplicarTema(_preferencias.Tema);
        AplicarFondo(_preferencias.Fondo);
        if (!Servicios.Opcion("--sin-tema")) AplicarTemaVisual(_preferencias.TemaVisual, guardar: false);
        var logo = Ui.ImagenLocal(Path.Combine(Servicios.CarpetaAssets, "logo.png"), 64);
        logo.Stretch = Stretch.Uniform;
        MarcoLogo.Child = logo;
        Raiz.ActualThemeChanged += (_, _) => AjustarBotonesVentana();

        foreach (var paso in _asistente.Pasos)
            ListaPasos.Items.Add(CrearElementoPaso(paso));
        _asistente.Cambio += (_, _) => MostrarPasoActual();

        // La barra inferior solo informa de lo que está pasando ahora (descargas, instalaciones, errores).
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

    // Recursos de acento que WinUI usa en botones, interruptores, selección y enlaces.
    private static readonly string[] ClavesAcento =
    [
        "SystemAccentColor", "SystemAccentColorLight1", "SystemAccentColorLight2", "SystemAccentColorLight3",
        "SystemAccentColorDark1", "SystemAccentColorDark2", "SystemAccentColorDark3",
        "AccentFillColorDefaultBrush", "AccentFillColorSecondaryBrush", "AccentFillColorTertiaryBrush",
        "AccentTextFillColorPrimaryBrush", "AccentTextFillColorSecondaryBrush", "AccentTextFillColorTertiaryBrush",
        "TextOnAccentFillColorPrimaryBrush", "TextOnAccentFillColorSecondaryBrush",
        "HyperlinkButtonForeground", "HyperlinkButtonForegroundPointerOver",
    ];

    /// <summary>
    /// Viste la app con un tema: acento (con contraste comprobado), degradado de fondo y modo claro u oscuro.
    /// "sistema" quita todo y vuelve al acento de Windows.
    /// </summary>
    internal void AplicarTemaVisual(string? clave, bool guardar = true)
    {
        var tema = CatalogoTemas.Buscar(clave);
        var recursos = Application.Current.Resources;
        foreach (var k in ClavesAcento) recursos.Remove(k);

        if (tema is null)
        {
            CapaDegradado.Background = null;
            AplicarTema(_preferencias.Tema);
        }
        else
        {
            var acento = tema.ColorAcento;
            recursos["SystemAccentColor"] = Color(acento);
            recursos["SystemAccentColorLight1"] = Color(acento.Aclarar(0.2));
            recursos["SystemAccentColorLight2"] = Color(acento.Aclarar(0.4));
            recursos["SystemAccentColorLight3"] = Color(acento.Aclarar(0.6));
            recursos["SystemAccentColorDark1"] = Color(acento.Oscurecer(0.2));
            recursos["SystemAccentColorDark2"] = Color(acento.Oscurecer(0.4));
            recursos["SystemAccentColorDark3"] = Color(acento.Oscurecer(0.6));
            recursos["AccentFillColorDefaultBrush"] = new SolidColorBrush(Color(tema.Relleno));
            recursos["AccentFillColorSecondaryBrush"] = new SolidColorBrush(Color(tema.Relleno, 230));
            recursos["AccentFillColorTertiaryBrush"] = new SolidColorBrush(Color(tema.Relleno, 204));
            var texto = new SolidColorBrush(Color(tema.TextoAcento));
            recursos["AccentTextFillColorPrimaryBrush"] = texto;
            recursos["AccentTextFillColorSecondaryBrush"] = texto;
            recursos["AccentTextFillColorTertiaryBrush"] = texto;
            recursos["HyperlinkButtonForeground"] = texto;
            recursos["HyperlinkButtonForegroundPointerOver"] = texto;
            recursos["TextOnAccentFillColorPrimaryBrush"] = new SolidColorBrush(Color(tema.TextoRelleno));
            recursos["TextOnAccentFillColorSecondaryBrush"] = new SolidColorBrush(Color(tema.TextoRelleno, 179));

            var degradado = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, 1) };
            var colores = tema.ColoresDegradado;
            for (var i = 0; i < colores.Count; i++)
                degradado.GradientStops.Add(new GradientStop { Color = Color(colores[i]), Offset = colores.Count == 1 ? 0 : i / (double)(colores.Count - 1) });
            CapaDegradado.Background = degradado;
            CapaDegradado.Opacity = _preferencias.Intensidad;

            Raiz.RequestedTheme = tema.Oscuro ? ElementTheme.Dark : ElementTheme.Light;
        }

        // Los {ThemeResource} solo se vuelven a leer al cambiar de tema: se alterna un instante para refrescarlos.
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
        return fila;
    }
}

internal static class AutomationPropertiesHelper
{
    public static void Nombre(DependencyObject elemento, string nombre) =>
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(elemento, nombre);
}
