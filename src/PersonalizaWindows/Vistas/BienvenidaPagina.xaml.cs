using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Controls;
using PersonalizaWindows.Core.Modelos;

namespace PersonalizaWindows.Vistas;

/// <summary>Paso 1: presenta la app y revisa qué herramientas ya están instaladas.</summary>
public sealed partial class BienvenidaPagina : Page
{
    public BienvenidaPagina()
    {
        InitializeComponent();
        Cuerpo.Children.Add(Ui.Titulo("Deja tu escritorio a tu gusto en pocos minutos"));
        Cuerpo.Children.Add(Ui.Parrafo(
            "Este asistente instala y configura Lively Wallpaper, Rainmeter y Windhawk sin que tengas que salir de esta ventana. " +
            "Cada paso trae una opción recomendada; puedes saltar lo que no quieras."));
        Cuerpo.Children.Add(Ui.Parrafo($"Tu PC: {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})."));

        Cuerpo.Children.Add(Ui.Subtitulo("Lo que ya tienes"));
        foreach (var herramienta in CatalogoHerramientas.Todas)
            Cuerpo.Children.Add(new TarjetaHerramienta(herramienta));

        Cuerpo.Children.Add(new CheckBox
        {
            Content = "Crear un punto de restauración antes de cambiar nada (llega en la v1)",
            IsChecked = true,
            IsEnabled = false,
        });
    }
}
