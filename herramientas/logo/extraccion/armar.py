import json, math, numpy as np
from PIL import Image, ImageDraw
L = json.load(open('/tmp/wolfcore-logo/limpio.json'))
N = {int(k): tuple(v) for k, v in L['N'].items()}; E = [tuple(e) for e in L['E']]
CX = 200.4
esp = lambda p: (2*CX - p[0], p[1])
mitad = [(CX,110),(182,110),(168,114),(120,64),(113,80),(98,186),(96,200),(84,240),(94,240),(80,261),(88,262),
         (86,291),(97,284),(100,319),(108,314),(123,355),(130,359),(150,389),(153,380),(176,405),(184,389),(CX,418)]
SIL = mitad + [esp(p) for p in reversed(mitad[1:-1])]
OJO = [(141,197),(173,197),(178,213),(158,212),(148,205)]
NARIZ = [(180,270),(188,266),(CX,269),(212.8,266),(220.8,270),(217.8,282),(205.8,297),(CX,300),(195,297),(183,282)]
BOCA = [(181,305),(190,304),(CX,302),(210.8,304),(219.8,305),(213.8,310),(187,310)]
LABIO = [(185,311),(215.8,311),(209.8,321),(191,321)]
BOTONES = [(CX, 338 + i * 12.5, 2.6) for i in range(6)]
segs_sil = [(SIL[i], SIL[(i+1) % len(SIL)]) for i in range(len(SIL))]
def proy(p, a, b):
    a, b, p = map(np.array, (a, b, p)); d = b - a
    t = np.clip(np.dot(p - a, d) / max(np.dot(d, d), 1e-9), 0, 1); return tuple(a + t * d), t
def dseg(p, a, b): q, _ = proy(p, a, b); return math.dist(p, q)
def cerca_sil(p): return min(dseg(p, a, b) for a, b in segs_sil)
# 1) líneas que van pegadas a la silueta: fuera
lin = []
for u, v in E:
    a, b = N[u], N[v]
    m = ((a[0]+b[0])/2, (a[1]+b[1])/2)
    if cerca_sil(m) < 4.5 and cerca_sil(a) < 6 and cerca_sil(b) < 6: continue
    # zonas que se dibujan a mano (nariz, boca, botones)
    if 172 < m[0] < 229 and 258 < m[1] < 330: continue
    if abs(m[0] - CX) < 8 and m[1] > 330: continue
    lin.append([a, b])
# 2) mitad izquierda + espejo
izq = []
for a, b in lin:
    if a[0] <= CX + 1 and b[0] <= CX + 1:
        a = (min(a[0], CX), a[1]) if abs(a[0]-CX) > 2.5 else (CX, a[1])
        b = (min(b[0], CX), b[1]) if abs(b[0]-CX) > 2.5 else (CX, b[1])
        izq.append([a, b])
    elif (a[0] < CX) != (b[0] < CX):
        l = a if a[0] < CX else b; izq.append([l, esp(l)])
# 3) hocico, cuello y camisa (dibujados a mano sobre el original, como la nariz y la boca)
izq += [[(183,282),(170,300)], [(170,300),(181,305)], [(187,310),(176,322)], [(191,321),(CX,334)],
        [(176,322),(CX,410)], [(165,292),(170,300)]]
# 4) extremos sueltos: se alargan o recortan hasta tocar la línea más cercana en su dirección
def zonas_seg():
    r = []
    for z in (OJO, NARIZ, BOCA, LABIO):
        r += [(z[i], z[(i+1) % len(z)]) for i in range(len(z))]
    return r
def interseca(p, t, a, b):
    d = (b[0]-a[0], b[1]-a[1]); den = t[0]*d[1] - t[1]*d[0]
    if abs(den) < 1e-9: return None
    w = (a[0]-p[0], a[1]-p[1])
    s_ = (w[0]*d[1] - w[1]*d[0]) / den; u = (w[0]*t[1] - w[1]*t[0]) / den
    if -0.02 <= u <= 1.02: return s_
    return None
def grado(p, lineas):
    return sum(1 for l in lineas for q in l if math.dist(p, q) < 1.0)
espejo_c = lambda l: [esp(l[0]), esp(l[1])]
for _ in range(2):
    todas = izq + [espejo_c(l) for l in izq]
    for l in izq:
        for k_ in (0, 1):
            p, q = l[k_], l[1-k_]
            if grado(p, todas) > 1 or p[0] == CX: continue
            L_ = math.dist(p, q) or 1e-9; t = ((p[0]-q[0])/L_, (p[1]-q[1])/L_)
            mejor = None
            objetivos = segs_sil + zonas_seg() + [(m[0], m[1]) for m in todas if m is not l and not (math.dist(m[0], q) < 0.5 or math.dist(m[1], q) < 0.5)]
            for a, b in objetivos:
                s_ = interseca(p, t, a, b)
                if s_ is not None and -7 < s_ < 11 and (mejor is None or abs(s_) < abs(mejor)): mejor = s_
            if mejor is not None and L_ + mejor > 3:
                l[k_] = (p[0] + t[0]*mejor, p[1] + t[1]*mejor)
izq = [l for l in izq if math.dist(*l) > 3]
pass
#json.dump(dict(CX=CX, SIL=SIL, izq=izq, OJO=OJO, NARIZ=NARIZ, BOCA=BOCA, LABIO=LABIO, BOTONES=BOTONES), open('/tmp/wolfcore-logo/armado.json', 'w'))
lineas = izq + [[esp(a), esp(b)] for a, b in izq if not (a[0] == CX and b[0] == CX)]
k = 3
img = Image.new('RGB', (400*k, 480*k), (16,17,22)); d = ImageDraw.Draw(img)
T = lambda q: [(x*k, y*k) for x, y in q]
for l in lineas: d.line(T(l), fill=(92,184,255), width=int(2*k))
for z in (OJO, [esp(p) for p in OJO], NARIZ, BOCA, LABIO): d.line(T(z + [z[0]]), fill=(154,216,255), width=int(2*k), joint='curve')
for x, y, r in BOTONES: d.ellipse([(x-r)*k, (y-r)*k, (x+r)*k, (y+r)*k], outline=(154,216,255), width=int(2*k))
d.line(T(SIL + [SIL[0]]), fill=(47,123,255), width=int(4*k), joint='curve')
img.resize((800, 960), Image.LANCZOS).save('/tmp/wolfcore-logo/armado.png')
print(len(lineas))
# 5) los que siguen sueltos: al punto más cercano de otra línea (hasta 14 px); si no hay, fuera si son cortos
BOTONES = [(CX, 338 + i * 12, 2.5) for i in range(5)]
todas = izq + [espejo_c(l) for l in izq]
objs = segs_sil + zonas_seg()
quitar = []
for l in izq:
    for k_ in (0, 1):
        p = l[k_]
        if p[0] == CX or grado(p, todas) > 1: continue
        cands = objs + [(m[0], m[1]) for m in todas if m is not l]
        dmin, qmin = min(((dseg(p, a, b), proy(p, a, b)[0]) for a, b in cands), key=lambda x: x[0])
        if dmin < 0.8: continue
        if dmin < 14: l[k_] = tuple(qmin)
        elif math.dist(*l) < 20: quitar.append(l)
izq = [l for l in izq if l not in quitar]
todas = izq + [espejo_c(l) for l in izq]
objs = segs_sil + zonas_seg()
sueltos = []
for l in izq:
    for p in l:
        if p[0] == CX: continue
        if grado(p, todas) > 1: continue
        if min(dseg(p, a, b) for a, b in objs + [(m[0], m[1]) for m in todas if m is not l]) < 0.8: continue
        sueltos.append(tuple(round(v,1) for v in p))
print('sueltos', sueltos)

json.dump(dict(CX=CX, SIL=SIL, izq=izq, OJO=OJO, NARIZ=NARIZ, BOCA=BOCA, LABIO=LABIO, BOTONES=BOTONES), open('/tmp/wolfcore-logo/armado.json', 'w'))
lineas = izq + [[esp(a), esp(b)] for a, b in izq if not (a[0] == CX and b[0] == CX)]
img = Image.new('RGB', (400*k, 480*k), (16,17,22)); d = ImageDraw.Draw(img)
for l in lineas: d.line(T(l), fill=(92,184,255), width=int(2*k))
for z in (OJO, [esp(p) for p in OJO], NARIZ, BOCA, LABIO): d.line(T(z + [z[0]]), fill=(154,216,255), width=int(2*k), joint='curve')
for x, y, r in BOTONES: d.ellipse([(x-r)*k, (y-r)*k, (x+r)*k, (y+r)*k], outline=(154,216,255), width=int(2*k))
d.line(T(SIL + [SIL[0]]), fill=(47,123,255), width=int(4*k), joint='curve')
img.resize((800, 960), Image.LANCZOS).save('/tmp/wolfcore-logo/armado.png')
