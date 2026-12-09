using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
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
            var registro = Path.Combine(carpeta, "registro.txt");
            void Anotar(string texto) => File.AppendAllText(registro, $"{DateTime.Now:HH:mm:ss.fff} {(oscuro ? "oscuro" : "claro")} {texto}{Environment.NewLine}");
            Anotar("Inicio · preferencias: " + System.Text.Json.JsonSerializer.Serialize(_preferencias));
            // La captura no incluye el efecto Mica: se usa el fondo sólido del tema.
            AplicarTema(oscuro ? TemaApp.Oscuro : TemaApp.Claro);
            FondoCaptura();
            var tema = oscuro ? "oscuro" : "claro";

            Anotar("Tema aplicado");
            await Task.Delay(4000);
            Anotar("Plantilla");
            // Animación de inicio: dos fotogramas (ensamblándose y completa).
            if (oscuro)
            {
                Anotar("Intro");
                var intro = MostrarIntro();
                await Task.Delay(1500);
                foreach (var ms in new[] { 700, 1300, 2600 })
                {
                    intro.Congelar(ms);
                    await Task.Delay(400);
                    await GuardarAsync(Path.Combine(carpeta, $"intro-{ms}ms.png"));
                }
                intro.Seguir();
                await Task.WhenAny(intro.Terminada, Task.Delay(5000));
                if (!intro.Terminada.IsCompleted) { Anotar("La intro no terminó sola"); intro.Cerrar(); await Task.WhenAny(intro.Terminada, Task.Delay(2000)); }
            }
            if (Servicios.Opcion("--rapido")) { await GuardarAsync(Path.Combine(carpeta, "diag.png")); Anotar("Fin rápido"); return; }
            // Con una plantilla elegida, las capturas muestran todos los pasos rellenados y el tema de ese tipo de usuario.
            var plantilla = Core.Plantillas.CatalogoPlantillas.Buscar(oscuro ? "Gamer / Neón" : "Estilo macOS");
            Servicios.EstiloElegido = plantilla.Nombre;
            Servicios.FondoElegido = Core.Plantillas.CatalogoPlantillas.Aplicar(plantilla, Servicios.OpcionesTerminal,
                Servicios.OpcionesWindows, Servicios.SkinsElegidas, Servicios.OpcionesAvanzadas);
            AplicarTemaVisual(Core.Apariencia.CatalogoTemas.ParaPlantilla(plantilla.Nombre)?.Clave, guardar: false);
            FondoCaptura();
            if (Servicios.Opcion("--temas")) { await CapturarTemasAsync(carpeta, oscuro, Anotar); return; }
            for (var i = 0; i < _asistente.Pasos.Count; i++)
            {
                Anotar($"Paso {i + 1}");
                _asistente.Ir(i);
                await Task.Delay(i == 0 ? 6000 : 3000); // deja que winget termine de comprobar
                await GuardarAsync(Path.Combine(carpeta, $"{tema}-paso-{i + 1}.png"));
                if (oscuro) await CapturarDesplazandoAsync(Path.Combine(carpeta, $"{tema}-paso-{i + 1}"));
            }
            // Un paso saltado se ve distinto de uno hecho en la barra de la izquierda (guion en vez de ✓).
            Anotar("Paso saltado");
            _asistente.Ir(3);
            await Task.Delay(1500);
            _asistente.Saltar();
            await Task.Delay(2500);
            await GuardarAsync(Path.Combine(carpeta, $"{tema}-paso-saltado.png"));
            MostrarProgramas();
            await Task.Delay(15000); // winget tarda en responder por cada programa
            await GuardarAsync(Path.Combine(carpeta, $"{tema}-mis-programas.png"));
            Anotar("Apariencia");
            MostrarApariencia();
            await Task.Delay(3000);
            await GuardarAsync(Path.Combine(carpeta, $"{tema}-apariencia.png"));
            // --basico: solo los pasos, Mis programas y Apariencia (la prueba del .exe único tiene 5 minutos).
            if (Servicios.Opcion("--basico")) { Anotar("Fin básico"); return; }

            // Otros temas y otros tamaños de ventana (portátil pequeño y pantalla grande).
            if (oscuro)
            {
                foreach (var clave in new[] { "catppuccin", "hacker", "wolfcore" })
                {
                    AplicarTemaVisual(clave, guardar: false);
                    FondoCaptura();
                    _asistente.Ir(1);
                    await Task.Delay(2500);
                    await GuardarAsync(Path.Combine(carpeta, $"tema-{clave}.png"));
                }
                foreach (var (ancho, alto) in new[] { (1024, 700), (860, 640) }) // el escritorio del servidor de pruebas es de 1024×768
                {
                    AppWindow.Resize(new Windows.Graphics.SizeInt32(ancho, alto));
                    foreach (var paso in new[] { 0, 1, 7 })
                    {
                        _asistente.Ir(paso);
                        await Task.Delay(3000);
                        await GuardarAsync(Path.Combine(carpeta, $"tamano-{ancho}x{alto}-paso-{paso + 1}.png"));
                    }
                }

                // Escala de pantalla 150 % y 200 %: el servidor de pruebas está al 100 %, así que se simula
                // con un área de 960×640 píxeles lógicos dibujada a 1,5× y 2× (lo que ve un portátil con escala).
                // Así se nota si una imagen se decodificó pequeña (borrosa) o si algo se corta.
                AppWindow.Resize(new Windows.Graphics.SizeInt32(1024, 740));
                Raiz.Width = 960;
                Raiz.Height = 640;
                foreach (var escala in new[] { 1.5, 2.0 })
                    foreach (var paso in new[] { 0, 1, 2, 5 })
                    {
                        _asistente.Ir(paso);
                        await Task.Delay(3500);
                        await GuardarAsync(Path.Combine(carpeta, $"escala-{escala * 100:0}-paso-{paso + 1}.png"), escala);
                    }
                Raiz.Width = Raiz.Height = double.NaN;

                // Idiomas: la misma app en inglés y francés (paso 1, plantillas, cursores y Apariencia).
                foreach (var idioma in new[] { "en", "fr" })
                {
                    ElegirIdioma(idioma);
                    foreach (var paso in new[] { 0, 1, 5 })
                    {
                        _asistente.Ir(paso);
                        await Task.Delay(3500);
                        await GuardarAsync(Path.Combine(carpeta, $"idioma-{idioma}-paso-{paso + 1}.png"));
                    }
                    MostrarApariencia();
                    await Task.Delay(3000);
                    await GuardarAsync(Path.Combine(carpeta, $"idioma-{idioma}-apariencia.png"));
                }
                ElegirIdioma("es");
            }
            await CapturarTemasAsync(carpeta, oscuro, Anotar);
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

    /// <summary>
    /// Los 19 temas con Windows en el modo contrario (la app arranca oscura y el tema es claro, o al revés):
    /// así se ve si algún texto o fondo se queda con el color del modo de Windows en vez del tema.
    /// Se cambia el tema estando en Apariencia (como lo hace el usuario) y luego se recorren varios pasos.
    /// </summary>
    private async Task CapturarTemasAsync(string carpeta, bool oscuro, Action<string> anotar)
    {
        var dir = Path.Combine(carpeta, "temas");
        Directory.CreateDirectory(dir);
        var modo = oscuro ? "win-oscuro" : "win-claro";
        AjustarBarraPasos(1300); // con los títulos de los pasos a la vista (en el servidor la ventana es estrecha)
        // Con Windows oscuro interesan sobre todo los temas claros, y al revés; el resto basta con una pantalla.
        foreach (var tema in Core.Apariencia.CatalogoTemas.Todos.Append(null))
        {
            var clave = tema?.Clave ?? Core.Apariencia.CatalogoTemas.ClaveSistema;
            anotar("Tema " + clave);
            MostrarApariencia();
            await Task.Delay(1200);
            AplicarTemaVisual(clave, guardar: false);
            FondoCaptura();
            await Task.Delay(1200);
            await GuardarAsync(Path.Combine(dir, $"{modo}-{clave}-apariencia.png"));
            var contrario = tema is not null && tema.Oscuro != oscuro;
            foreach (var paso in contrario ? new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 } : new[] { 1 })
            {
                if (paso >= _asistente.Pasos.Count) continue;
                _asistente.Ir(paso);
                await Task.Delay(paso == 3 || paso == 4 ? 3500 : 1800);
                await GuardarAsync(Path.Combine(dir, $"{modo}-{clave}-paso-{paso + 1}.png"));
            }
            if (contrario)
            {
                MostrarProgramas();
                await Task.Delay(4000);
                await GuardarAsync(Path.Combine(dir, $"{modo}-{clave}-mis-programas.png"));
            }
        }
        AjustarBarraPasos(Raiz.ActualWidth);
    }

    /// <summary>La captura no incluye el efecto Mica: debajo se pone un fondo sólido del modo que tenga la app en ese momento.</summary>
    private void FondoCaptura() => Raiz.Background = new SolidColorBrush(Raiz.ActualTheme == ElementTheme.Dark
        ? Windows.UI.Color.FromArgb(255, 0x20, 0x20, 0x20) : Windows.UI.Color.FromArgb(255, 0xF3, 0xF3, 0xF3));

    /// <summary>Baja por la página del paso y guarda una imagen por pantalla (hasta 6), para ver las secciones de abajo.</summary>
    private async Task CapturarDesplazandoAsync(string prefijo)
    {
        ScrollViewer? mayor = null;
        void Buscar(DependencyObject o)
        {
            for (var k = 0; k < VisualTreeHelper.GetChildrenCount(o); k++)
            {
                var hijo = VisualTreeHelper.GetChild(o, k);
                if (hijo is ScrollViewer sv && sv.ScrollableHeight > 0 && (mayor is null || sv.ScrollableHeight > mayor.ScrollableHeight)) mayor = sv;
                Buscar(hijo);
            }
        }
        Buscar(Raiz);
        if (mayor is null) return;
        var paso = mayor.ViewportHeight * 0.85;
        for (var n = 1; n <= 6; n++)
        {
            var destino = Math.Min(paso * n, mayor.ScrollableHeight);
            mayor.ChangeView(null, destino, null, disableAnimation: true);
            await Task.Delay(700);
            await GuardarAsync($"{prefijo}-{n + 1}.png");
            if (destino >= mayor.ScrollableHeight) break;
        }
        mayor.ChangeView(null, 0, null, disableAnimation: true);
    }

    private async Task GuardarAsync(string ruta, double escala = 1)
    {
        var imagen = new RenderTargetBitmap();
        if (escala == 1) await imagen.RenderAsync(Raiz);
        else await imagen.RenderAsync(Raiz, (int)(Raiz.ActualWidth * escala), (int)(Raiz.ActualHeight * escala));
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
