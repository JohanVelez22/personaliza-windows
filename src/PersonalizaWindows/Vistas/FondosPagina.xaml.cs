using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using PersonalizaWindows.Core.Fondos;
using PersonalizaWindows.Core.Modelos;
using Windows.Media.Core;

namespace PersonalizaWindows.Vistas;

/// <summary>
/// Paso 3: galería de fondos animados con vista previa en vivo (la animación o el video corren aquí mismo)
/// y botón para ponerlo de fondo con Lively sin abrir su ventana.
/// </summary>
public sealed partial class FondosPagina : Page
{
    private readonly Border _vista = Ui.Marco(new Grid(), 340);
    private readonly TextBlock _nombre = Ui.Subtitulo(string.Empty);
    private readonly TextBlock _descripcion = Ui.Parrafo(string.Empty);
    private readonly TextBlock _origen = Ui.Parrafo(string.Empty);
    private readonly StackPanel _etiquetas = new() { Orientation = Orientation.Horizontal, Spacing = 6 };
    private readonly TextBlock _estado = Ui.Parrafo(string.Empty);
    private readonly ProgressBar _barra = new() { Visibility = Visibility.Collapsed, Maximum = 1 };
    private readonly Button _poner = Ui.BotonAcento("Aplicar ahora");
    private readonly CheckBox _usar;
    private readonly GridView _galeria = new() { SelectionMode = ListViewSelectionMode.Single, IsItemClickEnabled = false };
    private WebView2? _web;
    private MediaPlayerElement? _video;
    private FondoAnimado? _actual;

    public FondosPagina()
    {
        InitializeComponent();
        _usar = Ui.Casilla("Incluir en «Aplicar todo»", false, v =>
        {
            if (_actual is null) return;
            if (v) Servicios.FondoElegido = _actual.Clave;
            else if (Servicios.FondoElegido == _actual.Clave) Servicios.FondoElegido = null;
        });
        _poner.Click += async (_, _) => await PonerAsync();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        Cuerpo.Children.Clear();
        Cuerpo.Children.Add(Ui.Titulo("Fondos animados"));
        Cuerpo.Children.Add(Ui.Parrafo("Elige un fondo y míralo moverse aquí antes de aplicarlo. Se pone con Lively Wallpaper, " +
            "que se instala solo si hace falta, y se pausa cuando juegas o usas una app en pantalla completa."));

        // Vista previa grande + datos del fondo
        var info = new StackPanel { Spacing = 6 };
        _nombre.Margin = new Thickness(0);
        info.Children.Add(_nombre);
        info.Children.Add(_etiquetas);
        info.Children.Add(_descripcion);
        info.Children.Add(_origen);
        var botones = new PanelFlujo();
        botones.Children.Add(_poner);
        info.Children.Add(botones);
        info.Children.Add(_usar);
        info.Children.Add(_barra);
        info.Children.Add(_estado);

        var arriba = new Grid { ColumnSpacing = 20 };
        arriba.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
        arriba.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        arriba.Children.Add(_vista);
        Grid.SetColumn(info, 1);
        arriba.Children.Add(info);
        Cuerpo.Children.Add(arriba);

        // Galería
        Cuerpo.Children.Add(Ui.Subtitulo("Galería"));
        _galeria.Items.Clear();
        foreach (var f in CatalogoFondos.Todos) _galeria.Items.Add(CrearTarjeta(f));
        _galeria.SelectionChanged += (_, _) =>
        {
            if (_galeria.SelectedItem is FrameworkElement { Tag: FondoAnimado f }) Mostrar(f);
        };
        Cuerpo.Children.Add(_galeria);
        Ui.AdaptarGaleria(_galeria, 200, (tarjeta, ancho) =>
        {
            tarjeta.Width = ancho;
            if (tarjeta is StackPanel { Children: [FrameworkElement marco, ..] })
            {
                marco.Width = ancho;
                marco.Height = Math.Round(ancho * 9 / 16); // 16:9 como el escritorio
            }
        });

        // Control del fondo actual
        Cuerpo.Children.Add(Ui.Subtitulo("Fondo actual"));
        var control = new PanelFlujo();
        control.Children.Add(BotonLively("Pausar", () => Servicios.Lively.ReproducirAsync(false)));
        control.Children.Add(BotonLively("Reanudar", () => Servicios.Lively.ReproducirAsync(true)));
        control.Children.Add(BotonLively("Quitar fondo", () => Servicios.Lively.QuitarAsync()));
        Cuerpo.Children.Add(control);

        Cuerpo.Children.Add(new TarjetaHerramienta(CatalogoHerramientas.Lively));

        Cuerpo.Children.Add(Ui.Subtitulo("Más fondos: anime, juegos, 4K"));
        Cuerpo.Children.Add(Ui.Parrafo("Estos sitios no permiten descargas automáticas: se abren aquí dentro, eliges y descargas, " +
            "y la app detecta el video y te ofrece ponerlo de fondo."));
        Cuerpo.Children.Add(Ui.Sitios(SitiosRecomendados.Fondos));

        var inicial = CatalogoFondos.Todos.FirstOrDefault(f => f.Clave == Servicios.FondoElegido) ?? CatalogoFondos.Todos[0];
        _galeria.SelectedIndex = CatalogoFondos.Todos.ToList().IndexOf(inicial);
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        DetenerVista();
    }

    private Button BotonLively(string texto, Func<Task<Core.Sistema.ResultadoProceso>> accion)
    {
        var b = new Button { Content = texto };
        b.Click += async (_, _) =>
        {
            b.IsEnabled = false;
            try
            {
                var r = await accion();
                _estado.Text = r.Exito ? $"✓ {texto}: hecho." : $"⚠ {texto}: {Texto(r)}";
            }
            catch (Exception ex)
            {
                _estado.Text = $"⚠ {texto}: {ex.Message}";
            }
            finally
            {
                b.IsEnabled = true;
            }
        };
        return b;
    }

    private static string Texto(Core.Sistema.ResultadoProceso r) =>
        r.CodigoSalida == Core.Sistema.ResultadoProceso.NoEncontrado ? "Lively Wallpaper no está instalado." :
        string.IsNullOrWhiteSpace(r.Errores) ? $"código {r.CodigoSalida}" : r.Errores.Trim();

    private static FrameworkElement CrearTarjeta(FondoAnimado f)
    {
        var imagen = f.Tipo == TipoFondo.Generativo
            ? Ui.ImagenLocal(Path.Combine(Servicios.CarpetaAssets, "VistasPrevias", "fondos", f.Clave + ".jpg"), 320)
            : Ui.ImagenWeb(f.UrlPortada!, 320);
        var marco = Ui.Marco(Ui.ConAlternativa(imagen, Ui.SinVista(f.Nombre, "\uE91B")), 118); // Foto
        marco.Width = 210;

        var panel = new StackPanel { Spacing = 4, Width = 210, Tag = f, Margin = new Thickness(0, 0, 0, 6) };
        panel.Children.Add(marco);
        panel.Children.Add(new TextBlock { Text = f.Nombre, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
        panel.Children.Add(Ui.Parrafo(f.Tipo == TipoFondo.Video ? $"Video {f.Calidad.Split(' ')[0]} · {f.TamanoMb} MB" : "Animación · cualquier resolución"));
        AutomationPropertiesHelper.Nombre(panel, f.Nombre);
        return panel;
    }

    private void Mostrar(FondoAnimado f)
    {
        _actual = f;
        _nombre.Text = f.Nombre;
        _descripcion.Text = f.Descripcion;
        _origen.Text = $"De {f.Autor} · Licencia: {f.Licencia}";
        _etiquetas.Children.Clear();
        _etiquetas.Children.Add(Ui.Etiqueta(f.Tipo == TipoFondo.Video ? f.Calidad : "Animación en vivo"));
        _etiquetas.Children.Add(Ui.Etiqueta(f.Tipo == TipoFondo.Video ? $"{f.TamanoMb} MB" : "Ligero"));
        _usar.IsChecked = Servicios.FondoElegido == f.Clave;
        _estado.Text = string.Empty;
        MostrarVista(f);
    }

    /// <summary>La animación corre en un WebView2 y el video se reproduce en su versión ligera, en bucle y sin sonido.</summary>
    private void MostrarVista(FondoAnimado f)
    {
        DetenerVista();
        var portada = f.Tipo == TipoFondo.Generativo
            ? Ui.ImagenLocal(Path.Combine(Servicios.CarpetaAssets, "VistasPrevias", "fondos", f.Clave + ".jpg"), 960)
            : Ui.ImagenWeb(f.UrlPortada!, 960);
        var capa = new Grid();
        capa.Children.Add(Ui.ConAlternativa(portada, Ui.SinVista(f.Nombre, "\uE91B")));

        // En modo capturas solo se usa la imagen fija: WebView2 y el video no salen en las capturas.
        if (!Servicios.ModoCaptura)
        {
            if (f.Tipo == TipoFondo.Generativo)
            {
                var ruta = Path.Combine(Servicios.CarpetaAssets, "Fondos", f.Carpeta!, "index.html");
                _web = new WebView2 { Source = new Uri(ruta), DefaultBackgroundColor = Microsoft.UI.Colors.Black };
                capa.Children.Add(_web);
            }
            else if (f.UrlVistaPrevia is { } previa)
            {
                _video = new MediaPlayerElement { AutoPlay = true, Stretch = Stretch.UniformToFill, AreTransportControlsEnabled = false };
                _video.SetMediaPlayer(new Windows.Media.Playback.MediaPlayer { IsLoopingEnabled = true, IsMuted = true, AutoPlay = true });
                _video.MediaPlayer.Source = MediaSource.CreateFromUri(previa);
                capa.Children.Add(_video);
            }
        }
        _vista.Child = capa;
    }

    private void DetenerVista()
    {
        if (_video?.MediaPlayer is { } reproductor)
        {
            reproductor.Pause();
            reproductor.Source = null;
            reproductor.Dispose();
        }
        _video = null;
        _web?.Close();
        _web = null;
    }

    private async Task PonerAsync()
    {
        if (_actual is not { } f) return;
        _poner.IsEnabled = false;
        _barra.Visibility = Visibility.Visible;
        _barra.IsIndeterminate = true;
        _estado.Text = await AplicarAsync(f, new Progress<double>(p =>
        {
            _barra.IsIndeterminate = false;
            _barra.Value = p;
            _estado.Text = $"Descargando… {p:P0}";
        }));
        _barra.Visibility = Visibility.Collapsed;
        _poner.IsEnabled = true;
    }

    /// <summary>Instala Lively si falta, prepara o descarga el fondo y lo aplica. Devuelve el texto para mostrar.</summary>
    internal static async Task<string> AplicarAsync(FondoAnimado f, IProgress<double>? progreso)
    {
        try
        {
            await Servicios.AsegurarOriginalAsync();
            if (Servicios.Lively.RutaLively() is null)
            {
                var estado = await Servicios.InstalarAsync(CatalogoHerramientas.Lively);
                if (Servicios.Lively.RutaLively() is null) return $"⚠ Falta Lively Wallpaper: {estado.Mensaje}";
            }

            var ruta = f.Tipo == TipoFondo.Generativo
                ? Servicios.Lively.PrepararGenerativo(f, Servicios.CarpetaAssets)
                : await Servicios.Fondos.DescargarAsync(f, Servicios.CarpetaVideos, progreso);

            var r = await Servicios.Lively.PonerAsync(ruta);
            if (!r.Exito) return $"⚠ Lively no pudo ponerlo ({Texto(r)}).";
            Servicios.Avisar($"Fondo «{f.Nombre}» aplicado.");
            return $"✓ «{f.Nombre}» es tu fondo ahora.";
        }
        catch (Exception ex)
        {
            return $"⚠ {ex.Message}";
        }
    }
}
