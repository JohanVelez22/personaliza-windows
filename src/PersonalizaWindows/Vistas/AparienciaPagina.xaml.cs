using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PersonalizaWindows.Core.Apariencia;
using PersonalizaWindows.Core.Localizacion;

namespace PersonalizaWindows.Vistas;

/// <summary>
/// Apariencia de la propia app: temas populares y degradados por tipo de usuario, modo claro/oscuro,
/// material de vidrio (Mica o acrílico) e intensidad del degradado. Los cambios se ven al momento.
/// </summary>
public sealed partial class AparienciaPagina : Page
{
    private readonly MainWindow _ventana = Servicios.Ventana!;
    private readonly List<(string Clave, Border Tarjeta)> _tarjetas = [];
    private readonly RadioButtons _modo = new() { Header = "Modo", MaxColumns = 3 };
    private readonly TextBlock _notaModo = Ui.Parrafo(string.Empty);

    public AparienciaPagina()
    {
        InitializeComponent();
        var p = _ventana.Preferencias;

        Cuerpo.Children.Add(Ui.Titulo("Apariencia de WolfCore Engine"));
        Cuerpo.Children.Add(Ui.Parrafo("Elige cómo se ve la app. Todos los temas cuidan el contraste para que el texto se lea bien " +
                                       "(nivel AA de accesibilidad). Esto no cambia Windows: para eso están los pasos del asistente."));

        // --- Ajustes rápidos ---
        var ajustes = new StackPanel { Spacing = 12 };
        foreach (var (texto, valor) in new[] { ("Como Windows", TemaApp.Sistema), ("Claro", TemaApp.Claro), ("Oscuro", TemaApp.Oscuro) })
            _modo.Items.Add(new RadioButton { Content = texto, Tag = valor });
        _modo.SelectedIndex = (int)p.Tema;
        _modo.SelectionChanged += (_, _) =>
        {
            if (_modo.SelectedItem is RadioButton { Tag: TemaApp t }) _ventana.ElegirModo(t);
        };
        ajustes.Children.Add(_modo);
        ajustes.Children.Add(_notaModo);

        var material = new RadioButtons { Header = "Material de la ventana", MaxColumns = 3 };
        foreach (var (texto, valor) in new[] { ("Mica", FondoVentana.Mica), ("Mica intensa", FondoVentana.MicaAlt), ("Acrílico (vidrio)", FondoVentana.Acrilico) })
            material.Items.Add(new RadioButton { Content = texto, Tag = valor });
        material.SelectedIndex = (int)p.Fondo;
        material.SelectionChanged += (_, _) =>
        {
            if (material.SelectedItem is RadioButton { Tag: FondoVentana f }) _ventana.ElegirFondo(f);
        };
        ajustes.Children.Add(material);

        var intensidad = new Slider
        {
            Header = "Intensidad del degradado", Minimum = 30, Maximum = 100, StepFrequency = 5,
            Value = Math.Round(p.Intensidad * 100), MaxWidth = 360, HorizontalAlignment = HorizontalAlignment.Left,
        };
        intensidad.ValueChanged += (_, e) => _ventana.ElegirIntensidad(e.NewValue / 100);
        ajustes.Children.Add(intensidad);

        ajustes.Children.Add(Ui.Interruptor("Cambiar el tema al elegir una plantilla (cada tipo de usuario trae el suyo)", p.TemaSiguePlantilla, v =>
        {
            p.TemaSiguePlantilla = v;
            p.Guardar();
        }));
        Cuerpo.Children.Add(Ui.Tarjeta(ajustes));

        // --- Idioma ---
        var idiomas = new StackPanel { Spacing = 8 };
        var sugerido = Idiomas.Sugerido(System.Globalization.CultureInfo.CurrentUICulture.Name);
        var lista = new ComboBox { Header = Idiomas.T("Idioma de la app"), MinWidth = 240 };
        foreach (var i in Idiomas.Todos)
            lista.Items.Add(new ComboBoxItem { Content = i.Codigo == sugerido ? $"{i.Nombre}  ★" : i.Nombre, Tag = i.Codigo });
        lista.SelectedIndex = Idiomas.Todos.ToList().FindIndex(i => i.Codigo == Idiomas.Actual);
        lista.SelectionChanged += (_, _) =>
        {
            if (lista.SelectedItem is ComboBoxItem { Tag: string codigo }) _ventana.ElegirIdioma(codigo);
        };
        idiomas.Children.Add(lista);
        idiomas.Children.Add(Ui.Parrafo("★ " + Idiomas.T("El idioma de Windows es el sugerido. Los textos que aún no están traducidos se muestran en español.")));
        Cuerpo.Children.Add(Ui.Tarjeta(idiomas));

        // --- Llevar la configuración a otro equipo ---
        var llevar = new StackPanel { Spacing = 8 };
        llevar.Children.Add(Ui.Subtitulo("Llevar tu configuración a otro equipo"));
        llevar.Children.Add(Ui.Parrafo("Exporta todo lo que elegiste (plantilla, fondo, barra, widgets, cursores, terminal, Linux, Windows, apariencia y tus plantillas) a un archivo. En el otro equipo, impórtalo y pulsa «Aplicar todo»."));
        var botones = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var exportar = Ui.BotonAcento("Exportar configuración completa…");
        exportar.Click += async (_, _) => await ImportarExportar.ExportarAsync(null);
        var importar = new Button { Content = Idiomas.T("Importar configuración…") };
        importar.Click += async (_, _) =>
        {
            if (await ImportarExportar.ImportarAsync(null)) _ventana.IrAPaso(Servicios.Asistente.Pasos.Count - 1);
        };
        botones.Children.Add(exportar);
        botones.Children.Add(importar);
        llevar.Children.Add(botones);
        Cuerpo.Children.Add(Ui.Tarjeta(llevar));

        // --- Galerías ---
        Cuerpo.Children.Add(Ui.Subtitulo("Del sistema"));
        Cuerpo.Children.Add(Galeria([null]));
        Cuerpo.Children.Add(Ui.Subtitulo(CatalogoTemas.Populares));
        Cuerpo.Children.Add(Ui.Parrafo("Las paletas más usadas en editores y terminales."));
        Cuerpo.Children.Add(Galeria(CatalogoTemas.Todos.Where(t => t.Grupo == CatalogoTemas.Populares)));
        Cuerpo.Children.Add(Ui.Subtitulo(CatalogoTemas.PorUsuario));
        Cuerpo.Children.Add(Ui.Parrafo("Degradados pensados para cada plantilla: gamer, programador, estudiante, creativo y más."));
        Cuerpo.Children.Add(Galeria(CatalogoTemas.Todos.Where(t => t.Grupo == CatalogoTemas.PorUsuario)));

        Marcar(p.TemaVisual);
    }

    private UIElement Galeria(IEnumerable<TemaVisual?> temas)
    {
        var panel = new RejillaAdaptable { AnchoMinimo = 200 };
        foreach (var t in temas) panel.Children.Add(CrearTarjeta(t));
        return panel;
    }

    /// <summary>Muestra del tema: su degradado, una "ventana" en miniatura con botón de acento y el nombre.</summary>
    private Border CrearTarjeta(TemaVisual? t)
    {
        var clave = t?.Clave ?? CatalogoTemas.ClaveSistema;
        var nombre = t?.Nombre ?? "Acento de Windows";
        var descripcion = t?.Descripcion ?? "Usa tu color de acento y el modo de Windows, sin degradado.";

        Brush fondo = t is null
            ? (Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"]
            : Degradado(t);
        var textoColor = t is null ? null : new SolidColorBrush(t.Oscuro ? Colors.White : Windows.UI.Color.FromArgb(255, 0x1A, 0x1A, 0x1A));

        var muestra = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        var boton = new Border
        {
            CornerRadius = new CornerRadius(4), Padding = new Thickness(10, 3, 10, 3),
            Background = t is null ? (Brush)Application.Current.Resources["AccentFillColorDefaultBrush"] : new SolidColorBrush(Ui.Color(t.Relleno.Hex)),
            Child = new TextBlock
            {
                Text = "Aceptar", FontSize = 12,
                Foreground = t is null ? (Brush)Application.Current.Resources["TextOnAccentFillColorPrimaryBrush"] : new SolidColorBrush(Ui.Color(t.TextoRelleno.Hex)),
            },
        };
        muestra.Children.Add(boton);
        if (t is not null)
            muestra.Children.Add(new TextBlock { Text = "enlace", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Ui.Color(t.TextoAcento.Hex)) });

        var vidrio = new Border
        {
            Margin = new Thickness(12, 12, 12, 0), Padding = new Thickness(10), CornerRadius = new CornerRadius(6), Height = 52,
            Background = t is null
                ? (Brush)Application.Current.Resources["LayerFillColorDefaultBrush"]
                : new SolidColorBrush(t.Oscuro ? Windows.UI.Color.FromArgb(90, 0, 0, 0) : Windows.UI.Color.FromArgb(150, 255, 255, 255)),
            Child = muestra,
        };

        var textos = new StackPanel { Margin = new Thickness(12, 8, 12, 10), Spacing = 2 };
        var titulo = new TextBlock { Text = nombre, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        var detalle = new TextBlock { Text = descripcion, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, Opacity = 0.85 };
        if (textoColor is not null) { titulo.Foreground = textoColor; detalle.Foreground = textoColor; }
        textos.Children.Add(titulo);
        textos.Children.Add(detalle);

        var contenido = new StackPanel();
        contenido.Children.Add(vidrio);
        contenido.Children.Add(textos);

        var tarjeta = new Border
        {
            CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(2),
            BorderBrush = new SolidColorBrush(Colors.Transparent), Background = fondo, Child = contenido,
        };
        ToolTipService.SetToolTip(tarjeta, descripcion);

        // Botón invisible encima: así la tarjeta se puede elegir con teclado (Tab + Enter) y lectores de pantalla.
        var elegir = new Button
        {
            Content = tarjeta, Padding = new Thickness(0), Background = new SolidColorBrush(Colors.Transparent),
            BorderThickness = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Stretch,
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(elegir, $"Tema {nombre}. {descripcion}");
        elegir.Click += (_, _) =>
        {
            _ventana.AplicarTemaVisual(clave);
            Marcar(clave);
            Servicios.Avisar($"Tema «{nombre}» aplicado.");
        };
        _tarjetas.Add((clave, tarjeta));
        return new Border { Child = elegir };
    }

    private void Marcar(string clave)
    {
        var acento = (Brush)Application.Current.Resources["AccentFillColorDefaultBrush"];
        foreach (var (c, tarjeta) in _tarjetas)
            tarjeta.BorderBrush = string.Equals(c, clave, StringComparison.OrdinalIgnoreCase) ? acento : new SolidColorBrush(Colors.Transparent);
        var conColores = CatalogoTemas.Buscar(clave) is not null;
        _modo.IsEnabled = !conColores;
        _notaModo.Text = conColores ? "Este tema ya define si la app es clara u oscura. Elige «Acento de Windows» para escoger el modo tú." : string.Empty;
        _notaModo.Visibility = conColores ? Visibility.Visible : Visibility.Collapsed;
    }

    private static LinearGradientBrush Degradado(TemaVisual t)
    {
        var d = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, 1) };
        var colores = t.Degradado;
        for (var i = 0; i < colores.Count; i++)
            d.GradientStops.Add(new GradientStop { Color = Ui.Color(colores[i]), Offset = i / (double)Math.Max(1, colores.Count - 1) });
        return d;
    }
}
