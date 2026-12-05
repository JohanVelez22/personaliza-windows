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

    public static string Generar(IEnumerable<HerramientaLinux> herramientas, bool fastfetchAlAbrir, string scriptShell = "")
    {
        var lista = herramientas.ToList();
        var b = new StringBuilder();
        b.Append("#!/usr/bin/env bash\n");
        b.Append("# Generado por WolfCore Engine. Funciona con apt (Ubuntu, Debian, Kali), dnf (Fedora, Alma),\n");
        b.Append("# pacman (Arch) y zypper (openSUSE).\n");
        b.Append("set -u\n");
        b.Append("export DEBIAN_FRONTEND=noninteractive\n");
        b.Append("if command -v apt-get >/dev/null 2>&1; then GP=apt\n");
        b.Append("elif command -v dnf >/dev/null 2>&1; then GP=dnf\n");
        b.Append("elif command -v pacman >/dev/null 2>&1; then GP=pacman\n");
        b.Append("elif command -v zypper >/dev/null 2>&1; then GP=zypper\n");
        b.Append("else echo \"RESULTADO gestor falta\"; echo \"RESULTADO fin ok\"; exit 0; fi\n");
        b.Append("echo \"RESULTADO gestor $GP\"\n");
        b.Append("paquete() {\n");
        b.Append("  case $GP in\n");
        b.Append("    apt) apt-get install -y \"$1\" ;;\n");
        b.Append("    dnf) dnf install -y \"$1\" ;;\n");
        b.Append("    pacman) pacman -S --noconfirm --needed \"$1\" ;;\n");
        b.Append("    zypper) zypper --non-interactive install --no-recommends \"$1\" ;;\n");
        b.Append("  esac >/dev/null 2>&1\n");
        b.Append("}\n");
        b.Append("alguno() { for p in \"$@\"; do paquete \"$p\" && return 0; done; return 1; }\n");
        b.Append("case $GP in\n");
        b.Append("  apt) apt-get update -y >/dev/null; base='git make gcc libc6-dev ca-certificates curl pkg-config libncurses-dev tar' ;;\n");
        b.Append("  dnf) dnf makecache -y >/dev/null; base='git make gcc curl pkgconf ncurses-devel tar gzip perl' ;;\n");
        b.Append("  pacman) pacman -Sy --noconfirm >/dev/null; base='git make gcc curl pkgconf ncurses tar gzip perl' ;;\n");
        b.Append("  zypper) zypper --non-interactive refresh >/dev/null; base='git make gcc curl pkg-config ncurses-devel tar gzip perl' ;;\n");
        b.Append("esac\n");
        b.Append("for p in $base; do paquete \"$p\"; done\n");
        b.Append("compilar() {\n");
        b.Append("  local dir; dir=$(mktemp -d)\n");
        b.Append("  git clone --depth 1 \"$1\" \"$dir\" >/dev/null 2>&1 && make -C \"$dir\" >/dev/null 2>&1 && make -C \"$dir\" install PREFIX=/usr/local >/dev/null 2>&1\n");
        b.Append("  local r=$?; rm -rf \"$dir\"; return $r\n");
        b.Append("}\n");
        // fastfetch no está en apt en Ubuntu 24.04: se usa el .deb oficial de su repositorio.
        b.Append("fastfetch_deb() {\n");
        b.Append("  [ \"$GP\" = apt ] || return 1\n");
        b.Append("  local arq; case \"$(dpkg --print-architecture)\" in arm64) arq=aarch64 ;; *) arq=amd64 ;; esac\n");
        b.Append("  local deb; deb=$(mktemp --suffix=.deb)\n");
        b.Append("  curl -fsSL -o \"$deb\" \"https://github.com/fastfetch-cli/fastfetch/releases/latest/download/fastfetch-linux-$arq.deb\" && apt-get install -y \"$deb\" >/dev/null 2>&1\n");
        b.Append("  local r=$?; rm -f \"$deb\"; return $r\n");
        b.Append("}\n");
        // asciiquarium ya no está en apt (Ubuntu 24.04+): Term::Animation desde CPAN y el script desde la página del autor.
        b.Append("asciiquarium_web() {\n");
        b.Append("  alguno libcurses-perl perl-Curses perl-curses >/dev/null 2>&1\n");
        b.Append("  if ! perl -MTerm::Animation -e 1 2>/dev/null; then\n");
        b.Append("    local dir; dir=$(mktemp -d)\n");
        b.Append("    curl -fsSL https://cpan.metacpan.org/authors/id/K/KB/KBAUCOM/Term-Animation-2.6.tar.gz | tar -xz -C \"$dir\" --strip-components=1 \\\n");
        b.Append("      && (cd \"$dir\" && perl Makefile.PL && make && make install) >/dev/null 2>&1\n");
        b.Append("    rm -rf \"$dir\"\n");
        b.Append("  fi\n");
        b.Append("  perl -MTerm::Animation -e 1 2>/dev/null || return 1\n");
        b.Append("  local dir2; dir2=$(mktemp -d)\n");
        b.Append("  curl -fsSL https://robobunny.com/projects/asciiquarium/asciiquarium_1.1.tar.gz | tar -xz -C \"$dir2\" --strip-components=1 \\\n");
        b.Append("    && install -m 755 \"$dir2/asciiquarium\" /usr/local/bin/asciiquarium\n");
        b.Append("  local r=$?; rm -rf \"$dir2\"; return $r\n");
        b.Append("}\n");
        // lolcat no está en los repositorios de openSUSE: se instala la gema oficial de RubyGems.
        b.Append("lolcat_gema() {\n");
        b.Append("  alguno ruby ruby3 >/dev/null 2>&1\n");
        // En openSUSE el comando se llama gem.ruby3.x y, por defecto, añade ese sufijo a lo que instala (lolcat.ruby3.x).
        b.Append("  local g; g=$(command -v gem || ls /usr/bin/gem* 2>/dev/null | head -n 1)\n");
        b.Append("  [ -n \"$g\" ] || { echo \"AVISO lolcat: no hay RubyGems\"; return 1; }\n");
        b.Append("  \"$g\" install --no-document --no-format-executable --bindir /usr/local/bin lolcat >/tmp/lolcat-gema.log 2>&1 || { echo \"AVISO lolcat: $(tail -n 2 /tmp/lolcat-gema.log | tr '\\n' ' ')\"; return 1; }\n");
        b.Append("}\n");
        b.Append("existe() { command -v \"$1\" >/dev/null 2>&1 || [ -x \"/usr/games/$1\" ]; }\n");

        foreach (var h in lista)
        {
            // En "fortune | cowsay | lolcat" el programa que se comprueba es el último.
            var binario = h.Comando.Split('|')[^1].Trim().Split(' ')[0];
            var pasos = new List<string>();
            if (h.Paquetes.Count > 0) pasos.Add("alguno " + string.Join(' ', h.Paquetes));
            if (h.Id == "fastfetch") pasos.Add("fastfetch_deb");
            if (h.Id == "asciiquarium") pasos.Add("asciiquarium_web");
            if (h.Id == "lolcat") pasos.Add("lolcat_gema");
            if (h.Git is { } git) pasos.Add($"compilar {git}");
            // Tras instalar se comprueba que el comando exista de verdad (un paquete puede instalarse con otro nombre).
            b.Append($"echo \"Instalando {h.Nombre}...\"\n");
            // Cada vía se da por buena solo si deja el comando instalado; si no, se prueba la siguiente
            // (p. ej. en openSUSE el paquete de lolcat instala "lolcat.ruby3.x" y hay que ir a RubyGems).
            var vias = string.Join(" || ", pasos.Select(p => $"{{ {p} && existe {binario}; }}"));
            b.Append($"if existe {binario} || {vias}; then echo \"RESULTADO {h.Id} ok\"; else echo \"RESULTADO {h.Id} falta\"; fi\n");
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
        b.Append(scriptShell);
        b.Append("echo \"RESULTADO fin ok\"\n");
        return b.ToString();
    }

    /// <summary>Valor tal cual de una línea "RESULTADO id valor" (p. ej. "sinusuario"), o null.</summary>
    public static string? LeerEstado(string salida, string id) =>
        salida.Split('\n').Select(l => l.Trim().Split(' ')).LastOrDefault(p => p.Length == 3 && p[0] == "RESULTADO" && p[1] == id)?[2];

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
