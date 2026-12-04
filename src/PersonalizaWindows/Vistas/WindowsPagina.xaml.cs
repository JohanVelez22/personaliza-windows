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
            resultado.Text = await AplicarAsync();
            aplicar.IsEnabled = true;
        };
        var deshacer = new Button { Content = "Volver a como estaba" };
        deshacer.Click += (_, _) => resultado.Text = Servicios.Windows.Restaurar()
            ? "✓ Ajustes de Windows restaurados."
            : "No hay cambios que deshacer.";
        var botones = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        botones.Children.Add(aplicar);
        botones.Children.Add(deshacer);
        Cuerpo.Children.Add(botones);
        Cuerpo.Children.Add(resultado);

        Cuerpo.Children.Add(Ui.Subtitulo("Fuentes"));
        Cuerpo.Children.Add(Ui.Parrafo("Próximamente: fuentes libres con vista previa (Inter, Poppins, JetBrains Mono, Montserrat) " +
            "instaladas solo para tu usuario. La terminal ya instala Meslo Nerd Font en el paso anterior."));
        Cuerpo.Children.Add(Ui.Sitios(
        (SitioRecomendado[])[
            new("Google Fonts", "Fuentes libres", "https://fonts.google.com/"),
            new("Nerd Fonts", "Fuentes con iconos para la terminal", "https://www.nerdfonts.com/"),
        ]));
    }

    /// <summary>Aplica los ajustes de registro y, si se pidió, instala TranslucentTB.</summary>
    internal static async Task<string> AplicarAsync()
    {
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
