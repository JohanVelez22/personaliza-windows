using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace PersonalizaWindows.Vistas;

/// <summary>
/// Fila de botones que pasa a la línea siguiente cuando no cabe (ventanas estrechas o textos largos),
/// en vez de cortar los últimos botones como hace un StackPanel horizontal.
/// </summary>
internal sealed class PanelFlujo : Panel
{
    public double Espacio { get; set; } = 8;

    protected override Size MeasureOverride(Size disponible)
    {
        double x = 0, y = 0, altoFila = 0, ancho = 0;
        foreach (var hijo in Children)
        {
            hijo.Measure(new Size(disponible.Width, double.PositiveInfinity));
            var d = hijo.DesiredSize;
            if (x > 0 && x + d.Width > disponible.Width)
            {
                y += altoFila + Espacio;
                x = 0;
                altoFila = 0;
            }
            x += d.Width + Espacio;
            ancho = Math.Max(ancho, x - Espacio);
            altoFila = Math.Max(altoFila, d.Height);
        }
        return new Size(double.IsInfinity(disponible.Width) ? ancho : Math.Min(ancho, disponible.Width), y + altoFila);
    }

    protected override Size ArrangeOverride(Size final)
    {
        double x = 0, y = 0, altoFila = 0;
        foreach (var hijo in Children)
        {
            var d = hijo.DesiredSize;
            if (x > 0 && x + d.Width > final.Width)
            {
                y += altoFila + Espacio;
                x = 0;
                altoFila = 0;
            }
            hijo.Arrange(new Rect(x, y, Math.Min(d.Width, final.Width), d.Height));
            x += d.Width + Espacio;
            altoFila = Math.Max(altoFila, d.Height);
        }
        return final;
    }
}
