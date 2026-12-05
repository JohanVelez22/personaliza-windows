using System.Text.Json;
using PersonalizaWindows.Core.Asistente;
using PersonalizaWindows.Core.Configuracion;

namespace PersonalizaWindows;

/// <summary>Pasa la configuración entre la app (lo elegido en cada paso) y un archivo .wolfcore-config.json.</summary>
internal static class ConfiguracionApp
{
    /// <summary>Sección que corresponde a cada paso del asistente (null en Bienvenida y Resumen: allí se usa todo).</summary>
    public static SeccionConfig? SeccionDe(TipoPaso tipo) => tipo switch
    {
        TipoPaso.Estilo => SeccionConfig.Plantilla,
        TipoPaso.Fondos => SeccionConfig.Fondo,
        TipoPaso.BarraYVentanas => SeccionConfig.Barra,
        TipoPaso.Widgets => SeccionConfig.Widgets,
        TipoPaso.Cursores => SeccionConfig.Cursores,
        TipoPaso.Terminal => SeccionConfig.Terminal,
        TipoPaso.Avanzado => SeccionConfig.Avanzado,
        TipoPaso.WindowsYDetalles => SeccionConfig.Windows,
        _ => null,
    };

    public static string Nombre(SeccionConfig s) => Core.Localizacion.Idiomas.T(s switch
    {
        SeccionConfig.Plantilla => "plantilla",
        SeccionConfig.Fondo => "fondo",
        SeccionConfig.Barra => "barra y ventanas",
        SeccionConfig.Widgets => "widgets",
        SeccionConfig.Cursores => "cursores",
        SeccionConfig.Terminal => "terminal",
        SeccionConfig.Avanzado => "Sandbox y Linux",
        SeccionConfig.Windows => "Windows y detalles",
        SeccionConfig.Apariencia => "apariencia de la app",
        _ => "plantillas propias",
    });

    /// <summary>Lo que hay elegido ahora en toda la app.</summary>
    public static ConfiguracionWolfCore Capturar()
    {
        var pendientesBarra = Servicios.EstilosWindhawkActivos.Union(Servicios.WindhawkPendientes).ToList();
        var c = new ConfiguracionWolfCore
        {
            Plantilla = Servicios.EstiloElegido,
            PlantillaPropia = Servicios.PlantillaPropiaElegida,
            Fondo = Servicios.FondoElegido,
            EstilosWindhawk = pendientesBarra,
            Skins = [.. Servicios.SkinsElegidas],
            Cursores = new ConfigCursores(Servicios.CursoresActivos?.Id ?? Servicios.CursoresPendientes, Servicios.TamanoCursores.ToString()),
            Terminal = Clonar(Servicios.OpcionesTerminal),
            Avanzado = ConfigAvanzado.Desde(Servicios.OpcionesAvanzadas),
            Windows = Clonar(Servicios.OpcionesWindows),
            PlantillasPropias = [.. Servicios.Plantillas.Listar()],
        };
        if (Servicios.Ventana?.Preferencias is { } p)
            c.Apariencia = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(JsonSerializer.Serialize(p));
        return c;
    }

    /// <summary>Pone en la app lo que trae el archivo. No instala nada: se aplica después con "Aplicar todo" (o en cada paso).</summary>
    public static IReadOnlyList<string> Cargar(ConfiguracionWolfCore c)
    {
        var hecho = new List<string>();
        if (c.PlantillasPropias is { } propias)
        {
            foreach (var p in propias)
                try { Servicios.Plantillas.Incorporar(p); }
                catch (ArgumentException ex) { Servicios.Registrar("Importar plantilla: " + ex.Message); }
            hecho.Add($"{propias.Count} plantilla(s) propia(s)");
        }
        if (c.Tiene(SeccionConfig.Plantilla))
        {
            Servicios.EstiloElegido = c.Plantilla;
            Servicios.PlantillaPropiaElegida = c.PlantillaPropia;
            hecho.Add("plantilla");
        }
        if (c.Fondo is not null && Core.Fondos.CatalogoFondos.Todos.Any(f => f.Clave == c.Fondo))
        {
            Servicios.FondoElegido = c.Fondo;
            hecho.Add("fondo");
        }
        if (c.EstilosWindhawk is { } estilos)
        {
            Servicios.WindhawkPendientes.Clear();
            foreach (var e in estilos.Where(e => Core.Windhawk.CatalogoWindhawk.Buscar(e) is not null)) Servicios.WindhawkPendientes.Add(e);
            hecho.Add("estilos de la barra y ventanas");
        }
        if (c.Skins is { } skins)
        {
            Servicios.SkinsElegidas.Clear();
            foreach (var s in skins.Where(s => Core.Rainmeter.CatalogoSkins.Todas.Any(x => x.Clave == s))) Servicios.SkinsElegidas.Add(s);
            hecho.Add("widgets");
        }
        if (c.Cursores is { } cur)
        {
            if (Enum.TryParse<Core.Cursores.TamanoCursor>(cur.Tamano, out var t) && Enum.IsDefined(t)) Servicios.TamanoCursores = t;
            Servicios.CursoresPendientes = cur.Paquete is not null && Core.Cursores.CatalogoCursores.Buscar(cur.Paquete) is not null ? cur.Paquete : null;
            hecho.Add("cursores");
        }
        if (c.Terminal is { } term)
        {
            Copiar(term, Servicios.OpcionesTerminal);
            hecho.Add("terminal");
        }
        if (c.Avanzado is { } av)
        {
            av.Aplicar(Servicios.OpcionesAvanzadas);
            hecho.Add("Sandbox y Linux");
        }
        if (c.Windows is { } w)
        {
            Copiar(w, Servicios.OpcionesWindows);
            hecho.Add("Windows y detalles");
        }
        if (c.Apariencia is { } ap && Servicios.Ventana is { } ventana)
        {
            try
            {
                var p = JsonSerializer.Deserialize<Preferencias>(JsonSerializer.Serialize(ap));
                if (p is not null)
                {
                    if (Enum.IsDefined(p.Tema)) ventana.ElegirModo(p.Tema);
                    if (Enum.IsDefined(p.Fondo)) ventana.ElegirFondo(p.Fondo);
                    ventana.ElegirIntensidad(p.Intensidad);
                    ventana.AplicarTemaVisual(p.TemaVisual);
                    if (!string.IsNullOrEmpty(p.Idioma)) ventana.ElegirIdioma(p.Idioma);
                    hecho.Add("apariencia de la app");
                }
            }
            catch (JsonException) { }
        }
        return hecho;
    }

    private static T Clonar<T>(T o) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(o))!;

    /// <summary>Copia las propiedades con set de un objeto a otro (así se conservan las instancias que usan las páginas).</summary>
    private static void Copiar<T>(T desde, T hacia)
    {
        foreach (var p in typeof(T).GetProperties().Where(p => p.CanRead && p.CanWrite))
            p.SetValue(hacia, p.GetValue(desde));
    }
}
