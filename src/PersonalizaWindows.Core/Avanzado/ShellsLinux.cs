using System.Text;
using System.Text.RegularExpressions;

namespace PersonalizaWindows.Core.Avanzado;

/// <summary>Cómo se ve la terminal dentro de Linux (WSL).</summary>
public enum ShellLinux { Ninguno, OhMyZsh, OhMyBash, OhMyPosh }

public sealed record TemaShell(string Id, string Nombre, string Descripcion);

/// <summary>Oh My Zsh, Oh My Bash y Oh My Posh para la distro: se instalan para el usuario de Linux (no para root).</summary>
public static partial class CatalogoShells
{
    public static IReadOnlyList<TemaShell> TemasZsh { get; } =
    [
        new("agnoster", "Agnoster", "Bloques con flechas: carpeta, git y estado. El más famoso."),
        new("robbyrussell", "Robby Russell", "El de siempre: sencillo y rápido."),
        new("af-magic", "AF Magic", "Línea separadora y colores suaves."),
        new("bira", "Bira", "Dos líneas con usuario, carpeta y git."),
        new("jonathan", "Jonathan", "Marco de línea completa, muy vistoso."),
        new("fino-time", "Fino Time", "Con la hora y la rama de git."),
    ];

    public static IReadOnlyList<TemaShell> TemasBash { get; } =
    [
        new("font", "Font", "El tema por defecto de Oh My Bash."),
        new("powerline", "Powerline", "Bloques de colores (necesita la fuente con iconos)."),
        new("agnoster", "Agnoster", "Como el de zsh, con flechas."),
        new("brainy", "Brainy", "Dos líneas con mucha información."),
        new("90210", "90210", "Minimalista con la rama de git."),
    ];

    public static IReadOnlyList<TemaShell> Temas(ShellLinux s) => s switch
    {
        ShellLinux.OhMyZsh => TemasZsh,
        ShellLinux.OhMyBash => TemasBash,
        _ => [],
    };

    /// <summary>Nombre de tema seguro para pegar en el script (solo letras, números, '-', '_' y '.').</summary>
    public static string Validar(string tema) =>
        TemaValido().IsMatch(tema) ? tema : throw new ArgumentException($"Tema no válido: '{tema}'.", nameof(tema));

    [GeneratedRegex("^[A-Za-z0-9_.-]{1,40}$")]
    private static partial Regex TemaValido();

    /// <summary>
    /// Parte del script de Linux que instala el shell elegido para el usuario 1000 (el que WSL crea al abrir la distro
    /// por primera vez). Imprime "RESULTADO shell ok|falta|sinusuario".
    /// </summary>
    public static string Script(ShellLinux shell, string tema, string temaOhMyPosh)
    {
        if (shell == ShellLinux.Ninguno) return string.Empty;
        tema = Validar(tema);
        temaOhMyPosh = Validar(temaOhMyPosh);
        var b = new StringBuilder();
        b.Append("USUARIO=$(getent passwd 1000 | cut -d: -f1)\n");
        b.Append("if [ -z \"$USUARIO\" ]; then echo \"RESULTADO shell sinusuario\"; else\n");
        b.Append("CASA=$(getent passwd \"$USUARIO\" | cut -d: -f6)\n");
        b.Append("como() { if command -v runuser >/dev/null 2>&1; then runuser -u \"$USUARIO\" -- env HOME=\"$CASA\" bash -c \"$1\"; else su - \"$USUARIO\" -s /bin/bash -c \"$1\"; fi; }\n");
        b.Append("usar_shell() { usermod -s \"$1\" \"$USUARIO\" >/dev/null 2>&1 || chsh -s \"$1\" \"$USUARIO\" >/dev/null 2>&1; [ \"$(getent passwd \"$USUARIO\" | cut -d: -f7)\" = \"$1\" ]; }\n");
        b.Append("cargar_alias() { grep -q personaliza-windows.sh \"$1\" 2>/dev/null || echo '[ -f /etc/profile.d/personaliza-windows.sh ] && . /etc/profile.d/personaliza-windows.sh' >> \"$1\"; chown \"$USUARIO\" \"$1\"; }\n");
        switch (shell)
        {
            case ShellLinux.OhMyZsh:
                b.Append("instalar_shell() {\n");
                b.Append("  existe zsh || alguno zsh || return 1\n");
                b.Append("  [ -d \"$CASA/.oh-my-zsh\" ] || como 'sh -c \"$(curl -fsSL https://raw.githubusercontent.com/ohmyzsh/ohmyzsh/master/tools/install.sh)\" \"\" --unattended' >/dev/null 2>&1\n");
                b.Append("  [ -f \"$CASA/.oh-my-zsh/oh-my-zsh.sh\" ] || return 1\n");
                b.Append("  local p=\"$CASA/.oh-my-zsh/custom/plugins\"\n");
                b.Append("  [ -d \"$p/zsh-autosuggestions\" ] || como \"git clone --depth 1 https://github.com/zsh-users/zsh-autosuggestions $p/zsh-autosuggestions\" >/dev/null 2>&1\n");
                b.Append("  [ -d \"$p/zsh-syntax-highlighting\" ] || como \"git clone --depth 1 https://github.com/zsh-users/zsh-syntax-highlighting $p/zsh-syntax-highlighting\" >/dev/null 2>&1\n");
                b.Append("  grep -q oh-my-zsh.sh \"$CASA/.zshrc\" 2>/dev/null || como 'cp ~/.oh-my-zsh/templates/zshrc.zsh-template ~/.zshrc'\n");
                b.Append($"  sed -i 's/^ZSH_THEME=.*/ZSH_THEME=\"{tema}\"/' \"$CASA/.zshrc\"\n");
                b.Append("  sed -i 's/^plugins=(.*)/plugins=(git zsh-autosuggestions zsh-syntax-highlighting)/' \"$CASA/.zshrc\"\n");
                b.Append("  cargar_alias \"$CASA/.zshrc\"\n");
                b.Append("  usar_shell \"$(command -v zsh)\"\n");
                b.Append("}\n");
                break;
            case ShellLinux.OhMyBash:
                b.Append("instalar_shell() {\n");
                b.Append("  [ -d \"$CASA/.oh-my-bash\" ] || como 'bash -c \"$(curl -fsSL https://raw.githubusercontent.com/ohmybash/oh-my-bash/master/tools/install.sh)\" --unattended' >/dev/null 2>&1\n");
                b.Append("  [ -f \"$CASA/.oh-my-bash/oh-my-bash.sh\" ] || return 1\n");
                b.Append("  grep -q oh-my-bash.sh \"$CASA/.bashrc\" 2>/dev/null || como 'cp ~/.oh-my-bash/templates/bashrc.osh-template ~/.bashrc'\n");
                b.Append($"  sed -i 's/^OSH_THEME=.*/OSH_THEME=\"{tema}\"/' \"$CASA/.bashrc\"\n");
                b.Append("  cargar_alias \"$CASA/.bashrc\"\n");
                b.Append("  usar_shell \"$(command -v bash)\"\n");
                b.Append("}\n");
                break;
            case ShellLinux.OhMyPosh:
                b.Append("instalar_shell() {\n");
                b.Append("  alguno unzip >/dev/null 2>&1\n");
                b.Append("  existe oh-my-posh || { curl -fsSL https://ohmyposh.dev/install.sh | bash -s -- -d /usr/local/bin; } >/dev/null 2>&1\n");
                b.Append("  existe oh-my-posh || return 1\n");
                b.Append("  touch \"$CASA/.bashrc\"\n");
                b.Append("  sed -i '/oh-my-posh init bash/d' \"$CASA/.bashrc\"\n");
                b.Append($"  echo 'eval \"$(oh-my-posh init bash --config https://raw.githubusercontent.com/JanDeDobbeleer/oh-my-posh/main/themes/{temaOhMyPosh}.omp.json)\"' >> \"$CASA/.bashrc\"\n");
                b.Append("  cargar_alias \"$CASA/.bashrc\"\n");
                b.Append("  usar_shell \"$(command -v bash)\"\n");
                b.Append("}\n");
                break;
        }
        b.Append("echo \"Configurando la terminal de Linux...\"\n");
        b.Append("if instalar_shell; then echo \"RESULTADO shell ok\"; else echo \"RESULTADO shell falta\"; fi\n");
        b.Append("fi\n");
        return b.ToString();
    }
}
