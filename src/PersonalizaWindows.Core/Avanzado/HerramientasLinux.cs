namespace PersonalizaWindows.Core.Avanzado;

public enum OrigenLinux
{
    /// <summary>Paquete de los repositorios de Ubuntu (apt).</summary>
    Apt,
    /// <summary>Se compila desde su repositorio de GitHub (no está en apt).</summary>
    Git,
}

/// <summary>Programa vistoso de terminal que se instala dentro de Ubuntu (WSL).</summary>
/// <param name="Paquete">Nombre del paquete apt, o URL del repositorio git.</param>
/// <param name="Comando">Lo que el usuario escribe para verlo.</param>
public sealed record HerramientaLinux(string Id, string Nombre, string Descripcion, OrigenLinux Origen, string Paquete, string Comando);

/// <summary>Las herramientas de terminal más populares para presumir el escritorio (r/unixporn y compañía).</summary>
public static class CatalogoLinux
{
    public static IReadOnlyList<HerramientaLinux> Todas { get; } =
    [
        new("fastfetch", "fastfetch", "Logo de la distro en ASCII y datos del equipo (sucesor de neofetch).", OrigenLinux.Apt, "fastfetch", "fastfetch"),
        new("neofetch", "neofetch", "El clásico: logo ASCII y datos del sistema.", OrigenLinux.Apt, "neofetch", "neofetch"),
        new("cmatrix", "cmatrix", "La lluvia de código de Matrix.", OrigenLinux.Apt, "cmatrix", "cmatrix"),
        new("btop", "btop", "Monitor de CPU, RAM, discos y red con gráficas.", OrigenLinux.Apt, "btop", "btop"),
        new("htop", "htop", "Monitor de procesos interactivo.", OrigenLinux.Apt, "htop", "htop"),
        new("ttyclock", "tty-clock", "Reloj digital gigante en la terminal.", OrigenLinux.Apt, "tty-clock", "tty-clock -c -s"),
        new("cbonsai", "cbonsai", "Un bonsái que crece en la terminal.", OrigenLinux.Apt, "cbonsai", "cbonsai -l"),
        new("lavat", "lavat", "Lámpara de lava animada.", OrigenLinux.Git, "https://github.com/AngelJumbo/lavat", "lavat"),
        new("pipes", "pipes.sh", "Tuberías de colores que llenan la pantalla.", OrigenLinux.Git, "https://github.com/pipeseroni/pipes.sh", "pipes.sh"),
        new("asciiquarium", "asciiquarium", "Un acuario de peces en ASCII.", OrigenLinux.Apt, "asciiquarium", "asciiquarium"),
        new("cowsay", "cowsay", "Una vaca que dice lo que escribas.", OrigenLinux.Apt, "cowsay", "cowsay Hola"),
        new("figlet", "figlet", "Texto en letras gigantes.", OrigenLinux.Apt, "figlet", "figlet Hola"),
        new("toilet", "toilet", "Letras gigantes con colores y efectos.", OrigenLinux.Apt, "toilet", "toilet -f mono12 -F gay Hola"),
        new("lolcat", "lolcat", "Pinta cualquier texto con arcoíris.", OrigenLinux.Apt, "lolcat", "fortune | cowsay | lolcat"),
        new("fortune", "fortune", "Frases al azar.", OrigenLinux.Apt, "fortune-mod", "fortune"),
        new("sl", "sl", "Un tren de vapor cruza la pantalla.", OrigenLinux.Apt, "sl", "sl"),
        new("hollywood", "hollywood", "Pantallas de hacker de película.", OrigenLinux.Apt, "hollywood", "hollywood"),
    ];

    /// <summary>Lo que viene marcado: todo menos hollywood (instala muchas dependencias).</summary>
    public static IReadOnlyList<string> Recomendadas { get; } = Todas.Where(h => h.Id != "hollywood").Select(h => h.Id).ToList();

    public static HerramientaLinux Buscar(string id) =>
        Todas.FirstOrDefault(h => h.Id == id) ?? throw new ArgumentException($"No existe la herramienta '{id}'.", nameof(id));
}
