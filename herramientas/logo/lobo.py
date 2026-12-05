"""Lobo de WolfCore Engine en vector: una sola fuente de verdad.

Define la mitad izquierda del lobo (facetas low-poly) y la refleja sobre x=120,
así el logo queda simétrico. Genera:
  - Assets/logo.svg           (vector)
  - Assets/logo.png           (512 px, fondo transparente)
  - Assets/icono.ico          (16..256 px)
  - Vistas/GeometriaLobo.g.cs (mismas facetas para la animación de inicio)

Uso: python3 herramientas/logo/lobo.py
"""
import math, os, sys
from PIL import Image, ImageDraw, ImageFilter

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
APP = os.path.join(RAIZ, "src", "PersonalizaWindows")
ANCHO, ALTO, CX = 240, 280, 120

# Paleta
ROJO = ["#E8141E", "#D0101A", "#F5333A", "#B80C16", "#FF4A4F", "#C40E18"]
NEGRO, AZUL, OREJA, BLANCO, GRIS = "#121214", "#1F4FA8", "#2A2A2E", "#FFFFFF", "#8A8F98"

# Puntos de la mitad izquierda (x <= 120)
P = {
    # silueta
    "A": (120, 50), "B": (100, 47), "C": (86, 50), "D": (64, 6), "E": (56, 62),
    "F": (52, 98), "G": (38, 116), "H": (50, 126), "I": (30, 152), "J": (48, 154),
    "K": (36, 182), "L": (52, 184), "M": (52, 212), "N": (62, 204), "O": (68, 236),
    "Pp": (78, 224), "Q": (90, 258), "R": (102, 240), "S": (120, 268),
    # interior
    "T": (120, 80), "U": (101, 72), "V": (82, 80), "W": (106, 104), "X": (78, 98),
    "Y": (112, 122), "Z": (72, 124), "a": (92, 130), "b": (120, 138), "c": (106, 148),
    "d": (120, 164), "e": (102, 172), "f": (84, 158), "g": (68, 158), "h": (82, 194),
    "i": (106, 192), "j": (100, 214), "k": (120, 182),
    # oreja interior
    "o1": (80, 56), "o2": (66, 20), "o3": (62, 74),
}

SILUETA = ["A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N",
           "O", "Pp", "Q", "R", "S"]

# Facetas: (puntos, color). El orden también es el orden de dibujo.
FACETAS = [
    (["A", "B", "U", "T"], 2),
    (["B", "C", "V", "U"], 0),
    (["C", "D", "E", "V"], 3),
    (["T", "U", "W", "Y", "b"], 4),
    (["U", "V", "X", "W"], 1),
    (["E", "F", "Z", "X", "V"], 0),
    (["F", "G", "H", "Z"], 3),
    (["H", "I", "J", "g", "Z"], 1),
    (["J", "K", "L", "g"], 5),
    (["L", "M", "N", "h", "g"], 0),
    (["N", "O", "Pp", "h"], 3),
    (["Pp", "Q", "R", "j", "h"], 1),
    (["X", "Z", "a", "W"], 2),
    (["W", "a", "c", "Y"], 0),
    (["Y", "c", "b"], 5),
    (["Z", "g", "f", "a"], 3),
    (["a", "f", "e", "c"], 2),
    (["g", "h", "i", "e", "f"], 5),
    (["h", "j", "i"], 3),
]

# Detalles (no se reflejan por separado: se definen con su mitad y se reflejan)
OREJA_INT = ["o1", "o2", "o3"]
OJO = [(105, 107), (80, 99), (88, 110), (102, 113)]
NARIZ = [(120, 142), (108, 147), (111, 157), (120, 160)]
BOCA = [(120, 162), (101, 165), (95, 177), (108, 194), (120, 198)]
DIENTES = [(120, 171), (104, 169), (109, 175), (120, 176)]
CUELLO = [(98, 190), (120, 252), (120, 198)]          # camisa blanca (mitad)
CORBATA = [(120, 202), (113, 214), (120, 250)]          # sombra gris (mitad)


def espejo(pts):
    return [(2 * CX - x, y) for x, y in pts]


def pts(nombres):
    return [P[n] for n in nombres]


def figuras():
    """Lista de (nombre, puntos, relleno) ya con las dos mitades."""
    sal = []
    sil = pts(SILUETA)
    sal.append(("silueta", sil + espejo(sil)[::-1][1:-1], ROJO[3]))
    for n, (f, c) in enumerate(FACETAS):
        q = pts(f)
        sal.append((f"faceta{n}i", q, ROJO[c]))
        sal.append((f"faceta{n}d", espejo(q), ROJO[c]))
    for lado, fn in (("i", lambda q: q), ("d", espejo)):
        sal.append((f"oreja{lado}", fn(pts(OREJA_INT)), OREJA))
    for lado, fn in (("i", lambda q: q), ("d", espejo)):
        sal.append((f"cuello{lado}", fn(CUELLO), BLANCO))
        sal.append((f"corbata{lado}", fn(CORBATA), GRIS))
    sal.append(("boca", BOCA + espejo(BOCA)[::-1][1:-1], NEGRO))
    sal.append(("dientes", DIENTES + espejo(DIENTES)[::-1][1:-1], BLANCO))
    sal.append(("nariz", NARIZ + espejo(NARIZ)[::-1][1:-1], NEGRO))
    for lado, fn in (("i", lambda q: q), ("d", espejo)):
        sal.append((f"ojo{lado}", fn(OJO), NEGRO))
    return sal


def contorno():
    sil = pts(SILUETA)
    return sil + espejo(sil)[::-1][1:-1]


def ojos():
    return [OJO, espejo(OJO)]


# ---------- SVG ----------
def d(q):
    return "M" + " L".join(f"{x:g},{y:g}" for x, y in q) + " Z"


def svg():
    lin = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="-8 -8 {ANCHO + 16} {ALTO + 16}">',
           "  <title>WolfCore Engine</title>",
           f'  <path d="{d(contorno())}" fill="{AZUL}" stroke="{AZUL}" stroke-width="14" stroke-linejoin="round"/>',
           f'  <g stroke="{NEGRO}" stroke-width="1.8" stroke-linejoin="round">']
    for nombre, q, c in figuras():
        lin.append(f'    <path id="{nombre}" d="{d(q)}" fill="{c}"/>')
    lin.append("  </g>")
    # botones de la camisa
    for i in range(5):
        lin.append(f'  <circle cx="120" cy="{210 + i * 7}" r="1.6" fill="{BLANCO}" stroke="{NEGRO}" stroke-width=".8"/>')
    lin.append("</svg>")
    return "\n".join(lin) + "\n"


# ---------- PNG ----------
def rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def render(px):
    k = 4  # superpixel para antialias
    s = px * k / (ALTO + 16)
    w = int(px * k)
    img = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    dx = (w - (ANCHO + 16) * s) / 2
    T = lambda q: [((x + 8) * s + dx, (y + 8) * s) for x, y in q]
    dr = ImageDraw.Draw(img)
    c = T(contorno())
    dr.polygon(c, fill=rgb(AZUL))
    dr.line(c + [c[0]], fill=rgb(AZUL), width=max(1, int(14 * s)), joint="curve")
    for x, y in c:
        r = 7 * s
        dr.ellipse([x - r, y - r, x + r, y + r], fill=rgb(AZUL))
    lw = max(1, round(1.8 * s)) if px >= 64 else max(1, round(1.2 * s))
    for _, q, col in figuras():
        t = T(q)
        dr.polygon(t, fill=rgb(col))
        if px >= 32:
            dr.line(t + [t[0]], fill=rgb(NEGRO), width=lw, joint="curve")
    if px >= 64:
        for i in range(5):
            x, y = T([(120, 210 + i * 7)])[0]
            r = 1.6 * s
            dr.ellipse([x - r, y - r, x + r, y + r], fill=rgb(BLANCO), outline=rgb(NEGRO), width=max(1, int(.8 * s)))
    return img.resize((px, px), Image.LANCZOS)


# ---------- C# ----------
def cs():
    def arr(q):
        return "new double[] { " + ", ".join(f"{v:g}" for x, y in q for v in (x, y)) + " }"
    filas = []
    for nombre, q, c in figuras():
        if nombre == "silueta":
            continue
        filas.append(f'        new("{nombre}", "{c}", {arr(q)}),')
    return f"""// <auto-generated> Generado por herramientas/logo/lobo.py. No editar a mano. </auto-generated>
namespace PersonalizaWindows.Vistas;

/// <summary>Facetas del lobo vectorial (mismo dibujo que Assets/logo.svg).</summary>
internal static partial class GeometriaLobo
{{
    public const double Ancho = {ANCHO};
    public const double Alto = {ALTO};
    public const string ColorContorno = "{AZUL}";
    public const string ColorLinea = "{NEGRO}";

    public static readonly double[] Contorno = {arr(contorno())};

    public static readonly double[][] Ojos = {{ {arr(OJO)}, {arr(espejo(OJO))} }};

    public static readonly Faceta[] Facetas =
    {{
{chr(10).join(filas)}
    }};
}}
"""


def main():
    with open(os.path.join(APP, "Assets", "logo.svg"), "w") as f:
        f.write(svg())
    render(512).save(os.path.join(APP, "Assets", "logo.png"))
    tam = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    imgs = [render(t) for t in tam]
    imgs[-1].save(os.path.join(APP, "Assets", "icono.ico"), sizes=[(t, t) for t in tam], append_images=imgs[:-1])
    with open(os.path.join(APP, "Vistas", "GeometriaLobo.g.cs"), "w") as f:
        f.write(cs())
    if len(sys.argv) > 1:
        render(int(sys.argv[1])).save("/tmp/lobo-prueba.png")


if __name__ == "__main__":
    main()
