using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PersonalizaWindows.Core.Fuentes;

namespace PersonalizaWindows.Vistas;

/// <summary>
/// Galería de fuentes libres con vista previa: cada una se instala desde aquí, para el usuario y sin administrador.
/// En la de terminal además se elige cuál usará Windows Terminal.
/// </summary>
internal sealed class GaleriaFuentes : StackPanel
{
    private readonly Action<string>? _alElegir;
    private readonly List<(FuenteLibre Fuente, RadioButton? Elegir)> _tarjetas = [];

    /// <param name="elegida">Id de la fuente elegida (solo terminal).</param>
    /// <param name="alElegir">Si no es null, cada tarjeta tiene "Usar en la terminal".</param>
    public GaleriaFuentes(TipoFuente tipo, string? elegida = null, Action<string>? alElegir = null)
    {
        Spacing = 8;
        _alElegir = alElegir;
        var rejilla = new VariableSizedWrapGrid { Orientation = Orientation.Horizontal, ItemWidth = 316, ItemHeight = alElegir is null ? 262 : 296 };
        foreach (var f in CatalogoFuentes.DeTipo(tipo))
            rejilla.Children.Add(CrearTarjeta(f, f.Id == elegida));
        Children.Add(rejilla);
    }

    private UIElement CrearTarjeta(FuenteLibre f, bool elegida)
    {
        var panel = new StackPanel { Spacing = 4 };
        var vista = Ui.ImagenLocal(Path.Combine(Servicios.CarpetaAssets, "VistasPrevias", "fuentes", f.Id + ".png"), 640);
        vista.Stretch = Stretch.Uniform;
        panel.Children.Add(new Border { CornerRadius = new CornerRadius(6), Child = vista, Height = 76 });
        var titulo = Ui.Subtitulo(f.Nombre);
        titulo.Margin = new Thickness(0, 4, 0, 0);
        panel.Children.Add(titulo);
        var descripcion = Ui.Parrafo(f.Descripcion);
        descripcion.MaxLines = 2;
        descripcion.TextTrimming = TextTrimming.CharacterEllipsis;
        descripcion.Height = 40;
        ToolTipService.SetToolTip(descripcion, f.Descripcion);
        panel.Children.Add(descripcion);
        panel.Children.Add(Ui.Parrafo($"de {f.Autor} · {f.Licencia}"));

        var estado = Ui.Parrafo(string.Empty);
        var barra = new ProgressBar { Visibility = Visibility.Collapsed, Maximum = 100 };
        var instalar = new Button { Content = "Instalar" };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(instalar, $"Instalar {f.Nombre}");
        void Refrescar()
        {
            var instalada = Servicios.Fuentes.EstaInstalada(f);
            instalar.Visibility = instalada ? Visibility.Collapsed : Visibility.Visible;
            if (instalada) estado.Text = "✓ Instalada";
        }
        instalar.Click += async (_, _) =>
        {
            instalar.IsEnabled = false;
            barra.Visibility = Visibility.Visible;
            estado.Text = "Descargando…";
            try
            {
                var r = await Servicios.Fuentes.InstalarAsync(f, new Progress<double>(p => barra.Value = p));
                estado.Text = r.Exito ? "✓ Instalada" : "⚠ " + r.Mensaje;
                ToolTipService.SetToolTip(estado, r.Mensaje);
                Servicios.Avisar(r.Mensaje);
            }
            catch (Exception ex)
            {
                estado.Text = "⚠ " + ex.Message;
            }
            finally
            {
                barra.Visibility = Visibility.Collapsed;
                instalar.IsEnabled = true;
                Refrescar();
            }
        };

        var fila = new PanelFlujo();
        fila.Children.Add(instalar);
        RadioButton? elegir = null;
        if (_alElegir is not null)
        {
            elegir = new RadioButton { Content = "Usar en la terminal", GroupName = "fuente-terminal", IsChecked = elegida, MinWidth = 0 };
            elegir.Checked += (_, _) => _alElegir(f.Id);
            fila.Children.Add(elegir);
        }
        panel.Children.Add(fila);
        panel.Children.Add(barra);
        panel.Children.Add(estado);
        _tarjetas.Add((f, elegir));
        Loaded += (_, _) => Refrescar();

        var tarjeta = Ui.Tarjeta(panel);
        tarjeta.Margin = new Thickness(0, 0, 12, 12);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(tarjeta, $"{f.Nombre}. {f.Descripcion}");
        return tarjeta;
    }
}
