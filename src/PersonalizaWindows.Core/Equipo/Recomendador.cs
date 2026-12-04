using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Plantillas;
using PersonalizaWindows.Core.Terminal;
using PersonalizaWindows.Core.Windows;

namespace PersonalizaWindows.Core.Equipo;

public enum Potencia { Basica, Media, Alta }

public enum TipoConsejo { Bien, Aviso, Sugerencia }

public sealed record Consejo(TipoConsejo Tipo, string Titulo, string Detalle);

/// <param name="Plantilla">Nombre de la plantilla que mejor le va al equipo.</param>
/// <param name="Fondo">Fondo sugerido (clave del catálogo).</param>
public sealed record Diagnostico(Potencia Potencia, string Resumen, string Plantilla, string Fondo, bool Videos4K,
    bool SandboxViable, bool WslViable, IReadOnlyList<Consejo> Consejos);

/// <summary>
/// Decide qué es viable en este equipo y qué conviene: fondos ligeros o videos 4K, Sandbox y WSL,
/// efectos de transparencia y qué plantilla empezar.
/// </summary>
public static class Recomendador
{
    public static Potencia Clasificar(InfoEquipo e)
    {
        if (e.RamGb < 7.5 || e.Hilos is > 0 and < 4) return Potencia.Basica;
        if (e.RamGb >= 15.5 && e.Hilos >= 8 && e.TieneGraficaDedicada) return Potencia.Alta;
        return Potencia.Media;
    }

    public static Diagnostico Analizar(InfoEquipo e, string? edicion)
    {
        var potencia = Clasificar(e);
        var c = new List<Consejo>();

        // --- Rendimiento y fondos ---
        var videos4K = potencia != Potencia.Basica && (e.TieneGraficaDedicada || e.RamGb >= 15.5);
        switch (potencia)
        {
            case Potencia.Basica:
                c.Add(new(TipoConsejo.Aviso, "Equipo modesto: fondos ligeros",
                    $"Con {e.RamGb:0.#} GB de RAM y {e.Hilos} hilos conviene un fondo animado ligero (Ondas o Aurora) en vez de videos 4K, " +
                    "y no tener más de dos o tres widgets a la vez."));
                break;
            case Potencia.Media:
                c.Add(new(TipoConsejo.Bien, "Va bien con fondos animados",
                    videos4K ? "Puede mover fondos animados y videos 4K. Lively los pausa solo cuando juegas o usas pantalla completa."
                             : "Puede mover los fondos animados propios sin problema. Los videos 4K funcionan, pero gastan más batería y memoria."));
                break;
            default:
                c.Add(new(TipoConsejo.Bien, "Equipo potente",
                    "Puede con todo: videos 4K, visualizadores de música y varios widgets a la vez."));
                break;
        }
        if (e.Pantalla4K && videos4K)
            c.Add(new(TipoConsejo.Sugerencia, "Tu pantalla es 4K", "Los videos 4K de la galería se verán a resolución nativa."));
        else if (e.Pantalla4K)
            c.Add(new(TipoConsejo.Sugerencia, "Pantalla 4K en equipo justo", "Los fondos animados propios se dibujan a cualquier resolución y gastan menos que un video 4K."));
        if (e.Portatil)
            c.Add(new(TipoConsejo.Sugerencia, "Es un portátil",
                "En Lively activa \"Pausar con batería\" para que el fondo no gaste energía cuando no estés enchufado."));
        if (e.Graficas.Count > 0 && e.Graficas.All(g => g.Integrada) && potencia != Potencia.Basica)
            c.Add(new(TipoConsejo.Sugerencia, "Gráficos integrados",
                $"{e.Graficas[0].Nombre} comparte la memoria con el sistema: mejor un fondo animado propio que un video 4K."));

        // --- Windows ---
        if (!e.EsWindows11 && e.Build > 0)
            c.Add(new(TipoConsejo.Aviso, "Windows 10",
                "El efecto Mica de Windows 11 no existe en Windows 10: la app usa acrílico. Algunos mods de Windhawk son solo para Windows 11."));
        if (e.EsArm)
            c.Add(new(TipoConsejo.Aviso, "Procesador ARM",
                "Rainmeter y algunos mods funcionan con emulación y pueden ir más lentos."));

        // --- Sandbox y WSL ---
        var sandboxEdicion = ConfiguradorAvanzado.EdicionPermiteSandbox(edicion);
        var sandboxViable = sandboxEdicion && e.VirtualizacionLista && e.RamGb >= 7.5 && !e.EsMaquinaVirtual;
        var wslViable = e.VirtualizacionLista && e.DiscoLibreGb >= 10 && !e.EsMaquinaVirtual;
        if (!e.VirtualizacionLista && !e.EsMaquinaVirtual)
            c.Add(new(TipoConsejo.Aviso, "Virtualización apagada en la BIOS",
                "WSL y Windows Sandbox la necesitan. Entra en la BIOS/UEFI al encender el equipo y activa Intel VT-x o AMD-V (SVM)."));
        if (e.EsMaquinaVirtual)
            c.Add(new(TipoConsejo.Aviso, "Estás en una máquina virtual",
                "WSL y Sandbox necesitan virtualización anidada, que muchas máquinas virtuales no tienen."));
        if (!sandboxEdicion)
            c.Add(new(TipoConsejo.Aviso, "Sin Windows Sandbox", "Tu edición de Windows no lo incluye (hace falta Pro, Enterprise o Education)."));
        else if (sandboxEdicion && e.RamGb < 7.5)
            c.Add(new(TipoConsejo.Aviso, "Sandbox justo de memoria", "Windows Sandbox pide 4 GB y va bien con 8 GB o más de RAM."));
        if (e.DiscoLibreGb is > 0 and < 10)
            c.Add(new(TipoConsejo.Aviso, "Poco espacio libre",
                $"Quedan {e.DiscoLibreGb:0.#} GB en el disco. WSL con Linux necesita unos 10 GB; libera espacio antes de instalarlo."));
        else if (wslViable)
            c.Add(new(TipoConsejo.Bien, "Listo para Linux (WSL)", $"Virtualización activa y {e.DiscoLibreGb:0} GB libres."));

        var plantilla = potencia switch
        {
            Potencia.Alta => "Gamer / Neón",
            Potencia.Basica => "Minimalista",
            _ => e.Portatil ? "Estudiante" : "Productivo",
        };
        var fondo = potencia == Potencia.Basica ? "ondas" : CatalogoPlantillas.Buscar(plantilla).Fondo ?? "ondas";
        if (!videos4K && fondo is "iss-tierra" or "tierra-noche") fondo = "aurora";

        var resumen = potencia switch
        {
            Potencia.Basica => "Equipo modesto: lo recomendado es un estilo limpio y ligero.",
            Potencia.Media => "Equipo equilibrado: puede con casi todo.",
            _ => "Equipo potente: puede con todo, incluidos videos 4K y efectos.",
        };
        return new Diagnostico(potencia, resumen, plantilla, fondo, videos4K, sandboxViable, wslViable, c);
    }

    /// <summary>Aplica la plantilla sugerida y ajusta lo que el equipo no aguanta o no permite.</summary>
    public static string? Aplicar(Diagnostico d, OpcionesTerminal terminal, OpcionesWindows windows, ISet<string> skins, OpcionesAvanzadas avanzadas)
    {
        CatalogoPlantillas.Aplicar(CatalogoPlantillas.Buscar(d.Plantilla), terminal, windows, skins, avanzadas);
        avanzadas.Sandbox &= d.SandboxViable;
        avanzadas.Wsl &= d.WslViable;
        if (d.Potencia == Potencia.Basica)
        {
            avanzadas.HerramientasLinux.Remove("hollywood");
            // Menos widgets en equipos modestos: solo el primero de la plantilla.
            foreach (var extra in skins.Skip(1).ToList()) skins.Remove(extra);
        }
        return d.Fondo;
    }
}
