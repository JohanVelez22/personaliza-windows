"""
Logo de WolfCore Engine a partir de geometria.py (dibujo geométrico simétrico hecho a mano,
inspirado en el lobo original del usuario: original.jpg). Genera:
  - Assets/logo.svg, logo.png, logo-mosaico.png e icono.ico
  - Vistas/GeometriaLobo.g.cs (los mismos trazos para la animación de inicio)
Todas las líneas son rectas entre vértices compartidos: no hay temblores ni extremos sueltos,
y la mitad derecha es el espejo exacto de la izquierda.
Uso: python3 lobo.py [tamaño-de-prueba]
"""
import importlib.util, math, os, sys
from PIL import Image, ImageDraw

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.abspath(os.path.join(AQUI, "..", ".."))
APP = os.path.join(RAIZ, "src", "PersonalizaWindows")

COLOR_SILUETA = "#2F7BFF"   # azul eléctrico
COLOR_LINEAS = "#5CB8FF"    # azul claro
COLOR_DETALLE = "#9AD8FF"   # ojos, nariz y boca
GROSOR_SILUETA = 4.5
GROSOR_LINEA = 2.2
MARGEN = 6

_spec = importlib.util.spec_from_file_location("geometria", os.path.join(AQUI, "geometria.py"))
G = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(G)


def espejo(p):
    return (2 * G.C - p[0], p[1])


def completar(mitad):
    """Mitad izquierda (de arriba abajo por el centro) + su espejo, sin repetir los puntos del eje."""
    return list(mitad) + [espejo(p) for p in reversed(mitad) if p[0] != G.C]


silueta = completar([G.P[n] for n in G.SIL])
lineas, vistas = [], set()
for a, b in G.AR:
    for f in (lambda p: p, espejo):
        l = [f(G.P[a]), f(G.P[b])]
        clave = tuple(sorted(l))
        if clave not in vistas:
            vistas.add(clave)
            lineas.append(l)
ojo = [G.P[n] for n in G.OJO]
pupila = list(G.PUPILA)
zonas = [ojo, [espejo(p) for p in ojo], pupila, [espejo(p) for p in pupila], list(G.NARIZ), list(G.BOCA)]
BOTONES = list(G.BOTONES)

x0 = min(x for x, _ in silueta) - MARGEN
y0 = min(y for _, y in silueta) - MARGEN
ANCHO = round(max(x for x, _ in silueta) + MARGEN - x0, 1)
ALTO = round(max(y for _, y in silueta) + MARGEN - y0, 1)
mover = lambda q: [(round(x - x0, 2), round(y - y0, 2)) for x, y in q]
lineas = [mover(l) for l in lineas]
zonas = [mover(z) for z in zonas]
silueta = mover(silueta)
BOTONES = [(round(x - x0, 2), round(y - y0, 2), r) for x, y, r in BOTONES]
# Orden de dibujo: de arriba abajo (así se "dibuja" la cabeza en la animación).
lineas.sort(key=lambda l: (min(y for _, y in l), min(x for x, _ in l)))


def centro(q):
    return (sum(x for x, _ in q) / len(q), sum(y for _, y in q) / len(q))


ojos = zonas[:2]
pupilas = zonas[2:4]


def d(q, cerrar=False):
    return "M" + " L".join(f"{x:g},{y:g}" for x, y in q) + (" Z" if cerrar else "")


def svg():
    l = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {ANCHO:g} {ALTO:g}" fill="none" stroke-linecap="round" stroke-linejoin="round">',
         "  <title>WolfCore Engine</title>",
         f'  <path id="silueta" d="{d(silueta, True)}" stroke="{COLOR_SILUETA}" stroke-width="{GROSOR_SILUETA}"/>',
         f'  <g id="lineas" stroke="{COLOR_LINEAS}" stroke-width="{GROSOR_LINEA}">']
    l += [f'    <path d="{d(q)}"/>' for q in lineas]
    l += ["  </g>", f'  <g id="detalles" stroke="{COLOR_DETALLE}" stroke-width="{GROSOR_LINEA}">']
    l += [f'    <path d="{d(q, True)}"' + (f' fill="{COLOR_DETALLE}"' if q in pupilas else "") + "/>" for q in zonas]
    l += [f'    <circle cx="{x:g}" cy="{y:g}" r="{r:g}"/>' for x, y, r in BOTONES]
    l += ["  </g>", "</svg>"]
    return "\n".join(l) + "\n"


def rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def render(px, fondo=None, mosaico=False):
    k = 4
    lado = px * k
    escala = 0.80 if mosaico else 1.0
    s = lado * escala / max(ANCHO, ALTO)
    dx, dy = (lado - ANCHO * s) / 2, (lado - ALTO * s) / 2
    img = Image.new("RGBA", (lado, lado), fondo or (0, 0, 0, 0))
    if mosaico:
        # Fondo azul noche con esquinas redondeadas: el icono se ve igual en barras claras y oscuras.
        capa = Image.new("RGBA", (lado, lado))
        dc = ImageDraw.Draw(capa)
        for i in range(lado):
            t = i / lado
            c = tuple(round(a + (b - a) * t) for a, b in zip((14, 20, 40), (8, 11, 22))) + (255,)
            dc.line([(0, i), (lado, i)], fill=c)
        mascara = Image.new("L", (lado, lado))
        ImageDraw.Draw(mascara).rounded_rectangle([0, 0, lado - 1, lado - 1], radius=lado * 0.22, fill=255)
        img.paste(capa, (0, 0), mascara)
    dr = ImageDraw.Draw(img)
    T = lambda q: [(x * s + dx, y * s + dy) for x, y in q]
    # En tamaños pequeños el trazo se engrosa para que el icono se siga leyendo.
    extra = max(1.0, 48 / px) if px < 96 else 1.0

    def trazo(q, color, grosor, cerrar=False):
        t = T(q + ([q[0]] if cerrar else []))
        w = max(1, round(grosor * s * extra))
        dr.line(t, fill=rgb(color), width=w, joint="curve")
        for x, y in (t[0], t[-1]):
            dr.ellipse([x - w / 2, y - w / 2, x + w / 2, y + w / 2], fill=rgb(color))

    detalle = px >= 48
    if detalle:
        for q in lineas:
            trazo(q, COLOR_LINEAS, GROSOR_LINEA)
        for q in zonas:
            trazo(q, COLOR_DETALLE, GROSOR_LINEA, True)
            if q in pupilas:
                dr.polygon(T(q), fill=rgb(COLOR_DETALLE))
        for x, y, r in BOTONES:
            (cx, cy), = T([(x, y)])
            dr.ellipse([cx - r * s, cy - r * s, cx + r * s, cy + r * s], outline=rgb(COLOR_DETALLE), width=max(1, round(GROSOR_LINEA * s)))
    else:
        for q in zonas:  # en el icono pequeño solo silueta, ojos, nariz y boca
            trazo(q, COLOR_DETALLE, GROSOR_LINEA * 1.3, True)
    trazo(silueta, COLOR_SILUETA, GROSOR_SILUETA, True)
    return img.resize((px, px), Image.LANCZOS)


def cs():
    def arr(q):
        return "new double[] { " + ", ".join(f"{v:g}" for x, y in q for v in (x, y)) + " }"
    filas = lambda qs: "\n".join(f"        {arr(q)}," for q in qs)
    return f"""// <auto-generated> Generado por herramientas/logo/lobo.py. No editar a mano. </auto-generated>
namespace PersonalizaWindows.Vistas;

/// <summary>Trazos del lobo (mismo dibujo que Assets/logo.svg), ordenados de arriba abajo.</summary>
internal static class GeometriaLobo
{{
    public const double Ancho = {ANCHO:g};
    public const double Alto = {ALTO:g};
    public const string ColorSilueta = "{COLOR_SILUETA}";
    public const string ColorLineas = "{COLOR_LINEAS}";
    public const string ColorDetalle = "{COLOR_DETALLE}";
    public const double GrosorSilueta = {GROSOR_SILUETA};
    public const double GrosorLinea = {GROSOR_LINEA};

    /// <summary>Contorno exterior (cerrado).</summary>
    public static readonly double[] Silueta = {arr(silueta + [silueta[0]])};

    /// <summary>Líneas interiores (abiertas).</summary>
    public static readonly double[][] Lineas =
    {{
{filas(lineas)}
    }};

    /// <summary>Ojos, nariz, boca y orejas (cerradas).</summary>
    public static readonly double[][] Zonas =
    {{
{filas([z + [z[0]] for z in zonas])}
    }};

    /// <summary>Centro de cada ojo (para el brillo).</summary>
    public static readonly double[][] Ojos = {{ {", ".join(arr([centro(o)]) for o in ojos)} }};

    /// <summary>Botones de la camisa: x, y, radio.</summary>
    public static readonly double[][] Botones = {{ {", ".join("new double[] { %g, %g, %g }" % b for b in BOTONES)} }};
}}
"""


def main():
    open(os.path.join(APP, "Assets", "logo.svg"), "w").write(svg())
    render(512).save(os.path.join(APP, "Assets", "logo.png"))
    tam = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    imgs = [render(t, mosaico=True) for t in tam]
    render(256, mosaico=True).save(os.path.join(APP, "Assets", "logo-mosaico.png"))
    imgs[-1].save(os.path.join(APP, "Assets", "icono.ico"), sizes=[(t, t) for t in tam], append_images=imgs[:-1])
    open(os.path.join(APP, "Vistas", "GeometriaLobo.g.cs"), "w").write(cs())
    print(f"{len(lineas)} líneas, {len(zonas)} zonas, ojos: {len(ojos)}, lienzo {ANCHO}×{ALTO}")
    if len(sys.argv) > 1:
        render(int(sys.argv[1]), (16, 17, 22, 255)).save("/tmp/lobo-prueba.png")


if __name__ == "__main__":
    main()
