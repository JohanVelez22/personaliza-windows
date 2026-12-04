using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PersonalizaWindows.Core.Asistente;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Rainmeter;

namespace PersonalizaWindows.Vistas;

/// <summary>Último paso: lista lo elegido en cada paso y lo aplica todo con un botón.</summary>
public sealed partial class ResumenPagina : Page
{
    private readonly Button _aplicar;
    private readonly StackPanel _registro = new() { Spacing = 6 };

    public ResumenPagina()
    {
        InitializeComponent();
        Cuerpo.Children.Add(Ui.Titulo("Resumen"));

        var a = Servicios.Asistente;
        var claves = a.HerramientasElegidas();
        var terminal = PasoActivo(TipoPaso.Terminal);
        var windows = PasoActivo(TipoPaso.WindowsYDetalles);
        var fondo = PasoActivo(TipoPaso.Fondos) && Servicios.FondoElegido is not null
            ? PersonalizaWindows.Core.Fondos.CatalogoFondos.Buscar(Servicios.FondoElegido) : null;
        var avanzado = PasoActivo(TipoPaso.Avanzado) && (Servicios.OpcionesAvanzadas.Sandbox || Servicios.OpcionesAvanzadas.Wsl);
        var skins = Servicios.SkinsElegidas.Select(CatalogoSkins.Buscar).ToList();
        var hayAlgo = claves.Count > 0 || terminal || windows || avanzado || skins.Count > 0 || fondo is not null;

        Cuerpo.Children.Add(Ui.Parrafo(hayAlgo
            ? $"Plantilla: {Servicios.EstiloElegido ?? "ninguna"}. Esto es lo que se va a aplicar. Windows puede pedir permiso de administrador para algunos programas."
            : "Saltaste todos los pasos. Vuelve atrás si quieres aplicar algo."));

        _aplicar = new Button
        {
            Content = "Aplicar todo",
            Style = (Style)Application.Current.Resources["AccentButtonStyle"],
            IsEnabled = hayAlgo,
        };
        _aplicar.Click += async (_, _) => await AplicarAsync(claves, skins, terminal, windows, avanzado, fondo);
        Cuerpo.Children.Add(_aplicar);
        Cuerpo.Children.Add(_registro);

        var lista = new StackPanel { Spacing = 4 };
        if (fondo is not null) lista.Children.Add(Ui.Parrafo($"• Fondo animado: {fondo.Nombre} ({fondo.Calidad})"));
        if (skins.Count > 0) lista.Children.Add(Ui.Parrafo("• Skins de Rainmeter: " + string.Join(", ", skins.Select(s => s.Nombre))));
        if (terminal) lista.Children.Add(Ui.Parrafo("• Terminal: " + DescribirTerminal()));
        if (windows) lista.Children.Add(Ui.Parrafo("• Windows: " + DescribirWindows()));
        if (avanzado) lista.Children.Add(Ui.Parrafo("• Sandbox y Linux: " + DescribirAvanzado()));
        if (lista.Children.Count > 0) Cuerpo.Children.Add(Ui.Tarjeta(lista));

        foreach (var clave in claves)
            Cuerpo.Children.Add(new TarjetaHerramienta(CatalogoHerramientas.Buscar(clave)));
    }

    private static bool PasoActivo(TipoPaso tipo)
    {
        var paso = Servicios.Asistente.Pasos.First(p => p.Tipo == tipo);
        return !Servicios.Asistente.Saltados.Contains(paso.Numero);
    }

    private static string DescribirTerminal()
    {
        var o = Servicios.OpcionesTerminal;
        var partes = new List<string>();
        if (o.Acrilico) partes.Add($"acrílico al {o.Opacidad}%");
        if (o.OhMyPosh) partes.Add($"Oh My Posh ({o.TemaOhMyPosh})");
        if (o.Iconos) partes.Add("iconos");
        if (o.Autocompletado) partes.Add("autocompletado");
        if (o.Fastfetch) partes.Add("fastfetch");
        return partes.Count == 0 ? "sin cambios" : string.Join(", ", partes);
    }

    private static string DescribirWindows()
    {
        var o = Servicios.OpcionesWindows;
        var partes = new List<string> { o.ModoOscuro ? "modo oscuro" : "modo claro" };
        if (o.Transparencias) partes.Add("transparencias");
        if (o.AcentoDesdeFondo) partes.Add("acento del fondo");
        if (o.BarraTransparente) partes.Add("barra transparente");
        return string.Join(", ", partes);
    }

    private static string DescribirAvanzado()
    {
        var o = Servicios.OpcionesAvanzadas;
        var partes = new List<string>();
        if (o.Sandbox) partes.Add("Windows Sandbox");
        if (o.Wsl) partes.Add($"WSL con {o.Distro} y {o.HerramientasLinux.Count} herramientas de terminal");
        return string.Join(", ", partes);
    }

    private async Task AplicarAsync(IReadOnlyList<string> claves, List<SkinRainmeter> skins, bool terminal, bool windows, bool avanzado,
        PersonalizaWindows.Core.Fondos.FondoAnimado? fondo)
    {
        _aplicar.IsEnabled = false;
        _registro.Children.Clear();
        void Anotar(string texto) => _registro.Children.Add(Ui.Parrafo(texto));

        foreach (var clave in claves)
        {
            if (Servicios.Estados.TryGetValue(clave, out var e) && e.Fase is FaseInstalacion.YaInstalada or FaseInstalacion.Completada)
                continue;
            var final = await Servicios.InstalarAsync(CatalogoHerramientas.Buscar(clave));
            Anotar($"{(final.Fase == FaseInstalacion.Error ? "⚠" : "✓")} {final.Mensaje}");
        }

        if (fondo is not null) Anotar($"Fondo: {await FondosPagina.AplicarAsync(fondo, null)}");

        foreach (var skin in skins)
            Anotar($"{skin.Nombre}: {await WidgetsPagina.InstalarSkinAsync(skin, null)}");

        if (terminal)
        {
            var tareas = new StackPanel { Spacing = 4 };
            _registro.Children.Add(tareas);
            await TerminalPagina.AplicarAsync(tareas);
        }

        if (windows) Anotar(await WindowsPagina.AplicarAsync());

        if (avanzado)
        {
            var o = Servicios.OpcionesAvanzadas;
            var estado = await Servicios.Avanzado.RevisarAsync(Servicios.Edicion);
            var sandbox = o.Sandbox && estado.EdicionPermiteSandbox && !estado.SandboxActivo;
            var wsl = o.Wsl && !estado.Tiene(o.Distro);
            if (sandbox || wsl)
                foreach (var t in await Servicios.Avanzado.ActivarAsync(sandbox, wsl, o.Distro))
                    Anotar($"{(t.Exito ? "✓" : "⚠")} {t.Nombre}: {t.Detalle}");
            if (o.Sandbox && !estado.EdicionPermiteSandbox)
                Anotar("⚠ Windows Sandbox: tu edición de Windows no lo incluye (hace falta Pro, Enterprise o Education).");
            if (o.Wsl && estado.Tiene(o.Distro))
            {
                var tareas = new StackPanel { Spacing = 4 };
                _registro.Children.Add(tareas);
                await AvanzadoPagina.InstalarHerramientasAsync(tareas);
            }
            else if (o.Wsl)
                Anotar($"Herramientas de Linux: reinicia, abre {o.Distro} una vez para crear tu usuario y vuelve al paso \"Sandbox y Linux\".");
        }

        _aplicar.Content = "¡Listo! Aplicar otra vez";
        _aplicar.IsEnabled = true;
        Servicios.Avisar("Personalización aplicada.");
    }
}
