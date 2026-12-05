using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PersonalizaWindows.Core.Apariencia;
using PersonalizaWindows.Core.Equipo;
using PersonalizaWindows.Core.Modelos;

namespace PersonalizaWindows.Vistas;

/// <summary>Paso 1: presenta la app, analiza el equipo para recomendar y revisa qué herramientas ya están instaladas.</summary>
public sealed partial class BienvenidaPagina : Page
{
    private readonly StackPanel _equipo = new() { Spacing = 12 };

    public BienvenidaPagina()
    {
        InitializeComponent();
        Cuerpo.Children.Add(Ui.Titulo("Te damos la bienvenida a WolfCore Engine"));
        Cuerpo.Children.Add(Ui.Parrafo(
            "Deja tu escritorio a tu gusto en pocos minutos. Este asistente instala y configura fondos animados (Lively), " +
            "widgets (Rainmeter), mods de la barra (Windhawk), una terminal con efecto vidrio, Linux y los ajustes de Windows, " +
            "sin salir de esta ventana. Cada paso trae una opción recomendada y puedes saltar lo que no quieras. " +
            "Cambia los colores de la app con «Apariencia», arriba a la derecha."));

        Cuerpo.Children.Add(Ui.Subtitulo("Tu equipo"));
        _equipo.Children.Add(new ProgressRing { IsActive = true, Width = 24, Height = 24, HorizontalAlignment = HorizontalAlignment.Left });
        _equipo.Children.Add(Ui.Parrafo("Revisando procesador, memoria, gráfica, pantalla y disco… (solo lectura, no cambia nada)"));
        Cuerpo.Children.Add(Ui.Tarjeta(_equipo));
        _ = MostrarEquipoAsync();

        Cuerpo.Children.Add(Ui.Subtitulo("Lo que ya tienes"));
        foreach (var herramienta in CatalogoHerramientas.Todas)
            Cuerpo.Children.Add(new TarjetaHerramienta(herramienta));
    }

    private async Task MostrarEquipoAsync()
    {
        try
        {
            await MostrarEquipoSinProtegerAsync();
        }
        catch (Exception ex)
        {
            _equipo.Children.Clear();
            _equipo.Children.Add(Ui.Parrafo("No se pudo mostrar el análisis del equipo: " + ex.Message));
            Servicios.Registrar(ex.ToString());
        }
    }

    private async Task MostrarEquipoSinProtegerAsync()
    {
        var info = await Servicios.InfoEquipoAsync();
        _equipo.Children.Clear();
        if (info is null)
        {
            _equipo.Children.Add(Ui.Parrafo("No se pudo leer el equipo. Puedes seguir igual: cada paso trae su opción recomendada."));
            return;
        }
        var d = Recomendador.Analizar(info, Servicios.Edicion);

        // Ficha técnica en dos columnas que se reacomodan si la ventana es estrecha.
        // Rejilla de dos columnas: cada fila toma la altura de su dato más largo (nada se corta).
        var ficha = new Grid { ColumnSpacing = 16 };
        ficha.ColumnDefinitions.Add(new ColumnDefinition());
        ficha.ColumnDefinitions.Add(new ColumnDefinition());
        void Dato(string icono, string titulo, string valor)
        {
            var i = ficha.Children.Count;
            if (i % 2 == 0) ficha.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var fila = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(0, 0, 0, 10) };
            Grid.SetRow(fila, i / 2);
            Grid.SetColumn(fila, i % 2);
            fila.Children.Add(new FontIcon { Glyph = icono, FontSize = 18, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 0, 0),
                Foreground = (Brush)Application.Current.Resources["AccentTextFillColorPrimaryBrush"] });
            var textos = new StackPanel { MaxWidth = 300 };
            textos.Children.Add(new TextBlock { Text = titulo, FontSize = 12, Opacity = 0.75 });
            textos.Children.Add(new TextBlock { Text = valor, TextWrapping = TextWrapping.Wrap });
            fila.Children.Add(textos);
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(fila, $"{titulo}: {valor}");
            ficha.Children.Add(fila);
        }
        Dato("", "Windows", $"{Sistema(info.Sistema)} · compilación {info.Build}{(info.EsArm ? " · ARM" : "")}");
        Dato("", "Procesador", $"{info.Procesador} ({info.Nucleos} núcleos, {info.Hilos} hilos)");
        Dato("", "Memoria", $"{info.RamGb:0.#} GB de RAM");
        Dato("", "Gráfica", info.Graficas.Count == 0 ? "No detectada"
            : string.Join(" + ", info.Graficas.Select(g => g.MemoriaGb is { } m && !g.Integrada ? $"{g.Nombre} ({m:0.#} GB)" : g.Nombre)));
        if (info.AnchoPantalla > 0) Dato("", "Pantalla", $"{info.AnchoPantalla} × {info.AltoPantalla}{(info.Pantalla4K ? " (4K)" : "")}");
        Dato("", "Disco del sistema", $"{info.DiscoLibreGb:0} GB libres de {info.DiscoTotalGb:0} GB");
        Dato("", "Virtualización", info.VirtualizacionLista ? "Activa (WSL y Sandbox pueden funcionar)" : "Apagada o no disponible");
        _equipo.Children.Add(ficha);

        // Veredicto y plantilla sugerida.
        var tema = CatalogoTemas.ParaPlantilla(d.Plantilla);
        var veredicto = new Grid { ColumnSpacing = 16, Padding = new Thickness(16), CornerRadius = new CornerRadius(8) };
        // Tarjeta con los colores del tema de la app (así no sale una tarjeta blanca en modo oscuro);
        // el tema sugerido se ve en una franja con su degradado a la izquierda.
        veredicto.Background = (Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"];
        veredicto.BorderBrush = tema is not null ? Ui.Degradado(tema.Degradado[0], tema.Degradado[^1])
            : (Brush)Application.Current.Resources["AccentFillColorDefaultBrush"];
        veredicto.BorderThickness = new Thickness(4, 0, 0, 0);
        Brush? textoVeredicto = null;
        veredicto.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        veredicto.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var textos = new StackPanel { Spacing = 4 };
        var resumen = new TextBlock { Text = d.Resumen, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
        if (textoVeredicto is not null) resumen.Foreground = textoVeredicto;
        textos.Children.Add(resumen);
        var sugerencia = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap, Opacity = 0.9,
            Text = $"Te sugerimos la plantilla «{d.Plantilla}» con el fondo {Core.Fondos.CatalogoFondos.Buscar(d.Fondo).Nombre}" +
                   (d.Videos4K ? ", y puedes usar videos 4K." : ", con fondos ligeros en vez de videos 4K.") +
                   (d.WslViable ? " Linux (WSL) funcionará bien." : string.Empty),
        };
        if (textoVeredicto is not null) sugerencia.Foreground = textoVeredicto;
        textos.Children.Add(sugerencia);
        veredicto.Children.Add(textos);
        var usar = Ui.BotonAcento("Usar lo recomendado");
        usar.VerticalAlignment = VerticalAlignment.Center;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(usar, $"Usar lo recomendado: plantilla {d.Plantilla}");
        usar.Click += (_, _) =>
        {
            Servicios.EstiloElegido = d.Plantilla;
            Servicios.PlantillaPropiaElegida = null;
            Servicios.FondoElegido = Recomendador.Aplicar(d, Servicios.OpcionesTerminal, Servicios.OpcionesWindows,
                Servicios.SkinsElegidas, Servicios.OpcionesAvanzadas);
            if (tema is not null && Servicios.Ventana is { } v && v.Preferencias.TemaSiguePlantilla) v.AplicarTemaVisual(tema.Clave);
            Servicios.Avisar($"Listo: plantilla «{d.Plantilla}» ajustada a tu equipo. Revisa cada paso con Siguiente.");
            Servicios.Asistente.Siguiente();
        };
        Grid.SetColumn(usar, 1);
        veredicto.Children.Add(usar);
        _equipo.Children.Add(veredicto);

        // Consejos.
        foreach (var c in d.Consejos)
        {
            var aviso = new InfoBar
            {
                Title = c.Titulo, Message = c.Detalle, IsOpen = true, IsClosable = false,
                Severity = c.Tipo switch { TipoConsejo.Aviso => InfoBarSeverity.Warning, TipoConsejo.Bien => InfoBarSeverity.Success, _ => InfoBarSeverity.Informational },
            };
            _equipo.Children.Add(aviso);
        }
    }

    /// <summary>"Microsoft Windows 11 Home" → "Windows 11 Home".</summary>
    private static string Sistema(string nombre) =>
        string.IsNullOrWhiteSpace(nombre) ? "Windows" : nombre.Replace("Microsoft ", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
}
