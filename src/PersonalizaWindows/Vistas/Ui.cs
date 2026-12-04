using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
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

    public static TextBlock Parrafo(string texto) => new()
    {
        Text = texto,
        TextWrapping = TextWrapping.Wrap,
        Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
    };

    public static Border Tarjeta(UIElement contenido) => new()
    {
        Child = contenido,
        Padding = new Thickness(20),
        CornerRadius = new CornerRadius(8),
        Background = (Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"],
        BorderBrush = (Brush)Application.Current.Resources["CardStrokeColorDefaultBrush"],
        BorderThickness = new Thickness(1),
    };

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
