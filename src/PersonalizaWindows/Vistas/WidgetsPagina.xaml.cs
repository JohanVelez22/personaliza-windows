using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Rainmeter;

namespace PersonalizaWindows.Vistas;

/// <summary>Paso 4: instala Rainmeter y deja elegir skins famosas que se descargan e instalan aquí mismo.</summary>
public sealed partial class WidgetsPagina : Page
{
    public WidgetsPagina()
    {
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        Cuerpo.Children.Clear();
        Cuerpo.Children.Add(Ui.Titulo("Widgets"));
        Cuerpo.Children.Add(Ui.Parrafo("Rainmeter pone relojes, clima, música y uso del sistema sobre tu escritorio. " +
            "Elige skins: se descargan de la página de su autor y se activan solas."));
        Cuerpo.Children.Add(new TarjetaHerramienta(CatalogoHerramientas.Rainmeter));

        Cuerpo.Children.Add(Ui.Subtitulo("Skins famosas"));
        var galeria = new RejillaAdaptable { AnchoMinimo = 274 };
        foreach (var skin in CatalogoSkins.Todas)
            galeria.Children.Add(CrearTarjeta(skin));
        Cuerpo.Children.Add(galeria);

        Cuerpo.Children.Add(Ui.Subtitulo("¿Bajaste una skin de otro sitio?"));
        Cuerpo.Children.Add(Ui.Parrafo("Descarga el archivo .rmskin desde la página que quieras. La app lo detecta en tu carpeta " +
            "Descargas y te ofrece instalarlo, o puedes elegirlo tú:"));
        var elegir = new Button { Content = "Elegir archivo .rmskin…" };
        elegir.Click += async (_, _) => await ElegirArchivoAsync();
        Cuerpo.Children.Add(elegir);
        Cuerpo.Children.Add(Ui.Sitios(SitiosRecomendados.Widgets));
    }

    private static UIElement CrearTarjeta(SkinRainmeter skin)
    {
        var panel = new StackPanel { Spacing = 4 };
        panel.Children.Add(VistaPrevia(skin));
        var titulo = Ui.Subtitulo(skin.Nombre);
        titulo.Margin = new Thickness(0);
        panel.Children.Add(titulo);
        panel.Children.Add(Ui.Parrafo($"de {skin.Autor} · {skin.Estilo}"));
        var descripcion = Ui.Parrafo(skin.Descripcion);
        descripcion.Height = 60;
        descripcion.MaxLines = 3;
        descripcion.TextTrimming = TextTrimming.CharacterEllipsis;
        ToolTipService.SetToolTip(descripcion, skin.Descripcion);
        panel.Children.Add(descripcion);
        panel.Children.Add(Ui.Parrafo($"Licencia: {skin.Licencia}"));

        var estado = Ui.Parrafo(string.Empty);
        var barra = new ProgressBar { Visibility = Visibility.Collapsed };
        var botones = new PanelFlujo { Margin = new Thickness(0, 6, 0, 0) };

        if (skin.DescargaDirecta)
        {
            var instalar = new Button { Content = "Instalar" };
            var elegida = Ui.Casilla("Incluir en «Aplicar todo»", Servicios.SkinsElegidas.Contains(skin.Clave), marcada =>
            {
                if (marcada) Servicios.SkinsElegidas.Add(skin.Clave); else Servicios.SkinsElegidas.Remove(skin.Clave);
            });
            instalar.Click += async (_, _) =>
            {
                instalar.IsEnabled = false;
                barra.Visibility = Visibility.Visible;
                barra.IsIndeterminate = true;
                estado.Text = "Preparando…";
                estado.Text = await InstalarSkinAsync(skin, new Progress<double>(p =>
                {
                    barra.IsIndeterminate = false;
                    barra.Value = p;
                    estado.Text = $"Descargando… {p:0}%";
                }));
                barra.Visibility = Visibility.Collapsed;
                instalar.IsEnabled = true;
            };
            botones.Children.Add(instalar);
            panel.Children.Add(botones);
            panel.Children.Add(elegida);
        }
        else
        {
            var abrir = new HyperlinkButton { Content = "Abrir su página para descargar" };
            abrir.Click += (_, _) => VentanaNavegador.Abrir(skin.Nombre, skin.Pagina);
            botones.Children.Add(abrir);
            panel.Children.Add(botones);
        }

        panel.Children.Add(barra);
        panel.Children.Add(estado);
        var tarjeta = Ui.Tarjeta(panel);
        // El espacio entre tarjetas lo pone la rejilla adaptable.
        return tarjeta;
    }

    /// <summary>
    /// Captura del autor. Si no publicó una, o no carga (sin internet, enlace caído), queda una tarjeta con el nombre
    /// y un botón para ver sus capturas en su página, aquí dentro.
    /// </summary>
    internal static FrameworkElement VistaPrevia(SkinRainmeter skin, double alto = 150)
    {
        var (desde, hasta) = ColoresEstilo(skin.Estilo);
        var alternativa = Ui.SinVista(skin.Nombre, "\uE7F4", desde, hasta, () => VentanaNavegador.Abrir(skin.Nombre, skin.Pagina)); // TVMonitor
        FrameworkElement contenido = alternativa;
        if (skin.VistaPrevia is { } url)
        {
            contenido = Ui.ConAlternativa(Ui.ImagenWeb(url, 560), alternativa);
            ToolTipService.SetToolTip(contenido, new Image { Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(url), MaxWidth = 900 });
        }
        var marco = Ui.Marco(contenido, alto);
        marco.Margin = new Thickness(0, 0, 0, 6);
        return marco;
    }

    /// <summary>Degradado de la tarjeta sin captura, según el tipo de usuario de la skin.</summary>
    private static (string, string) ColoresEstilo(string estilo) => estilo switch
    {
        "Gamer / Neón" => ("#3A0066", "#00334D"),
        "Productivo" => ("#0F3A6B", "#1F5F8B"),
        "Minimalista" => ("#1F1F1F", "#3A3A3A"),
        "Estilo macOS" => ("#3B5BA5", "#7A5BA5"),
        _ => ("#2B3A55", "#5A3D7A"),
    };

    /// <summary>Instala Rainmeter si falta y luego la skin. Devuelve el texto para mostrar.</summary>
    internal static async Task<string> InstalarSkinAsync(SkinRainmeter skin, IProgress<double>? progreso)
    {
        await Servicios.AsegurarOriginalAsync();
        if (!await AsegurarRainmeterAsync()) return "Primero hay que instalar Rainmeter (falló, revisa arriba).";
        try
        {
            var r = await Servicios.Skins.InstalarDelCatalogoAsync(skin, progreso);
            Servicios.Avisar($"{skin.Nombre} instalada y activada.");
            return $"✓ Instalada y activada ({string.Join(", ", r.Carpetas)}).";
        }
        catch (Exception ex)
        {
            return $"⚠ {ex.Message}";
        }
    }

    internal static async Task<bool> AsegurarRainmeterAsync()
    {
        if (await Servicios.Instalador.EstaInstaladaAsync(CatalogoHerramientas.Rainmeter)) return true;
        var estado = await Servicios.InstalarAsync(CatalogoHerramientas.Rainmeter);
        return estado.Fase is FaseInstalacion.Completada or FaseInstalacion.YaInstalada;
    }

    private static async Task ElegirArchivoAsync()
    {
        if (Servicios.Ventana is not { } ventana) return;
        var selector = new Microsoft.Windows.Storage.Pickers.FileOpenPicker(ventana.AppWindow.Id);
        selector.FileTypeFilter.Add(".rmskin");
        var archivo = await selector.PickSingleFileAsync();
        if (archivo is not null) await ventana.InstalarRmskinAsync(archivo.Path);
    }
}
