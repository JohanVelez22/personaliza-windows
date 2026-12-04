using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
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

        AplicarTema(_preferencias.Tema);
        AplicarFondo(_preferencias.Fondo);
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

        Servicios.Ventana = this;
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

    internal void MostrarProgramas()
    {
        ListaPasos.SelectedIndex = -1;
        Contenido.Navigate(typeof(GestionPagina));
        BotonAtras.IsEnabled = false;
        BotonSaltar.IsEnabled = false;
        BotonSiguiente.IsEnabled = false;
    }

    // ---------- Apariencia ----------

    private void Tema_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string t } && Enum.TryParse<TemaApp>(t, out var tema))
        {
            AplicarTema(tema);
            _preferencias.Tema = tema;
            _preferencias.Guardar();
        }
    }

    private void Fondo_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string f } && Enum.TryParse<FondoVentana>(f, out var fondo))
        {
            AplicarFondo(fondo);
            _preferencias.Fondo = fondo;
            _preferencias.Guardar();
        }
    }

    internal void AplicarTema(TemaApp tema)
    {
        Raiz.RequestedTheme = tema switch
        {
            TemaApp.Claro => ElementTheme.Light,
            TemaApp.Oscuro => ElementTheme.Dark,
            _ => ElementTheme.Default,
        };
        (tema switch { TemaApp.Claro => TemaClaro, TemaApp.Oscuro => TemaOscuro, _ => TemaSistema }).IsChecked = true;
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
        (fondo switch { FondoVentana.Acrilico => FondoAcrilico, FondoVentana.MicaAlt => FondoMicaAlt, _ => FondoMica }).IsChecked = true;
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
