namespace PersonalizaWindows.Core.Avanzado;

/// <summary>Programa vistoso de terminal que se instala dentro de la distribución de Linux (WSL).</summary>
/// <param name="Paquetes">Nombres posibles del paquete: se prueban en orden con el gestor de la distro (apt, dnf, pacman o zypper).</param>
/// <param name="Git">Repositorio para compilarlo si ningún paquete existe en esa distro (o null).</param>
/// <param name="Comando">Lo que el usuario escribe para verlo.</param>
public sealed record HerramientaLinux(string Id, string Nombre, string Descripcion, IReadOnlyList<string> Paquetes, string? Git, string Comando);

/// <summary>Las herramientas de terminal más populares para presumir el escritorio (r/unixporn y compañía).</summary>
public static class CatalogoLinux
{
    public static IReadOnlyList<HerramientaLinux> Todas { get; } =
    [
        new("fastfetch", "fastfetch", "Logo de la distro en ASCII y datos del equipo (sucesor de neofetch).", ["fastfetch"], null, "fastfetch"),
        new("neofetch", "neofetch", "El clásico: logo ASCII y datos del sistema.", ["neofetch"], "https://github.com/dylanaraps/neofetch", "neofetch"),
        new("cmatrix", "cmatrix", "La lluvia de código de Matrix.", ["cmatrix"], null, "cmatrix"),
        new("btop", "btop", "Monitor de CPU, RAM, discos y red con gráficas.", ["btop"], null, "btop"),
        new("htop", "htop", "Monitor de procesos interactivo.", ["htop"], null, "htop"),
        new("ttyclock", "tty-clock", "Reloj digital gigante en la terminal.", ["tty-clock"], "https://github.com/xorg62/tty-clock", "tty-clock -c -s"),
        new("cbonsai", "cbonsai", "Un bonsái que crece en la terminal.", ["cbonsai"], "https://gitlab.com/jallbrit/cbonsai", "cbonsai -l"),
        new("lavat", "lavat", "Lámpara de lava animada.", [], "https://github.com/AngelJumbo/lavat", "lavat"),
        new("pipes", "pipes.sh", "Tuberías de colores que llenan la pantalla.", [], "https://github.com/pipeseroni/pipes.sh", "pipes.sh"),
        new("asciiquarium", "asciiquarium", "Un acuario de peces en ASCII.", ["asciiquarium"], null, "asciiquarium"),
        new("cowsay", "cowsay", "Una vaca que dice lo que escribas.", ["cowsay"], null, "cowsay Hola"),
        new("figlet", "figlet", "Texto en letras gigantes.", ["figlet"], null, "figlet Hola"),
        new("toilet", "toilet", "Letras gigantes con colores y efectos.", ["toilet"], null, "toilet -f mono12 -F gay Hola"),
        new("lolcat", "lolcat", "Pinta cualquier texto con arcoíris.", ["lolcat", "rubygem-lolcat", "ruby-lolcat"], null, "fortune | cowsay | lolcat"),
        new("fortune", "fortune", "Frases al azar.", ["fortune-mod", "fortune"], null, "fortune"),
        new("sl", "sl", "Un tren de vapor cruza la pantalla.", ["sl"], null, "sl"),
        new("hollywood", "hollywood", "Pantallas de hacker de película (solo Ubuntu, Debian y Kali).", ["hollywood"], null, "hollywood"),
    ];

    /// <summary>Lo que viene marcado: todo menos hollywood (instala muchas dependencias).</summary>
    public static IReadOnlyList<string> Recomendadas { get; } = Todas.Where(h => h.Id != "hollywood").Select(h => h.Id).ToList();

    public static HerramientaLinux Buscar(string id) =>
        Todas.FirstOrDefault(h => h.Id == id) ?? throw new ArgumentException($"No existe la herramienta '{id}'.", nameof(id));
}
