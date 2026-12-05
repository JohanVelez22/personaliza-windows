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

    /// <summary>Marco con esquinas redondeadas para una vista previa.</summary>
    public static Border Marco(UIElement contenido, double alto, Brush? fondo = null) => new()
    {
        Height = alto,
        CornerRadius = new CornerRadius(8),
        Background = fondo ?? (Brush)Application.Current.Resources["CardBackgroundFillColorSecondaryBrush"],
        Child = contenido,
    };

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
        Background = (Brush)Application.Current.Resources["AccentFillColorDefaultBrush"],
        HorizontalAlignment = HorizontalAlignment.Left,
        Child = new TextBlock
        {
            Text = texto, FontSize = 11,
            Foreground = (Brush)Application.Current.Resources["TextOnAccentFillColorPrimaryBrush"],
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
            Title = titulo,
            Content = mensaje,
            PrimaryButtonText = aceptar,
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = raiz,
            Style = (Style)Application.Current.Resources["DefaultContentDialogStyle"],
        };
        return await dialogo.ShowAsync() == ContentDialogResult.Primary;
    }

    /// <summary>Aviso con un solo botón (errores que el usuario debe leer).</summary>
    public static async Task InformarAsync(XamlRoot raiz, string titulo, string mensaje)
    {
        var dialogo = new ContentDialog
        {
            Title = titulo,
            Content = new TextBlock { Text = mensaje, TextWrapping = TextWrapping.Wrap },
            CloseButtonText = "Entendido",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = raiz,
            Style = (Style)Application.Current.Resources["DefaultContentDialogStyle"],
        };
        await dialogo.ShowAsync();
    }
}
