using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;

namespace PersonalizaWindows.Vistas;

/// <summary>
/// Navegador dentro de la app (WebView2) para sitios de descarga manual y páginas de autores.
/// Lo que se descargue va a la carpeta Descargas, donde la app lo detecta y ofrece aplicarlo.
/// </summary>
internal sealed class VentanaNavegador : Window
{
    private readonly WebView2 _web = new();
    private readonly TextBlock _direccion = new() { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };

    private VentanaNavegador(string titulo, Uri url)
    {
        Title = $"{titulo} · WolfCore Engine";
        SystemBackdrop = new Microsoft.UI.Xaml.Media.MicaBackdrop();
        var area = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Primary).WorkArea;
        int ancho = Math.Min(1200, area.Width), alto = Math.Min(820, area.Height);
        AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(area.X + (area.Width - ancho) / 2, area.Y + (area.Height - alto) / 2, ancho, alto));
        AppWindow.SetIcon(Path.Combine(Servicios.CarpetaAssets, "icono.ico"));

        var atras = new Button { Content = new SymbolIcon(Symbol.Back) };
        atras.Click += (_, _) => { if (_web.CanGoBack) _web.GoBack(); };
        atras.KeyboardAccelerators.Add(new Microsoft.UI.Xaml.Input.KeyboardAccelerator { Key = Windows.System.VirtualKey.Left, Modifiers = Windows.System.VirtualKeyModifiers.Menu });
        var recargar = new Button { Content = new SymbolIcon(Symbol.Refresh) };
        recargar.Click += (_, _) => _web.Reload();
        recargar.KeyboardAccelerators.Add(new Microsoft.UI.Xaml.Input.KeyboardAccelerator { Key = Windows.System.VirtualKey.F5 });
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(atras, "Atrás");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(recargar, "Recargar");
        ToolTipService.SetToolTip(atras, "Atrás");
        ToolTipService.SetToolTip(recargar, "Recargar");

        var barra = new Grid { Padding = new Thickness(12, 8, 12, 8), ColumnSpacing = 8 };
        barra.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        barra.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        barra.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        barra.Children.Add(atras);
        Grid.SetColumn(recargar, 1);
        barra.Children.Add(recargar);
        Grid.SetColumn(_direccion, 2);
        barra.Children.Add(_direccion);

        var nota = new InfoBar
        {
            IsOpen = true, IsClosable = true, Severity = InfoBarSeverity.Informational,
            Message = "Descarga lo que quieras desde aquí: la app lo detecta en tu carpeta Descargas y te ofrece aplicarlo.",
        };

        var raiz = new Grid();
        raiz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        raiz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        raiz.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        raiz.Children.Add(barra);
        Grid.SetRow(nota, 1);
        raiz.Children.Add(nota);
        Grid.SetRow(_web, 2);
        raiz.Children.Add(_web);
        raiz.RequestedTheme = Ui.TemaActual; // el mismo modo (claro u oscuro) que la ventana principal
        Content = raiz;

        _web.NavigationCompleted += (_, _) => _direccion.Text = _web.Source?.ToString() ?? string.Empty;
        _ = IniciarAsync(url);
    }

    private async Task IniciarAsync(Uri url)
    {
        try
        {
            await _web.EnsureCoreWebView2Async();
            // Las ventanas emergentes (anuncios, "abrir en pestaña nueva") se abren aquí mismo.
            _web.CoreWebView2.NewWindowRequested += (_, e) =>
            {
                e.Handled = true;
                if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var nueva) && nueva.Scheme == Uri.UriSchemeHttps)
                    _web.CoreWebView2.Navigate(nueva.ToString());
            };
            _web.CoreWebView2.DownloadStarting += (_, e) =>
                DispatcherQueue.TryEnqueue(() => _direccion.Text = $"Descargando {Path.GetFileName(e.ResultFilePath)}…");
            _web.Source = url;
        }
        catch (Exception ex)
        {
            _direccion.Text = $"No se pudo abrir el navegador integrado (WebView2): {ex.Message}";
        }
    }

    /// <summary>Abre una página https dentro de la app.</summary>
    public static void Abrir(string titulo, string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps) return;
        new VentanaNavegador(titulo, uri).Activate();
    }
}
