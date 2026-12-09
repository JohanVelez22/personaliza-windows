using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PersonalizaWindows.Core.Modelos;

namespace PersonalizaWindows.Vistas;

/// <summary>Paso 7: apariencia del propio Windows (modo oscuro, acento, transparencias, barra) y fuentes.</summary>
public sealed partial class WindowsPagina : Page
{
    public WindowsPagina()
    {
        InitializeComponent();
        var o = Servicios.OpcionesWindows;

        Cuerpo.Children.Add(Ui.Titulo("Windows y detalles"));
        Cuerpo.Children.Add(Ui.Parrafo("Ajustes del propio Windows para que todo combine. No necesitan permisos de administrador " +
            "y se pueden deshacer con un botón."));

        var opciones = new StackPanel { Spacing = 2 };
        opciones.Children.Add(Ui.Interruptor("Modo oscuro en Windows y en las apps", o.ModoOscuro, v => o.ModoOscuro = v));
        opciones.Children.Add(Ui.Interruptor("Efectos de transparencia", o.Transparencias, v => o.Transparencias = v));
        opciones.Children.Add(Ui.Interruptor("Color de acento tomado del fondo de pantalla", o.AcentoDesdeFondo, v => o.AcentoDesdeFondo = v));
        opciones.Children.Add(Ui.Interruptor("Color de acento en Inicio y la barra de tareas", o.AcentoEnBarra, v => o.AcentoEnBarra = v));
        opciones.Children.Add(Ui.Interruptor("Barra de tareas transparente (instala TranslucentTB)", o.BarraTransparente, v => o.BarraTransparente = v));
        Cuerpo.Children.Add(Ui.Tarjeta(opciones));

        var resultado = Ui.Parrafo(string.Empty);
        var aplicar = new Button { Content = "Aplicar ahora", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
        aplicar.Click += async (_, _) =>
        {
            aplicar.IsEnabled = false;
            try { resultado.Text = await AplicarAsync(); }
            catch (Exception ex) { resultado.Text = $"⚠ {ex.Message}"; }
            finally { aplicar.IsEnabled = true; }
        };
        var deshacer = new Button { Content = "Deshacer cambios" };
        deshacer.Click += async (_, _) =>
        {
            if (!await Ui.ConfirmarAsync(XamlRoot, "¿Deshacer los cambios de Windows?",
                    "Vuelven el tema, las transparencias y el color de acento que tenías antes de usar WolfCore Engine.", "Deshacer")) return;
            try
            {
                resultado.Text = await Task.Run(Servicios.Windows.Restaurar) ? "✓ Ajustes de Windows restaurados." : "No hay cambios que deshacer.";
            }
            catch (Exception ex)
            {
                resultado.Text = $"⚠ No se pudieron restaurar: {ex.Message}";
            }
        };
        var botones = new PanelFlujo();
        botones.Children.Add(aplicar);
        botones.Children.Add(deshacer);
        Cuerpo.Children.Add(botones);
        Cuerpo.Children.Add(resultado);

        Cuerpo.Children.Add(Ui.Subtitulo("Fuentes"));
        Cuerpo.Children.Add(Ui.Parrafo("Fuentes libres de Google Fonts para tus documentos, diseños y apps. Se instalan solo para tu usuario, " +
            "sin permisos de administrador, y quedan disponibles al momento en Word, Photoshop, Figma y demás. " +
            "Las fuentes con iconos para la terminal están en el paso Terminal."));
        Cuerpo.Children.Add(new GaleriaFuentes(Core.Fuentes.TipoFuente.Texto));
        Cuerpo.Children.Add(Ui.Parrafo("¿Buscas otra? Explora los catálogos completos:"));
        Cuerpo.Children.Add(Ui.Sitios(
        (SitioRecomendado[])[
            new("Google Fonts", "Fuentes libres", "https://fonts.google.com/"),
            new("Nerd Fonts", "Fuentes con iconos para la terminal", "https://www.nerdfonts.com/"),
        ]));
    }

    /// <summary>Aplica los ajustes de registro y, si se pidió, instala TranslucentTB.</summary>
    internal static async Task<string> AplicarAsync()
    {
        await Servicios.AsegurarOriginalAsync();
        try
        {
            Servicios.Windows.Aplicar(Servicios.OpcionesWindows);
        }
        catch (Exception ex)
        {
            return $"⚠ No se pudieron cambiar los ajustes: {ex.Message}";
        }

        if (!Servicios.OpcionesWindows.BarraTransparente)
            return "✓ Ajustes de Windows aplicados.";

        var estado = await Servicios.InstalarAsync(CatalogoHerramientas.TranslucentTB);
        return estado.Fase == FaseInstalacion.Error
            ? $"✓ Ajustes aplicados. ⚠ TranslucentTB: {estado.Mensaje}"
            : "✓ Ajustes aplicados y TranslucentTB instalado (búscalo en Inicio para abrirlo la primera vez).";
    }
}
