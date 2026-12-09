using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PersonalizaWindows.Core.Windhawk;

namespace PersonalizaWindows.Vistas;

/// <summary>
/// Estilos de Windhawk con un clic (Explorador translúcido, barra dock, Inicio limpio…).
/// Se instalan con windhawk-cli, sin abrir Windhawk; cada uno se quita con otro clic.
/// </summary>
internal sealed class GaleriaWindhawk : StackPanel
{
    private readonly TextBlock _estadoCli;
    private readonly Button _instalarCli;
    private readonly ProgressBar _barraCli;
    private readonly Dictionary<string, (Button Boton, TextBlock Estado)> _tarjetas = new();
    private HashSet<string> _activos = [];
    private bool _ocupado;

    public GaleriaWindhawk()
    {
        Spacing = 10;
        Children.Add(Ui.Subtitulo("Estilos para Windows con un clic"));
        Children.Add(Ui.Parrafo("Elige cómo quieres que se vean el Explorador, la barra de tareas y el menú Inicio. " +
            "Se aplican al momento y se quitan con otro clic. Funcionan en Windows 11."));

        _estadoCli = Ui.Parrafo("Comprobando Windhawk…");
        _instalarCli = new Button { Content = "Instalar Windhawk 2.0", Visibility = Visibility.Collapsed };
        _instalarCli.Click += async (_, _) => await InstalarCliAsync();
        _barraCli = new ProgressBar { Visibility = Visibility.Collapsed, Maximum = 1 };
        var aviso = new StackPanel { Spacing = 6 };
        aviso.Children.Add(_estadoCli);
        aviso.Children.Add(_instalarCli);
        aviso.Children.Add(_barraCli);
        Children.Add(Ui.Tarjeta(aviso));

        foreach (var zona in CatalogoWindhawk.Estilos.GroupBy(e => e.Zona))
        {
            var titulo = Ui.Subtitulo(zona.Key);
            titulo.FontSize = 16;
            Children.Add(titulo);
            var rejilla = new RejillaAdaptable { AnchoMinimo = 272 };
            foreach (var e in zona) rejilla.Children.Add(CrearTarjeta(e));
            Children.Add(rejilla);
        }
        Children.Add(Ui.Parrafo("Los mods son de código abierto y se descargan del catálogo oficial de Windhawk. " +
            "Las vistas previas vienen de las guías de estilos de sus autores."));

        Loaded += async (_, _) => await RefrescarAsync();
    }

    private UIElement CrearTarjeta(EstiloWindhawk e)
    {
        var panel = new StackPanel { Spacing = 4 };
        if (e.Vista is { } vista)
        {
            var imagen = Ui.ImagenWeb(new Uri(vista), 560);
            imagen.Stretch = Stretch.UniformToFill;
            panel.Children.Add(Ui.Marco(Ui.ConAlternativa(imagen, Ui.SinVista(e.Nombre, "\uE737")), 140)); // Ventana
        }
        var titulo = Ui.Subtitulo(e.Nombre);
        titulo.Margin = new Thickness(0, 4, 0, 0);
        panel.Children.Add(titulo);
        var descripcion = Ui.Parrafo(e.Descripcion);
        descripcion.MaxLines = 2;
        descripcion.Height = 40;
        descripcion.TextTrimming = TextTrimming.CharacterEllipsis;
        ToolTipService.SetToolTip(descripcion, e.Descripcion);
        panel.Children.Add(descripcion);
        panel.Children.Add(Ui.Parrafo($"de {e.Autor} · MIT"));
        var boton = new Button { Content = "Aplicar", IsEnabled = false };
        AutomationProperties.SetName(boton, $"Aplicar {e.Nombre}");
        boton.Click += async (_, _) => await AlternarAsync(e);
        var estado = Ui.Parrafo(string.Empty);
        var fila = new PanelFlujo();
        fila.Children.Add(boton);
        panel.Children.Add(fila);
        panel.Children.Add(estado);
        _tarjetas[e.Clave] = (boton, estado);

        var tarjeta = Ui.Tarjeta(panel);
        // El espacio entre tarjetas lo pone la rejilla adaptable.
        AutomationProperties.SetName(tarjeta, $"{e.Nombre}. {e.Descripcion}");
        return tarjeta;
    }

    private async Task RefrescarAsync()
    {
        var hay = Servicios.Windhawk.TieneCli;
        _instalarCli.Visibility = hay ? Visibility.Collapsed : Visibility.Visible;
        _estadoCli.Text = hay
            ? "Windhawk 2.0 está listo: los estilos se aplican desde aquí."
            : $"Para aplicar estilos con un clic hace falta Windhawk {CatalogoWindhawk.VersionCli} (beta oficial con línea de comandos). " +
              "Se descarga de su página de GitHub, se comprueba su huella y se instala con un permiso de administrador. Si ya tienes Windhawk 1.x, se actualiza y conserva tus mods.";
        if (hay)
        {
            try
            {
                _activos = (await Servicios.Windhawk.EstilosActivosAsync()).ToHashSet();
                Servicios.EstilosWindhawkActivos.Clear();
                Servicios.EstilosWindhawkActivos.UnionWith(_activos);
            }
            catch (Exception ex) { Servicios.Registrar("Windhawk: " + ex.Message); }
        }
        Pintar();
    }

    private void Pintar()
    {
        var hay = Servicios.Windhawk.TieneCli;
        foreach (var e in CatalogoWindhawk.Estilos)
        {
            var (boton, estado) = _tarjetas[e.Clave];
            var activo = _activos.Contains(e.Clave);
            boton.Content = activo ? "Quitar" : "Aplicar";
            AutomationProperties.SetName(boton, $"{boton.Content} {e.Nombre}");
            boton.IsEnabled = hay && !_ocupado;
            if (!_ocupado) estado.Text = activo ? "Activo" : string.Empty;
        }
    }

    private async Task InstalarCliAsync()
    {
        _instalarCli.IsEnabled = false;
        _barraCli.Visibility = Visibility.Visible;
        _estadoCli.Text = "Descargando Windhawk…";
        try
        {
            await Servicios.AsegurarOriginalAsync();
            var r = await Servicios.Windhawk.InstalarWindhawkAsync(new Progress<double>(p => _barraCli.Value = p));
            Servicios.Avisar(r.Mensaje);
            if (!r.Exito) _estadoCli.Text = r.Mensaje;
        }
        catch (Exception ex)
        {
            // Sin esto, un fallo de red dejaba el texto en "Descargando Windhawk…" para siempre.
            _estadoCli.Text = "No se pudo instalar Windhawk: " + ex.Message;
            Servicios.Registrar("Windhawk: " + ex);
        }
        finally
        {
            _barraCli.Visibility = Visibility.Collapsed;
            _instalarCli.IsEnabled = true;
        }
        if (Servicios.Windhawk.TieneCli) await RefrescarAsync();
    }

    private async Task AlternarAsync(EstiloWindhawk e)
    {
        if (_ocupado) return;
        _ocupado = true;
        var estado = _tarjetas[e.Clave].Estado;
        Pintar();
        try
        {
            await Servicios.AsegurarOriginalAsync();
            if (_activos.Contains(e.Clave))
            {
                estado.Text = "Quitando…";
                var r = await Servicios.Windhawk.QuitarAsync(e, ActivosSin(e.Clave));
                if (r.Exito) { _activos.Remove(e.Clave); Servicios.EstilosWindhawkActivos.Remove(e.Clave); }
                Informar(estado, r);
            }
            else
            {
                // Solo un estilo por zona: el anterior se quita primero.
                foreach (var otro in CatalogoWindhawk.Estilos.Where(o => _activos.Contains(o.Clave) && CatalogoWindhawk.Excluyentes(o, e)).ToList())
                {
                    var q = await Servicios.Windhawk.QuitarAsync(otro, ActivosSin(otro.Clave).Append(e));
                    if (q.Exito) { _activos.Remove(otro.Clave); Servicios.EstilosWindhawkActivos.Remove(otro.Clave); }
                }
                estado.Text = "Instalando… (puede tardar un minuto)";
                var r = await Servicios.Windhawk.AplicarAsync(e);
                if (r.Exito) { _activos.Add(e.Clave); Servicios.EstilosWindhawkActivos.Add(e.Clave); }
                Informar(estado, r);
            }
        }
        catch (Exception ex)
        {
            estado.Text = "No se pudo: " + ex.Message;
        }
        finally
        {
            _ocupado = false;
            var texto = estado.Text;
            Pintar();
            if (!_activos.Contains(e.Clave) || texto.StartsWith("No se", StringComparison.Ordinal)) estado.Text = texto;
        }
    }

    private IEnumerable<EstiloWindhawk> ActivosSin(string clave) =>
        CatalogoWindhawk.Estilos.Where(o => o.Clave != clave && _activos.Contains(o.Clave));

    private static void Informar(TextBlock estado, ResultadoWindhawk r)
    {
        estado.Text = r.Exito ? r.Mensaje : "No se pudo: " + r.Mensaje;
        ToolTipService.SetToolTip(estado, Servicios.Windhawk.UltimaSalida);
        Servicios.Registrar("Windhawk: " + r.Mensaje + " · " + Servicios.Windhawk.UltimaSalida);
        Servicios.Avisar(r.Mensaje);
    }
}
