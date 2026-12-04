using System.Text.Json;

namespace PersonalizaWindows.Core.Windows;

/// <summary>Acceso al registro de Windows (solo HKEY_CURRENT_USER), abstraído para las pruebas.</summary>
public interface IRegistro
{
    int? LeerDword(string clave, string nombre);

    /// <summary>Escribe el valor respetando el tipo que ya tenía (DWORD o texto).</summary>
    void EscribirDword(string clave, string nombre, int valor);

    void Borrar(string clave, string nombre);

    /// <summary>Avisa a Windows y a las apps abiertas de que cambió el tema, para que se vea sin reiniciar.</summary>
    void NotificarCambioDeTema();
}

/// <summary>Lo que el usuario elige en el paso "Windows y detalles".</summary>
public sealed class OpcionesWindows
{
    public bool ModoOscuro { get; set; } = true;
    public bool Transparencias { get; set; } = true;

    /// <summary>Windows elige el color de acento a partir del fondo de pantalla.</summary>
    public bool AcentoDesdeFondo { get; set; } = true;

    /// <summary>Muestra el color de acento en Inicio y la barra de tareas.</summary>
    public bool AcentoEnBarra { get; set; }

    /// <summary>Instala TranslucentTB para una barra de tareas transparente.</summary>
    public bool BarraTransparente { get; set; } = true;
}

public sealed record CambioRegistro(string Clave, string Nombre, int Valor);

public sealed record ValorAnterior(string Clave, string Nombre, int? Valor);

/// <summary>Aplica ajustes de apariencia de Windows y guarda los valores anteriores para poder deshacerlos.</summary>
public sealed class AjustesWindows(IRegistro registro, string rutaRespaldo)
{
    internal const string Personalizar = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    internal const string Escritorio = @"Control Panel\Desktop";

    public static IReadOnlyList<CambioRegistro> Plan(OpcionesWindows o)
    {
        var claro = o.ModoOscuro ? 0 : 1;
        return
        [
            new(Personalizar, "AppsUseLightTheme", claro),
            new(Personalizar, "SystemUsesLightTheme", claro),
            new(Personalizar, "EnableTransparency", o.Transparencias ? 1 : 0),
            new(Personalizar, "ColorPrevalence", o.AcentoEnBarra ? 1 : 0),
            new(Escritorio, "AutoColorization", o.AcentoDesdeFondo ? 1 : 0),
        ];
    }

    public bool HayRespaldo => File.Exists(rutaRespaldo);

    public void Aplicar(OpcionesWindows o)
    {
        var plan = Plan(o);
        // Solo se guarda el primer respaldo: así "Volver a como estaba" vuelve al estado original, no al de la vez anterior.
        if (!HayRespaldo)
        {
            var anteriores = plan.Select(c => new ValorAnterior(c.Clave, c.Nombre, registro.LeerDword(c.Clave, c.Nombre))).ToList();
            Directory.CreateDirectory(Path.GetDirectoryName(rutaRespaldo)!);
            File.WriteAllText(rutaRespaldo, JsonSerializer.Serialize(anteriores));
        }

        foreach (var c in plan) registro.EscribirDword(c.Clave, c.Nombre, c.Valor);
        registro.NotificarCambioDeTema();
    }

    /// <summary>Devuelve cada valor a como estaba antes de la primera vez que se aplicó. Devuelve false si no hay respaldo.</summary>
    public bool Restaurar()
    {
        if (!HayRespaldo) return false;
        var anteriores = JsonSerializer.Deserialize<List<ValorAnterior>>(File.ReadAllText(rutaRespaldo)) ?? [];
        foreach (var a in anteriores)
        {
            if (a.Valor is { } v) registro.EscribirDword(a.Clave, a.Nombre, v);
            else registro.Borrar(a.Clave, a.Nombre);
        }
        registro.NotificarCambioDeTema();
        File.Delete(rutaRespaldo);
        return true;
    }
}
