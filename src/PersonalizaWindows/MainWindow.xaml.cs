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

    public MainWindow()
    {
        InitializeComponent();
        SystemBackdrop = new MicaBackdrop();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(BarraTitulo);
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1200, 800));

        foreach (var paso in _asistente.Pasos)
            ListaPasos.Items.Add(CrearElementoPaso(paso));
        _asistente.Cambio += (_, _) => MostrarPasoActual();
        // La barra inferior solo informa de lo que está pasando ahora (descargas, instalaciones, errores).
        Servicios.EstadoCambio += (_, estado) =>
        {
            if (estado.Fase is not (FaseInstalacion.Pendiente or FaseInstalacion.Comprobando or FaseInstalacion.YaInstalada))
                TextoEstado.Text = estado.Mensaje;
        };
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
            TipoPaso.Fondos or TipoPaso.Widgets or TipoPaso.BarraYVentanas => typeof(HerramientaPagina),
            TipoPaso.FuentesYDetalles => typeof(FuentesPagina),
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
        if (e.ClickedItem is FrameworkElement { Tag: PasoAsistente paso })
            _asistente.Ir(paso.Numero - 1);
    }

    /// <summary>Círculo con el número del paso y su título.</summary>
    private static StackPanel CrearElementoPaso(PasoAsistente paso)
    {
        var numero = new TextBlock
        {
            Text = paso.Numero.ToString(),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = (Brush)Application.Current.Resources["TextOnAccentFillColorPrimaryBrush"],
        };
        var circulo = new Border
        {
            Width = 28,
            Height = 28,
            CornerRadius = new CornerRadius(14),
            Background = (Brush)Application.Current.Resources["AccentFillColorDefaultBrush"],
            Child = numero,
        };
        var fila = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Padding = new Thickness(0, 8, 0, 8), Tag = paso };
        fila.Children.Add(circulo);
        fila.Children.Add(new TextBlock { Text = paso.Titulo, VerticalAlignment = VerticalAlignment.Center });
        return fila;
    }
}
