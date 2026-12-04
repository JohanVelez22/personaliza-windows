using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace PersonalizaWindows;

public sealed partial class MainWindow
{
    /// <summary>Recorre los 7 pasos, guarda una imagen PNG de cada uno y cierra la app.</summary>
    public async Task CapturarPasosAsync(string carpeta, bool oscuro)
    {
        Directory.CreateDirectory(carpeta);
        try
        {
            Directory.CreateDirectory(carpeta);
            await File.AppendAllTextAsync(Path.Combine(carpeta, "registro.txt"), $"Inicio {DateTime.Now:O}{Environment.NewLine}");
            Raiz.RequestedTheme = oscuro ? ElementTheme.Dark : ElementTheme.Light;
            // La captura no incluye el efecto Mica: se usa el fondo sólido del tema.
            Raiz.Background = (Brush)Application.Current.Resources["SolidBackgroundFillColorBaseBrush"];
            var tema = oscuro ? "oscuro" : "claro";

            await Task.Delay(4000);
            for (var i = 0; i < _asistente.Pasos.Count; i++)
            {
                _asistente.Ir(i);
                await Task.Delay(i == 0 ? 6000 : 3000); // deja que winget termine de comprobar
                await GuardarAsync(Path.Combine(carpeta, $"{tema}-paso-{i + 1}.png"));
            }
        }
        catch (Exception ex)
        {
            await File.AppendAllTextAsync(Path.Combine(carpeta, "error.txt"), ex + Environment.NewLine);
        }
        finally
        {
            Application.Current.Exit();
        }
    }

    private async Task GuardarAsync(string ruta)
    {
        var imagen = new RenderTargetBitmap();
        await imagen.RenderAsync(Raiz);
        var pixeles = await imagen.GetPixelsAsync();

        using var memoria = new InMemoryRandomAccessStream();
        var codificador = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, memoria);
        codificador.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied,
            (uint)imagen.PixelWidth, (uint)imagen.PixelHeight, 96, 96, pixeles.ToArray());
        await codificador.FlushAsync();

        memoria.Seek(0);
        await using var archivo = File.Create(ruta);
        await memoria.AsStreamForRead().CopyToAsync(archivo);
    }
}
