using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PersonalizaWindows.Core.Apariencia;
using PersonalizaWindows.Core.Equipo;
using PersonalizaWindows.Core.Fondos;
using PersonalizaWindows.Core.Localizacion;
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
    private readonly StackPanel _propias = new() { Spacing = 8 };
    private readonly GridView _galeria = new() { SelectionMode = ListViewSelectionMode.Single };
    private readonly Dictionary<string, Border> _insignias = [];

    public EstiloPagina()
    {
        InitializeComponent();
        Cuerpo.Children.Add(Ui.Titulo("Elige una plantilla"));
        Cuerpo.Children.Add(Ui.Parrafo("Cada plantilla junta fondo animado, widgets, terminal y colores pensados para un tipo de usuario. " +
            "Al elegirla se rellenan los siguientes pasos; después puedes cambiar lo que quieras."));

        var galeria = _galeria;
        foreach (var p in CatalogoPlantillas.Todas) galeria.Items.Add(CrearTarjeta(p));
        Cuerpo.Children.Add(galeria);
        Ui.AdaptarGaleria(galeria, 240, (tarjeta, ancho) => { tarjeta.Width = ancho; tarjeta.Height = Math.Round(ancho * 170 / 260); });
        Cuerpo.Children.Add(_detalle);

        Cuerpo.Children.Add(Ui.Subtitulo("Mis plantillas"));
        Cuerpo.Children.Add(Ui.Parrafo("Guarda tu combinación (fondo, widgets, terminal, Windows, Linux y tema de la app) para volver a ella " +
                                       "con un clic o compartirla como archivo .wolfcore.json."));
        var acciones = new PanelFlujo();
        var guardar = new Button { Content = "Guardar lo elegido como plantilla" };
        guardar.Click += async (_, _) => await GuardarActualAsync();
        var importar = new Button { Content = "Importar…" };
        importar.Click += async (_, _) => await ImportarAsync();
        acciones.Children.Add(guardar);
        acciones.Children.Add(importar);
        Cuerpo.Children.Add(acciones);
        Cuerpo.Children.Add(_propias);
        CargarPropias();
        _ = MarcarRecomendadaAsync();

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
            Servicios.PlantillaPropiaElegida = null;
            Servicios.FondoElegido = CatalogoPlantillas.Aplicar(p, Servicios.OpcionesTerminal, Servicios.OpcionesWindows,
                Servicios.SkinsElegidas, Servicios.OpcionesAvanzadas);
            SeguirTema(CatalogoTemas.ParaPlantilla(p.Nombre)?.Clave);
            Servicios.Avisar($"Plantilla «{p.Nombre}» elegida: los siguientes pasos ya vienen rellenados.");
            MostrarDetalle(p);
        };
    }

    private UIElement CrearTarjeta(Plantilla p)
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
        var insignia = Ui.Etiqueta("★ Recomendada para tu equipo");
        insignia.Margin = new Thickness(10);
        insignia.VerticalAlignment = VerticalAlignment.Top;
        insignia.Visibility = Visibility.Collapsed;
        capa.Children.Add(insignia);
        _insignias[p.Nombre] = insignia;
        var tarjeta = new Border { Width = 260, Height = 170, CornerRadius = new CornerRadius(8), Background = Ui.Degradado(p.ColorDesde, p.ColorHasta), Child = capa };
        AutomationPropertiesHelper.Nombre(tarjeta, $"Plantilla {p.Nombre}. {p.ParaQuien}"); // el elemento de la galería es el Border
        return tarjeta;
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
            vistas.Children.Add(Pieza($"Fondo: {f.Nombre}", Ui.ConAlternativa(img, Ui.SinVista(f.Nombre, "\uE91B"))));
        }
        foreach (var s in p.Skins.Select(CatalogoSkins.Buscar))
        {
            UIElement contenido = s.VistaPrevia is { } url
                ? Ui.ConAlternativa(Ui.ImagenWeb(url, 480), Ui.SinVista(s.Nombre, "\uE7F4"))
                : Ui.SinVista(s.Nombre, "\uE7F4");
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

    private static void SeguirTema(string? clave)
    {
        if (clave is null || Servicios.Ventana is not { } v || !v.Preferencias.TemaSiguePlantilla) return;
        v.AplicarTemaVisual(clave);
    }

    /// <summary>Marca con una estrella la plantilla que mejor va con el hardware de este equipo.</summary>
    private async Task MarcarRecomendadaAsync()
    {
        if (Servicios.ModoCaptura) { Mostrar("Gamer / Neón"); return; }
        var info = await Servicios.InfoEquipoAsync();
        if (info is null) return;
        Mostrar(Recomendador.Analizar(info, Servicios.Edicion).Plantilla);

        void Mostrar(string nombre)
        {
            if (_insignias.TryGetValue(nombre, out var b)) b.Visibility = Visibility.Visible;
        }
    }

    // ---------- Plantillas propias ----------

    private void CargarPropias()
    {
        _propias.Children.Clear();
        var lista = Servicios.Plantillas.Listar();
        if (lista.Count == 0)
        {
            _propias.Children.Add(Ui.Parrafo("Aún no tienes plantillas propias. Elige una de arriba, ajusta los pasos a tu gusto y vuelve aquí para guardarla."));
            return;
        }
        foreach (var p in lista) _propias.Children.Add(CrearFilaPropia(p));
    }

    private UIElement CrearFilaPropia(PlantillaPropia p)
    {
        var fila = new Grid { ColumnSpacing = 14 };
        fila.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
        fila.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        fila.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        fila.Children.Add(new Border { Width = 56, Height = 56, CornerRadius = new CornerRadius(8), Background = Ui.Degradado(p.ColorDesde, p.ColorHasta) });

        var textos = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2 };
        textos.Children.Add(new TextBlock { Text = p.Nombre, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        var resumen = new List<string>();
        if (p.Fondo is { } f) resumen.Add($"Fondo {CatalogoFondos.Buscar(f).Nombre}");
        if (p.Skins.Count > 0) resumen.Add($"{p.Skins.Count} widget(s)");
        resumen.Add($"terminal {TemasOhMyPosh.Todos.First(t => t.Id == p.TemaOhMyPosh).Nombre}");
        if (p.Wsl) resumen.Add($"Linux {p.Distro}");
        if (CatalogoTemas.Buscar(p.TemaApp) is { } tema) resumen.Add($"tema {tema.Nombre}");
        textos.Children.Add(Ui.Parrafo(string.IsNullOrWhiteSpace(p.Descripcion) ? string.Join(" · ", resumen) : $"{p.Descripcion}\n{string.Join(" · ", resumen)}"));
        Grid.SetColumn(textos, 1);
        fila.Children.Add(textos);

        var botones = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        var usar = new Button { Content = "Usar" };
        usar.Click += (_, _) => UsarPropia(p);
        var mas = new DropDownButton { Content = "Más", };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(mas, $"Más acciones para {p.Nombre}");
        var menu = new MenuFlyout();
        void Opcion(string texto, string icono, Func<Task> accion)
        {
            var item = new MenuFlyoutItem { Text = texto, Icon = new FontIcon { Glyph = icono } };
            item.Click += async (_, _) =>
            {
                try { await accion(); }
                catch (Exception ex) { Servicios.Registrar("Plantilla: " + ex); Servicios.Avisar($"⚠ {texto}: {ex.Message}"); }
            };
            menu.Items.Add(item);
        }
        Opcion("Editar nombre y colores", "\uE70F", () => EditarAsync(p));
        Opcion("Actualizar con lo elegido ahora", "\uE72C", () => ActualizarAsync(p));
        Opcion("Duplicar", "\uE8C8", () => { Servicios.Plantillas.Duplicar(p.Id); CargarPropias(); return Task.CompletedTask; });
        Opcion("Exportar…", "\uEDE1", () => ExportarAsync(p));
        menu.Items.Add(new MenuFlyoutSeparator());
        Opcion("Eliminar", "\uE74D", () => EliminarAsync(p));
        mas.Flyout = menu;
        botones.Children.Add(usar);
        botones.Children.Add(mas);
        Grid.SetColumn(botones, 2);
        fila.Children.Add(botones);
        return Ui.Tarjeta(fila);
    }

    private void UsarPropia(PlantillaPropia p)
    {
        _galeria.SelectedIndex = -1;
        Servicios.EstiloElegido = p.Nombre;
        Servicios.PlantillaPropiaElegida = p.Id;
        Servicios.FondoElegido = p.Aplicar(Servicios.OpcionesTerminal, Servicios.OpcionesWindows, Servicios.SkinsElegidas, Servicios.OpcionesAvanzadas);
        // Cursores y estilos de Windows van al Resumen, para aplicarlos con todo lo demás.
        Servicios.CursoresPendientes = p.Cursores;
        if (Enum.TryParse<PersonalizaWindows.Core.Cursores.TamanoCursor>(p.TamanoCursores, out var tamano)) Servicios.TamanoCursores = tamano;
        Servicios.WindhawkPendientes.Clear();
        foreach (var w in p.EstilosWindhawk ?? []) if (!Servicios.EstilosWindhawkActivos.Contains(w)) Servicios.WindhawkPendientes.Add(w);
        SeguirTema(p.TemaApp);
        _detalle.Children.Clear();
        _detalle.Children.Add(Ui.Subtitulo($"Usando: {p.Nombre}"));
        _detalle.Children.Add(Ui.Parrafo("Los siguientes pasos ya vienen con tu plantilla. Pulsa Siguiente para revisarlos."));
        Servicios.Avisar($"Plantilla propia «{p.Nombre}» aplicada.");
    }

    private PlantillaPropia Actual(string nombre) => PlantillaPropia.Desde(nombre, Servicios.OpcionesTerminal, Servicios.OpcionesWindows,
        Servicios.SkinsElegidas, Servicios.OpcionesAvanzadas, Servicios.FondoElegido, Servicios.Ventana?.Preferencias.TemaVisual,
        Servicios.PlantillaPropiaElegida is null ? Servicios.EstiloElegido : null,
        Servicios.CursoresActivos?.Id ?? Servicios.CursoresPendientes, Servicios.TamanoCursores.ToString(),
        Servicios.EstilosWindhawkActivos.Concat(Servicios.WindhawkPendientes).Distinct());

    private async Task GuardarActualAsync()
    {
        var nombre = Servicios.Plantillas.NombreLibre(Servicios.EstiloElegido is { } e ? $"Mi {e}" : "Mi plantilla");
        var nueva = await DialogoAsync("Guardar como plantilla", Actual(nombre));
        if (nueva is null) return;
        if (Guardar(nueva)) Servicios.Avisar($"Plantilla «{nueva.Nombre}» guardada.");
    }

    private async Task EditarAsync(PlantillaPropia p)
    {
        var editada = await DialogoAsync("Editar plantilla", p);
        if (editada is not null && Guardar(editada)) Servicios.Avisar("Cambios guardados.");
    }

    private async Task ActualizarAsync(PlantillaPropia p)
    {
        if (!await Ui.ConfirmarAsync(XamlRoot, $"¿Actualizar «{p.Nombre}»?",
                "Se guardará lo que tienes elegido ahora en todos los pasos, manteniendo el nombre y los colores.", "Actualizar")) return;
        var actual = Actual(p.Nombre) with { Id = p.Id, Descripcion = p.Descripcion, ColorDesde = p.ColorDesde, ColorHasta = p.ColorHasta };
        if (Guardar(actual)) Servicios.Avisar($"«{p.Nombre}» actualizada.");
    }

    private async Task EliminarAsync(PlantillaPropia p)
    {
        if (!await Ui.ConfirmarAsync(XamlRoot, $"¿Eliminar «{p.Nombre}»?", "Si la exportaste, podrás importarla de nuevo.", "Eliminar")) return;
        Servicios.Plantillas.Eliminar(p.Id);
        CargarPropias();
    }

    private bool Guardar(PlantillaPropia p)
    {
        try
        {
            Servicios.Plantillas.Guardar(p);
            CargarPropias();
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            Servicios.Avisar($"No se pudo guardar: {ex.Message}");
            return false;
        }
    }

    private async Task ExportarAsync(PlantillaPropia p)
    {
        if (Servicios.Ventana is not { } ventana) return;
        var selector = new Microsoft.Windows.Storage.Pickers.FileSavePicker(ventana.AppWindow.Id)
        {
            SuggestedFileName = string.Concat(p.Nombre.Split(Path.GetInvalidFileNameChars())) + ".wolfcore",
        };
        selector.FileTypeChoices.Add("Plantilla de WolfCore Engine", [".json"]);
        var archivo = await selector.PickSaveFileAsync();
        if (archivo is null) return;
        var ruta = archivo.Path.EndsWith(AlmacenPlantillas.Extension, StringComparison.OrdinalIgnoreCase)
            ? archivo.Path : Path.ChangeExtension(archivo.Path, null) + AlmacenPlantillas.Extension;
        try
        {
            Servicios.Plantillas.Exportar(p, ruta);
            Servicios.Avisar($"Exportada en {ruta}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Servicios.Avisar($"No se pudo exportar: {ex.Message}");
        }
    }

    private async Task ImportarAsync()
    {
        if (Servicios.Ventana is not { } ventana) return;
        var selector = new Microsoft.Windows.Storage.Pickers.FileOpenPicker(ventana.AppWindow.Id);
        selector.FileTypeFilter.Add(".json");
        var archivo = await selector.PickSingleFileAsync();
        if (archivo is null) return;
        try
        {
            var p = Servicios.Plantillas.Importar(archivo.Path);
            CargarPropias();
            Servicios.Avisar($"Plantilla «{p.Nombre}» importada.");
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            await Ui.InformarAsync(XamlRoot, "No se pudo importar", ex.Message);
        }
    }

    /// <summary>Diálogo para nombre, descripción, colores y tema de la app. Devuelve null si se cancela.</summary>
    private async Task<PlantillaPropia?> DialogoAsync(string titulo, PlantillaPropia p)
    {
        var nombre = new TextBox { Header = "Nombre", Text = p.Nombre, MaxLength = 40 };
        var descripcion = new TextBox { Header = "Descripción (opcional)", Text = p.Descripcion, MaxLength = 200, AcceptsReturn = false };
        // Un solo selector (cabe entero en el diálogo) y un interruptor para elegir qué extremo del degradado se edita.
        var desde = Ui.Color(p.ColorDesde);
        var hasta = Ui.Color(p.ColorHasta);
        var selector = new ColorPicker { Color = desde, IsAlphaEnabled = false, IsMoreButtonVisible = false, ColorSpectrumShape = ColorSpectrumShape.Ring, IsColorChannelTextInputVisible = false };
        var extremo = new RadioButtons { Header = "Editar", MaxColumns = 2, SelectedIndex = 0, Items = { "Color inicial", "Color final" } };
        var muestra = new Border { Height = 40, CornerRadius = new CornerRadius(8), Background = Ui.Degradado(p.ColorDesde, p.ColorHasta) };
        var cambiando = false;
        extremo.SelectionChanged += (_, _) => { cambiando = true; selector.Color = extremo.SelectedIndex == 0 ? desde : hasta; cambiando = false; };
        selector.ColorChanged += (_, e) =>
        {
            if (cambiando) return;
            if (extremo.SelectedIndex == 0) desde = e.NewColor; else hasta = e.NewColor;
            muestra.Background = Ui.Degradado(Hex(desde), Hex(hasta));
        };

        var temas = new ComboBox { Header = "Tema de la app", HorizontalAlignment = HorizontalAlignment.Stretch };
        temas.Items.Add(new ComboBoxItem { Content = "Acento de Windows", Tag = CatalogoTemas.ClaveSistema });
        foreach (var t in CatalogoTemas.Todos) temas.Items.Add(new ComboBoxItem { Content = t.Nombre, Tag = t.Clave });
        temas.SelectedIndex = Math.Max(0, CatalogoTemas.Todos.ToList().FindIndex(t => t.Clave == p.TemaApp) + 1);

        var error = Ui.SegunTema(new TextBlock { TextWrapping = TextWrapping.Wrap }, t => t.Foreground = Ui.Pincel("SystemFillColorCriticalBrush"));
        var colores = new StackPanel { Spacing = 8 };
        colores.Children.Add(extremo);
        colores.Children.Add(selector);

        var panel = new StackPanel { Spacing = 12, Width = 460 };
        panel.Children.Add(nombre);
        panel.Children.Add(descripcion);
        panel.Children.Add(temas);
        panel.Children.Add(muestra);
        panel.Children.Add(colores);
        panel.Children.Add(error);

        var dialogo = new ContentDialog
        {
            Title = Idiomas.T(titulo), Content = new ScrollViewer { Content = panel, MaxHeight = 560 },
            PrimaryButtonText = Idiomas.T("Guardar"), CloseButtonText = Idiomas.T("Cancelar"), DefaultButton = ContentDialogButton.Primary, XamlRoot = XamlRoot,
            RequestedTheme = Ui.TemaActual,
        };
        Traduccion.Aplicar(panel); // encabezados de los campos (el diálogo no está dentro de la página)
        PlantillaPropia? resultado = null;
        dialogo.PrimaryButtonClick += (_, e) =>
        {
            var clave = (temas.SelectedItem as ComboBoxItem)?.Tag as string;
            var candidata = p with
            {
                Nombre = nombre.Text.Trim(), Descripcion = descripcion.Text.Trim(),
                ColorDesde = Hex(desde), ColorHasta = Hex(hasta),
                TemaApp = CatalogoTemas.Buscar(clave)?.Clave,
            };
            var problemas = candidata.Validar();
            if (problemas.Count > 0)
            {
                error.Text = string.Join(" ", problemas);
                e.Cancel = true;
                return;
            }
            resultado = candidata;
        };
        await dialogo.ShowAsync();
        return resultado;
    }

    private static string Hex(Windows.UI.Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    private static UIElement Pieza(string titulo, UIElement contenido)
    {
        var panel = new StackPanel { Spacing = 4, Width = 240 };
        panel.Children.Add(Ui.Marco(contenido, 135));
        panel.Children.Add(Ui.Parrafo(titulo));
        return panel;
    }
}
