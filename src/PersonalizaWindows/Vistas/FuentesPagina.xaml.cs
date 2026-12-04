using Microsoft.UI.Xaml.Controls;
using PersonalizaWindows.Core.Modelos;

namespace PersonalizaWindows.Vistas;

/// <summary>Paso 6: fuentes, tema y acento. Solo un marcador en el prototipo.</summary>
public sealed partial class FuentesPagina : Page
{
    public FuentesPagina()
    {
        InitializeComponent();
        Cuerpo.Children.Add(Ui.Titulo("Fuentes y detalles"));
        Cuerpo.Children.Add(Ui.Parrafo(
            "Próximamente: fuentes libres con vista previa (Inter, Poppins, JetBrains Mono Nerd Font, Montserrat, Fira Code), " +
            "tema oscuro o claro y color de acento. Se instalarán solo para tu usuario, sin pedir permisos de administrador."));
        Cuerpo.Children.Add(Ui.Sitios(
        (SitioRecomendado[])[
            new("Google Fonts", "Fuentes libres", "https://fonts.google.com/"),
            new("Nerd Fonts", "Fuentes con iconos para la terminal", "https://www.nerdfonts.com/"),
        ]));
    }
}
