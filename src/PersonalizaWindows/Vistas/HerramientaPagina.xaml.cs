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

        // Este paso solo se usa para "Barra y ventanas": Fondos y Widgets tienen su propia página.
        var sitios = SitiosRecomendados.Barra;
        Cuerpo.Children.Add(new GaleriaWindhawk());
        const string nota = "Hay cientos de mods más en el catálogo de Windhawk: se abren aquí mismo y se activan con un clic.";
        Cuerpo.Children.Add(Ui.Subtitulo("Más mods"));
        Cuerpo.Children.Add(Ui.Parrafo(nota));
        Cuerpo.Children.Add(Ui.Sitios(sitios));
    }
}
