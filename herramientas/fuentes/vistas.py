"""Vistas previas de las fuentes del catálogo (Assets/VistasPrevias/fuentes/<id>.png).

Las fuentes no se guardan en el repositorio: se descargan aparte y se pasan las carpetas.
Uso: python3 herramientas/fuentes/vistas.py <carpeta con las .ttf/.otf> [...]
"""
import glob, os, sys
from PIL import Image, ImageDraw, ImageFont

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SALIDA = os.path.join(RAIZ, "src", "PersonalizaWindows", "Assets", "VistasPrevias", "fuentes")

TERMINAL = {
    "meslo": "MesloLGMNerdFont-Regular", "jetbrains": "JetBrainsMonoNerdFont-Regular", "firacode": "FiraCodeNerdFont-Regular",
    "cascadia": "CaskaydiaCoveNerdFont-Regular", "hack": "HackNerdFont-Regular", "geist": "GeistMonoNerdFont-Regular",
    "sourcecode": "SauceCodeProNerdFont-Regular", "ubuntu": "UbuntuMonoNerdFont-Regular", "0xproto": "0xProtoNerdFont-Regular",
    "mononoki": "MononokiNerdFont-Regular",
}
TEXTO = {
    "inter": "Inter", "poppins": "Poppins-Regular", "montserrat": "Montserrat", "roboto": "Roboto",
    "nunito": "Nunito", "outfit": "Outfit", "spacegrotesk": "SpaceGrotesk",
}

ANCHO, ALTO = 640, 170


def buscar(carpetas, nombre):
    for c in carpetas:
        for ext in ("ttf", "otf"):
            r = glob.glob(os.path.join(c, "**", f"{nombre}.{ext}"), recursive=True)
            if r:
                return r[0]
    raise SystemExit(f"Falta la fuente {nombre}")


def lienzo():
    img = Image.new("RGB", (ANCHO, ALTO), (16, 18, 28))
    d = ImageDraw.Draw(img)
    for y in range(ALTO):
        t = y / ALTO
        d.line([(0, y), (ANCHO, y)], fill=(round(18 + 6 * t), round(20 + 4 * t), round(34 - 8 * t)))
    return img, d


def terminal(ruta, salida):
    img, d = lienzo()
    f = ImageFont.truetype(ruta, 26)
    x, y = 22, 22
    # Prompt al estilo Oh My Posh: bloques de color con iconos de la propia Nerd Font.
    for texto, fondo, tinta in [("   ", (47, 123, 255), (255, 255, 255)), ("  ~/proyectos ", (92, 184, 255), (10, 20, 40)),
                                ("  main ", (255, 199, 95), (40, 30, 10))]:
        w = d.textlength(texto, font=f)
        d.rectangle([x, y, x + w, y + 38], fill=fondo)
        d.text((x, y + 4), texto, font=f, fill=tinta)
        x += w
    d.text((x, y + 4), "", font=f, fill=(255, 199, 95))
    d.text((22, 76), "❯ ls   app.cs   Dockerfile   web.js", font=f, fill=(220, 228, 240))
    d.text((22, 118), "0O 1lI  => != <= {}  ~/.config", font=f, fill=(140, 150, 175))
    img.save(salida)


def texto(ruta, salida):
    img, d = lienzo()
    grande = ImageFont.truetype(ruta, 46)
    try:
        grande.set_variation_by_name("Bold")
    except Exception:
        pass
    normal = ImageFont.truetype(ruta, 24)
    d.text((24, 24), "WolfCore Engine", font=grande, fill=(255, 255, 255))
    d.text((26, 96), "Aa Bb Cc · 0123456789 · ¡Hola, escritorio!", font=normal, fill=(170, 200, 255))
    img.save(salida)


def main():
    carpetas = sys.argv[1:] or ["."]
    os.makedirs(SALIDA, exist_ok=True)
    for id_, nombre in TERMINAL.items():
        terminal(buscar(carpetas, nombre), os.path.join(SALIDA, f"{id_}.png"))
    for id_, nombre in TEXTO.items():
        texto(buscar(carpetas, nombre), os.path.join(SALIDA, f"{id_}.png"))
    print("Listo:", len(TERMINAL) + len(TEXTO), "vistas previas")


if __name__ == "__main__":
    main()
