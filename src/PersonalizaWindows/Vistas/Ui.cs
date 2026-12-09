using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using PersonalizaWindows.Core.Localizacion;
using PersonalizaWindows.Core.Modelos;

namespace PersonalizaWindows.Vistas;

/// <summary>Piezas de interfaz que se repiten en varias pantallas.</summary>
internal static class Ui
{
    /// <summary>Claro u oscuro, según lo que se ve ahora en la ventana (no el modo de Windows).</summary>
    public static ElementTheme TemaActual => Servicios.Ventana?.TemaActual
        ?? (Application.Current.RequestedTheme == ApplicationTheme.Dark ? ElementTheme.Dark : ElementTheme.Light);

    /// <summary>
    /// Pincel de WinUI del modo que se ve en la ventana. <c>Application.Current.Resources[clave]</c> devuelve siempre el del
    /// modo de Windows: con Windows oscuro y un tema claro daba texto blanco y tarjetas oscuras. Los pinceles de acento
    /// (propios de la app, iguales en los dos modos) se devuelven tal cual.
    /// </summary>
    public static Brush Pincel(string clave)
    {
        var recursos = Application.Current.Resources;
        if (MainWindow.EsRecursoAcento(clave)) return (Brush)recursos[clave];
        var nombres = TemaActual == ElementTheme.Dark ? new[] { "Dark", "Default" } : new[] { "Light" };
        return BuscarEnTema(recursos, clave, nombres) as Brush ?? (Brush)recursos[clave];
    }

    private static object? BuscarEnTema(ResourceDictionary d, string clave, string[] nombres)
    {
        foreach (var n in nombres)
            if (d.ThemeDictionaries.TryGetValue(n, out var t) && t is ResourceDictionary td && td.TryGetValue(clave, out var v)) return v;
        foreach (var m in d.MergedDictionaries)
            if (BuscarEnTema(m, clave, nombres) is { } v) return v;
        return null;
    }

    /// <summary>
    /// Aplica <paramref name="pintar"/> ahora y cada vez que el elemento cambia de modo claro/oscuro
    /// (para colores puestos desde el código, que no se actualizan solos como un {ThemeResource}).
    /// </summary>
    public static T SegunTema<T>(T elemento, Action<T> pintar) where T : FrameworkElement
    {
        pintar(elemento);
        elemento.Loaded += (_, _) => pintar(elemento);
        elemento.ActualThemeChanged += (_, _) => pintar(elemento);
        return elemento;
    }

    public static TextBlock Titulo(string texto) => new()
    {
        Text = Idiomas.T(texto),
        Style = (Style)Application.Current.Resources["TitleTextBlockStyle"],
    };

    public static TextBlock Subtitulo(string texto) => new()
    {
        Text = Idiomas.T(texto),
        Style = (Style)Application.Current.Resources["SubtitleTextBlockStyle"],
        Margin = new Thickness(0, 8, 0, 0),
    };

    // Se usan estilos con ThemeResource (App.xaml) para que el cambio de tema se vea al instante.
    public static TextBlock Parrafo(string texto) => new()
    {
        Text = Idiomas.T(texto),
        Style = (Style)Application.Current.Resources["EstiloTextoSecundario"],
    };

    public static Border Tarjeta(UIElement contenido) => new()
    {
        Child = contenido,
        Style = (Style)Application.Current.Resources["EstiloTarjeta"],
    };

    /// <summary>Fila compacta al estilo de Configuración de Windows: texto a la izquierda, interruptor a la derecha.</summary>
    public static Grid Interruptor(string titulo, bool activo, Action<bool> alCambiar)
    {
        titulo = Idiomas.T(titulo);
        var interruptor = new ToggleSwitch { IsOn = activo, OnContent = string.Empty, OffContent = string.Empty, MinWidth = 0 };
        interruptor.Toggled += (_, _) => alCambiar(interruptor.IsOn);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(interruptor, titulo);

        var fila = new Grid { MinHeight = 40 };
        fila.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        fila.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        fila.Children.Add(new TextBlock { Text = titulo, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
        Grid.SetColumn(interruptor, 1);
        fila.Children.Add(interruptor);
        return fila;
    }

    /// <summary>Igual que <see cref="Interruptor(string, bool, Action{bool})"/>, y da el ToggleSwitch para poder desactivarlo.</summary>
    public static Grid Interruptor(string titulo, bool activo, Action<bool> alCambiar, out ToggleSwitch interruptor)
    {
        var fila = Interruptor(titulo, activo, alCambiar);
        interruptor = fila.Children.OfType<ToggleSwitch>().First();
        return fila;
    }

    /// <summary>Aviso con el estilo de Windows (InfoBar) que sigue el tema, sin botón de cerrar.</summary>
    public static InfoBar Aviso(string texto)
    {
        var aviso = new InfoBar { IsOpen = true, IsClosable = false };
        Estado(aviso, texto);
        return aviso;
    }

    /// <summary>
    /// Cambia el texto de un aviso. Un "✓" o "⚠" al principio se convierte en la severidad
    /// (Correcto o Advertencia) con su icono Fluent, así el estado no depende de un emoji ni solo del color.
    /// </summary>
    public static void Estado(InfoBar aviso, string texto)
    {
        texto = texto.Trim();
        (aviso.Severity, texto) = texto switch
        {
            _ when texto.StartsWith('✓') => (InfoBarSeverity.Success, texto[1..].TrimStart()),
            _ when texto.StartsWith('⚠') => (InfoBarSeverity.Warning, texto[1..].TrimStart()),
            _ => (InfoBarSeverity.Informational, texto),
        };
        aviso.Message = texto;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(aviso, aviso.Severity switch
        {
            InfoBarSeverity.Success => "Correcto: ",
            InfoBarSeverity.Warning => "Atención: ",
            _ => string.Empty,
        } + texto);
    }

    /// <summary>
    /// Galería que se adapta al ancho: calcula cuántas columnas caben con <paramref name="anchoMinimo"/>
    /// y estira cada tarjeta para llenar la fila (los GridViewItem dejan 4 px de margen a la derecha).
    /// </summary>
    public static void AdaptarGaleria(GridView galeria, double anchoMinimo, Action<FrameworkElement, double> ajustar)
    {
        const double margen = 4;
        galeria.SizeChanged += (_, e) =>
        {
            var disponible = e.NewSize.Width - galeria.Padding.Left - galeria.Padding.Right - 8;
            if (disponible <= 0) return;
            var columnas = Math.Max(1, (int)(disponible / (anchoMinimo + margen)));
            var ancho = Math.Floor(disponible / columnas - margen);
            foreach (var item in galeria.Items.OfType<FrameworkElement>()) ajustar(item, ancho);
        };
    }

    /// <summary>Casilla con texto que se ajusta en varias líneas.</summary>
    public static CheckBox Casilla(string texto, bool marcada, Action<bool> alCambiar)
    {
        var casilla = new CheckBox { Content = new TextBlock { Text = Idiomas.T(texto), TextWrapping = TextWrapping.Wrap }, IsChecked = marcada };
        casilla.Checked += (_, _) => alCambiar(true);
        casilla.Unchecked += (_, _) => alCambiar(false);
        return casilla;
    }

    /// <summary>Fila de enlaces a sitios para descargar a mano.</summary>
    public static UIElement Sitios(IEnumerable<SitioRecomendado> sitios)
    {
        var panel = new StackPanel { Spacing = 4 };
        foreach (var sitio in sitios)
        {
            // Se abren dentro de la app: lo que se descargue lo detecta la carpeta Descargas.
            var enlace = new HyperlinkButton { Content = $"{sitio.Nombre} · {sitio.ParaQue}" };
            var (nombre, url) = (sitio.Nombre, sitio.Url);
            enlace.Click += (_, _) => VentanaNavegador.Abrir(nombre, url);
            panel.Children.Add(enlace);
        }
        return panel;
    }

    public static string TextoFase(FaseInstalacion fase) => fase switch
    {
        FaseInstalacion.YaInstalada or FaseInstalacion.Completada => "✓ Instalado",
        FaseInstalacion.Error => "⚠ Error",
        FaseInstalacion.Pendiente => "Sin instalar",
        _ => "Trabajando…",
    };

    /// <summary>Imagen de una carpeta local (Assets). Se carga desde archivo porque la app no va empaquetada.</summary>
    public static Image ImagenLocal(string ruta, int anchoDecodificado = 640)
    {
        var imagen = new Image { Stretch = Stretch.UniformToFill };
        if (File.Exists(ruta)) _ = CargarAsync(imagen, ruta, anchoDecodificado);
        return imagen;
    }

    private static async Task CargarAsync(Image imagen, string ruta, int ancho)
    {
        try
        {
            // Ancho en píxeles lógicos: en pantallas al 150 % o 200 % se decodifica más grande y se ve nítido.
            var bmp = new BitmapImage { DecodePixelType = DecodePixelType.Logical, DecodePixelWidth = ancho };
            await using var archivo = File.OpenRead(ruta);
            await bmp.SetSourceAsync(archivo.AsRandomAccessStream());
            imagen.Source = bmp;
        }
        catch (Exception)
        {
            // Sin vista previa: se queda el fondo de la tarjeta.
        }
    }

    /// <summary>Imagen de internet (vista previa publicada por el autor o la fuente oficial).</summary>
    public static Image ImagenWeb(Uri url, int anchoDecodificado = 640) => new()
    {
        Stretch = Stretch.UniformToFill,
        Source = new BitmapImage(url) { DecodePixelType = DecodePixelType.Logical, DecodePixelWidth = anchoDecodificado },
    };

    /// <summary>
    /// Pone <paramref name="alternativa"/> debajo de la imagen y la quita cuando la imagen se abre. Si la imagen no carga
    /// (sin internet, enlace caído, archivo que falta), queda la alternativa en vez de un hueco vacío.
    /// </summary>
    public static Grid ConAlternativa(Image imagen, UIElement alternativa)
    {
        var capa = new Grid();
        capa.Children.Add(alternativa);
        capa.Children.Add(imagen);
        imagen.ImageOpened += (_, _) => alternativa.Visibility = Visibility.Collapsed;
        imagen.ImageFailed += (_, e) =>
        {
            imagen.Visibility = Visibility.Collapsed;
            Servicios.Registrar("Vista previa no disponible: " + e.ErrorMessage);
        };
        return capa;
    }

    /// <summary>
    /// Tarjeta para cuando no hay captura: degradado con un icono y el nombre, y opcionalmente un botón para ver la página
    /// del autor. Usa colores fijos (texto blanco sobre degradado oscuro) para leerse igual en temas claros y oscuros.
    /// </summary>
    public static Grid SinVista(string nombre, string glifo, string desde = "#2B3A55", string hasta = "#5A3D7A", Action? verPagina = null)
    {
        var capa = new Grid { Background = Degradado(desde, hasta) };
        var pila = new StackPanel { Spacing = 6, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Padding = new Thickness(8) };
        var blanco = new SolidColorBrush(Microsoft.UI.Colors.White);
        pila.Children.Add(new FontIcon { Glyph = glifo, FontSize = 28, Foreground = blanco, Opacity = 0.9 });
        pila.Children.Add(new TextBlock
        {
            Text = nombre, Foreground = blanco, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap,
        });
        if (verPagina is not null)
        {
            var ver = BotonAcento("Ver capturas en su página");
            ver.HorizontalAlignment = HorizontalAlignment.Center;
            ver.Click += (_, _) => verPagina();
            pila.Children.Add(ver);
        }
        capa.Children.Add(pila);
        return capa;
    }

    /// <summary>Marco con esquinas redondeadas para una vista previa.</summary>
    public static Border Marco(UIElement contenido, double alto, Brush? fondo = null)
    {
        var marco = new Border { Height = alto, CornerRadius = new CornerRadius(8), Background = fondo, Child = contenido };
        return fondo is null ? SegunTema(marco, m => m.Background = Pincel("CardBackgroundFillColorSecondaryBrush")) : marco;
    }

    /// <summary>Explica en una línea por qué falló un programa externo (mismo formato en toda la app).</summary>
    public static string TextoError(Core.Sistema.ResultadoProceso r) => r.CodigoSalida switch
    {
        Core.Sistema.ResultadoProceso.TiempoAgotado => string.IsNullOrWhiteSpace(r.Errores) ? "no respondió a tiempo y se cerró." : r.Errores.Trim(),
        Core.Sistema.ResultadoProceso.NoEncontrado => "no está instalado o no se pudo abrir.",
        Core.Sistema.ResultadoProceso.RequiereAdmin => "necesita permiso de administrador.",
        _ => string.IsNullOrWhiteSpace(r.Errores)
            ? $"terminó con código 0x{r.CodigoSalida:X8}."
            : $"{r.Errores.Trim().Split('\n')[0]} (código 0x{r.CodigoSalida:X8})",
    };

    /// <summary>Degradado de dos colores #RRGGBB.</summary>
    public static LinearGradientBrush Degradado(string desde, string hasta)
    {
        var d = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, 1) };
        d.GradientStops.Add(new GradientStop { Color = Color(desde), Offset = 0 });
        d.GradientStops.Add(new GradientStop { Color = Color(hasta), Offset = 1 });
        return d;
    }

    public static Windows.UI.Color Color(string hex) => Windows.UI.Color.FromArgb(255,
        Convert.ToByte(hex.Substring(1, 2), 16), Convert.ToByte(hex.Substring(3, 2), 16), Convert.ToByte(hex.Substring(5, 2), 16));

    /// <summary>Etiqueta pequeña (p. ej. "4K").</summary>
    public static Border Etiqueta(string texto) => new()
    {
        CornerRadius = new CornerRadius(4),
        Padding = new Thickness(6, 2, 6, 2),
        Background = Pincel("AccentFillColorDefaultBrush"),
        HorizontalAlignment = HorizontalAlignment.Left,
        Child = new TextBlock
        {
            Text = texto, FontSize = 11,
            Foreground = Pincel("TextOnAccentFillColorPrimaryBrush"),
        },
    };

    public static Button BotonAcento(string texto) => new()
    {
        Content = Idiomas.T(texto),
        Style = (Style)Application.Current.Resources["AccentButtonStyle"],
    };

    /// <summary>Pide confirmación con un diálogo. Devuelve true si el usuario acepta.</summary>
    public static async Task<bool> ConfirmarAsync(XamlRoot raiz, string titulo, string mensaje, string aceptar)
    {
        var dialogo = new ContentDialog
        {
            // Los diálogos no están dentro de la página, así que la traducción automática de la pantalla no los alcanza.
            Title = Idiomas.T(titulo),
            Content = new TextBlock { Text = Idiomas.T(mensaje), TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = Idiomas.T(aceptar),
            CloseButtonText = Idiomas.T("Cancelar"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = raiz,
            RequestedTheme = TemaActual, // los diálogos no heredan el tema de la ventana: irían con el de Windows
            Style = (Style)Application.Current.Resources["DefaultContentDialogStyle"],
        };
        return await dialogo.ShowAsync() == ContentDialogResult.Primary;
    }

    /// <summary>Aviso con un solo botón (errores que el usuario debe leer).</summary>
    public static async Task InformarAsync(XamlRoot raiz, string titulo, string mensaje)
    {
        var dialogo = new ContentDialog
        {
            Title = Idiomas.T(titulo),
            Content = new TextBlock { Text = Idiomas.T(mensaje), TextWrapping = TextWrapping.Wrap },
            CloseButtonText = Idiomas.T("Entendido"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = raiz,
            RequestedTheme = TemaActual, // los diálogos no heredan el tema de la ventana: irían con el de Windows
            Style = (Style)Application.Current.Resources["DefaultContentDialogStyle"],
        };
        await dialogo.ShowAsync();
    }
}
