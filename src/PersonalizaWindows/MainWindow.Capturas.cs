using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace PersonalizaWindows;

public sealed partial class MainWindow
{
    /// <summary>Recorre los pasos y "Mis programas", guarda una imagen PNG de cada uno y cierra la app.</summary>
    public async Task CapturarPasosAsync(string carpeta, bool oscuro)
    {
        Directory.CreateDirectory(carpeta);
        try
        {
            Directory.CreateDirectory(carpeta);
            await File.AppendAllTextAsync(Path.Combine(carpeta, "registro.txt"), $"Inicio {DateTime.Now:O}{Environment.NewLine}");
            // La captura no incluye el efecto Mica: se usa el fondo sólido del tema.
            AplicarTema(oscuro ? TemaApp.Oscuro : TemaApp.Claro);
            Raiz.Background = (Brush)Application.Current.Resources["SolidBackgroundFillColorBaseBrush"];
            var tema = oscuro ? "oscuro" : "claro";

            await Task.Delay(4000);
            // Con una plantilla elegida, las capturas muestran todos los pasos rellenados.
            var plantilla = Core.Plantillas.CatalogoPlantillas.Buscar("Gamer / Neón");
            Servicios.EstiloElegido = plantilla.Nombre;
            Servicios.FondoElegido = Core.Plantillas.CatalogoPlantillas.Aplicar(plantilla, Servicios.OpcionesTerminal,
                Servicios.OpcionesWindows, Servicios.SkinsElegidas, Servicios.OpcionesAvanzadas);
            for (var i = 0; i < _asistente.Pasos.Count; i++)
            {
                _asistente.Ir(i);
                await Task.Delay(i == 0 ? 6000 : 3000); // deja que winget termine de comprobar
                await GuardarAsync(Path.Combine(carpeta, $"{tema}-paso-{i + 1}.png"));
            }
            MostrarProgramas();
            await Task.Delay(15000); // winget tarda en responder por cada programa
            await GuardarAsync(Path.Combine(carpeta, $"{tema}-mis-programas.png"));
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
