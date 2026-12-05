"""Lobo de WolfCore Engine en trazos (line art), calcado del logo original.

Lee trazos.json (salida de trazar.py) y genera:
  - Assets/logo.svg           (vector, solo líneas en azul)
  - Assets/logo.png           (512 px, fondo transparente)
  - Assets/icono.ico          (16..256 px, trazo más grueso en tamaños pequeños)
  - Vistas/GeometriaLobo.g.cs (los mismos trazos para la animación de inicio)

Uso: python3 herramientas/logo/lobo.py [px de prueba]
"""
import json, math, os, sys
from PIL import Image, ImageDraw

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.abspath(os.path.join(AQUI, "..", ".."))
APP = os.path.join(RAIZ, "src", "PersonalizaWindows")

COLOR_SILUETA = "#2F7BFF"   # azul eléctrico
COLOR_LINEAS = "#5CB8FF"    # azul claro
COLOR_DETALLE = "#9AD8FF"   # ojos, nariz y boca
GROSOR_SILUETA, GROSOR_LINEA = 3.2, 1.4
MARGEN = 6

datos = json.load(open(os.path.join(AQUI, "trazos.json")))
K = datos["K"]


def largo(p):
    return sum(math.dist(p[i], p[i + 1]) for i in range(len(p) - 1))


def cerrada(p):
    return len(p) > 2 and math.dist(p[0], p[-1]) < 1.5


# Escala a píxeles de la imagen original y quita los anillos pequeños del esqueleto (botones: se dibujan aparte).
lineas = [[(x / K, y / K) for x, y in l] for l in datos["lineas"]]
lineas = [l for l in lineas if not (cerrada(l) and largo(l) < 30)]
lineas = [l for l in lineas if not all(abs(x - 200) < 9 and y > 330 for x, y in l)]  # restos de los botones
zonas = [[(x / K, y / K) for x, y in z] for z in datos["zonas"]]



# Ojos, nariz y boca dibujados a mano sobre el original (coordenadas en píxeles de original.jpg, eje de simetría x = 200):
# el calco automático de estas piezas pequeñas salía tembloroso; así quedan con lados rectos y simétricas.
def espejo(q):
    return [(400 - x, y) for x, y in reversed(q)]


OJO = [(141, 197), (173, 197), (178, 213), (158, 212), (148, 205)]
NARIZ = [(180, 270), (188, 266), (200, 269), (212, 266), (220, 270),
         (217, 282), (205, 297), (200, 300), (195, 297), (183, 282)]
BOCA = [(181, 305), (190, 304), (200, 302), (210, 304), (219, 305), (213, 310), (187, 310)]
LABIO = [(185, 311), (215, 311), (209, 321), (191, 321)]
PIEZAS = [OJO, espejo(OJO), NARIZ]


def caja(q):
    xs = [x for x, _ in q]; ys = [y for _, y in q]
    return min(xs), min(ys), max(xs), max(ys)


def dentro(q, c, margen=2):
    return all(c[0] - margen <= x <= c[2] + margen and c[1] - margen <= y <= c[3] + margen for x, y in q)


for pieza in PIEZAS:
    cp = caja(pieza)
    centro_p = ((cp[0] + cp[2]) / 2, (cp[1] + cp[3]) / 2)
    k = min(range(len(zonas)), key=lambda i: math.dist(centro_p, ((caja(zonas[i])[0] + caja(zonas[i])[2]) / 2, (caja(zonas[i])[1] + caja(zonas[i])[3]) / 2)))
    zonas[k] = [tuple(map(float, v)) for v in pieza]
# La boca: se quitan los trazos calcados de esa zona y se ponen los dos polígonos.
caja_boca = (178, 300, 222, 323)
lineas = [l for l in lineas if not dentro(l, caja_boca)]
zonas += [[tuple(map(float, v)) for v in BOCA], [tuple(map(float, v)) for v in LABIO]]
silueta = [(x / K, y / K) for x, y in datos["silueta"]]
BOTONES = [(200, 338 + i * 12.5, 2.6) for i in range(6)]


# --- Pulido: el esqueleto deja trazos temblorosos; el dibujo original es low-poly (todo rectas). ---
def rdp(q, eps):
    if len(q) < 3:
        return list(q)
    (ax, ay), (bx, by) = q[0], q[-1]
    L = math.hypot(bx - ax, by - ay) or 1e-9
    dist = [abs((bx - ax) * (ay - y) - (ax - x) * (by - ay)) / L for x, y in q[1:-1]]
    i = max(range(len(dist)), key=dist.__getitem__)
    if dist[i] <= eps:
        return [q[0], q[-1]]
    return rdp(q[:i + 2], eps)[:-1] + rdp(q[i + 1:], eps)


def angulo(a, b, c):
    v1 = (b[0] - a[0], b[1] - a[1]); v2 = (c[0] - b[0], c[1] - b[1])
    n = math.hypot(*v1) * math.hypot(*v2) or 1e-9
    return math.degrees(math.acos(max(-1, min(1, (v1[0] * v2[0] + v1[1] * v2[1]) / n))))


def fusionar(q, grados, cerrar=False):
    """Quita los vértices donde la línea apenas se dobla: dos tramos casi alineados pasan a ser una recta."""
    q = list(q)
    cambio = True
    while cambio and len(q) > (3 if cerrar else 2):
        cambio = False
        rango = range(len(q)) if cerrar else range(1, len(q) - 1)
        for i in rango:
            a, b, c = q[i - 1], q[i], q[(i + 1) % len(q)]
            if angulo(a, b, c) < grados or math.dist(a, b) < 1.2:
                del q[i]; cambio = True; break
    return q


def enderezar(q, eps, grados, cerrar=False):
    if cerrar:
        # Corta el anillo por el punto más alejado del inicio para que RDP no lo colapse.
        j = max(range(len(q)), key=lambda k: math.dist(q[0], q[k]))
        q = rdp(q[:j + 1], eps)[:-1] + rdp(q[j:] + [q[0]], eps)[:-1]
    else:
        q = rdp(q, eps)
    return fusionar(q, grados, cerrar)


def proyectar(p, a, b):
    dx, dy = b[0] - a[0], b[1] - a[1]
    t = max(0.0, min(1.0, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / ((dx * dx + dy * dy) or 1e-9)))
    return (a[0] + t * dx, a[1] + t * dy)


silueta = enderezar(silueta, 1.1, 9, cerrar=True)
zonas = [z if len(z) <= 13 and all(float(x).is_integer() for x, _ in z) else enderezar(z, 1.7, 24, cerrar=True) for z in zonas]
lineas = [enderezar(l, 2.2, 20) for l in lineas]
lineas = [l for l in lineas if largo(l) >= 4]


def direccion(a, b):
    n = math.dist(a, b) or 1e-9
    return ((b[0] - a[0]) / n, (b[1] - a[1]) / n)


def alineados(u, v, grados):
    return u[0] * v[0] + u[1] * v[1] > math.cos(math.radians(grados))


# Une los trazos cortados en dos (el calco deja huecos donde la línea original era fina): mismo rumbo y hueco corto.
unido = True
while unido:
    unido = False
    for i in range(len(lineas)):
        for j in range(len(lineas)):
            if i == j:
                continue
            a, b = lineas[i], lineas[j]
            fin, ini = a[-1], b[0]
            for bb in (b, b[::-1]):
                ini = bb[0]
                hueco = math.dist(fin, ini)
                if 0 < hueco < 12 and alineados(direccion(a[-2], fin), direccion(ini, bb[1]), 22) and \
                        alineados(direccion(a[-2], fin), direccion(fin, ini), 25):
                    lineas[i] = a + bb
                    del lineas[j]
                    unido = True
                    break
            if unido:
                break
        if unido:
            break
lineas = [enderezar(l, 2.2, 20) for l in lineas]

# Une los extremos cercanos en un mismo nudo (las uniones quedan limpias, sin escalones).
extremos = [(i, k) for i, l in enumerate(lineas) for k in (0, -1)]
grupos = []
for i, k in extremos:
    p = lineas[i][k]
    for g in grupos:
        if math.dist(p, g["c"]) < 4.0:
            g["m"].append((i, k)); n = len(g["m"])
            g["c"] = ((g["c"][0] * (n - 1) + p[0]) / n, (g["c"][1] * (n - 1) + p[1]) / n); break
    else:
        grupos.append({"c": p, "m": [(i, k)]})
for g in grupos:
    for i, k in g["m"]:
        lineas[i][k] = g["c"]

# Los extremos sueltos que casi tocan otra línea o la silueta se apoyan exactamente en ella (uniones en T).
def apoyar(p, propia):
    mejor, dmin = p, 4.0
    tramos = [(silueta[j], silueta[(j + 1) % len(silueta)]) for j in range(len(silueta))]
    tramos += [(l[j], l[j + 1]) for n, l in enumerate(lineas) if n != propia for j in range(len(l) - 1)]
    for a, b in tramos:
        c = proyectar(p, a, b)
        d_ = math.dist(p, c)
        if 0.05 < d_ < dmin:
            mejor, dmin = c, d_
    return mejor


for i, l in enumerate(lineas):
    for k in (0, -1):
        l[k] = apoyar(l[k], i)
lineas = [fusionar(l, 16) for l in lineas]

x0 = min(x for x, _ in silueta) - MARGEN
y0 = min(y for _, y in silueta) - MARGEN
ANCHO = round(max(x for x, _ in silueta) + MARGEN - x0, 1)
ALTO = round(max(y for _, y in silueta) + MARGEN - y0, 1)
mover = lambda q: [(round(x - x0, 1), round(y - y0, 1)) for x, y in q]
lineas = [mover(l) for l in lineas]
zonas = [mover(z) for z in zonas]
silueta = mover(silueta)
BOTONES = [(round(x - x0, 1), round(y - y0, 1), r) for x, y, r in BOTONES]
# Orden de dibujo: de arriba abajo (así se "dibuja" la cabeza en la animación).
lineas.sort(key=lambda l: min(y for _, y in l))
zonas.sort(key=lambda z: min(y for _, y in z))


def centro(q):
    return (sum(x for x, _ in q) / len(q), sum(y for _, y in q) / len(q))


# Los ojos: las dos zonas cerradas a la altura de los ojos, una a cada lado.
ojos = sorted([z for z in zonas if abs(centro(z)[1] - (205 - y0)) < 25], key=lambda z: centro(z)[0])


def d(q, cerrar=False):
    return "M" + " L".join(f"{x:g},{y:g}" for x, y in q) + (" Z" if cerrar else "")


def svg():
    l = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {ANCHO:g} {ALTO:g}" fill="none" stroke-linecap="round" stroke-linejoin="round">',
         "  <title>WolfCore Engine</title>",
         f'  <path id="silueta" d="{d(silueta, True)}" stroke="{COLOR_SILUETA}" stroke-width="{GROSOR_SILUETA}"/>',
         f'  <g id="lineas" stroke="{COLOR_LINEAS}" stroke-width="{GROSOR_LINEA}">']
    l += [f'    <path d="{d(q)}"/>' for q in lineas]
    l += ["  </g>", f'  <g id="detalles" stroke="{COLOR_DETALLE}" stroke-width="{GROSOR_LINEA}">']
    l += [f'    <path d="{d(q, True)}"/>' for q in zonas]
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
