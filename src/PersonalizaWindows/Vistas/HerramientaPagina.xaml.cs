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
        const string nota = "Los mods se eligen dentro de Windhawk: busca, por ejemplo, barra transparente, iconos centrados o menú Inicio clásico, " +
            "y actívalos con un clic. Cada mod se puede apagar cuando quieras.";
        Cuerpo.Children.Add(Ui.Subtitulo("Contenido"));
        Cuerpo.Children.Add(Ui.Parrafo(nota));
        Cuerpo.Children.Add(Ui.Sitios(sitios));
    }
}
