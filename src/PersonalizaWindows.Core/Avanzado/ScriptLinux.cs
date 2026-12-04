using System.Text;

namespace PersonalizaWindows.Core.Avanzado;

/// <summary>
/// Genera el script bash que instala las herramientas dentro de Ubuntu (se ejecuta como root en WSL).
/// Cada paquete se instala por separado: si uno no existe en esa versión de Ubuntu, los demás siguen.
/// Al final imprime una línea "RESULTADO id ok|falta" por herramienta, que la app lee.
/// </summary>
public static class ScriptLinux
{
    public const string MarcaInicio = "# >>> PersonalizaWindows >>>";
    public const string MarcaFin = "# <<< PersonalizaWindows <<<";

    public static string Generar(IEnumerable<HerramientaLinux> herramientas, bool fastfetchAlAbrir)
    {
        var lista = herramientas.ToList();
        var b = new StringBuilder();
        b.Append("#!/usr/bin/env bash\n");
        b.Append("# Generado por Personaliza Windows.\n");
        b.Append("set -u\n");
        b.Append("export DEBIAN_FRONTEND=noninteractive\n");
        b.Append("apt-get update -y\n");
        b.Append("apt-get install -y --no-install-recommends git make gcc libc6-dev ca-certificates curl\n");
        b.Append("instalar_apt() { apt-get install -y \"$1\" >/dev/null 2>&1; }\n");
        b.Append("instalar_git() {\n");
        b.Append("  local dir; dir=$(mktemp -d)\n");
        b.Append("  git clone --depth 1 \"$1\" \"$dir\" >/dev/null 2>&1 && make -C \"$dir\" >/dev/null 2>&1 && make -C \"$dir\" install PREFIX=/usr/local >/dev/null 2>&1\n");
        b.Append("  local r=$?; rm -rf \"$dir\"; return $r\n");
        b.Append("}\n");
        // fastfetch no está en apt en Ubuntu 24.04: se usa el .deb oficial de su repositorio.
        b.Append("instalar_fastfetch_deb() {\n");
        b.Append("  local arq; case \"$(dpkg --print-architecture)\" in arm64) arq=aarch64 ;; *) arq=amd64 ;; esac\n");
        b.Append("  local deb; deb=$(mktemp --suffix=.deb)\n");
        b.Append("  curl -fsSL -o \"$deb\" \"https://github.com/fastfetch-cli/fastfetch/releases/latest/download/fastfetch-linux-$arq.deb\" && apt-get install -y \"$deb\" >/dev/null 2>&1\n");
        b.Append("  local r=$?; rm -f \"$deb\"; return $r\n");
        b.Append("}\n");
        b.Append("instalar_asciiquarium() {\n");
        // Term::Animation ya no está en apt (Ubuntu 24.04+): se compila desde CPAN, su fuente oficial.
        b.Append("  apt-get install -y libcurses-perl perl make >/dev/null 2>&1 || { echo \"apt: faltan libcurses-perl o make\"; return 1; }\n");
        b.Append("  if ! perl -MTerm::Animation -e 1 2>/dev/null; then\n");
        b.Append("    local dir; dir=$(mktemp -d)\n");
        b.Append("    curl -fsSL https://cpan.metacpan.org/authors/id/K/KB/KBAUCOM/Term-Animation-2.6.tar.gz | tar -xz -C \"$dir\" --strip-components=1 \\\n");
        b.Append("      && (cd \"$dir\" && perl Makefile.PL && make && make install) 2>&1 | tail -n 5\n");
        b.Append("    rm -rf \"$dir\"\n");
        b.Append("  fi\n");
        b.Append("  perl -MTerm::Animation -e 1 2>&1 || return 1\n");
        // Fuente oficial del autor (robobunny.com, GPL-2.0).
        b.Append("  local dir2; dir2=$(mktemp -d)\n");
        b.Append("  curl -fsSL https://robobunny.com/projects/asciiquarium/asciiquarium_1.1.tar.gz | tar -xz -C \"$dir2\" --strip-components=1 \\\n");
        b.Append("    && install -m 755 \"$dir2/asciiquarium\" /usr/local/bin/asciiquarium\n");
        b.Append("  local r=$?; rm -rf \"$dir2\"; return $r\n");
        b.Append("}\n");
        b.Append("existe() { command -v \"$1\" >/dev/null 2>&1 || [ -x \"/usr/games/$1\" ]; }\n");

        foreach (var h in lista)
        {
            var binario = h.Comando.Split(' ')[0];
            var instalar = h.Origen == OrigenLinux.Apt ? $"instalar_apt {h.Paquete}" : $"instalar_git {h.Paquete}";
            if (h.Id == "fastfetch") instalar += " || instalar_fastfetch_deb";
            // neofetch se retiró de apt en Ubuntu 26.04: se instala desde su repositorio (es un script).
            if (h.Id == "neofetch") instalar += " || instalar_git https://github.com/dylanaraps/neofetch";
            if (h.Id == "asciiquarium") instalar += " || instalar_asciiquarium";
            b.Append($"echo \"Instalando {h.Nombre}...\"\n");
            b.Append($"if existe {binario} || {instalar}; then echo \"RESULTADO {h.Id} ok\"; else echo \"RESULTADO {h.Id} falta\"; fi\n");
        }

        // /usr/games (cowsay, sl, fortune, lolcat) no está en el PATH de todos los usuarios; y alias fáciles de recordar.
        b.Append("cat > /etc/profile.d/personaliza-windows.sh <<'FIN'\n");
        b.Append(MarcaInicio + "\n");
        b.Append("case \":$PATH:\" in *:/usr/games:*) ;; *) export PATH=\"$PATH:/usr/games\" ;; esac\n");
        b.Append("alias matrix='cmatrix -ab'\n");
        b.Append("alias reloj='tty-clock -c -s -C 6'\n");
        b.Append("alias lava='lavat -c cyan -R 1'\n");
        b.Append("alias bonsai='cbonsai -l -i'\n");
        b.Append("alias acuario='asciiquarium'\n");
        b.Append("alias tuberias='pipes.sh'\n");
        if (fastfetchAlAbrir)
            b.Append("if [ -t 1 ] && command -v fastfetch >/dev/null 2>&1; then fastfetch; elif [ -t 1 ] && command -v neofetch >/dev/null 2>&1; then neofetch; fi\n");
        b.Append(MarcaFin + "\n");
        b.Append("FIN\n");
        b.Append("echo \"RESULTADO fin ok\"\n");
        return b.ToString();
    }

    /// <summary>Lee las líneas "RESULTADO id ok|falta" del script.</summary>
    public static IReadOnlyDictionary<string, bool> LeerResultados(string salida)
    {
        var r = new Dictionary<string, bool>();
        foreach (var linea in salida.Split('\n'))
        {
            var partes = linea.Trim().Split(' ');
            if (partes.Length == 3 && partes[0] == "RESULTADO") r[partes[1]] = partes[2] == "ok";
        }
        return r;
    }
}
