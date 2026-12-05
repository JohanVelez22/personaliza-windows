"""Genera las vistas previas de los paquetes de cursores (Assets/VistasPrevias/cursores/<id>.png).

Uso: python3 herramientas/cursores/vistas.py <carpeta con los .zip oficiales>
Lee de cada zip la carpeta Regular, el install.inf y dibuja flecha, mano, texto, espera y mover sobre un fondo neutro.
"""
import io, os, re, struct, sys, zipfile
from PIL import Image, ImageDraw

AQUI = os.path.dirname(os.path.abspath(__file__))
DESTINO = os.path.join(AQUI, "..", "..", "src", "PersonalizaWindows", "Assets", "VistasPrevias", "cursores")
PAQUETES = {  # id: (zip, prefijo, oscuro sobre claro)
    "bibata-classic": ("Bibata-Modern-Classic-Windows.zip", "Bibata-Modern-Classic", True),
    "bibata-ice": ("Bibata-Modern-Ice-Windows.zip", "Bibata-Modern-Ice", False),
    "macos": ("macOS-Windows.zip", "macOS", True),
    "bibata-amber": ("Bibata-Modern-Amber-Windows.zip", "Bibata-Modern-Amber", True),
    "macos-blanco": ("macOS-White-Windows.zip", "macOS-White", False),
    "bibata-original": ("Bibata-Original-Classic-Windows.zip", "Bibata-Original-Classic", True),
    "breezex-negro": ("BreezeX-Black-Windows.zip", "BreezeX-Black", True),
    "breezex-claro": ("BreezeX-Light-Windows.zip", "BreezeX-Light", False),
    "googledot-negro": ("GoogleDot-Black-Windows.zip", "GoogleDot-Black", True),
    "googledot-azul": ("GoogleDot-Blue-Windows.zip", "GoogleDot-Blue", True),
    "fuchsia-pop": ("Fuchsia-Pop-Windows.zip", "Fuchsia-Pop", True),
    "banana": ("Banana-Windows.zip", "Banana", True),
    "bibata-classic-zurdo": ("Bibata-Modern-Classic-Right-Windows.zip", "Bibata-Modern-Classic-Right", True),
    "bibata-ice-zurdo": ("Bibata-Modern-Ice-Right-Windows.zip", "Bibata-Modern-Ice-Right", False),
    "bibata-amber-zurdo": ("Bibata-Modern-Amber-Right-Windows.zip", "Bibata-Modern-Amber-Right", True),
    "bibata-original-ice": ("Bibata-Original-Ice-Windows.zip", "Bibata-Original-Ice", False),
    "bibata-original-amber": ("Bibata-Original-Amber-Windows.zip", "Bibata-Original-Amber", True),
    "breezex-oscuro": ("BreezeX-Dark-Windows.zip", "BreezeX-Dark", True),
    "googledot-blanco": ("GoogleDot-White-Windows.zip", "GoogleDot-White", False),
    "googledot-rojo": ("GoogleDot-Red-Windows.zip", "GoogleDot-Red", True),
    "xcursor-pro-oscuro": ("XCursor-Pro-Dark-Windows.zip", "XCursor-Pro-Dark", True),
    "xcursor-pro-claro": ("XCursor-Pro-Light-Windows.zip", "XCursor-Pro-Light", False),
    "xcursor-pro-rojo": ("XCursor-Pro-Red-Windows.zip", "XCursor-Pro-Red", True),
    "fuchsia": ("Fuchsia-Windows.zip", "Fuchsia", False),
    "fuchsia-amber": ("Fuchsia-Amber-Windows.zip", "Fuchsia-Amber", True),
    "fuchsia-rojo": ("Fuchsia-Red-Windows.zip", "Fuchsia-Red", True),
    "banana-azul": ("Banana-Blue-Windows.zip", "Banana-Blue", True),
    "banana-verde": ("Banana-Green-Windows.zip", "Banana-Green", True),
    "banana-rojo": ("Banana-Red-Windows.zip", "Banana-Red", True),
    "bibata-dodgerblue": ("Bibata-Modern-DodgerBlue-Windows.zip", "Bibata-Modern-DodgerBlue-Windows/", True),
    "bibata-rosa": ("Bibata-Modern-Pink-Windows.zip", "Bibata-Modern-Pink-Windows/", True),
    "bibata-turquesa": ("Bibata-Modern-Turquoise-Windows.zip", "Bibata-Modern-Turquoise-Windows/", True),
    "bibata-rojo": ("Bibata-Modern-DarkRed-Windows.zip", "Bibata-Modern-DarkRed-Windows/", True),
    "nordzy": ("Nordzy-cursors_windows.zip", "Nordzy-cursors/", True),
    "nordzy-blanco": ("Nordzy-cursors-white_windows.zip", "Nordzy-cursors-white/", False),
}
ORDEN = ["Arrow", "Help", "AppStarting", "Wait", "Crosshair", "IBeam", "NWPen", "No", "SizeNS", "SizeWE",
         "SizeNWSE", "SizeNESW", "SizeAll", "UpArrow", "Hand", "Pin", "Person"]
MOSTRAR = ["Arrow", "Hand", "IBeam", "Wait", "SizeAll", "No"]


def leer_inf(texto):
    cadenas, esquema, en, directos = {}, None, False, {}
    for l in texto.splitlines():
        m = re.match(r'^HKCU,"Control Panel\\Cursors",([A-Za-z-]+),0x[0-9A-Fa-f]+,"(.*)"$', l.strip(), re.I)
        if m:
            directos[m.group(1).lower()] = m.group(2)
        l = l.strip()
        if l.startswith("["):
            en = l.lower() == "[strings]"; continue
        if en and "=" in l:
            k, v = l.split("=", 1); cadenas[k.strip().lower()] = v.strip().strip('"')
        if l.lower().startswith('hkcu,"control panel\\cursors\\schemes"'):
            esquema = l.split(",,", 1)[1].strip().strip('"')
    papeles = {}
    if directos:
        for papel in ORDEN:
            v = directos.get(papel.lower())
            claves = re.findall(r"%([^%]+)%", v or "")
            if claves and claves[-1].lower() in cadenas:
                papeles[papel] = cadenas[claves[-1].lower()]
        return papeles
    for i, parte in enumerate(esquema.split(",")[:len(ORDEN)]):
        claves = re.findall(r"%([^%]+)%", parte)
        if claves and claves[-1].lower() in cadenas:
            papeles[ORDEN[i]] = cadenas[claves[-1].lower()]
    return papeles


def primer_icono_ani(datos):
    i = datos.find(b"icon")
    while i >= 0:
        n = struct.unpack("<I", datos[i + 4:i + 8])[0]
        return datos[i + 8:i + 8 + n]
    return None


def abrir(datos, nombre):
    if nombre.lower().endswith(".ani"):
        datos = primer_icono_ani(datos)
    # Un .cur es un .ico con puntos calientes: se lee la entrada más grande (PNG o mapa de bits).
    n = struct.unpack("<H", datos[4:6])[0]
    entradas = []
    for k in range(n):
        e = datos[6 + 16 * k: 22 + 16 * k]
        w = e[0] or 256
        tam, off = struct.unpack("<II", e[8:16])
        entradas.append((w, datos[off:off + tam]))
    w, bloque = max(entradas, key=lambda t: t[0])
    if bloque[:4] == b"\x89PNG":
        return Image.open(io.BytesIO(bloque)).convert("RGBA")
    # Mapa de bits: se envuelve como .ico de una sola entrada para que PIL lo lea.
    ico = struct.pack("<HHH", 0, 1, 1) + struct.pack("<BBBBHHII", w % 256, w % 256, 0, 0, 1, 32, len(bloque), 22) + bloque
    return Image.open(io.BytesIO(ico)).convert("RGBA")


def vista(zip_ruta, prefijo, oscuro):
    z = zipfile.ZipFile(zip_ruta)
    carpeta = prefijo if prefijo.endswith("/") else prefijo + "-Regular-Windows/"
    papeles = leer_inf(z.read(carpeta + "install.inf").decode("utf-8", "replace"))
    W, H = 1280, 340
    fondo = (232, 236, 244) if oscuro else (30, 34, 46)
    img = Image.new("RGBA", (W, H), fondo + (255,))
    d = ImageDraw.Draw(img)
    for x in range(0, W, 40):
        d.line([(x, 0), (x, H)], fill=tuple(c + (-8 if oscuro else 8) for c in fondo) + (255,))
    paso = W // len(MOSTRAR)
    for i, papel in enumerate(MOSTRAR):
        archivo = papeles.get(papel)
        if not archivo:
            continue
        c = abrir(z.read(carpeta + archivo), archivo)
        lado = 150
        c = c.resize((lado, lado * c.height // c.width), Image.LANCZOS)
        img.alpha_composite(c, (i * paso + (paso - c.width) // 2, (H - c.height) // 2))
    return img.convert("RGB")


def main():
    origen = sys.argv[1]
    os.makedirs(DESTINO, exist_ok=True)
    for id_, (zipn, prefijo, oscuro) in PAQUETES.items():
        vista(os.path.join(origen, zipn), prefijo, oscuro).save(os.path.join(DESTINO, id_ + ".png"), optimize=True)
        print("ok", id_)


if __name__ == "__main__":
    main()
