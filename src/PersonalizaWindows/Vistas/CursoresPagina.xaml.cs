using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using PersonalizaWindows.Core.Asistente;
using PersonalizaWindows.Core.Cursores;

namespace PersonalizaWindows.Vistas;

/// <summary>Paso Cursores: los paquetes más populares con vista previa; se aplican al momento y se deshacen con un clic.</summary>
public sealed partial class CursoresPagina : Page
{
    private readonly List<(PaqueteCursores Paquete, Button Boton, TextBlock Estado, ProgressBar Barra)> _tarjetas = [];
    private TextBlock _actual = Ui.Parrafo(string.Empty);
    private Button _deshacer = new() { Content = "Volver a mis cursores de antes" };
    private bool _ocupado;

    public CursoresPagina()
    {
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        var paso = e.Parameter as PasoAsistente;
        Cuerpo.Children.Clear();
        _tarjetas.Clear();
        Cuerpo.Children.Add(Ui.Titulo(paso?.Titulo ?? "Cursores"));
        Cuerpo.Children.Add(Ui.Parrafo("Los cursores más descargados de código abierto. Se instalan solo para tu usuario, sin permiso de administrador, " +
            "y cambian al momento. Si no te gustan, vuelve a los que tenías o a los de Windows con un clic."));

        // Tamaño y acciones para volver atrás.
        var tamano = new ComboBox { Header = "Tamaño", MinWidth = 180, SelectedIndex = (int)Servicios.TamanoCursores };
        tamano.Items.Add("Normal");
        tamano.Items.Add("Grande");
        tamano.Items.Add("Muy grande");
        tamano.SelectionChanged += (_, _) => Servicios.TamanoCursores = (TamanoCursor)Math.Max(0, tamano.SelectedIndex);
        _actual = Ui.Parrafo(string.Empty);
        _deshacer = new Button { Content = "Volver a mis cursores de antes" };
        _deshacer.Click += (_, _) => Informar(Servicios.Cursores.Deshacer());
        var porDefecto = new Button { Content = "Poner los cursores de Windows" };
        porDefecto.Click += (_, _) => Informar(Servicios.Cursores.PonerPorDefecto());
        var acciones = new PanelFlujo();
        acciones.Children.Add(_deshacer);
        acciones.Children.Add(porDefecto);
        var arriba = new StackPanel { Spacing = 10 };
        arriba.Children.Add(tamano);
        arriba.Children.Add(_actual);
        arriba.Children.Add(acciones);
        Cuerpo.Children.Add(Ui.Tarjeta(arriba));

        var rejilla = new VariableSizedWrapGrid { Orientation = Orientation.Horizontal, ItemWidth = 316, ItemHeight = 262 };
        foreach (var p in CatalogoCursores.Paquetes) rejilla.Children.Add(CrearTarjeta(p));
        Cuerpo.Children.Add(rejilla);

        Cuerpo.Children.Add(Ui.Subtitulo("Más cursores"));
        Cuerpo.Children.Add(Ui.Parrafo("Estos son muy populares, pero sus autores no permiten descargarlos desde otra app: se abren aquí mismo y los instalas con su archivo install.inf (clic derecho › Instalar)."));
        Cuerpo.Children.Add(Ui.Sitios(CatalogoCursores.Sitios));
        Refrescar();
    }

    private UIElement CrearTarjeta(PaqueteCursores p)
    {
        var panel = new StackPanel { Spacing = 4 };
        var vista = Ui.ImagenLocal(Path.Combine(Servicios.CarpetaAssets, "VistasPrevias", "cursores", p.Id + ".png"), 640);
        vista.Stretch = Stretch.Uniform;
        panel.Children.Add(new Border { CornerRadius = new CornerRadius(6), Child = vista, Height = 76 });
        var titulo = Ui.Subtitulo(p.Nombre);
        titulo.Margin = new Thickness(0, 4, 0, 0);
        panel.Children.Add(titulo);
        var descripcion = Ui.Parrafo(p.Descripcion);
        descripcion.MaxLines = 2;
        descripcion.Height = 40;
        descripcion.TextTrimming = TextTrimming.CharacterEllipsis;
        panel.Children.Add(descripcion);
        panel.Children.Add(Ui.Parrafo($"de {p.Autor} · {p.Licencia} · {p.Descargas:N0} descargas"));
        var boton = new Button { Content = "Aplicar" };
        AutomationProperties.SetName(boton, $"Aplicar los cursores {p.Nombre}");
        var estado = Ui.Parrafo(string.Empty);
        var barra = new ProgressBar { Visibility = Visibility.Collapsed, Maximum = 1 };
        boton.Click += async (_, _) => await AplicarAsync(p);
        panel.Children.Add(boton);
        panel.Children.Add(barra);
        panel.Children.Add(estado);
        _tarjetas.Add((p, boton, estado, barra));
        var tarjeta = Ui.Tarjeta(panel);
        tarjeta.Margin = new Thickness(0, 0, 12, 12);
        AutomationProperties.SetName(tarjeta, $"{p.Nombre}. {p.Descripcion}");
        return tarjeta;
    }

    private async Task AplicarAsync(PaqueteCursores p)
    {
        if (_ocupado) return;
        _ocupado = true;
        var t = _tarjetas.First(x => x.Paquete == p);
        foreach (var x in _tarjetas) x.Boton.IsEnabled = false;
        t.Barra.Visibility = Visibility.Visible;
        t.Estado.Text = "Descargando…";
        try
        {
            var r = await Servicios.Cursores.InstalarAsync(p, Servicios.TamanoCursores, new Progress<double>(v => t.Barra.Value = v));
            t.Estado.Text = r.Exito ? string.Empty : "No se pudo: " + r.Mensaje;
            Informar(r);
        }
        catch (Exception ex)
        {
            t.Estado.Text = "No se pudo: " + ex.Message;
        }
        finally
        {
            t.Barra.Visibility = Visibility.Collapsed;
            _ocupado = false;
            Refrescar();
        }
    }

    private void Informar(ResultadoCursores r)
    {
        Servicios.Avisar(r.Mensaje);
        Servicios.Registrar("Cursores: " + r.Mensaje);
        Refrescar();
    }

    private void Refrescar()
    {
        var actual = Servicios.Cursores.Actual;
        _actual.Text = "Ahora usas: " + (string.IsNullOrEmpty(actual) || actual == CatalogoCursores.NombrePorDefecto
            ? "los cursores de Windows" : actual.Replace(" (WolfCore)", string.Empty));
        _deshacer.IsEnabled = Servicios.Cursores.PuedeDeshacer;
        foreach (var (p, boton, _, _) in _tarjetas)
        {
            var activo = Servicios.Cursores.EstaActivo(p);
            boton.Content = activo ? "Aplicado" : "Aplicar";
            boton.IsEnabled = !_ocupado && !activo;
        }
    }
}
