namespace PersonalizaWindows.Core.Modelos;

public enum FaseInstalacion
{
    Pendiente,
    Comprobando,
    YaInstalada,
    Descargando,
    Instalando,
    Completada,
    Error,
}

/// <summary>Aviso de progreso que la interfaz muestra en cada tarjeta.</summary>
public sealed record EstadoInstalacion(string Clave, FaseInstalacion Fase, string Mensaje, double? Porcentaje = null)
{
    public bool Terminada => Fase is FaseInstalacion.YaInstalada or FaseInstalacion.Completada or FaseInstalacion.Error;
}
