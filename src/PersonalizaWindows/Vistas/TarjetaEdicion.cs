using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PersonalizaWindows.Core.Avanzado;

namespace PersonalizaWindows.Vistas;

/// <summary>
/// Pasar de Windows Home a Pro desde la app (para tener Windows Sandbox y otras funciones), con todas las advertencias
/// sobre la licencia. Después del reinicio, muestra si Pro está activado y cómo activarlo.
/// </summary>
internal sealed class TarjetaEdicion : StackPanel
{
    // En las capturas se muestra la versión para Home, que es la que tiene el proceso completo.
    private readonly string? _edicion = Servicios.ModoCaptura ? "Core" : Servicios.Edicion;

    public TarjetaEdicion()
    {
        Spacing = 10;
        var familia = CambioEdicion.Familia(_edicion);
        switch (familia)
        {
            case FamiliaEdicion.Home:
                CrearCambio();
                break;
            case FamiliaEdicion.Pro:
                Children.Add(new TextBlock { Text = "Windows Pro", Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"] });
                Children.Add(Ui.Parrafo("Comprobando la activación…"));
                _ = RevisarActivacionAsync();
                break;
            case FamiliaEdicion.Empresa:
                Visibility = Visibility.Collapsed; // ya tiene todo
                break;
            default:
                Children.Add(new TextBlock { Text = "Pasar a Windows Pro", Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"] });
                Children.Add(Ui.Parrafo(CambioEdicion.MotivoNoDisponible(_edicion)!));
                Children.Add(BotonActivacion("Abrir Activación de Windows"));
                break;
        }
    }

    private void CrearCambio()
    {
        Children.Add(new TextBlock { Text = "Pasar de Windows Home a Pro", Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"] });
        Children.Add(Ui.Parrafo("Tu Windows es Home. Pro añade: " +
            string.Join("; ", CambioEdicion.FuncionesPro.Select(f => $"{f.Nombre} ({char.ToLowerInvariant(f.Para[0])}{f.Para[1..].TrimEnd('.')})")) + ". " +
            "El cambio se hace sin reinstalar y conserva tus archivos y programas."));

        var aviso = new InfoBar
        {
            Title = "Antes de seguir, lee esto", IsOpen = true, IsClosable = false, Severity = InfoBarSeverity.Warning,
            Content = Lista(CambioEdicion.Advertencias(conClaveGenerica: true)),
        };
        Children.Add(aviso);

        var conClave = new RadioButton { Content = "Tengo una clave de Windows Pro (la que compré)", GroupName = "pro", IsChecked = true };
        var sinClave = new RadioButton { Content = "Cambiar ahora sin clave: Pro quedará sin activar hasta que compre una", GroupName = "pro" };
        var clave = new TextBox { Header = "Clave de producto de Windows Pro", PlaceholderText = "XXXXX-XXXXX-XXXXX-XXXXX-XXXXX", MaxLength = 29, MaxWidth = 380, HorizontalAlignment = HorizontalAlignment.Left };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(clave, "Clave de producto de Windows Pro");
        var entiendo = new CheckBox { Content = new TextBlock { TextWrapping = TextWrapping.Wrap,
            Text = "Entiendo que mi licencia de Home no pasa a Pro, que el equipo se reiniciará y que tendré que activar Windows Pro con una licencia válida." } };
        var pasar = Ui.BotonAcento("Pasar a Windows Pro");
        pasar.IsEnabled = false;
        var resultado = Ui.Parrafo(string.Empty);

        void Revisar()
        {
            var conClaveSi = conClave.IsChecked == true;
            clave.Visibility = conClaveSi ? Visibility.Visible : Visibility.Collapsed;
            aviso.Content = Lista(CambioEdicion.Advertencias(conClaveGenerica: !conClaveSi));
            pasar.IsEnabled = entiendo.IsChecked == true && (!conClaveSi || CambioEdicion.NormalizarClave(clave.Text) is not null);
        }
        conClave.Checked += (_, _) => Revisar();
        sinClave.Checked += (_, _) => Revisar();
        clave.TextChanged += (_, _) => Revisar();
        entiendo.Checked += (_, _) => Revisar();
        entiendo.Unchecked += (_, _) => Revisar();

        pasar.Click += async (_, _) =>
        {
            var conClaveSi = conClave.IsChecked == true;
            var texto = conClaveSi ? clave.Text : CambioEdicion.ClaveGenerica(_edicion);
            var confirmar = conClaveSi
                ? "Windows cambiará a Pro con tu clave y se reiniciará. Guarda tu trabajo antes de seguir."
                : "Windows cambiará a Pro con la clave genérica de Microsoft y se reiniciará. Pro quedará SIN ACTIVAR: " +
                  "verás la marca de agua y la personalización de Windows estará bloqueada hasta que lo actives con una clave de Pro.";
            if (!await Ui.ConfirmarAsync(XamlRoot, "¿Pasar a Windows Pro ahora?", confirmar, "Sí, pasar a Pro")) return;
            pasar.IsEnabled = false;
            resultado.Text = "Windows te pedirá permiso de administrador…";
            var r = await Servicios.CambioEdicion.PasarAProAsync(_edicion, texto);
            resultado.Text = (r.Exito ? "✓ " : "⚠ ") + r.Mensaje;
            pasar.IsEnabled = !r.Exito;
        };

        var opciones = new StackPanel { Spacing = 6 };
        opciones.Children.Add(conClave);
        opciones.Children.Add(sinClave);
        Children.Add(opciones);
        Children.Add(clave);
        Children.Add(entiendo);
        var botones = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        botones.Children.Add(pasar);
        botones.Children.Add(BotonActivacion("Comprar Pro en Activación de Windows"));
        Children.Add(botones);
        Children.Add(resultado);
        Revisar();
    }

    private async Task RevisarActivacionAsync()
    {
        var estado = await Servicios.CambioEdicion.LicenciaAsync();
        Children.RemoveAt(Children.Count - 1);
        switch (estado)
        {
            case EstadoLicencia.Activada:
                Children.Add(Ui.Parrafo("✓ Windows Pro está activado. Puedes encender Windows Sandbox arriba."));
                break;
            case EstadoLicencia.SinActivar or EstadoLicencia.PeriodoDeGracia:
                Children.Add(new InfoBar
                {
                    Title = "Activa Windows Pro", IsOpen = true, IsClosable = false, Severity = InfoBarSeverity.Warning,
                    Message = "Tu Windows ya es Pro pero no está activado. Ve a Activación → «Cambiar clave de producto» y escribe tu clave de Pro, " +
                              "o cómprala desde ahí en Microsoft Store. Mientras tanto, la personalización de Windows puede estar bloqueada.",
                });
                Children.Add(BotonActivacion("Abrir Activación de Windows"));
                break;
            default:
                Children.Add(Ui.Parrafo("No se pudo comprobar la activación."));
                Children.Add(BotonActivacion("Abrir Activación de Windows"));
                break;
        }
    }

    private static Button BotonActivacion(string texto)
    {
        var b = new Button { Content = texto };
        b.Click += async (_, _) => await global::Windows.System.Launcher.LaunchUriAsync(new Uri(CambioEdicion.AjustesActivacion));
        return b;
    }

    private static StackPanel Lista(IEnumerable<string> puntos)
    {
        var p = new StackPanel { Spacing = 4, Margin = new Thickness(0, 0, 0, 12) };
        foreach (var punto in puntos) p.Children.Add(new TextBlock { Text = "• " + punto, TextWrapping = TextWrapping.Wrap });
        return p;
    }
}
