namespace PersonalizaWindows.Core.Terminal;

/// <summary>Lo que el usuario elige en el paso Terminal. Los valores por defecto son la recomendación.</summary>
public sealed class OpcionesTerminal
{
    public bool InstalarWindowsTerminal { get; set; } = true;
    public bool InstalarPowerShell7 { get; set; } = true;
    public bool OhMyPosh { get; set; } = true;
    public string TemaOhMyPosh { get; set; } = TemasOhMyPosh.Todos[0].Id;
    public bool FuenteNerd { get; set; } = true;

    /// <summary>Id de la Nerd Font del catálogo (Fuentes.CatalogoFuentes) que usará la terminal.</summary>
    public string FuenteTerminal { get; set; } = Fuentes.CatalogoFuentes.IdPorDefecto;
    public bool Iconos { get; set; } = true;
    public bool Autocompletado { get; set; } = true;
    public bool Fastfetch { get; set; } = true;
    public bool ComandosLinux { get; set; } = true;
    public bool Acrilico { get; set; } = true;

    /// <summary>Opacidad del fondo de la terminal, de 30 a 100.</summary>
    public int Opacidad { get; set; } = 80;
}

public sealed record TemaOhMyPosh(string Id, string Nombre, string Descripcion);

/// <summary>Temas oficiales de Oh My Posh (carpeta themes del repositorio).</summary>
public static class TemasOhMyPosh
{
    public static IReadOnlyList<TemaOhMyPosh> Todos { get; } =
    [
        new("atomic", "Atomic", "Colorido, con hora, git y tiempo de ejecución."),
        new("catppuccin_mocha", "Catppuccin Mocha", "Pastel oscuro, muy de moda."),
        new("tokyonight_storm", "Tokyo Night", "Azules y morados nocturnos."),
        new("jandedobbeleer", "Jan De Dobbeleer", "El tema del autor de Oh My Posh."),
        new("night-owl", "Night Owl", "Oscuro de alto contraste."),
        new("powerlevel10k_rainbow", "Powerlevel10k Rainbow", "Bloques de colores al estilo zsh."),
        new("paradox", "Paradox", "Sencillo y elegante."),
    ];

    public static string UrlTema(string id) =>
        $"https://raw.githubusercontent.com/JanDeDobbeleer/oh-my-posh/main/themes/{id}.omp.json";
}
