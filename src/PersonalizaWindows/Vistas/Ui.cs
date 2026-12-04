using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PersonalizaWindows.Core.Modelos;

namespace PersonalizaWindows.Vistas;

/// <summary>Piezas de interfaz que se repiten en varias pantallas.</summary>
internal static class Ui
{
    public static TextBlock Titulo(string texto) => new()
    {
        Text = texto,
        Style = (Style)Application.Current.Resources["TitleTextBlockStyle"],
    };

    public static TextBlock Subtitulo(string texto) => new()
    {
        Text = texto,
        Style = (Style)Application.Current.Resources["SubtitleTextBlockStyle"],
        Margin = new Thickness(0, 8, 0, 0),
    };

    // Se usan estilos con ThemeResource (App.xaml) para que el cambio de tema se vea al instante.
    public static TextBlock Parrafo(string texto) => new()
    {
        Text = texto,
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

    /// <summary>Casilla con texto que se ajusta en varias líneas.</summary>
    public static CheckBox Casilla(string texto, bool marcada, Action<bool> alCambiar)
    {
        var casilla = new CheckBox { Content = new TextBlock { Text = texto, TextWrapping = TextWrapping.Wrap }, IsChecked = marcada };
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
            panel.Children.Add(new HyperlinkButton
            {
                Content = $"{sitio.Nombre} · {sitio.ParaQue}",
                NavigateUri = new Uri(sitio.Url),
            });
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
}
