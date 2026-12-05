using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PersonalizaWindows.Core.Modelos;

namespace PersonalizaWindows.Vistas;

/// <summary>Tarjeta con nombre, licencia, botón Instalar y barra de progreso de una herramienta.</summary>
internal sealed class TarjetaHerramienta : ContentControl
{
    private readonly Herramienta _herramienta;
    private readonly Button _boton;
    private readonly ProgressBar _barra;
    private readonly TextBlock _estado;

    public TarjetaHerramienta(Herramienta herramienta)
    {
        _herramienta = herramienta;
        HorizontalContentAlignment = HorizontalAlignment.Stretch;

        // Botón normal: en cada página el único botón de color es la acción principal (Siguiente / Aplicar).
        _boton = new Button { Content = $"Instalar {herramienta.Nombre}" };
        _boton.Click += async (_, _) => await InstalarAsync();
        _barra = new ProgressBar { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 4, 0, 0) };
        _estado = Ui.Parrafo("Sin comprobar.");

        var cabecera = new Grid();
        cabecera.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        cabecera.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var nombre = Ui.Subtitulo(herramienta.Nombre);
        nombre.Margin = new Thickness(0);
        cabecera.Children.Add(nombre);
        Grid.SetColumn(_boton, 1);
        cabecera.Children.Add(_boton);

        var cuerpo = new StackPanel { Spacing = 6 };
        cuerpo.Children.Add(cabecera);
        cuerpo.Children.Add(Ui.Parrafo(herramienta.Descripcion));
        cuerpo.Children.Add(Ui.Parrafo($"Licencia {herramienta.Licencia} · se instala desde winget ({herramienta.WingetId}) o desde el instalador oficial."));
        var sitio = new HyperlinkButton { Content = "Sitio oficial", Padding = new Thickness(0) };
        sitio.Click += (_, _) => VentanaNavegador.Abrir(herramienta.Nombre, herramienta.SitioWeb);
        cuerpo.Children.Add(sitio);
        cuerpo.Children.Add(_estado);
        cuerpo.Children.Add(_barra);
        Content = Ui.Tarjeta(cuerpo);

        Loaded += async (_, _) =>
        {
            Servicios.EstadoCambio += AlCambiarEstado;
            if (Servicios.Estados.TryGetValue(_herramienta.Clave, out var conocido))
                Mostrar(conocido);
            else
                await ComprobarAsync();
        };
        Unloaded += (_, _) => Servicios.EstadoCambio -= AlCambiarEstado;
    }

    public Task<EstadoInstalacion> InstalarAsync()
    {
        _boton.IsEnabled = false;
        return Servicios.InstalarAsync(_herramienta);
    }

    private async Task ComprobarAsync()
    {
        _estado.Text = "Comprobando si ya está instalado…";
        var instalada = await Servicios.Instalador.EstaInstaladaAsync(_herramienta);
        Servicios.Anotar(new EstadoInstalacion(_herramienta.Clave,
            instalada ? FaseInstalacion.YaInstalada : FaseInstalacion.Pendiente,
            instalada ? $"{_herramienta.Nombre} ya está instalado." : $"{_herramienta.Nombre} no está instalado."));
    }

    private void AlCambiarEstado(object? sender, EstadoInstalacion estado)
    {
        if (estado.Clave == _herramienta.Clave) Mostrar(estado);
    }

    private void Mostrar(EstadoInstalacion estado)
    {
        _estado.Text = $"{Ui.TextoFase(estado.Fase)} · {estado.Mensaje}";
        var trabajando = estado.Fase is FaseInstalacion.Comprobando or FaseInstalacion.Descargando or FaseInstalacion.Instalando;
        _barra.Visibility = trabajando ? Visibility.Visible : Visibility.Collapsed;
        _barra.IsIndeterminate = estado.Porcentaje is null;
        _barra.Value = estado.Porcentaje ?? 0;

        var instalada = estado.Fase is FaseInstalacion.YaInstalada or FaseInstalacion.Completada;
        _boton.IsEnabled = !trabajando && !instalada;
        _boton.Content = instalada ? "Instalado" : estado.Fase == FaseInstalacion.Error ? "Reintentar" : $"Instalar {_herramienta.Nombre}";
    }
}
