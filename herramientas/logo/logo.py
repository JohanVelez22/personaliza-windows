"""
Logo de WolfCore Engine: usa la imagen del usuario (original.jpg, lobo de líneas neón sobre negro) tal cual,
sin redibujarla. Genera en src/PersonalizaWindows/Assets:
  - logo.png           512 px, fondo transparente (README y documentación)
  - logo-mosaico.png   256 px, el lobo sobre su fondo oscuro con esquinas redondeadas (barra de título)
  - icono.ico          16 a 256 px, el mismo mosaico (ventana, barra de tareas, instalador)
  - lobo-intro.png     el lobo recortado y transparente para la animación de inicio
Con una carpeta como argumento, copia también ahí los archivos para compartir.
Uso: python3 logo.py [carpeta-extra]
"""
import os, shutil, sys
import numpy as np
from PIL import Image, ImageDraw

AQUI = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.abspath(os.path.join(AQUI, "..", "..", "src", "PersonalizaWindows", "Assets"))

ORIGINAL = Image.open(os.path.join(AQUI, "original.jpg")).convert("RGB")
# Recorte de la intro (coordenadas del original de 2048 px): todo el lobo con un margen a los lados.
RECORTE_INTRO = (233, 0, 1815, 2048)
ALTO_INTRO = 800


def transparente(im):
    """Quita el fondo casi negro: el brillo de cada píxel pasa a ser su opacidad (los bordes suaves se conservan)."""
    a = np.asarray(im).astype(np.float32)
    fondo = np.median(np.concatenate([a[:8, :8].reshape(-1, 3), a[-8:, -8:].reshape(-1, 3)]), axis=0)
    c = np.clip(a - fondo, 0, None)
    # Por debajo de 10 es ruido de la compresión JPEG del fondo: queda totalmente transparente.
    alfa = np.clip((c.max(axis=2) - 10) / 190.0, 0, 1)
    color = np.where(alfa[..., None] > 0, np.clip(c / np.maximum(alfa[..., None], 1e-6), 0, 255), 0)
    rgba = np.dstack([color, alfa * 255]).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA")


def mosaico(lado):
    """El original (cuadrado) con esquinas redondeadas, como un icono de aplicación."""
    grande = 1024
    im = ORIGINAL.resize((grande, grande), Image.LANCZOS).convert("RGBA")
    mascara = Image.new("L", (grande, grande), 0)
    ImageDraw.Draw(mascara).rounded_rectangle((0, 0, grande - 1, grande - 1), radius=int(grande * .2), fill=255)
    im.putalpha(mascara)
    return im.resize((lado, lado), Image.LANCZOS)


def main():
    t = transparente(ORIGINAL)
    caja = t.getbbox()
    lobo = t.crop(caja)
    lado = max(lobo.size)
    cuadro = Image.new("RGBA", (lado, lado), (0, 0, 0, 0))
    cuadro.paste(lobo, ((lado - lobo.width) // 2, (lado - lobo.height) // 2))
    cuadro.resize((512, 512), Image.LANCZOS).save(os.path.join(ASSETS, "logo.png"), optimize=True)

    intro = t.crop(RECORTE_INTRO)
    intro = intro.resize((round(intro.width * ALTO_INTRO / intro.height), ALTO_INTRO), Image.LANCZOS)
    intro.save(os.path.join(ASSETS, "lobo-intro.png"), optimize=True)

    mosaico(256).save(os.path.join(ASSETS, "logo-mosaico.png"), optimize=True)
    tamanos = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    mosaico(256).save(os.path.join(ASSETS, "icono.ico"), sizes=[(s, s) for s in tamanos],
                      append_images=[mosaico(s) for s in tamanos])

    if len(sys.argv) > 1:
        destino = sys.argv[1]
        os.makedirs(destino, exist_ok=True)
        ORIGINAL.save(os.path.join(destino, "wolfcore-logo.png"), optimize=True)
        cuadro.save(os.path.join(destino, "wolfcore-logo-transparente.png"), optimize=True)
        mosaico(1024).save(os.path.join(destino, "wolfcore-mosaico.png"), optimize=True)
        shutil.copy(os.path.join(ASSETS, "icono.ico"), os.path.join(destino, "wolfcore-icono.ico"))
    print("Logo generado:", ", ".join(sorted(os.listdir(ASSETS))))


if __name__ == "__main__":
    main()
