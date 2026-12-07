using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using PersonalizaWindows.Core.Localizacion;

namespace PersonalizaWindows.Vistas;

/// <summary>
/// Traduce una pantalla ya construida: recorre sus controles y cambia los textos en español que tienen traducción
/// en <see cref="Idiomas"/>. Lo que no tiene traducción se queda como está. En español no hace nada.
/// </summary>
internal static class Traduccion
{
    public static void Aplicar(DependencyObject? raiz)
    {
        if (raiz is null || Idiomas.Actual == Idiomas.PorDefecto) return;
        Recorrer(raiz, 0);
    }

    private static void Recorrer(DependencyObject o, int profundidad)
    {
        if (profundidad > 64) return;
        switch (o)
        {
            case TextBlock t:
                if (t.Inlines.Count > 1)
                    foreach (var r in t.Inlines.OfType<Run>()) r.Text = Idiomas.T(r.Text);
                else t.Text = Idiomas.T(t.Text);
                break;
            case ToggleSwitch s:
                if (s.Header is string hs) s.Header = Idiomas.T(hs);
                break;
            case RadioButtons rb:
                if (rb.Header is string hr) rb.Header = Idiomas.T(hr);
                foreach (var i in rb.Items) if (i is DependencyObject d) Recorrer(d, profundidad + 1);
                break;
            case ComboBox cb:
                if (cb.Header is string hc) cb.Header = Idiomas.T(hc);
                break;
            case Slider sl:
                if (sl.Header is string hsl) sl.Header = Idiomas.T(hsl);
                break;
            case TextBox tb:
                if (tb.Header is string ht) tb.Header = Idiomas.T(ht);
                tb.PlaceholderText = Idiomas.T(tb.PlaceholderText);
                break;
            case InfoBar ib:
                ib.Title = Idiomas.T(ib.Title);
                ib.Message = Idiomas.T(ib.Message);
                break;
            case Expander ex:
                if (ex.Header is string he) ex.Header = Idiomas.T(he);
                break;
        }
        if (o is ContentControl { Content: string c } cc) cc.Content = Idiomas.T(c);
        if (o is FrameworkElement fe && ToolTipService.GetToolTip(fe) is string tip) ToolTipService.SetToolTip(fe, Idiomas.T(tip));

        var hijos = VisualTreeHelper.GetChildrenCount(o);
        if (hijos > 0)
        {
            for (var i = 0; i < hijos; i++)
            {
                // El árbol puede cambiar mientras se recorre (una galería que se rellena, una página que se cierra).
                DependencyObject hijo;
                try { hijo = VisualTreeHelper.GetChild(o, i); }
                catch (System.Runtime.InteropServices.COMException) { return; }
                Recorrer(hijo, profundidad + 1);
            }
            return;
        }
        // Antes de dibujarse, un control aún no tiene hijos visuales: se recorre su contenido lógico.
        switch (o)
        {
            case Panel p: foreach (var h in p.Children) Recorrer(h, profundidad + 1); break;
            case Border b when b.Child is not null: Recorrer(b.Child, profundidad + 1); break;
            case ContentControl { Content: DependencyObject d }: Recorrer(d, profundidad + 1); break;
            case ItemsControl ic: foreach (var i in ic.Items) if (i is DependencyObject d3) Recorrer(d3, profundidad + 1); break;
        }
    }
}
