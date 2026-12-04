using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using PersonalizaWindows.Core.Asistente;
using PersonalizaWindows.Core.Modelos;

namespace PersonalizaWindows.Vistas;

/// <summary>Pasos 3, 4 y 5: instalar Lively, Rainmeter o Windhawk y enlazar sitios de contenido.</summary>
public sealed partial class HerramientaPagina : Page
{
    public HerramientaPagina()
    {
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is not PasoAsistente { ClaveHerramienta: { } clave } paso) return;
        var herramienta = CatalogoHerramientas.Buscar(clave);

        Cuerpo.Children.Clear();
        Cuerpo.Children.Add(Ui.Titulo(paso.Titulo));
        Cuerpo.Children.Add(Ui.Parrafo(paso.Subtitulo));
        Cuerpo.Children.Add(new TarjetaHerramienta(herramienta));

        var (sitios, nota) = paso.Tipo switch
        {
            TipoPaso.Fondos => (SitiosRecomendados.Fondos,
                "Próximamente: galería de fondos con vista previa y aplicación en un clic. " +
                "Por ahora, descarga un video desde estos sitios y ábrelo con Lively."),
            TipoPaso.Widgets => (SitiosRecomendados.Widgets,
                "Próximamente: galería de skins famosas (Mond, Elegance 2, Sonder…) que se instalan y activan solas."),
            _ => (SitiosRecomendados.Barra,
                "Próximamente: lista de mods con interruptores (barra transparente, iconos centrados, menú Inicio)."),
        };
        Cuerpo.Children.Add(Ui.Subtitulo("Contenido"));
        Cuerpo.Children.Add(Ui.Parrafo(nota));
        Cuerpo.Children.Add(Ui.Sitios(sitios));
    }
}
