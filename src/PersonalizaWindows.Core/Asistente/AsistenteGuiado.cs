namespace PersonalizaWindows.Core.Asistente;

public enum TipoPaso
{
    Bienvenida,
    Estilo,
    Fondos,
    Widgets,
    BarraYVentanas,
    Cursores,
    Terminal,
    Avanzado,
    WindowsYDetalles,
    Resumen,
}

/// <param name="ClaveHerramienta">Herramienta que instala este paso, si alguna.</param>
public sealed record PasoAsistente(int Numero, TipoPaso Tipo, string Titulo, string Subtitulo, string? ClaveHerramienta = null);

/// <summary>Los pasos en línea recta del documento de diseño, con Atrás / Saltar / Siguiente.</summary>
public sealed class AsistenteGuiado
{
    public static IReadOnlyList<PasoAsistente> PasosPredeterminados { get; } =
    [
        new(1, TipoPaso.Bienvenida, "Bienvenida", "Revisamos tu PC y lo que ya tienes instalado."),
        new(2, TipoPaso.Estilo, "Plantilla", "Elige una plantilla según tu estilo: gamer, programador, macOS, estudiante…"),
        new(3, TipoPaso.Fondos, "Fondo animado", "Lively Wallpaper pone videos y escenas animadas de fondo.", "lively"),
        new(4, TipoPaso.Widgets, "Widgets", "Rainmeter agrega relojes, clima y más al escritorio.", "rainmeter"),
        new(5, TipoPaso.BarraYVentanas, "Barra y ventanas", "Windhawk cambia la barra de tareas y el menú Inicio.", "windhawk"),
        new(6, TipoPaso.Cursores, "Cursores", "Los cursores más populares: se instalan para tu usuario y se quitan con un clic."),
        new(7, TipoPaso.Terminal, "Terminal", "Terminal con transparencia, PowerShell 7, Oh My Posh, iconos y autocompletado."),
        new(8, TipoPaso.Avanzado, "Sandbox y Linux", "Windows Sandbox, WSL con Ubuntu y herramientas vistosas de terminal."),
        new(9, TipoPaso.WindowsYDetalles, "Windows y detalles", "Modo oscuro, color de acento, transparencias y barra de tareas."),
        new(10, TipoPaso.Resumen, "Resumen", "Revisa todo y aplícalo con un clic."),
    ];

    private readonly HashSet<int> _saltados = [];

    public AsistenteGuiado(IReadOnlyList<PasoAsistente>? pasos = null)
    {
        Pasos = pasos ?? PasosPredeterminados;
        if (Pasos.Count == 0) throw new ArgumentException("El asistente necesita al menos un paso.", nameof(pasos));
    }

    public IReadOnlyList<PasoAsistente> Pasos { get; }
    public int Indice { get; private set; }
    public PasoAsistente Actual => Pasos[Indice];
    public bool PuedeRetroceder => Indice > 0;
    public bool EsUltimo => Indice == Pasos.Count - 1;
    public IReadOnlySet<int> Saltados => _saltados;

    public event EventHandler? Cambio;

    public bool Siguiente()
    {
        if (EsUltimo) return false;
        _saltados.Remove(Actual.Numero);
        Ir(Indice + 1);
        return true;
    }

    /// <summary>Avanza marcando el paso actual como saltado (no se aplicará en el resumen).</summary>
    public bool Saltar()
    {
        if (EsUltimo) return false;
        _saltados.Add(Actual.Numero);
        Ir(Indice + 1);
        return true;
    }

    public bool Atras()
    {
        if (!PuedeRetroceder) return false;
        Ir(Indice - 1);
        return true;
    }

    public void Ir(int indice)
    {
        if (indice < 0 || indice >= Pasos.Count) throw new ArgumentOutOfRangeException(nameof(indice));
        if (indice == Indice) return;
        Indice = indice;
        Cambio?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Claves de las herramientas de los pasos no saltados, en orden.</summary>
    public IReadOnlyList<string> HerramientasElegidas() =>
        Pasos.Where(p => p.ClaveHerramienta is not null && !_saltados.Contains(p.Numero))
             .Select(p => p.ClaveHerramienta!)
             .ToList();
}
