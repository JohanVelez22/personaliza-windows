using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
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
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(BarraTitulo);
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1200, 800));

        ListaPasos.ItemsSource = _asistente.Pasos;
        _asistente.Cambio += (_, _) => MostrarPasoActual();
        Servicios.EstadoCambio += (_, estado) => TextoEstado.Text = estado.Mensaje;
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
        if (e.ClickedItem is PasoAsistente paso)
            _asistente.Ir(paso.Numero - 1);
    }
}
