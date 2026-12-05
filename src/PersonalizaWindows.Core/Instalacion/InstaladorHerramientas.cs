using PersonalizaWindows.Core.Modelos;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Instalacion;

/// <summary>
/// Instala una herramienta sin que el usuario salga de la app:
/// 1) si ya está, no hace nada; 2) intenta con winget; 3) si winget falta o falla,
/// descarga el instalador oficial y lo ejecuta en modo silencioso.
/// </summary>
public sealed class InstaladorHerramientas(
    WingetCliente winget,
    IDescargadorInstaladores descargador,
    IEjecutorProcesos procesos,
    ISistemaArchivos archivos)
{
    public async Task<bool> EstaInstaladaAsync(Herramienta herramienta, CancellationToken cancelacion = default)
    {
        if (herramienta.RutasEjecutable.Any(r => archivos.ExisteArchivo(archivos.ExpandirVariables(r))))
            return true;
        return await winget.EstaInstaladoAsync(herramienta.WingetId, cancelacion).ConfigureAwait(false);
    }

    public async Task<EstadoInstalacion> InstalarAsync(Herramienta herramienta,
        IProgress<EstadoInstalacion>? progreso = null, CancellationToken cancelacion = default)
    {
        EstadoInstalacion Avisar(FaseInstalacion fase, string mensaje, double? porcentaje = null)
        {
            var estado = new EstadoInstalacion(herramienta.Clave, fase, mensaje, porcentaje);
            progreso?.Report(estado);
            return estado;
        }

        try
        {
            Avisar(FaseInstalacion.Comprobando, $"Buscando {herramienta.Nombre} en tu PC…");
            if (await EstaInstaladaAsync(herramienta, cancelacion).ConfigureAwait(false))
                return Avisar(FaseInstalacion.YaInstalada, $"{herramienta.Nombre} ya estaba instalado.", 100);

            string? errorWinget = null;
            if (await winget.EstaDisponibleAsync(cancelacion).ConfigureAwait(false))
            {
                Avisar(FaseInstalacion.Instalando, $"Instalando {herramienta.Nombre} con winget…");
                var r = await winget.InstalarAsync(herramienta.WingetId, cancelacion).ConfigureAwait(false);
                if (r.Exito)
                    return Avisar(FaseInstalacion.Completada, $"{herramienta.Nombre} quedó instalado.", 100);
                errorWinget = r.CodigoSalida == ResultadoProceso.TiempoAgotado
                    ? r.Errores
                    : $"winget terminó con código 0x{r.CodigoSalida:X8}.";
            }

            if (herramienta.Respaldo is null)
                return Avisar(FaseInstalacion.Error, errorWinget ?? "winget no está disponible y no hay instalador de respaldo.");

            Avisar(FaseInstalacion.Descargando, $"Descargando el instalador oficial de {herramienta.Nombre}…", 0);
            var porcentaje = new Progress<double>(p =>
                Avisar(FaseInstalacion.Descargando, $"Descargando {herramienta.Nombre}… {p:0}%", p));
            var ruta = await descargador.DescargarAsync(herramienta.Respaldo, archivos.CarpetaTemporal(), porcentaje, cancelacion)
                .ConfigureAwait(false);

            Avisar(FaseInstalacion.Instalando, $"Instalando {herramienta.Nombre}…");
            var instalacion = await procesos.EjecutarAsync(ruta, herramienta.Respaldo.ArgumentosSilenciosos,
                WingetCliente.LimiteInstalacion, cancelacion).ConfigureAwait(false);
            if (instalacion.CodigoSalida == ResultadoProceso.RequiereAdmin)
            {
                // Instaladores que van a Archivos de programa (Rainmeter, Windhawk): Windows pide permiso de administrador.
                Avisar(FaseInstalacion.Instalando, $"Instalando {herramienta.Nombre}: acepta el permiso de administrador…");
                var codigo = await procesos.EjecutarComoAdminAsync(ruta, herramienta.Respaldo.ArgumentosSilenciosos, cancelacion)
                    .ConfigureAwait(false);
                instalacion = codigo switch
                {
                    ResultadoProceso.NoEncontrado => new ResultadoProceso(codigo, "", $"No se dio el permiso de administrador y {herramienta.Nombre} no se instaló."),
                    ResultadoProceso.TiempoAgotado => new ResultadoProceso(codigo, "", $"El instalador de {herramienta.Nombre} no terminó a tiempo."),
                    _ => new ResultadoProceso(codigo, "", ""),
                };
            }
            BorrarSinError(ruta);
            return instalacion.Exito
                ? Avisar(FaseInstalacion.Completada, $"{herramienta.Nombre} quedó instalado.", 100)
                : Avisar(FaseInstalacion.Error, instalacion.CodigoSalida is ResultadoProceso.TiempoAgotado or ResultadoProceso.NoEncontrado
                    && instalacion.Errores.Length > 0
                    ? instalacion.Errores
                    : $"El instalador de {herramienta.Nombre} terminó con código {instalacion.CodigoSalida}.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return Avisar(FaseInstalacion.Error, $"No se pudo instalar {herramienta.Nombre}: {ex.Message}");
        }
    }

    private static void BorrarSinError(string ruta)
    {
        try
        {
            File.Delete(ruta);
            var carpeta = Path.GetDirectoryName(ruta);
            if (carpeta is not null && !Directory.EnumerateFileSystemEntries(carpeta).Any()) Directory.Delete(carpeta);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
