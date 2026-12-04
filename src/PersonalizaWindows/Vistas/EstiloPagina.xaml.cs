using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PersonalizaWindows.Core.Fondos;
using PersonalizaWindows.Core.Plantillas;
using PersonalizaWindows.Core.Rainmeter;
using PersonalizaWindows.Core.Terminal;

namespace PersonalizaWindows.Vistas;

/// <summary>
/// Paso 2: plantillas por tipo de usuario con los estilos más populares. Al elegir una se rellenan
/// todos los pasos (fondo, widgets, terminal, Windows) y se muestra qué incluye, con vistas previas.
/// </summary>
public sealed partial class EstiloPagina : Page
{
    private readonly StackPanel _detalle = new() { Spacing = 10 };

    public EstiloPagina()
    {
        InitializeComponent();
        Cuerpo.Children.Add(Ui.Titulo("Elige una plantilla"));
        Cuerpo.Children.Add(Ui.Parrafo("Cada plantilla junta fondo animado, widgets, terminal y colores pensados para un tipo de usuario. " +
            "Al elegirla se rellenan los siguientes pasos; después puedes cambiar lo que quieras."));

        var galeria = new GridView { SelectionMode = ListViewSelectionMode.Single };
        foreach (var p in CatalogoPlantillas.Todas) galeria.Items.Add(CrearTarjeta(p));
        Cuerpo.Children.Add(galeria);
        Cuerpo.Children.Add(_detalle);

        var indice = CatalogoPlantillas.Todas.ToList().FindIndex(p => p.Nombre == Servicios.EstiloElegido);
        if (indice >= 0)
        {
            galeria.SelectedIndex = indice;
            MostrarDetalle(CatalogoPlantillas.Todas[indice]);
        }
        else
        {
            _detalle.Children.Add(Ui.Parrafo("Elige una para ver qué incluye. Si prefieres decidir todo tú, pulsa Saltar."));
        }

        galeria.SelectionChanged += (_, _) =>
        {
            if (galeria.SelectedIndex < 0) return;
            var p = CatalogoPlantillas.Todas[galeria.SelectedIndex];
            Servicios.EstiloElegido = p.Nombre;
            Servicios.FondoElegido = CatalogoPlantillas.Aplicar(p, Servicios.OpcionesTerminal, Servicios.OpcionesWindows,
                Servicios.SkinsElegidas, Servicios.OpcionesAvanzadas);
            Servicios.Avisar($"Plantilla «{p.Nombre}» elegida: los siguientes pasos ya vienen rellenados.");
            MostrarDetalle(p);
        };
    }

    private static UIElement CrearTarjeta(Plantilla p)
    {
        var texto = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Padding = new Thickness(16), Spacing = 4 };
        texto.Children.Add(new TextBlock { Text = p.Nombre, FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Colors.White) });
        texto.Children.Add(new TextBlock { Text = p.ParaQuien, TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(Colors.White), Opacity = 0.9 });

        var capa = new Grid();
        // La miniatura del fondo animado, teñida con los colores de la plantilla.
        if (p.Fondo is { } clave && CatalogoFondos.Buscar(clave) is { Tipo: TipoFondo.Generativo } f)
        {
            var imagen = Ui.ImagenLocal(Path.Combine(Servicios.CarpetaAssets, "VistasPrevias", "fondos", f.Clave + ".jpg"), 320);
            imagen.Opacity = 0.55;
            capa.Children.Add(imagen);
        }
        capa.Children.Add(new Border
        {
            Background = new LinearGradientBrush
            {
                StartPoint = new(0, 0), EndPoint = new(0, 1),
                GradientStops = { new GradientStop { Color = Windows.UI.Color.FromArgb(0, 0, 0, 0), Offset = 0.3 }, new GradientStop { Color = Windows.UI.Color.FromArgb(170, 0, 0, 0), Offset = 1 } },
            },
        });
        capa.Children.Add(texto);
        AutomationPropertiesHelper.Nombre(capa, $"Plantilla {p.Nombre}");
        return new Border { Width = 260, Height = 170, CornerRadius = new CornerRadius(8), Background = Ui.Degradado(p.ColorDesde, p.ColorHasta), Child = capa };
    }

    /// <summary>Qué incluye la plantilla, con la vista previa del fondo, las skins y el tema de la terminal.</summary>
    private void MostrarDetalle(Plantilla p)
    {
        _detalle.Children.Clear();
        _detalle.Children.Add(Ui.Subtitulo($"Incluye: {p.Nombre}"));
        _detalle.Children.Add(Ui.Parrafo(p.Descripcion));

        var vistas = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        if (p.Fondo is { } clave)
        {
            var f = CatalogoFondos.Buscar(clave);
            var img = f.Tipo == TipoFondo.Generativo
                ? Ui.ImagenLocal(Path.Combine(Servicios.CarpetaAssets, "VistasPrevias", "fondos", f.Clave + ".jpg"), 480)
                : Ui.ImagenWeb(f.UrlPortada!, 480);
            vistas.Children.Add(Pieza($"Fondo: {f.Nombre}", img));
        }
        foreach (var s in p.Skins.Select(CatalogoSkins.Buscar))
        {
            UIElement contenido = s.VistaPrevia is { } url
                ? Ui.ImagenWeb(url, 480)
                : new TextBlock { Text = s.Nombre, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            vistas.Children.Add(Pieza($"Widgets: {s.Nombre}", contenido));
        }
        _detalle.Children.Add(new ScrollViewer
        {
            Content = vistas,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollMode = ScrollMode.Disabled,
        });

        var tema = TemasOhMyPosh.Todos.First(t => t.Id == p.TemaOhMyPosh);
        _detalle.Children.Add(Ui.Parrafo($"Terminal: Oh My Posh con el tema {tema.Nombre} · {tema.Descripcion}"));
        var omp = Ui.ImagenLocal(Path.Combine(Servicios.CarpetaAssets, "VistasPrevias", "omp", tema.Id + ".png"), 1100);
        omp.Stretch = Stretch.Uniform;
        omp.HorizontalAlignment = HorizontalAlignment.Left;
        var marcoOmp = Ui.Marco(omp, 130);
        marcoOmp.MaxWidth = 640;
        marcoOmp.HorizontalAlignment = HorizontalAlignment.Left;
        _detalle.Children.Add(marcoOmp);

        _detalle.Children.Add(Ui.Parrafo($"Windows: modo {(p.ModoOscuro ? "oscuro" : "claro")}, transparencias" +
            (p.BarraTransparente ? ", barra de tareas transparente" : string.Empty) + "."));
        if (p.SugerenciaFondo is { } sitio)
            _detalle.Children.Add(Ui.Parrafo($"Fondo: elige uno en {sitio} desde el paso Fondos; la app lo detecta y lo aplica."));
        if (p.HerramientasLinux is { Count: > 0 } linux)
            _detalle.Children.Add(Ui.Parrafo($"Linux (WSL): {linux.Count} herramientas de terminal (paso Sandbox y Linux)."));
    }

    private static UIElement Pieza(string titulo, UIElement contenido)
    {
        var panel = new StackPanel { Spacing = 4, Width = 240 };
        panel.Children.Add(Ui.Marco(contenido, 135));
        panel.Children.Add(Ui.Parrafo(titulo));
        return panel;
    }
}
