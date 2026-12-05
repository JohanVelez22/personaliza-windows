using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace PersonalizaWindows.Vistas;

/// <summary>
/// Animación de inicio: el lobo se dibuja trazo a trazo (primero el contorno, luego las líneas de arriba abajo),
/// se enciende un halo azul, brillan los ojos y aparece el nombre. Dura unos 3 s; un clic o una tecla la salta.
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

        var lienzo = new Canvas { Width = GeometriaLobo.Ancho + 24, Height = GeometriaLobo.Alto + 24 };
        var capa = new Canvas { RenderTransform = new TranslateTransform { X = 12, Y = 12 } };
        lienzo.Children.Add(capa);
        ConstruirLobo(capa);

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
            case (Shape f, "StrokeDashOffset"): f.StrokeDashOffset = v; break;
            case (TranslateTransform m, "Y"): m.Y = v; break;
            case (CompositeTransform c, "ScaleX"): c.ScaleX = v; break;
            case (CompositeTransform c, "ScaleY"): c.ScaleY = v; break;
            case (CompositeTransform c, "TranslateX"): c.TranslateX = v; break;
            case (CompositeTransform c, "TranslateY"): c.TranslateY = v; break;
            case (CompositeTransform c, "Rotation"): c.Rotation = v; break;
            default: throw new ArgumentException($"Propiedad no animable: {propiedad}");
        }
    }

    private void ConstruirLobo(Canvas capa)
    {
        // Halo: copia gruesa y translúcida del contorno que se enciende al terminar el dibujo.
        var halo = Trazo(GeometriaLobo.Silueta, GeometriaLobo.ColorSilueta, 12, cerrado: true);
        halo.Opacity = 0;
        capa.Children.Add(halo);
        Animar(halo, "Opacity", 0, .28, 1500, 500, Suave());
        Animar(halo, "Opacity", .28, .14, 2000, 700, Suave());

        // 1. Contorno exterior: se dibuja de una vez alrededor de la cabeza.
        Dibujar(capa, GeometriaLobo.Silueta, GeometriaLobo.ColorSilueta, GeometriaLobo.GrosorSilueta, 80, 1150, cerrado: true);

        // 2. Líneas interiores, de arriba abajo, como si alguien las fuera trazando.
        var n = GeometriaLobo.Lineas.Length;
        for (var i = 0; i < n; i++)
        {
            var l = GeometriaLobo.Lineas[i];
            Dibujar(capa, l, GeometriaLobo.ColorLineas, GeometriaLobo.GrosorLinea, 250 + i * 1100.0 / n,
                Math.Clamp(Largo(l) * 4, 160, 420), cerrado: false);
        }

        // 3. Detalles: ojos, nariz, boca y orejas.
        for (var i = 0; i < GeometriaLobo.Zonas.Length; i++)
            Dibujar(capa, GeometriaLobo.Zonas[i], GeometriaLobo.ColorDetalle, GeometriaLobo.GrosorLinea, 1150 + i * 70, 380, cerrado: true);
        foreach (var b in GeometriaLobo.Botones)
        {
            var boton = new Ellipse { Width = b[2] * 2, Height = b[2] * 2, Stroke = Pincel(GeometriaLobo.ColorDetalle), StrokeThickness = GeometriaLobo.GrosorLinea, Opacity = 0 };
            Canvas.SetLeft(boton, b[0] - b[2]);
            Canvas.SetTop(boton, b[1] - b[2]);
            capa.Children.Add(boton);
            Animar(boton, "Opacity", 0, 1, 1350 + (b[1] - GeometriaLobo.Botones[0][1]) * 4, 200, Suave());
        }

        // 4. Ojos que se encienden.
        foreach (var o in GeometriaLobo.Ojos)
        {
            var brillo = new Ellipse
            {
                Width = 46, Height = 30, Opacity = 0, IsHitTestVisible = false,
                Fill = new RadialGradientBrush
                {
                    GradientStops =
                    {
                        new GradientStop { Color = Windows.UI.Color.FromArgb(230, 0x9A, 0xE6, 0xFF), Offset = 0 },
                        new GradientStop { Color = Windows.UI.Color.FromArgb(0, 0x2F, 0x7B, 0xFF), Offset = 1 },
                    },
                },
            };
            Canvas.SetLeft(brillo, o[0] - 23);
            Canvas.SetTop(brillo, o[1] - 15);
            capa.Children.Add(brillo);
            Animar(brillo, "Opacity", 0, 1, 1600, 220, Suave());
            Animar(brillo, "Opacity", 1, .55, 1820, 700, Suave());
        }
    }

    /// <summary>Un trazo que aparece de principio a fin (StrokeDashOffset va del largo a 0).</summary>
    private void Dibujar(Canvas capa, double[] puntos, string color, double grosor, double inicio, double duracion, bool cerrado)
    {
        var p = Trazo(puntos, color, grosor, cerrado);
        var largo = Largo(puntos) / grosor + 1; // el patrón de guiones va en múltiplos del grosor
        p.StrokeDashArray = new DoubleCollection { largo, largo + 2 };
        p.StrokeDashOffset = largo;
        p.Opacity = 0;
        capa.Children.Add(p);
        Animar(p, "Opacity", 0, 1, inicio, 1, Suave());
        Animar(p, "StrokeDashOffset", largo, 0, inicio, duracion, Suave());
    }

    private static Path Trazo(double[] puntos, string color, double grosor, bool cerrado) => new()
    {
        Data = Linea(puntos, cerrado), Stroke = Pincel(color), StrokeThickness = grosor,
        StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
        StrokeDashCap = PenLineCap.Flat, IsHitTestVisible = false,
    };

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
    private static Func<double, double> Rebote() => p => { const double s = 1.2; var q = p - 1; return 1 + (s + 1) * q * q * q + s * q * q; };
    private static SolidColorBrush Pincel(string hex) => new(Ui.Color(hex));

    private static PathGeometry Linea(double[] p, bool cerrado)
    {
        var figura = new PathFigure { StartPoint = new Point(p[0], p[1]), IsClosed = cerrado, IsFilled = false };
        for (var i = 2; i < p.Length; i += 2) figura.Segments.Add(new LineSegment { Point = new Point(p[i], p[i + 1]) });
        var g = new PathGeometry();
        g.Figures.Add(figura);
        return g;
    }

    private static double Largo(double[] p)
    {
        double total = 0;
        for (var i = 2; i < p.Length; i += 2)
            total += Math.Sqrt(Math.Pow(p[i] - p[i - 2], 2) + Math.Pow(p[i + 1] - p[i - 1], 2));
        return total;
    }
}
