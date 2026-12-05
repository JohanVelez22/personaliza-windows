using PersonalizaWindows.Core.Instalacion;
using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Terminal;

/// <summary>Resultado de cada tarea del paso Terminal, para mostrarlo en la lista de progreso.</summary>
public sealed record TareaTerminal(string Nombre, bool Exito, string Detalle);

/// <summary>Instala y configura la terminal según <see cref="OpcionesTerminal"/>. Nunca lanza: informa cada tarea.</summary>
public sealed class ConfiguradorTerminal(
    InstaladorHerramientas instalador,
    IEjecutorProcesos procesos,
    ISistemaArchivos archivos)
{
    private static readonly TimeSpan Limite = TimeSpan.FromMinutes(5);

    /// <summary>Carpeta donde se guarda el tema exportado de Oh My Posh.</summary>
    internal const string CarpetaTema = @"%USERPROFILE%\.config\personaliza-windows";

    /// <summary>
    /// Instalación compartida con el resto de la app (evita dos winget del mismo programa a la vez y
    /// mantiene al día las tarjetas). Si no se indica, se usa el instalador directamente.
    /// </summary>
    public Func<Herramienta, Task<EstadoInstalacion>>? InstalarCompartido { get; init; }

    /// <summary>Instalador de fuentes de la app (Nerd Fonts). Sin él se usa "oh-my-posh font install meslo".</summary>
    public Fuentes.InstaladorFuentes? InstaladorFuentes { get; init; }

    public async Task<IReadOnlyList<TareaTerminal>> AplicarAsync(OpcionesTerminal o,
        IProgress<TareaTerminal>? progreso = null, CancellationToken cancelacion = default)
    {
        var tareas = new List<TareaTerminal>();
        void Anotar(TareaTerminal t) { tareas.Add(t); progreso?.Report(t); }

        // 1. Programas
        var programas = new List<Herramienta>();
        if (o.InstalarWindowsTerminal) programas.Add(CatalogoHerramientas.WindowsTerminal);
        if (o.InstalarPowerShell7 || o.Iconos || o.Autocompletado) programas.Add(CatalogoHerramientas.PowerShell);
        if (o.OhMyPosh) programas.Add(CatalogoHerramientas.OhMyPosh);
        if (o.Fastfetch) programas.Add(CatalogoHerramientas.Fastfetch);
        foreach (var h in programas.Distinct())
        {
            var estado = InstalarCompartido is { } compartido
                ? await compartido(h).ConfigureAwait(false)
                : await instalador.InstalarAsync(h, cancelacion: cancelacion).ConfigureAwait(false);
            Anotar(new(h.Nombre, estado.Fase != FaseInstalacion.Error, estado.Mensaje));
        }

        var pwsh = Ejecutable(CatalogoHerramientas.PowerShell, "pwsh");
        var omp = Ejecutable(CatalogoHerramientas.OhMyPosh, "oh-my-posh");

        // 2. Fuente con iconos (Nerd Font) elegida por el usuario: la instala la propia app, sin administrador.
        if (o.FuenteNerd)
        {
            var fuente = Fuentes.CatalogoFuentes.Buscar(o.FuenteTerminal) ?? Fuentes.CatalogoFuentes.Buscar(Fuentes.CatalogoFuentes.IdPorDefecto)!;
            if (InstaladorFuentes is { } fuentes)
            {
                var r = await fuentes.InstalarAsync(fuente, cancelacion: cancelacion).ConfigureAwait(false);
                Anotar(new($"Fuente con iconos ({fuente.Nombre})", r.Exito, r.Mensaje));
            }
            else if (o.OhMyPosh)
            {
                var r = await procesos.EjecutarAsync(omp, "font install meslo", Limite, cancelacion).ConfigureAwait(false);
                Anotar(new("Fuente con iconos (Meslo Nerd Font)", r.Exito, r.Exito ? "Instalada para tu usuario." : Error(r)));
            }
        }

        // 3. Oh My Posh: tema guardado en local (arranca más rápido y sin internet)
        string? rutaTema = null;
        if (o.OhMyPosh)
        {

            var carpeta = archivos.ExpandirVariables(CarpetaTema);
            var destino = Path.Combine(carpeta, $"{o.TemaOhMyPosh}.omp.json");
            archivos.CrearCarpeta(carpeta);
            var e = await procesos.EjecutarAsync(omp,
                $"config export --config {TemasOhMyPosh.UrlTema(o.TemaOhMyPosh)} --output \"{destino}\"", Limite, cancelacion)
                .ConfigureAwait(false);
            rutaTema = e.Exito ? destino : TemasOhMyPosh.UrlTema(o.TemaOhMyPosh);
            Anotar(new($"Tema de Oh My Posh: {o.TemaOhMyPosh}", true,
                e.Exito ? "Guardado en tu equipo." : "Se usará desde internet (no se pudo guardar copia local)."));
        }

        // 4. Iconos al listar archivos
        if (o.Iconos)
        {
            const string script =
                "if (Get-Command Install-PSResource -ErrorAction SilentlyContinue) " +
                "{ Install-PSResource Terminal-Icons -Scope CurrentUser -TrustRepository -Quiet } " +
                "else { Install-Module Terminal-Icons -Scope CurrentUser -Force -AllowClobber }";
            var r = await procesos.EjecutarAsync(pwsh, $"-NoProfile -NonInteractive -Command \"{script}\"", Limite, cancelacion)
                .ConfigureAwait(false);
            Anotar(new("Iconos al listar (Terminal-Icons)", r.Exito, r.Exito ? "Instalado." : Error(r)));
        }

        // 5. Perfil de PowerShell 7
        var perfil = await RutaPerfilAsync(pwsh, cancelacion).ConfigureAwait(false);
        try
        {
            var bloque = PerfilPowerShell.GenerarBloque(o, rutaTema);
            archivos.EscribirConRespaldo(perfil, PerfilPowerShell.Aplicar(archivos.LeerTexto(perfil), bloque));
            Anotar(new("Perfil de PowerShell", true, $"Actualizado: {perfil} (se guardó una copia del anterior)."));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Anotar(new("Perfil de PowerShell", false, ex.Message));
        }

        // 6. Transparencia, fuente y perfil por defecto de Windows Terminal
        Anotar(AjustarWindowsTerminal(o));

        return tareas;
    }

    private TareaTerminal AjustarWindowsTerminal(OpcionesTerminal o)
    {
        try
        {
            var hayPwsh = archivos.ExisteArchivo(archivos.ExpandirVariables(CatalogoHerramientas.PowerShell.RutasEjecutable[0]));
            var rutas = AjustesWindowsTerminal.RutasPosibles.Select(archivos.ExpandirVariables).ToList();
            var existentes = rutas.Where(archivos.ExisteArchivo).ToList();
            if (existentes.Count == 0)
            {
                // La terminal está instalada pero nunca se abrió: se crea su archivo con nuestros ajustes.
                var carpetaPaquete = Path.GetDirectoryName(Path.GetDirectoryName(rutas[0]))!;
                if (!archivos.ExisteCarpeta(carpetaPaquete))
                    return new("Ajustes de Windows Terminal", false, "No se encontró Windows Terminal instalado.");
                existentes.Add(rutas[0]);
            }

            foreach (var ruta in existentes)
                archivos.EscribirConRespaldo(ruta, AjustesWindowsTerminal.Aplicar(archivos.LeerTexto(ruta), o, hayPwsh));

            var detalle = o.Acrilico ? $"Acrílico con {o.Opacidad}% de opacidad" : "Sin transparencia";
            return new("Ajustes de Windows Terminal", true, $"{detalle}. Se guardó una copia de tus ajustes (en el archivo nuevo no quedan los comentarios // que tuviera).");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidOperationException)
        {
            return new("Ajustes de Windows Terminal", false, ex.Message);
        }
    }

    /// <summary>Pregunta a PowerShell 7 dónde está su perfil (respeta Documentos movido a OneDrive).</summary>
    private async Task<string> RutaPerfilAsync(string pwsh, CancellationToken cancelacion)
    {
        var r = await procesos.EjecutarAsync(pwsh, "-NoProfile -NonInteractive -Command \"$PROFILE.CurrentUserCurrentHost\"",
            TimeSpan.FromMinutes(1), cancelacion).ConfigureAwait(false);
        var ruta = r.Salida.Trim();
        if (r.Exito && ruta.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase)) return ruta;
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "PowerShell", "Microsoft.PowerShell_profile.ps1");
    }

    /// <summary>Ruta completa si existe (recién instalado aún no está en el PATH de este proceso); si no, el nombre.</summary>
    private string Ejecutable(Herramienta h, string nombre) =>
        h.RutasEjecutable.Select(archivos.ExpandirVariables).FirstOrDefault(archivos.ExisteArchivo) ?? nombre;

    private static string Error(ResultadoProceso r)
    {
        var texto = string.IsNullOrWhiteSpace(r.Errores) ? r.Salida : r.Errores;
        texto = texto.Trim();
        return texto.Length == 0 ? $"Código {r.CodigoSalida}." : texto.Length > 200 ? texto[..200] + "…" : texto;
    }
}
