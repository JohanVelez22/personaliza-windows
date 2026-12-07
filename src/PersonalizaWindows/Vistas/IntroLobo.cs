using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;

namespace PersonalizaWindows.Vistas;

/// <summary>
/// Animación de inicio con el logo del usuario (Assets/lobo-intro.png, la imagen tal cual): una línea de luz recorre
/// el lobo de arriba abajo y lo va encendiendo, se enciende un halo azul, brillan los ojos y aparece el nombre.
/// Dura unos 3 s; un clic o una tecla la salta.
/// </summary>
internal sealed class IntroLobo : UserControl
{
    private const double FinMs = 3000;

    // La animación se calcula fotograma a fotograma (CompositionTarget.Rendering) a partir del tiempo transcurrido:
    // así cualquier instante se puede reproducir exactamente (capturas) y no depende de animaciones del compositor.
    private sealed record Pista(object Objetivo, string Propiedad, double Desde, double Hasta, double Inicio, double Duracion,
        Func<double, double> Curva, bool Primera);
    private readonly List<Pista> _pistas = [];
    private readonly System.Diagnostics.Stopwatch _reloj = new();
    private double _desfase;
    private bool _corriendo;
    private bool _congelada;
    private readonly TaskCompletionSource _terminada = new();
    private bool _cerrando;

    /// <summary>Si Windows tiene las animaciones desactivadas (accesibilidad), no se muestra.</summary>
    public static bool Permitida => new Windows.UI.ViewManagement.UISettings().AnimationsEnabled;

    public Task Terminada => _terminada.Task;

    public IntroLobo()
    {
        var raiz = new Grid();
        Content = raiz;
        raiz.Background = new RadialGradientBrush
        {
            Center = new Point(.5, .42), GradientOrigin = new Point(.5, .42), RadiusX = .75, RadiusY = .75,
            GradientStops =
            {
                new GradientStop { Color = Ui.Color("#0E1A33"), Offset = 0 },
                new GradientStop { Color = Ui.Color("#0B0C10"), Offset = 1 },
            },
        };
        IsTabStop = true;
        UseSystemFocusVisuals = false;
        AutomationProperties_Nombre(this, "WolfCore Engine se está iniciando");

        var lienzo = new Canvas { Width = Ancho, Height = Alto };
        ConstruirLobo(lienzo);

        var titulo = new TextBlock
        {
            Text = "WolfCore Engine", FontSize = 30, FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Colors.White), HorizontalAlignment = HorizontalAlignment.Center,
            CharacterSpacing = 40, Opacity = 0, RenderTransform = new TranslateTransform { Y = 14 },
        };
        var lema = new TextBlock
        {
            Text = "Tu escritorio, a otro nivel", FontSize = 14, Foreground = new SolidColorBrush(Ui.Color("#B8C2D6")),
            HorizontalAlignment = HorizontalAlignment.Center, Opacity = 0, RenderTransform = new TranslateTransform { Y = 10 },
        };
        Animar(titulo, "Opacity", 0, 1, 1800, 450, Suave());
        Animar(titulo.RenderTransform, "Y", 14, 0, 1800, 450, Suave());
        Animar(lema, "Opacity", 0, .9, 2000, 450, Suave());
        Animar(lema.RenderTransform, "Y", 10, 0, 2000, 450, Suave());

        var pila = new StackPanel { Spacing = 10, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        pila.Children.Add(new Viewbox { Height = 280, Child = lienzo, Margin = new Thickness(0, 0, 0, 12) });
        pila.Children.Add(titulo);
        pila.Children.Add(lema);
        raiz.Children.Add(pila);

        Aplicar(0);
        Loaded += (_, _) => { Seguir(); Vigilar(); Focus(FocusState.Programmatic); };
        Unloaded += (_, _) => Detener();
        PointerPressed += (_, _) => Cerrar();
        KeyDown += (_, _) => Cerrar();
    }

    private static void AutomationProperties_Nombre(UIElement e, string nombre) =>
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(e, nombre);

    /// <summary>Detiene la animación en un instante (para las capturas de documentación).</summary>
    public void Congelar(double ms)
    {
        Detener();
        _congelada = true;
        _desfase = ms;
        _reloj.Reset();
        Aplicar(ms);
    }

    public void Seguir()
    {
        if (_corriendo) return;
        if (_congelada) { _congelada = false; Vigilar(); }
        _corriendo = true;
        _reloj.Start();
        CompositionTarget.Rendering += AlDibujar;
    }

    private void Detener()
    {
        if (!_corriendo) return;
        _corriendo = false;
        _reloj.Stop();
        CompositionTarget.Rendering -= AlDibujar;
    }

    private void AlDibujar(object? sender, object e)
    {
        var t = _desfase + _reloj.Elapsed.TotalMilliseconds;
        Aplicar(Math.Min(t, FinMs));
        if (t >= FinMs) { Detener(); Cerrar(); }
    }

    private void Aplicar(double t)
    {
        foreach (var p in _pistas)
        {
            if (t < p.Inicio && !p.Primera) continue; // una segunda animación de la misma propiedad aún no empezó
            var avance = p.Duracion <= 0 ? 1 : Math.Clamp((t - p.Inicio) / p.Duracion, 0, 1);
            Poner(p.Objetivo, p.Propiedad, p.Desde + (p.Hasta - p.Desde) * p.Curva(avance));
        }
    }

    private static void Poner(object o, string propiedad, double v)
    {
        switch (o, propiedad)
        {
            case (UIElement e, "Opacity"): e.Opacity = v; break;
            case (TranslateTransform m, "Y"): m.Y = v; break;
            case (CompositeTransform c, "ScaleX"): c.ScaleX = v; break;
            case (CompositeTransform c, "ScaleY"): c.ScaleY = v; break;
            case (CompositeTransform c, "TranslateX"): c.TranslateX = v; break;
            case (CompositeTransform c, "TranslateY"): c.TranslateY = v; break;
            case (CompositeTransform c, "Rotation"): c.Rotation = v; break;
            case (RectangleGeometry r, "Alto"): r.Rect = new Rect(0, 0, r.Rect.Width, Math.Max(0, v)); break;
            default: throw new ArgumentException($"Propiedad no animable: {propiedad}");
        }
    }

    // Medidas de Assets/lobo-intro.png (lo genera herramientas/logo/logo.py) y centro de los ojos en esa imagen.
    private const double Ancho = 618, Alto = 800;
    private static readonly double[][] Ojos = [[225, 324], [393, 324]];
    private const double InicioBarrido = 150, DuracionBarrido = 1350;

    private void ConstruirLobo(Canvas capa)
    {
        var ruta = System.IO.Path.Combine(Servicios.CarpetaAssets, "lobo-intro.png");
        capa.RenderTransform = new CompositeTransform { CenterX = Ancho / 2, CenterY = Alto / 2 };
        Animar(capa.RenderTransform, "ScaleX", .96, 1, 0, 1900, Suave());
        Animar(capa.RenderTransform, "ScaleY", .96, 1, 0, 1900, Suave());

        // Halo detrás del lobo: se enciende cuando termina el barrido y queda tenue.
        var halo = new Ellipse
        {
            Width = Ancho * 1.25, Height = Alto * 1.05, Opacity = 0, IsHitTestVisible = false,
            Fill = new RadialGradientBrush
            {
                GradientStops =
                {
                    new GradientStop { Color = Windows.UI.Color.FromArgb(150, 0x1E, 0x6B, 0xFF), Offset = 0 },
                    new GradientStop { Color = Windows.UI.Color.FromArgb(0, 0x1E, 0x6B, 0xFF), Offset = 1 },
                },
            },
        };
        Canvas.SetLeft(halo, (Ancho - halo.Width) / 2);
        Canvas.SetTop(halo, (Alto - halo.Height) / 2);
        capa.Children.Add(halo);
        Animar(halo, "Opacity", 0, .55, 1400, 500, Suave());
        Animar(halo, "Opacity", .55, .3, 1900, 800, Suave());

        // 1. El lobo apagado (una sombra tenue) aparece enseguida.
        var sombra = Imagen(ruta);
        capa.Children.Add(sombra);
        Animar(sombra, "Opacity", 0, .14, 0, 300, Suave());

        // 2. La imagen encendida se descubre de arriba abajo, al paso de una línea de luz.
        var lobo = Imagen(ruta);
        lobo.Opacity = 1;
        var recorte = new RectangleGeometry { Rect = new Rect(0, 0, Ancho, 0) };
        lobo.Clip = recorte;
        capa.Children.Add(lobo);
        Animar(recorte, "Alto", 0, Alto, InicioBarrido, DuracionBarrido, Barrido());

        var luz = new Rectangle
        {
            Width = Ancho, Height = 6, Opacity = 0, IsHitTestVisible = false,
            RenderTransform = new TranslateTransform { Y = -3 },
            Fill = new LinearGradientBrush
            {
                StartPoint = new Point(0, .5), EndPoint = new Point(1, .5),
                GradientStops =
                {
                    new GradientStop { Color = Windows.UI.Color.FromArgb(0, 0x7F, 0xE3, 0xFF), Offset = 0 },
                    new GradientStop { Color = Windows.UI.Color.FromArgb(255, 0xC8, 0xF4, 0xFF), Offset = .5 },
                    new GradientStop { Color = Windows.UI.Color.FromArgb(0, 0x7F, 0xE3, 0xFF), Offset = 1 },
                },
            },
        };
        capa.Children.Add(luz);
        Animar(luz, "Opacity", 0, 1, InicioBarrido, 120, Suave());
        Animar(luz.RenderTransform, "Y", -3, Alto - 3, InicioBarrido, DuracionBarrido, Barrido());
        Animar(luz, "Opacity", 1, 0, InicioBarrido + DuracionBarrido, 250, Suave());

        // 3. Ojos que se encienden.
        foreach (var o in Ojos)
        {
            var brillo = new Ellipse
            {
                Width = 110, Height = 60, Opacity = 0, IsHitTestVisible = false,
                Fill = new RadialGradientBrush
                {
                    GradientStops =
                    {
                        new GradientStop { Color = Windows.UI.Color.FromArgb(230, 0x9A, 0xE6, 0xFF), Offset = 0 },
                        new GradientStop { Color = Windows.UI.Color.FromArgb(0, 0x2F, 0x7B, 0xFF), Offset = 1 },
                    },
                },
            };
            Canvas.SetLeft(brillo, o[0] - brillo.Width / 2);
            Canvas.SetTop(brillo, o[1] - brillo.Height / 2);
            capa.Children.Add(brillo);
            Animar(brillo, "Opacity", 0, 1, 1600, 220, Suave());
            Animar(brillo, "Opacity", 1, .5, 1820, 700, Suave());
        }
    }

    private static Image Imagen(string ruta)
    {
        var imagen = Ui.ImagenLocal(ruta, (int)Ancho);
        imagen.Stretch = Stretch.Fill;
        imagen.Width = Ancho;
        imagen.Height = Alto;
        imagen.Opacity = 0;
        imagen.IsHitTestVisible = false;
        return imagen;
    }

    /// <summary>Desvanece y quita la intro. Usa un temporizador propio: termina aunque la ventana no se esté dibujando.</summary>
    public void Cerrar()
    {
        if (_cerrando) return;
        _cerrando = true;
        Detener();
        IsHitTestVisible = false;
        var inicio = System.Diagnostics.Stopwatch.StartNew();
        var temporizador = DispatcherQueue.CreateTimer();
        temporizador.Interval = TimeSpan.FromMilliseconds(16);
        temporizador.Tick += (t, _) =>
        {
            var p = Math.Min(1, inicio.Elapsed.TotalMilliseconds / 380);
            Opacity = 1 - Suave()(p);
            if (p < 1) return;
            t.Stop();
            Quitar();
        };
        temporizador.Start();
    }

    private void Quitar()
    {
        Detener();
        if (Parent is Panel padre) padre.Children.Remove(this);
        _terminada.TrySetResult();
    }

    /// <summary>Por si el bucle de dibujo no avanza (ventana oculta o minimizada): la intro nunca debe tapar la app.</summary>
    private void Vigilar()
    {
        var vigia = DispatcherQueue.CreateTimer();
        vigia.Interval = TimeSpan.FromMilliseconds(FinMs + 1500);
        vigia.IsRepeating = false;
        vigia.Tick += (_, _) => { if (!_congelada) Cerrar(); };
        vigia.Start();
    }

    private void Animar(object objetivo, string propiedad, double desde, double hasta, double inicioMs, double duracionMs,
        Func<double, double> curva, bool dependiente = false)
    {
        var primera = !_pistas.Any(p => ReferenceEquals(p.Objetivo, objetivo) && p.Propiedad == propiedad);
        _pistas.Add(new Pista(objetivo, propiedad, desde, hasta, inicioMs, duracionMs, curva, primera));
    }

    private static Func<double, double> Suave() => p => 1 - Math.Pow(1 - p, 3);
    /// <summary>Barrido a velocidad casi constante, que frena un poco al final.</summary>
    private static Func<double, double> Barrido() => p => p < .8 ? p * .9 / .8 : .9 + .1 * (1 - Math.Pow(1 - (p - .8) / .2, 2));
}
