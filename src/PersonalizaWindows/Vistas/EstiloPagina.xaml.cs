using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace PersonalizaWindows.Vistas;

/// <summary>Paso 2: tarjetas de estilo. En el prototipo solo se recuerda la elección.</summary>
public sealed partial class EstiloPagina : Page
{
    private static readonly (string Nombre, string Descripcion, Color Desde, Color Hasta)[] Estilos =
    [
        ("Minimalista", "Reloj limpio, fondo sereno y barra discreta.", Color.FromArgb(255, 70, 80, 100), Color.FromArgb(255, 150, 160, 180)),
        ("Gamer / Neón", "Visualizador de música, colores vivos y fondo animado.", Color.FromArgb(255, 120, 0, 200), Color.FromArgb(255, 0, 200, 255)),
        ("Anime", "Fondos animados de anime y widgets suaves.", Color.FromArgb(255, 255, 120, 170), Color.FromArgb(255, 120, 170, 255)),
        ("Estilo macOS", "Barra superior, dock e iconos redondeados.", Color.FromArgb(255, 40, 40, 60), Color.FromArgb(255, 200, 120, 90)),
        ("Productivo", "Clima, calendario, uso del sistema y ventanas ordenadas.", Color.FromArgb(255, 10, 80, 70), Color.FromArgb(255, 60, 170, 120)),
    ];

    public EstiloPagina()
    {
        InitializeComponent();
        Cuerpo.Children.Add(Ui.Titulo("Elige un estilo"));
        Cuerpo.Children.Add(Ui.Parrafo("Un estilo preselecciona fondo, widgets, mods y fuentes. Luego puedes cambiar cualquier cosa."));

        var galeria = new GridView { SelectionMode = ListViewSelectionMode.Single };
        foreach (var (nombre, descripcion, desde, hasta) in Estilos)
            galeria.Items.Add(CrearTarjeta(nombre, descripcion, desde, hasta));

        galeria.SelectedIndex = Math.Max(0, Array.FindIndex(Estilos, e => e.Nombre == Servicios.EstiloElegido));
        Servicios.EstiloElegido ??= Estilos[0].Nombre;
        galeria.SelectionChanged += (_, _) =>
        {
            if (galeria.SelectedIndex >= 0) Servicios.EstiloElegido = Estilos[galeria.SelectedIndex].Nombre;
        };
        Cuerpo.Children.Add(galeria);
    }

    private static UIElement CrearTarjeta(string nombre, string descripcion, Color desde, Color hasta)
    {
        var degradado = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, 1) };
        degradado.GradientStops.Add(new GradientStop { Color = desde, Offset = 0 });
        degradado.GradientStops.Add(new GradientStop { Color = hasta, Offset = 1 });

        var texto = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Padding = new Thickness(16), Spacing = 4 };
        texto.Children.Add(new TextBlock { Text = nombre, FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Colors.White) });
        texto.Children.Add(new TextBlock { Text = descripcion, TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(Colors.White) });

        return new Border { Width = 260, Height = 170, CornerRadius = new CornerRadius(8), Background = degradado, Child = texto };
    }
}
