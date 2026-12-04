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
  grep -oE '(\]\([^) ]+\.(png|jpe?g|gif|webp)[^) ]*\))|(src="[^"]+\.(png|jpe?g|gif|webp)[^"]*")|(https?://[^ )"]+\.(png|jpe?g|gif|webp))' /tmp/readme.md \
    | sed -E 's/^\]\(//; s/\)$//; s/^src="//; s/"$//' | grep -viE 'shields\.io|badge' | awk '!v[$0]++' | head -4 \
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
