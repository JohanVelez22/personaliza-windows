using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PersonalizaWindows.Core.Apariencia;
using PersonalizaWindows.Core.Asistente;
using PersonalizaWindows.Core.Localizacion;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Vistas;

namespace PersonalizaWindows;

public sealed partial class MainWindow : Window
{
    private readonly AsistenteGuiado _asistente = Servicios.Asistente;
    private readonly Preferencias _preferencias = Preferencias.Cargar();

    public MainWindow()
    {
        Idiomas.Actual = _preferencias.Idioma ?? Idiomas.Sugerido(System.Globalization.CultureInfo.CurrentUICulture.Name);
        PrepararPinceles();
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(BarraTitulo);
        AjustarTamanoInicial();
        AppWindow.SetIcon(Path.Combine(Servicios.CarpetaAssets, "icono.ico"));

        Servicios.Ventana = this;
        AplicarTema(_preferencias.Tema);
        AplicarFondo(_preferencias.Fondo);
        AplicarTemaVisual(_preferencias.TemaVisual, guardar: false);
        var logo = Ui.ImagenLocal(Path.Combine(Servicios.CarpetaAssets, "logo-mosaico.png"), 64);
        logo.Stretch = Stretch.Uniform;
        MarcoLogo.Child = logo;
        Raiz.ActualThemeChanged += (_, _) =>
        {
            AjustarBotonesVentana();
            if (_temaVisual is null) PintarAcentoDelSistema(); // con el acento de Windows, los tonos cambian con el modo
            PintarEstadosPasos(); // los títulos de los pasos llevan colores puestos desde el código
        };

        foreach (var paso in _asistente.Pasos)
            ListaPasos.Items.Add(CrearElementoPaso(paso));
        TraducirVentana();
        // Cada pantalla se traduce al cargarse, y otra vez un momento después (galerías que se llenan al llegar los datos).
        Contenido.Navigated += (_, e) =>
        {
            if (e.Content is not FrameworkElement pagina) return;
            pagina.Loaded += (_, _) =>
            {
                Traduccion.Aplicar(pagina);
                var t = DispatcherQueue.CreateTimer();
                t.Interval = TimeSpan.FromMilliseconds(1200);
                t.IsRepeating = false;
                t.Tick += (_, _) => { if (pagina.IsLoaded) Traduccion.Aplicar(pagina); };
                t.Start();
            };
        };
        _asistente.Cambio += (_, _) => MostrarPasoActual();

        // La barra inferior solo informa de lo que está pasando ahora (descargas, instalaciones, errores).
        // Ventana estrecha (portátil pequeño o media pantalla): la barra de pasos queda solo con los números.
        Raiz.SizeChanged += (_, e) => AjustarBarraPasos(e.NewSize.Width);

        Servicios.EstadoCambio += (_, estado) =>
        {
            if (estado.Fase is not (FaseInstalacion.Pendiente or FaseInstalacion.Comprobando or FaseInstalacion.YaInstalada))
                TextoEstado.Text = estado.Mensaje;
        };
        Servicios.Aviso += (_, texto) => TextoEstado.Text = texto;
        // El texto de estado se corta si es largo: el mensaje completo queda en la información sobre herramientas.
        TextoEstado.RegisterPropertyChangedCallback(TextBlock.TextProperty, (_, _) => ToolTipService.SetToolTip(TextoEstado,
            string.IsNullOrEmpty(TextoEstado.Text) ? null : TextoEstado.Text));

        // Si el usuario cambia el color de acento de Windows con la app abierta, el tema "Acento de Windows" lo sigue.
        // Igual con el modo claro/oscuro de Windows cuando la app está en "Como Windows".
        _ajustesUi.ColorValuesChanged += (_, _) => DispatcherQueue.TryEnqueue(() =>
        {
            if (_temaVisual is not null) return;
            if (_preferencias.Tema == TemaApp.Sistema && !Servicios.ModoCaptura) AplicarTema(TemaApp.Sistema);
            PintarAcentoDelSistema();
        });

        VigilarDescargas();
        MostrarPasoActual();

        if (!Servicios.Opcion("--capturas") && IntroLobo.Permitida) MostrarIntro();
    }

    private readonly global::Windows.UI.ViewManagement.UISettings _ajustesUi = new();

    /// <summary>Animación del lobo al abrir la app (se salta con un clic o una tecla).</summary>
    internal IntroLobo MostrarIntro()
    {
        var intro = new IntroLobo();
        Grid.SetRowSpan(intro, 4);
        Grid.SetColumnSpan(intro, 2);
        Raiz.Children.Add(intro);
        return intro;
    }

    /// <summary>
    /// 1280×860 si cabe; si no, lo que permita la pantalla (portátiles pequeños o con escala 150 %).
    /// La ventana queda centrada y no se puede encoger por debajo de lo que la interfaz necesita.
    /// </summary>
    private void AjustarTamanoInicial()
    {
        var area = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Primary).WorkArea;
        var ancho = Math.Min(1280, area.Width);
        var alto = Math.Min(860, area.Height);
        AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(area.X + (area.Width - ancho) / 2, area.Y + (area.Height - alto) / 2, ancho, alto));
        if (AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presentador)
        {
            presentador.PreferredMinimumWidth = Math.Min(720, area.Width);
            presentador.PreferredMinimumHeight = Math.Min(560, area.Height);
        }
    }

    private bool _navegacionBloqueada;

    /// <summary>Mientras "Aplicar todo" trabaja no se puede cambiar de paso ni volver a lanzarlo.</summary>
    internal void BloquearNavegacion(bool bloquear)
    {
        _navegacionBloqueada = bloquear;
        ListaPasos.IsEnabled = !bloquear;
        BotonProgramas.IsEnabled = !bloquear;
        BotonApariencia.IsEnabled = !bloquear;
        if (bloquear) BotonAtras.IsEnabled = BotonSaltar.IsEnabled = BotonSiguiente.IsEnabled = false;
        else ActualizarBotones();
    }

    private void ActualizarBotones()
    {
        if (_navegacionBloqueada) return;
        BotonAtras.IsEnabled = _asistente.PuedeRetroceder;
        BotonSaltar.IsEnabled = !_asistente.EsUltimo;
        BotonSiguiente.IsEnabled = !_asistente.EsUltimo;
    }

    /// <summary>Va a un paso aunque ya sea el actual (p. ej. al volver desde "Mis programas").</summary>
    internal void IrAPaso(int indice)
    {
        if (_asistente.Indice == indice) MostrarPasoActual();
        else _asistente.Ir(indice);
    }

    private void MostrarPasoActual()
    {
        var paso = _asistente.Actual;
        if (_pasoAnterior is int anterior && anterior != _asistente.Indice) _pasosHechos.Add(anterior);
        _pasoAnterior = _asistente.Indice;
        ListaPasos.SelectedIndex = _asistente.Indice;
        PintarEstadosPasos();
        var total = _asistente.Pasos.Count;
        TextoPasoDe.Text = Idiomas.PasoDe(paso.Numero, total, paso.Titulo);
        var seccion = ConfiguracionApp.SeccionDe(paso.Tipo);
        var parte = seccion is { } s ? ConfiguracionApp.Nombre(s) : Idiomas.T("toda la configuración");
        ToolTipService.SetToolTip(BotonImportarPaso, $"{Idiomas.T("Importar desde un archivo:")} {parte}");
        ToolTipService.SetToolTip(BotonExportarPaso, $"{Idiomas.T("Exportar a un archivo:")} {parte}");
        BarraProgresoPasos.Value = (double)paso.Numero / total;
        CabeceraPaso.Visibility = Visibility.Visible;

        var pagina = paso.Tipo switch
        {
            TipoPaso.Bienvenida => typeof(BienvenidaPagina),
            TipoPaso.Estilo => typeof(EstiloPagina),
            TipoPaso.Fondos => typeof(FondosPagina),
            TipoPaso.BarraYVentanas => typeof(HerramientaPagina),
            TipoPaso.Widgets => typeof(WidgetsPagina),
            TipoPaso.Cursores => typeof(CursoresPagina),
            TipoPaso.Terminal => typeof(TerminalPagina),
            TipoPaso.Avanzado => typeof(AvanzadoPagina),
            TipoPaso.WindowsYDetalles => typeof(WindowsPagina),
            _ => typeof(ResumenPagina),
        };
        Contenido.Navigate(pagina, paso);
        ActualizarBotones();
    }

    private async void BotonImportarPaso_Click(object sender, RoutedEventArgs e)
    {
        var tipo = _asistente.Actual.Tipo;
        var seccion = ConfiguracionApp.SeccionDe(tipo);
        if (!await ImportarExportar.ImportarAsync(seccion)) return;
        // Toda la configuración: se va al Resumen para revisarla y aplicarla. Un paso: se vuelve a mostrar con lo importado.
        if (seccion is null) IrAPaso(_asistente.Pasos.Count - 1);
        else MostrarPasoActual();
    }

    private async void BotonExportarPaso_Click(object sender, RoutedEventArgs e) =>
        await ImportarExportar.ExportarAsync(ConfiguracionApp.SeccionDe(_asistente.Actual.Tipo));

    // ---------- Idioma ----------

    /// <summary>Cambia el idioma de la app y vuelve a mostrar la pantalla actual ya traducida.</summary>
    internal void ElegirIdioma(string codigo)
    {
        if (!Idiomas.Existe(codigo)) return;
        _preferencias.Idioma = codigo;
        _preferencias.Guardar();
        if (Idiomas.Actual == codigo) return;
        Idiomas.Actual = codigo;
        TraducirVentana();
        if (CabeceraPaso.Visibility == Visibility.Visible) MostrarPasoActual();
        else if (Contenido.Content is Page pagina) MostrarAparte(pagina.GetType());
    }

    /// <summary>Textos fijos de la ventana (barra superior, pasos y botones) en el idioma actual.</summary>
    private void TraducirVentana()
    {
        BotonAtras.Content = Idiomas.T("Atrás");
        BotonSaltar.Content = Idiomas.T("Saltar");
        BotonSiguiente.Content = Idiomas.T("Siguiente");
        TextoMisProgramas.Text = Idiomas.T("Mis programas");
        TextoApariencia.Text = Idiomas.T("Apariencia");
        TextoImportarPaso.Text = Idiomas.T("Importar");
        TextoExportarPaso.Text = Idiomas.T("Exportar");
        ToolTipService.SetToolTip(BotonProgramas, Idiomas.T("Ver, abrir, actualizar o quitar lo que instalaste"));
        ToolTipService.SetToolTip(BotonApariencia, Idiomas.T("Temas, colores y vidrio de la app"));
        var seleccion = ListaPasos.SelectedIndex;
        ListaPasos.Items.Clear();
        foreach (var paso in _asistente.Pasos) ListaPasos.Items.Add(CrearElementoPaso(paso));
        ListaPasos.SelectedIndex = seleccion;
        PintarEstadosPasos();
        foreach (var item in ListaPasos.Items.OfType<StackPanel>())
            if (item.Children.Count > 1) item.Children[1].Visibility = _barraCompacta ? Visibility.Collapsed : Visibility.Visible;
    }

    private void BotonAtras_Click(object sender, RoutedEventArgs e) => _asistente.Atras();
    private void BotonSaltar_Click(object sender, RoutedEventArgs e) => _asistente.Saltar();
    private void BotonSiguiente_Click(object sender, RoutedEventArgs e) => _asistente.Siguiente();

    private void ListaPasos_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not FrameworkElement { Tag: PasoAsistente paso }) return;
        IrAPaso(paso.Numero - 1); // también sirve para volver desde "Mis programas"
    }

    /// <summary>"Mis programas": gestiona lo instalado sin salir de la app. Se puede abrir desde cualquier paso.</summary>
    private void BotonProgramas_Click(object sender, RoutedEventArgs e) => MostrarProgramas();

    internal void MostrarProgramas() => MostrarAparte(typeof(GestionPagina));

    private void BotonApariencia_Click(object sender, RoutedEventArgs e) => MostrarApariencia();

    internal void MostrarApariencia() => MostrarAparte(typeof(AparienciaPagina));

    /// <summary>Páginas fuera del asistente (Mis programas, Apariencia): se vuelve con cualquier paso de la izquierda.</summary>
    private void MostrarAparte(Type pagina)
    {
        ListaPasos.SelectedIndex = -1;
        CabeceraPaso.Visibility = Visibility.Collapsed;
        Contenido.Navigate(pagina);
        BotonAtras.IsEnabled = false;
        BotonSaltar.IsEnabled = false;
        BotonSiguiente.IsEnabled = false;
    }

    // ---------- Apariencia ----------

    internal Preferencias Preferencias => _preferencias;

    /// <summary>Modo claro/oscuro/sistema (solo manda cuando el tema de colores es "sistema").</summary>
    internal void ElegirModo(TemaApp tema)
    {
        _preferencias.Tema = tema;
        _preferencias.Guardar();
        if (CatalogoTemas.Buscar(_preferencias.TemaVisual) is null) AplicarTema(tema);
    }

    internal void ElegirFondo(FondoVentana fondo)
    {
        AplicarFondo(fondo);
        _preferencias.Fondo = fondo;
        _preferencias.Guardar();
    }

    internal void ElegirIntensidad(double intensidad)
    {
        _preferencias.Intensidad = Math.Clamp(intensidad, 0.3, 1);
        CapaDegradado.Opacity = _preferencias.Intensidad;
        // El deslizador cambia muchas veces por segundo: se guarda cuando el usuario se detiene.
        _guardarIntensidad ??= CrearTemporizadorGuardado();
        _guardarIntensidad.Stop();
        _guardarIntensidad.Start();
    }

    private Microsoft.UI.Dispatching.DispatcherQueueTimer? _guardarIntensidad;

    private Microsoft.UI.Dispatching.DispatcherQueueTimer CrearTemporizadorGuardado()
    {
        var t = DispatcherQueue.CreateTimer();
        t.Interval = TimeSpan.FromMilliseconds(300);
        t.IsRepeating = false;
        t.Tick += (_, _) => _preferencias.Guardar();
        return t;
    }

    // ---------- Tema de colores ----------

    private enum Papel { Relleno, RellenoHover, RellenoPulsado, TextoRelleno, TextoRellenoSuave, TextoAcento }

    /// <summary>
    /// Pinceles propios para cada recurso de acento de WinUI. Se crean una vez y al cambiar de tema solo se cambia su color:
    /// así se actualizan al instante botones, interruptores, casillas, deslizadores y la selección, incluidos los recursos
    /// que WinUI define como alias (p. ej. AccentButtonBackground) y que no ven un reemplazo hecho después.
    /// </summary>
    private static readonly (string Clave, Papel Papel)[] RecursosAcento =
    [
        ("AccentFillColorDefaultBrush", Papel.Relleno), ("AccentFillColorSecondaryBrush", Papel.RellenoHover), ("AccentFillColorTertiaryBrush", Papel.RellenoPulsado),
        ("AccentTextFillColorPrimaryBrush", Papel.TextoAcento), ("AccentTextFillColorSecondaryBrush", Papel.TextoAcento), ("AccentTextFillColorTertiaryBrush", Papel.TextoAcento),
        ("TextOnAccentFillColorPrimaryBrush", Papel.TextoRelleno), ("TextOnAccentFillColorSecondaryBrush", Papel.TextoRellenoSuave),
        ("AccentButtonBackground", Papel.Relleno), ("AccentButtonBackgroundPointerOver", Papel.RellenoHover), ("AccentButtonBackgroundPressed", Papel.RellenoPulsado),
        ("AccentButtonForeground", Papel.TextoRelleno), ("AccentButtonForegroundPointerOver", Papel.TextoRelleno), ("AccentButtonForegroundPressed", Papel.TextoRellenoSuave),
        ("ToggleSwitchFillOn", Papel.Relleno), ("ToggleSwitchFillOnPointerOver", Papel.RellenoHover), ("ToggleSwitchFillOnPressed", Papel.RellenoPulsado),
        ("ToggleSwitchStrokeOn", Papel.Relleno), ("ToggleSwitchStrokeOnPointerOver", Papel.RellenoHover), ("ToggleSwitchStrokeOnPressed", Papel.RellenoPulsado),
        ("ToggleSwitchKnobFillOn", Papel.TextoRelleno), ("ToggleSwitchKnobFillOnPointerOver", Papel.TextoRelleno), ("ToggleSwitchKnobFillOnPressed", Papel.TextoRelleno),
        ("RadioButtonOuterEllipseCheckedFill", Papel.Relleno), ("RadioButtonOuterEllipseCheckedFillPointerOver", Papel.RellenoHover), ("RadioButtonOuterEllipseCheckedFillPressed", Papel.RellenoPulsado),
        ("RadioButtonOuterEllipseCheckedStroke", Papel.Relleno), ("RadioButtonOuterEllipseCheckedStrokePointerOver", Papel.RellenoHover), ("RadioButtonOuterEllipseCheckedStrokePressed", Papel.RellenoPulsado),
        ("RadioButtonCheckGlyphFill", Papel.TextoRelleno), ("RadioButtonCheckGlyphFillPointerOver", Papel.TextoRelleno), ("RadioButtonCheckGlyphFillPressed", Papel.TextoRellenoSuave),
        ("CheckBoxCheckBackgroundFillChecked", Papel.Relleno), ("CheckBoxCheckBackgroundFillCheckedPointerOver", Papel.RellenoHover), ("CheckBoxCheckBackgroundFillCheckedPressed", Papel.RellenoPulsado),
        ("CheckBoxCheckBackgroundStrokeChecked", Papel.Relleno), ("CheckBoxCheckBackgroundStrokeCheckedPointerOver", Papel.RellenoHover), ("CheckBoxCheckBackgroundStrokeCheckedPressed", Papel.RellenoPulsado),
        ("CheckBoxCheckGlyphForegroundChecked", Papel.TextoRelleno), ("CheckBoxCheckGlyphForegroundCheckedPointerOver", Papel.TextoRelleno), ("CheckBoxCheckGlyphForegroundCheckedPressed", Papel.TextoRellenoSuave),
        ("SliderThumbBackground", Papel.Relleno), ("SliderThumbBackgroundPointerOver", Papel.RellenoHover), ("SliderThumbBackgroundPressed", Papel.RellenoPulsado),
        ("SliderTrackValueFill", Papel.Relleno), ("SliderTrackValueFillPointerOver", Papel.RellenoHover), ("SliderTrackValueFillPressed", Papel.RellenoPulsado),
        ("ListViewItemSelectionIndicatorBrush", Papel.Relleno), ("ListViewItemSelectionIndicatorPointerOverBrush", Papel.RellenoHover), ("ListViewItemSelectionIndicatorPressedBrush", Papel.RellenoPulsado),
        ("GridViewItemSelectedBorderBrush", Papel.Relleno), ("ProgressRingForeground", Papel.Relleno), ("ProgressBarForeground", Papel.Relleno),
        ("HyperlinkButtonForeground", Papel.TextoAcento), ("HyperlinkButtonForegroundPointerOver", Papel.TextoAcento), ("HyperlinkButtonForegroundPressed", Papel.TextoAcento),
    ];

    private static readonly HashSet<string> ClavesAcento = RecursosAcento.Select(r => r.Clave).ToHashSet();

    /// <summary>Recursos que la app reemplaza por pinceles propios (iguales en claro y oscuro).</summary>
    internal static bool EsRecursoAcento(string clave) => ClavesAcento.Contains(clave);

    /// <summary>Claro u oscuro, tal como se ve la ventana ahora.</summary>
    internal ElementTheme TemaActual => Raiz.ActualTheme;

    private static readonly Dictionary<Papel, SolidColorBrush> Pinceles = Enum.GetValues<Papel>().ToDictionary(p => p, _ => new SolidColorBrush());

    /// <summary>Pone los pinceles en los recursos de la app. Debe llamarse antes de crear cualquier control.</summary>
    private static void PrepararPinceles()
    {
        var recursos = Application.Current.Resources;
        foreach (var (clave, papel) in RecursosAcento) recursos[clave] = Pinceles[papel];
    }

    private void PintarAcento(ColorRgb relleno, ColorRgb textoRelleno, ColorRgb textoAcento, ColorRgb acento)
    {
        Pinceles[Papel.Relleno].Color = Color(relleno);
        Pinceles[Papel.RellenoHover].Color = Color(relleno, 230);
        Pinceles[Papel.RellenoPulsado].Color = Color(relleno, 204);
        Pinceles[Papel.TextoRelleno].Color = Color(textoRelleno);
        Pinceles[Papel.TextoRellenoSuave].Color = Color(textoRelleno, 179);
        Pinceles[Papel.TextoAcento].Color = Color(textoAcento);

        var recursos = Application.Current.Resources;
        recursos["SystemAccentColor"] = Color(acento);
        recursos["SystemAccentColorLight1"] = Color(acento.Aclarar(0.2));
        recursos["SystemAccentColorLight2"] = Color(acento.Aclarar(0.4));
        recursos["SystemAccentColorLight3"] = Color(acento.Aclarar(0.6));
        recursos["SystemAccentColorDark1"] = Color(acento.Oscurecer(0.2));
        recursos["SystemAccentColorDark2"] = Color(acento.Oscurecer(0.4));
        recursos["SystemAccentColorDark3"] = Color(acento.Oscurecer(0.6));
    }

    /// <summary>Acento de Windows con los mismos tonos que usa WinUI en modo claro u oscuro.</summary>
    private void PintarAcentoDelSistema()
    {
        var ui = new global::Windows.UI.ViewManagement.UISettings();
        ColorRgb Leer(global::Windows.UI.ViewManagement.UIColorType t) { var c = ui.GetColorValue(t); return new(c.R, c.G, c.B); }
        var oscuro = Raiz.ActualTheme == ElementTheme.Dark;
        var acento = Leer(global::Windows.UI.ViewManagement.UIColorType.Accent);
        PintarAcento(
            Leer(oscuro ? global::Windows.UI.ViewManagement.UIColorType.AccentLight2 : global::Windows.UI.ViewManagement.UIColorType.AccentDark1),
            oscuro ? ColorRgb.Negro : ColorRgb.Blanco,
            Leer(oscuro ? global::Windows.UI.ViewManagement.UIColorType.AccentLight3 : global::Windows.UI.ViewManagement.UIColorType.AccentDark2),
            acento);
    }

    private TemaVisual? _temaVisual;

    /// <summary>
    /// Viste la app con un tema: acento (con contraste comprobado), degradado de fondo y modo claro u oscuro.
    /// "sistema" vuelve al acento y al modo de Windows.
    /// </summary>
    internal void AplicarTemaVisual(string? clave, bool guardar = true)
    {
        var tema = _temaVisual = CatalogoTemas.Buscar(clave);
        if (tema is null)
        {
            CapaDegradado.Background = null;
            AplicarTema(_preferencias.Tema);
            PintarAcentoDelSistema();
        }
        else
        {
            PintarAcento(tema.Relleno, tema.TextoRelleno, tema.TextoAcento, tema.ColorAcento);
            var degradado = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, 1) };
            var colores = tema.ColoresDegradado;
            for (var i = 0; i < colores.Count; i++)
                degradado.GradientStops.Add(new GradientStop { Color = Color(colores[i]), Offset = colores.Count == 1 ? 0 : i / (double)(colores.Count - 1) });
            CapaDegradado.Background = degradado;
            CapaDegradado.Opacity = _preferencias.Intensidad;
            Raiz.RequestedTheme = tema.Oscuro ? ElementTheme.Dark : ElementTheme.Light;
        }

        // Los {ThemeResource} de colores (SystemAccentColor…) solo se releen al cambiar de tema: se alterna un instante.
        var actual = Raiz.RequestedTheme;
        Raiz.RequestedTheme = Raiz.ActualTheme == ElementTheme.Dark ? ElementTheme.Light : ElementTheme.Dark;
        Raiz.RequestedTheme = actual;
        AjustarBotonesVentana();
        PintarEstadosPasos();

        if (guardar)
        {
            _preferencias.TemaVisual = tema?.Clave ?? CatalogoTemas.ClaveSistema;
            _preferencias.Guardar();
        }
    }

    private static Windows.UI.Color Color(ColorRgb c, byte alfa = 255) => Windows.UI.Color.FromArgb(alfa, c.R, c.G, c.B);

    internal void AplicarTema(TemaApp tema)
    {
        Raiz.RequestedTheme = tema switch
        {
            TemaApp.Claro => ElementTheme.Light,
            TemaApp.Oscuro => ElementTheme.Dark,
            // No vale ElementTheme.Default: ese es el modo con el que arrancó la app (App lo fija con el tema guardado),
            // no el de Windows. Al pasar de un tema oscuro a "Como Windows" con Windows claro, la app se quedaba oscura.
            _ => ModoWindows(),
        };
        AjustarBotonesVentana();
    }

    /// <summary>Modo claro u oscuro de Windows para las apps (el fondo es negro en modo oscuro).</summary>
    private ElementTheme ModoWindows()
    {
        var fondo = _ajustesUi.GetColorValue(global::Windows.UI.ViewManagement.UIColorType.Background);
        return fondo.R + fondo.G + fondo.B < 3 * 128 ? ElementTheme.Dark : ElementTheme.Light;
    }

    private void AplicarFondo(FondoVentana fondo)
    {
        SystemBackdrop = fondo switch
        {
            FondoVentana.Acrilico => new DesktopAcrylicBackdrop(),
            FondoVentana.MicaAlt => new MicaBackdrop { Kind = MicaKind.BaseAlt },
            _ => new MicaBackdrop(),
        };
    }

    /// <summary>Los botones minimizar/maximizar/cerrar no siguen el tema solos cuando la barra es propia.</summary>
    private void AjustarBotonesVentana()
    {
        var oscuro = Raiz.ActualTheme == ElementTheme.Dark;
        var barra = AppWindow.TitleBar;
        barra.ButtonBackgroundColor = Colors.Transparent;
        barra.ButtonInactiveBackgroundColor = Colors.Transparent;
        barra.ButtonForegroundColor = oscuro ? Colors.White : Colors.Black;
        barra.ButtonHoverBackgroundColor = oscuro ? Windows.UI.Color.FromArgb(0x20, 0xFF, 0xFF, 0xFF) : Windows.UI.Color.FromArgb(0x20, 0, 0, 0);
        barra.ButtonHoverForegroundColor = barra.ButtonForegroundColor;
    }

    private bool _barraCompacta;

    private void AjustarBarraPasos(double ancho)
    {
        var compacta = ancho < 1200;
        if (compacta == _barraCompacta) return;
        _barraCompacta = compacta;
        ColumnaPasos.Width = new GridLength(compacta ? 64 : 260);
        PanelContenido.Padding = compacta ? new Thickness(20, 16, 20, 16) : new Thickness(32, 24, 32, 24);
        foreach (var item in ListaPasos.Items.OfType<StackPanel>())
            if (item.Children.Count > 1) item.Children[1].Visibility = compacta ? Visibility.Collapsed : Visibility.Visible;
    }

    // Pasos por los que ya pasaste (se marcan con ✓), y el último mostrado.
    private readonly HashSet<int> _pasosHechos = [];
    private int? _pasoAnterior;

    /// <summary>Tres estados: hecho (✓ verde), actual (acento y negrita) y pendiente (solo borde, texto secundario).</summary>
    private void PintarEstadosPasos()
    {
        var recursos = Application.Current.Resources;
        static Brush Pincel(string clave) => Ui.Pincel(clave); // del modo que se ve, no del de Windows
        foreach (var fila in ListaPasos.Items.OfType<StackPanel>())
        {
            if (fila.Tag is not PasoAsistente paso || fila.Children[0] is not Border circulo) continue;
            var indice = paso.Numero - 1;
            var actual = indice == _asistente.Indice;
            var hecho = !actual && _pasosHechos.Contains(indice);
            // Un paso saltado no se aplica en el Resumen: no lleva la marca verde de "hecho", sino un guion.
            var saltado = hecho && _asistente.Saltados.Contains(paso.Numero);
            var titulo = (TextBlock)fila.Children[1];
            if (actual)
            {
                circulo.Background = Pincel("AccentFillColorDefaultBrush");
                circulo.BorderThickness = new Thickness(0);
                circulo.Child = new TextBlock { Text = paso.Numero.ToString(), Style = (Style)recursos["EstiloNumeroPaso"] };
                titulo.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
                titulo.Foreground = Pincel("TextFillColorPrimaryBrush");
            }
            else if (saltado)
            {
                circulo.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
                circulo.BorderBrush = Pincel("ControlStrongStrokeColorDefaultBrush");
                circulo.BorderThickness = new Thickness(1.5);
                circulo.Child = new FontIcon
                {
                    Glyph = "\uE738", FontSize = 12, // Remove (guion)
                    Foreground = Pincel("TextFillColorSecondaryBrush"),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                };
                titulo.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
                titulo.Foreground = Pincel("TextFillColorSecondaryBrush");
            }
            else if (hecho)
            {
                circulo.Background = Pincel("SystemFillColorSuccessBrush");
                circulo.BorderThickness = new Thickness(0);
                circulo.Child = new FontIcon
                {
                    Glyph = "\uE73E", FontSize = 14, // CheckMark
                    // El verde de "correcto" es oscuro en modo claro y claro en modo oscuro: no depende del acento del tema.
                    Foreground = new SolidColorBrush(TemaActual == ElementTheme.Dark ? Microsoft.UI.Colors.Black : Microsoft.UI.Colors.White),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                };
                titulo.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
                titulo.Foreground = Pincel("TextFillColorPrimaryBrush");
            }
            else
            {
                circulo.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
                circulo.BorderBrush = Pincel("ControlStrongStrokeColorDefaultBrush");
                circulo.BorderThickness = new Thickness(1.5);
                circulo.Child = new TextBlock
                {
                    Text = paso.Numero.ToString(), HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center, Foreground = Pincel("TextFillColorSecondaryBrush"),
                };
                titulo.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
                titulo.Foreground = Pincel("TextFillColorSecondaryBrush");
            }
            var estado = actual ? "paso actual" : saltado ? "saltado" : hecho ? "hecho" : "pendiente";
            AutomationPropertiesHelper.Nombre(fila, $"Paso {paso.Numero}: {paso.Titulo}, {estado}");
        }
    }

    /// <summary>Círculo con el número del paso y su título.</summary>
    private static StackPanel CrearElementoPaso(PasoAsistente paso)
    {
        var circulo = new Border
        {
            Style = (Style)Application.Current.Resources["EstiloCirculoPaso"],
            Child = new TextBlock { Text = paso.Numero.ToString(), Style = (Style)Application.Current.Resources["EstiloNumeroPaso"] },
        };
        var fila = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Padding = new Thickness(0, 8, 0, 8), Tag = paso };
        fila.Children.Add(circulo);
        var titulo = Idiomas.T(paso.Titulo);
        fila.Children.Add(new TextBlock { Text = titulo, VerticalAlignment = VerticalAlignment.Center });
        AutomationPropertiesHelper.Nombre(fila, $"{paso.Numero}: {titulo}");
        ToolTipService.SetToolTip(fila, titulo); // se ve cuando la barra está compacta
        return fila;
    }
}

internal static class AutomationPropertiesHelper
{
    public static void Nombre(DependencyObject elemento, string nombre) =>
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(elemento, nombre);
}
