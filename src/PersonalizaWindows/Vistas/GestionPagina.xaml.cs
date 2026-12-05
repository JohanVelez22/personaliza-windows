using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Gestion;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Rainmeter;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Vistas;

/// <summary>
/// "Mis programas": todo lo que instaló la app, con su versión, y botones para abrirlo, actualizarlo o quitarlo.
/// También controla el fondo animado, las skins de Rainmeter y deshace los cambios de Windows sin salir de aquí.
/// </summary>
public sealed partial class GestionPagina : Page
{
    private readonly StackPanel _programas = new() { Spacing = 8 };
    private readonly StackPanel _skins = new() { Spacing = 6 };
    private readonly TextBlock _estado = Ui.Parrafo(string.Empty);
    private readonly StackPanel _puntos = new() { Spacing = 8 };
    private readonly Button _refrescar = new() { Content = "Buscar actualizaciones" };

    // winget no admite muchas consultas a la vez (bloquea su caché de orígenes): como mucho dos.
    private static readonly SemaphoreSlim Consultas = new(2);

    public GestionPagina()
    {
        InitializeComponent();
        Cuerpo.Children.Add(Ui.Titulo("Mis programas"));
        Cuerpo.Children.Add(Ui.Parrafo("Lo que instalaste con WolfCore Engine. Ábrelo, actualízalo o quítalo desde aquí; " +
            "las actualizaciones y desinstalaciones se hacen con winget, sin ventanas extra."));
        Cuerpo.Children.Add(_estado);

        _refrescar.Click += async (_, _) => await CargarProgramasAsync();
        Cuerpo.Children.Add(_refrescar);
        Cuerpo.Children.Add(_programas);

        Cuerpo.Children.Add(Ui.Subtitulo("Fondo animado"));
        Cuerpo.Children.Add(Ui.Tarjeta(CrearFondo()));

        Cuerpo.Children.Add(Ui.Subtitulo("Skins de Rainmeter"));
        Cuerpo.Children.Add(Ui.Parrafo("Enciende o apaga cada widget. Los cambios se ven al momento en tu escritorio."));
        Cuerpo.Children.Add(Ui.Tarjeta(_skins));

        Cuerpo.Children.Add(Ui.Subtitulo("Atajos"));
        Cuerpo.Children.Add(Ui.Tarjeta(CrearAtajos()));

        Cuerpo.Children.Add(Ui.Subtitulo("Restaurar"));
        Cuerpo.Children.Add(Ui.Parrafo("Antes de aplicar cambios, WolfCore guarda un punto con tu tema, colores, cursores, terminal y Rainmeter. " +
            "Vuelve a cualquiera con un clic; el primero es cómo estaba tu equipo antes de WolfCore."));
        Cuerpo.Children.Add(Ui.Tarjeta(_puntos));
        PintarPuntos();

        Loaded += async (_, _) =>
        {
            CargarSkins();
            await CargarProgramasAsync();
        };
    }

    // ---------- Programas ----------

    private async Task CargarProgramasAsync()
    {
        if (!_refrescar.IsEnabled) return; // ya se está cargando
        _refrescar.IsEnabled = false;
        try
        {
            await CargarProgramasSinGuardiaAsync();
        }
        finally
        {
            _refrescar.IsEnabled = true;
        }
    }

    private static async Task<EstadoPrograma> EstadoAsync(Herramienta h)
    {
        await Consultas.WaitAsync();
        try { return await Servicios.Gestor.EstadoAsync(h); }
        finally { Consultas.Release(); }
    }

    private async Task CargarProgramasSinGuardiaAsync()
    {
        _programas.Children.Clear();
        _estado.Text = "Comprobando qué tienes instalado…";
        var filas = CatalogoHerramientas.Catalogo.Select(h => (Herramienta: h, Fila: new StackPanel())).ToList();
        foreach (var (_, fila) in filas) _programas.Children.Add(fila);

        var pendientes = filas.Select(async f =>
        {
            Rellenar(f.Fila, f.Herramienta, null);
            try
            {
                Rellenar(f.Fila, f.Herramienta, await EstadoAsync(f.Herramienta));
            }
            catch (Exception ex)
            {
                f.Fila.Children.Add(Ui.Parrafo($"⚠ {ex.Message}"));
            }
        });
        await Task.WhenAll(pendientes);
        var actualizaciones = _programas.Children.OfType<StackPanel>().Count(p => p.Tag is EstadoPrograma { Actualizacion: not null });
        _estado.Text = actualizaciones == 0 ? "Todo está al día." : $"Hay {actualizaciones} actualización(es) disponible(s).";
    }

    private void Rellenar(StackPanel fila, Herramienta h, EstadoPrograma? e)
    {
        fila.Tag = e;
        fila.Children.Clear();
        var rejilla = new Grid { ColumnSpacing = 12 };
        rejilla.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        rejilla.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var texto = new StackPanel { Spacing = 2 };
        var nombre = new TextBlock { Text = h.Nombre, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        texto.Children.Add(nombre);
        texto.Children.Add(Ui.Parrafo(e switch
        {
            null => "Comprobando…",
            { Instalado: false } => "No instalado.",
            { Actualizacion: { } nueva } => $"Versión {e.Version} · hay una nueva: {nueva}",
            { Version: { } v } => $"Versión {v} · al día" + (e.EnEjecucion ? " · abierto" : string.Empty),
            _ => "Instalado" + (e.EnEjecucion ? " · abierto" : string.Empty),
        }));
        rejilla.Children.Add(texto);

        var botones = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        if (e is { Instalado: true })
        {
            if (Servicios.Gestor.PuedeAbrirse(h))
            {
                var abrir = new Button { Content = "Abrir" };
                abrir.Click += async (_, _) =>
                {
                    if (!await Servicios.Gestor.AbrirAsync(h)) Servicios.Avisar($"No se pudo abrir {h.Nombre}.");
                };
                botones.Children.Add(abrir);
            }
            if (e.Actualizacion is not null)
            {
                var actualizar = new Button { Content = "Actualizar" };
                actualizar.Click += async (_, _) => await EjecutarAsync(fila, h, "Actualizando", () => Servicios.Gestor.ActualizarAsync(h));
                botones.Children.Add(actualizar);
            }
            var quitar = new Button { Content = "Desinstalar" };
            quitar.Click += async (_, _) =>
            {
                if (!await Ui.ConfirmarAsync(XamlRoot, $"¿Desinstalar {h.Nombre}?",
                        "Se quitará con winget. Tus skins, fondos y ajustes guardados no se borran.", "Desinstalar")) return;
                await EjecutarAsync(fila, h, "Desinstalando", () => Servicios.Gestor.DesinstalarAsync(h));
            };
            botones.Children.Add(quitar);
        }
        else if (e is { Instalado: false })
        {
            var instalar = new Button { Content = "Instalar" };
            instalar.Click += async (_, _) =>
            {
                instalar.IsEnabled = false;
                try
                {
                    var final = await Servicios.InstalarAsync(h);
                    _estado.Text = final.Mensaje;
                    Rellenar(fila, h, await EstadoAsync(h));
                }
                catch (Exception ex)
                {
                    _estado.Text = $"⚠ {h.Nombre}: {ex.Message}";
                    instalar.IsEnabled = true;
                }
            };
            botones.Children.Add(instalar);
        }
        Grid.SetColumn(botones, 1);
        rejilla.Children.Add(botones);
        fila.Children.Add(Ui.Tarjeta(rejilla));
    }

    private async Task EjecutarAsync(StackPanel fila, Herramienta h, string accion, Func<Task<ResultadoProceso>> tarea)
    {
        fila.Children.Add(new ProgressBar { IsIndeterminate = true });
        _estado.Text = $"{accion} {h.Nombre}…";
        try
        {
            var r = await tarea();
            _estado.Text = r.Exito ? $"✓ {h.Nombre}: listo." : $"⚠ {h.Nombre}: {Ui.TextoError(r)}";
            Rellenar(fila, h, await EstadoAsync(h));
        }
        catch (Exception ex)
        {
            _estado.Text = $"⚠ {h.Nombre}: {ex.Message}";
            Rellenar(fila, h, null);
        }
    }

    // ---------- Fondo ----------

    private StackPanel CrearFondo()
    {
        var p = new StackPanel { Spacing = 8 };
        p.Children.Add(Ui.Parrafo("Controla el fondo de Lively Wallpaper sin abrir su ventana."));
        var fila = new PanelFlujo();
        fila.Children.Add(Accion("Pausar", () => Servicios.Lively.ReproducirAsync(false)));
        fila.Children.Add(Accion("Reanudar", () => Servicios.Lively.ReproducirAsync(true)));
        fila.Children.Add(Accion("Quitar fondo", () => Servicios.Lively.QuitarAsync()));
        var cambiar = new Button { Content = "Elegir otro fondo" };
        cambiar.Click += (_, _) => Servicios.Ventana?.IrAPaso(Servicios.Asistente.Pasos.ToList().FindIndex(x => x.Tipo == Core.Asistente.TipoPaso.Fondos));
        fila.Children.Add(cambiar);
        p.Children.Add(fila);
        return p;
    }

    private Button Accion(string texto, Func<Task<ResultadoProceso>> accion)
    {
        var b = new Button { Content = texto };
        b.Click += async (_, _) =>
        {
            b.IsEnabled = false;
            try
            {
                var r = await accion();
                _estado.Text = r.Exito ? $"✓ {texto}: hecho."
                    : r.CodigoSalida == ResultadoProceso.NoEncontrado ? "⚠ Lively Wallpaper no está instalado." : $"⚠ {texto}: {Ui.TextoError(r)}";
            }
            catch (Exception ex)
            {
                _estado.Text = $"⚠ {texto}: {ex.Message}";
            }
            finally
            {
                b.IsEnabled = true;
            }
        };
        return b;
    }

    // ---------- Skins ----------

    private void CargarSkins()
    {
        _skins.Children.Clear();
        IReadOnlyList<SkinLocal> lista;
        try
        {
            lista = Servicios.Skins.Instaladas();
        }
        catch (Exception ex)
        {
            _skins.Children.Add(Ui.Parrafo($"⚠ No se pudo leer la carpeta de Rainmeter: {ex.Message}"));
            return;
        }
        if (lista.Count == 0)
        {
            _skins.Children.Add(Ui.Parrafo("Aún no hay skins. Instálalas en el paso Widgets."));
            return;
        }

        foreach (var skin in lista)
        {
            var expansor = new Expander
            {
                Header = $"{skin.Nombre}{(skin.Activa ? " · activa" : string.Empty)}",
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
            };
            var variantes = new StackPanel { Spacing = 2 };
            foreach (var v in skin.Variantes)
            {
                var interruptor = new ToggleSwitch { Header = $"{v.Config} · {Path.GetFileNameWithoutExtension(v.Archivo)}", IsOn = v.Activa, OnContent = "Activa", OffContent = "Apagada" };
                interruptor.Toggled += async (_, _) =>
                {
                    try
                    {
                        if (interruptor.IsOn) await Servicios.Skins.ActivarVarianteAsync(v);
                        else await Servicios.Skins.DesactivarAsync(v.Config);
                    }
                    catch (Exception ex)
                    {
                        _estado.Text = $"⚠ {ex.Message}";
                    }
                };
                variantes.Children.Add(interruptor);
            }
            var carpeta = new HyperlinkButton { Content = "Abrir su carpeta" };
            carpeta.Click += (_, _) => Servicios.Abrir("explorer.exe", $"\"{skin.Carpeta}\"");
            variantes.Children.Add(carpeta);
            expansor.Content = variantes;
            _skins.Children.Add(expansor);
        }
    }

    // ---------- Atajos ----------

    private StackPanel CrearAtajos()
    {
        var p = new StackPanel { Spacing = 8 };
        var fila = new PanelFlujo();

        var terminal = new Button { Content = "Abrir la terminal" };
        terminal.Click += (_, _) => Servicios.Abrir("wt.exe");
        fila.Children.Add(terminal);

        var ubuntu = new Button { Content = $"Abrir {Servicios.OpcionesAvanzadas.Distro}" };
        ubuntu.Click += (_, _) =>
        {
            if (CatalogoDistros.EsValido(Servicios.OpcionesAvanzadas.Distro))
                Servicios.Abrir("wsl.exe", $"-d {Servicios.OpcionesAvanzadas.Distro}");
        };
        // Solo si WSL está instalado (wsl.exe existe en System32 aunque no haya distros, y entonces lo explica él mismo).
        if (File.Exists(Path.Combine(Environment.SystemDirectory, "wsl.exe"))) fila.Children.Add(ubuntu);

        // Windows Sandbox solo existe si está activado (Pro, Enterprise o Education).
        var rutaSandbox = Environment.ExpandEnvironmentVariables(ConfiguradorAvanzado.EjecutableSandboxPublico);
        if (File.Exists(rutaSandbox))
        {
            var sandbox = new Button { Content = "Abrir Windows Sandbox" };
            sandbox.Click += (_, _) => Servicios.Abrir(rutaSandbox);
            fila.Children.Add(sandbox);
        }
        p.Children.Add(fila);

        var deshacer = new Button { Content = "Deshacer cambios de Windows" };
        ToolTipService.SetToolTip(deshacer, "Tema, transparencias y color de acento como estaban antes");
        deshacer.IsEnabled = Servicios.Windows.HayRespaldo;
        deshacer.Click += async (_, _) =>
        {
            if (!await Ui.ConfirmarAsync(XamlRoot, "¿Deshacer los cambios de Windows?",
                    "Se vuelven a poner el tema, las transparencias y el color de acento que tenías antes de usar la app.", "Deshacer")) return;
            try { _estado.Text = await Task.Run(Servicios.Windows.Restaurar) ? "✓ Ajustes de Windows restaurados." : "No había cambios que deshacer."; }
            catch (Exception ex) { _estado.Text = $"⚠ No se pudieron restaurar: {ex.Message}"; }
        };
        p.Children.Add(deshacer);
        return p;
    }

    private void PintarPuntos()
    {
        _puntos.Children.Clear();
        var crear = new Button { Content = "Crear un punto ahora" };
        crear.Click += async (_, _) =>
        {
            crear.IsEnabled = false;
            var p = await Servicios.CrearPuntoAsync("Guardado a mano");
            _estado.Text = p is null ? "⚠ No se pudo crear el punto." : $"✓ Punto creado ({p.Manifiesto.Fecha:g}).";
            PintarPuntos();
        };
        var quitarProgramas = new CheckBox { Content = "Al restaurar, desinstalar también los programas que instaló WolfCore y no tenías" };
        var quitarEstilos = new CheckBox { Content = "Al restaurar, quitar los estilos de Windows (Windhawk) que no tenías", IsChecked = true };
        _puntos.Children.Add(crear);
        var puntos = Servicios.Puntos.Listar();
        if (puntos.Count == 0) _puntos.Children.Add(Ui.Parrafo("Aún no hay puntos: se crea uno solo al pulsar «Aplicar todo»."));
        foreach (var punto in puntos)
        {
            var fila = new Grid { ColumnSpacing = 12 };
            fila.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fila.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var texto = Ui.Parrafo($"{punto.Manifiesto.Nombre} · {punto.Manifiesto.Fecha:g}");
            texto.VerticalAlignment = VerticalAlignment.Center;
            fila.Children.Add(texto);
            var restaurar = new Button { Content = "Restaurar" };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(restaurar, $"Restaurar {punto.Manifiesto.Nombre}");
            restaurar.Click += async (_, _) => await RestaurarAsync(punto, quitarProgramas.IsChecked == true, quitarEstilos.IsChecked == true);
            Grid.SetColumn(restaurar, 1);
            fila.Children.Add(restaurar);
            _puntos.Children.Add(fila);
        }
        if (puntos.Count > 0)
        {
            _puntos.Children.Add(quitarEstilos);
            _puntos.Children.Add(quitarProgramas);
        }
    }

    private async Task RestaurarAsync(Core.Respaldo.PuntoRestauracion punto, bool quitarProgramas, bool quitarEstilos)
    {
        var extra = (quitarEstilos ? " Se desactivan los estilos de Windows que no tenías." : "") +
                    (quitarProgramas ? " Se desinstalan los programas que no tenías." : "");
        if (!await Ui.ConfirmarAsync(XamlRoot, "¿Volver a este punto?",
                $"Tu tema, colores, cursores, ajustes de la terminal, perfil de PowerShell y Rainmeter vuelven a como estaban el {punto.Manifiesto.Fecha:g}." + extra,
                "Restaurar")) return;
        _estado.Text = "Restaurando…";
        var avisos = new List<string>();
        try
        {
            var r = await Servicios.Puntos.RestaurarAsync(punto);
            avisos.AddRange(r.Fallos);
            if (quitarEstilos && Servicios.Windhawk.TieneCli)
            {
                var antes = punto.Manifiesto.ModsWindhawkActivos.ToHashSet();
                var activos = await Servicios.Windhawk.EstilosActivosAsync();
                foreach (var clave in activos.Where(a => !antes.Contains(a)))
                    if (Core.Windhawk.CatalogoWindhawk.Buscar(clave) is { } estilo)
                    {
                        var q = await Servicios.Windhawk.QuitarAsync(estilo, []);
                        if (q.Exito) Servicios.EstilosWindhawkActivos.Remove(clave); else avisos.Add(q.Mensaje);
                    }
            }
            if (quitarProgramas)
            {
                var antes = punto.Manifiesto.ProgramasPrevios.ToHashSet();
                foreach (var h in CatalogoHerramientas.Todas.Where(h => !antes.Contains(h.Clave)))
                {
                    var estado = await Servicios.Gestor.EstadoAsync(h);
                    if (!estado.Instalado) continue;
                    var d = await Servicios.Gestor.DesinstalarAsync(h);
                    if (!d.Exito) avisos.Add($"{h.Nombre}: {Ui.TextoError(d)}");
                }
            }
            new RegistroWindows().NotificarCambioDeTema();
            new Core.Cursores.RegistroCursoresWindows().Recargar();
            _estado.Text = avisos.Count == 0
                ? "✓ Restaurado. Algunos cambios (cursores, colores) se ven al momento; otros al cerrar sesión."
                : "⚠ Restaurado con avisos: " + string.Join(" · ", avisos);
        }
        catch (Exception ex)
        {
            _estado.Text = $"⚠ No se pudo restaurar: {ex.Message}";
        }
    }
}
