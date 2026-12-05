using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace PersonalizaWindows.Vistas;

/// <summary>
/// Cuadrícula que reparte el ancho disponible: tantas columnas como quepan con <see cref="AnchoMinimo"/>
/// y todas estiradas por igual, así no queda un tercio vacío a la derecha ni se cortan tarjetas.
/// Cada fila mide lo que su tarjeta más alta.
/// </summary>
internal sealed class RejillaAdaptable : Panel
{
    public double AnchoMinimo { get; set; } = 260;
    public double Espacio { get; set; } = 12;

    private (int Columnas, double Ancho) Columnas(double disponible)
    {
        if (double.IsInfinity(disponible) || disponible <= 0) return (1, AnchoMinimo);
        var columnas = Math.Max(1, (int)((disponible + Espacio) / (AnchoMinimo + Espacio)));
        columnas = Math.Min(columnas, Math.Max(1, Children.Count));
        return (columnas, (disponible - Espacio * (columnas - 1)) / columnas);
    }

    protected override Size MeasureOverride(Size disponible)
    {
        var (columnas, ancho) = Columnas(disponible.Width);
        double alto = 0, altoFila = 0;
        for (var i = 0; i < Children.Count; i++)
        {
            Children[i].Measure(new Size(ancho, double.PositiveInfinity));
            altoFila = Math.Max(altoFila, Children[i].DesiredSize.Height);
            if (i % columnas == columnas - 1 || i == Children.Count - 1)
            {
                alto += altoFila + (i == Children.Count - 1 ? 0 : Espacio);
                altoFila = 0;
            }
        }
        var total = double.IsInfinity(disponible.Width) ? columnas * ancho + (columnas - 1) * Espacio : disponible.Width;
        return new Size(total, alto);
    }

    protected override Size ArrangeOverride(Size final)
    {
        var (columnas, ancho) = Columnas(final.Width);
        double y = 0;
        for (var inicio = 0; inicio < Children.Count; inicio += columnas)
        {
            var fin = Math.Min(inicio + columnas, Children.Count);
            double altoFila = 0;
            for (var i = inicio; i < fin; i++) altoFila = Math.Max(altoFila, Children[i].DesiredSize.Height);
            for (var i = inicio; i < fin; i++)
                Children[i].Arrange(new Rect((i - inicio) * (ancho + Espacio), y, ancho, altoFila));
            y += altoFila + Espacio;
        }
        return final;
    }
}
