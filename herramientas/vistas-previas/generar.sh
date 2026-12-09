#!/usr/bin/env bash
# Genera las vistas previas que la app trae incluidas:
#  - Temas de Oh My Posh: los SVG de ohmyposh.dev/docs/themes (MIT) pintados a PNG con una Nerd Font.
#  - Lista las imágenes de los README de las skins para elegir la vista previa de cada una.
# Se ejecuta en GitHub Actions (ubuntu-latest).
set -euo pipefail
salida=${1:-salida}
mkdir -p "$salida/omp" "$salida/skins" ~/.local/share/fonts

curl -fsSL -o /tmp/meslo.zip https://github.com/ryanoasis/nerd-fonts/releases/latest/download/Meslo.zip
unzip -o -q /tmp/meslo.zip 'MesloLGMNerdFont-*.ttf' -d ~/.local/share/fonts
fc-cache -f >/dev/null

chrome=$(command -v google-chrome || command -v chromium)
for svg in herramientas/vistas-previas/omp/*.svg; do
  nombre=$(basename "$svg" .svg)
  ancho=$(grep -oP '^<svg[^>]*width="\K[0-9.]+' "$svg" | head -1)
  alto=$(grep -oP '^<svg[^>]*height="\K[0-9.]+' "$svg" | head -1)
  html=/tmp/$nombre.html
  { echo '<html><body style="margin:0;background:transparent">'
    sed 's/font-family="Victor Mono"/font-family="MesloLGM Nerd Font"/' "$svg"
    echo '</body></html>'; } > "$html"
  "$chrome" --headless=new --no-sandbox --disable-gpu --hide-scrollbars --force-device-scale-factor=1 \
    --default-background-color=00000000 --window-size="${ancho%.*},${alto%.*}" \
    --screenshot="$PWD/$salida/omp/$nombre.png" "file://$html" >/dev/null 2>&1
  echo "omp $nombre ${ancho}x${alto}"
done

while read -r clave repo; do
  gh api "repos/$repo/readme" -H "Accept: application/vnd.github.raw" > /tmp/readme.md || continue
  rama=$(gh api "repos/$repo" --jq .default_branch)
  ({ grep -oiE '<img[^>]+src="[^"]+"' /tmp/readme.md | sed -E 's/.*src="([^"]+)"/\1/I' || true
    grep -oE '!\[[^]]*\]\([^) ]+' /tmp/readme.md | sed -E 's/.*\(//' || true; } \
    | grep -viE 'shields\.io|badge|\.svg' | awk '!v[$0]++' | head -6 || true) \
    | while read -r url; do
        case "$url" in http*) ;; /*) url="https://raw.githubusercontent.com/$repo/$rama$url" ;; *) url="https://raw.githubusercontent.com/$repo/$rama/${url#./}" ;; esac
        echo "skin $clave $url"
      done
done <<'LISTA'
monstercat marcopixel/Monstercat-Visualizer
sonder mpurses/Sonder
monterey creewick/MontereyRainmeter
fountain alatsombath/Fountain-of-Colors
sysdash marcopixel/SysDash
win10widgets tjmarkham/win10widgets
elementary flyinghyrax/Elementary
meenimal stenakis/Meenimal-for-Rainmeter
modernclocks nstechbytes/ModernClocks
LISTA

# Skins sin imagen en el README: imágenes del repositorio (sin iconos), de su wiki y copias en archive.org de enlaces caídos.
while read -r clave repo; do
  rama=$(gh api "repos/$repo" --jq .default_branch) || continue
  gh api "repos/$repo/git/trees/$rama?recursive=1" --jq '.tree[] | select(.type=="blob") | .path' 2>/dev/null \
    | grep -iE '\.(png|jpe?g|gif|webp)$' | grep -viE 'icon|glyph|button|arrow|/weather|/fonts?/|cursor|logo|bg|background|/images/[a-z]+/[a-z0-9_-]+\.(png)$' | head -12 \
    | while read -r ruta; do echo "skin $clave https://raw.githubusercontent.com/$repo/$rama/$(printf '%s' "$ruta" | sed 's/ /%20/g')"; done || true
  if git clone -q --depth 1 "https://github.com/$repo.wiki.git" "/tmp/wiki-$clave" 2>/dev/null; then
    grep -rhoE 'https?://[^ )"]+\.(png|jpe?g|gif)' "/tmp/wiki-$clave" | awk '!v[$0]++' | head -6 | while read -r url; do echo "skin $clave $url"; done || true
  fi
done <<'LISTA'
fountain alatsombath/Fountain-of-Colors
sysdash marcopixel/SysDash
win10widgets tjmarkham/win10widgets
elementary flyinghyrax/Elementary
LISTA
echo "skin modernclocks https://raw.githubusercontent.com/NSTechBytes/Projects-Templates/main/RainmeterSkins/ModernClocks/Screenshot%20(92).png"
echo "skin sysdash https://web.archive.org/web/2019id_/http://marcopixel.eu/img/sysDash.png"
echo "skin fountain https://web.archive.org/web/2016id_/http://orig12.deviantart.net/f9d0/f/2015/114/2/9/fountain_of_colors__music_visualizer___rainmeter__by_alatsombath-d8kxplv.gif"
