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

/// <summary>Una faceta del lobo: nombre, color de relleno y vértices (x0, y0, x1, y1…).</summary>
internal sealed record Faceta(string Nombre, string Color, double[] Puntos)
{
    public Point Centro
    {
        get
        {
            double x = 0, y = 0;
            for (var i = 0; i < Puntos.Length; i += 2) { x += Puntos[i]; y += Puntos[i + 1]; }
            var n = Puntos.Length / 2;
            return new Point(x / n, y / n);
        }
    }
}

/// <summary>
/// Animación de inicio: las facetas del lobo llegan desde fuera y se ensamblan, el contorno azul
/// se dibuja, los ojos se encienden y aparece el nombre. Dura unos 2,5 s; un clic o una tecla la salta.
/// </summary>
internal sealed class IntroLobo : UserControl
{
    private static readonly Point Origen = new(120, 132); // punto hacia el que se ensamblan las facetas
    private const double FinMs = 2400;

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
                new GradientStop { Color = Ui.Color("#2B0B10"), Offset = 0 },
                new GradientStop { Color = Ui.Color("#0B0C10"), Offset = 1 },
            },
        };
        IsTabStop = true;
        UseSystemFocusVisuals = false;
        AutomationProperties_Nombre(this, "WolfCore Engine se está iniciando");

        var lienzo = new Canvas { Width = GeometriaLobo.Ancho + 16, Height = GeometriaLobo.Alto + 16 };
        var capa = new Canvas { RenderTransform = new TranslateTransform { X = 8, Y = 8 } };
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
        Animar(titulo, "Opacity", 0, 1, 1250, 450, Suave());
        Animar(titulo.RenderTransform, "Y", 14, 0, 1250, 450, Suave());
        Animar(lema, "Opacity", 0, .9, 1450, 450, Suave());
        Animar(lema.RenderTransform, "Y", 10, 0, 1450, 450, Suave());

        var pila = new StackPanel { Spacing = 10, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        pila.Children.Add(new Viewbox { Height = 240, Child = lienzo, Margin = new Thickness(0, 0, 0, 12) });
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
        // 1. Contorno azul que se dibuja alrededor de la cabeza.
        var contorno = Poligono(GeometriaLobo.Contorno);
        var largo = Perimetro(GeometriaLobo.Contorno) / 14; // StrokeDashArray va en múltiplos del grosor
        var trazo = new Path
        {
            Data = contorno, Stroke = Pincel(GeometriaLobo.ColorContorno), StrokeThickness = 14,
            StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            StrokeDashArray = new DoubleCollection { largo, largo }, StrokeDashOffset = largo,
        };
        capa.Children.Add(trazo);
        Animar(trazo, "StrokeDashOffset", largo, 0, 150, 1100, Suave(), dependiente: true);

        // 2. Base roja (rellena los huecos entre facetas).
        var baseRoja = new Path { Data = Poligono(GeometriaLobo.Contorno), Fill = Pincel("#B80C16"), Opacity = 0 };
        capa.Children.Add(baseRoja);
        Animar(baseRoja, "Opacity", 0, 1, 700, 400, Suave());

        // 3. Facetas: llegan desde fuera, del centro hacia los bordes.
        foreach (var f in GeometriaLobo.Facetas)
        {
            var c = f.Centro;
            double dx = c.X - Origen.X, dy = c.Y - Origen.Y;
            var distancia = Math.Sqrt(dx * dx + dy * dy);
            var n = Math.Max(distancia, 1);
            var mover = new CompositeTransform
            {
                CenterX = c.X, CenterY = c.Y, ScaleX = .3, ScaleY = .3,
                TranslateX = dx / n * 26, TranslateY = dy / n * 26, Rotation = dx < 0 ? -18 : 18,
            };
            var p = new Path
            {
                Data = Poligono(f.Puntos), Fill = Pincel(f.Color), Stroke = Pincel(GeometriaLobo.ColorLinea),
                StrokeThickness = 1.8, StrokeLineJoin = PenLineJoin.Round, Opacity = 0, RenderTransform = mover,
            };
            capa.Children.Add(p);
            var inicio = 250 + distancia * 4.2;
            const double dura = 420;
            Animar(p, "Opacity", 0, 1, inicio, dura * .6, Suave());
            foreach (var prop in new[] { "ScaleX", "ScaleY" }) Animar(mover, prop, .3, 1, inicio, dura, Rebote());
            Animar(mover, "TranslateX", mover.TranslateX, 0, inicio, dura, Suave());
            Animar(mover, "TranslateY", mover.TranslateY, 0, inicio, dura, Suave());
            Animar(mover, "Rotation", mover.Rotation, 0, inicio, dura, Suave());
        }

        // 4. Ojos que se encienden con un brillo azul.
        foreach (var ojo in GeometriaLobo.Ojos)
        {
            var centro = new Faceta("", "", ojo).Centro;
            var halo = new Ellipse
            {
                Width = 44, Height = 30, Opacity = 0, IsHitTestVisible = false,
                Fill = new RadialGradientBrush
                {
                    GradientStops =
                    {
                        new GradientStop { Color = Windows.UI.Color.FromArgb(200, 0x5A, 0xC8, 0xFF), Offset = 0 },
                        new GradientStop { Color = Windows.UI.Color.FromArgb(0, 0x5A, 0xC8, 0xFF), Offset = 1 },
                    },
                },
            };
            Canvas.SetLeft(halo, centro.X - 22);
            Canvas.SetTop(halo, centro.Y - 15);
            var brillo = new Path { Data = Poligono(ojo), Fill = Pincel("#7FD6FF"), Opacity = 0 };
            capa.Children.Add(halo);
            capa.Children.Add(brillo);
            Animar(brillo, "Opacity", 0, 1, 1250, 220, Suave());
            Animar(halo, "Opacity", 0, 1, 1250, 260, Suave());
            Animar(halo, "Opacity", 1, .45, 1520, 600, Suave());
            Animar(brillo, "Opacity", 1, .75, 1520, 600, Suave());
        }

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
    private static Func<double, double> Rebote() => p => { const double s = 1.2; var q = p - 1; return 1 + (s + 1) * q * q * q + s * q * q; };
    private static SolidColorBrush Pincel(string hex) => new(Ui.Color(hex));

    private static PathGeometry Poligono(double[] p)
    {
        var figura = new PathFigure { StartPoint = new Point(p[0], p[1]), IsClosed = true, IsFilled = true };
        for (var i = 2; i < p.Length; i += 2) figura.Segments.Add(new LineSegment { Point = new Point(p[i], p[i + 1]) });
        var g = new PathGeometry();
        g.Figures.Add(figura);
        return g;
    }

    private static double Perimetro(double[] p)
    {
        double total = 0;
        for (var i = 0; i < p.Length; i += 2)
        {
            var j = (i + 2) % p.Length;
            total += Math.Sqrt(Math.Pow(p[j] - p[i], 2) + Math.Pow(p[j + 1] - p[i + 1], 2));
        }
        return total;
    }
}
