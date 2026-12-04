using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PersonalizaWindows.Core.Modelos;

namespace PersonalizaWindows.Vistas;

/// <summary>Paso 7: lista lo elegido e instala todo con un botón.</summary>
public sealed partial class ResumenPagina : Page
{
    private readonly Button _aplicar;

    public ResumenPagina()
    {
        InitializeComponent();
        Cuerpo.Children.Add(Ui.Titulo("Resumen"));

        var claves = Servicios.Asistente.HerramientasElegidas();
        var estilo = Servicios.EstiloElegido ?? "ninguno";
        Cuerpo.Children.Add(Ui.Parrafo(claves.Count == 0
            ? "Saltaste todos los pasos de instalación. Vuelve atrás si quieres instalar algo."
            : $"Estilo: {estilo}. Se instalará lo siguiente. Windows puede pedirte permiso de administrador una vez por programa."));

        foreach (var clave in claves)
        {
            Cuerpo.Children.Add(new TarjetaHerramienta(CatalogoHerramientas.Buscar(clave)));
        }

        _aplicar = new Button
        {
            Content = "Aplicar todo",
            Style = (Style)Application.Current.Resources["AccentButtonStyle"],
            IsEnabled = claves.Count > 0,
        };
        _aplicar.Click += async (_, _) => await AplicarAsync();
        Cuerpo.Children.Add(_aplicar);
    }

    private async Task AplicarAsync()
    {
        _aplicar.IsEnabled = false;
        var errores = 0;
        foreach (var clave in Servicios.Asistente.HerramientasElegidas())
        {
            if (Servicios.Estados.TryGetValue(clave, out var e) &&
                e.Fase is FaseInstalacion.YaInstalada or FaseInstalacion.Completada)
                continue;
            var final = await Servicios.InstalarAsync(CatalogoHerramientas.Buscar(clave));
            if (final.Fase == FaseInstalacion.Error) errores++;
        }
        _aplicar.Content = errores == 0 ? "¡Listo!" : $"Terminado con {errores} error(es)";
        _aplicar.IsEnabled = errores > 0;
    }
}
