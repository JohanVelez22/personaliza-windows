import json, math, numpy as np
from PIL import Image, ImageDraw
r = json.load(open('/tmp/wolfcore-logo/red.json'))
N = {i+1: tuple(p) for i, p in enumerate(r['nodos'])}
nid = max(N) + 1
def rdp(q, eps):
    if len(q) < 3: return q
    a, b = np.array(q[0]), np.array(q[-1]); d = b - a; L = np.linalg.norm(d) or 1e-9
    dist = [abs(d[0]*(p[1]-a[1]) - d[1]*(p[0]-a[0])) / L for p in q[1:-1]]
    i = int(np.argmax(dist)) + 1
    if dist[i-1] > eps: return rdp(q[:i+1], eps)[:-1] + rdp(q[i:], eps)
    return [q[0], q[-1]]
E = set()
for a in r['aristas']:
    if len(a['nudos']) != 2: continue
    u, v = a['nudos']
    if u == v: continue
    pts = [N[u]] + [tuple(p) for p in a['px']] + [N[v]]
    simple = rdp(pts, 1.6)
    ids = [u]
    for p in simple[1:-1]:
        N[nid] = p; ids.append(nid); nid += 1
    ids.append(v)
    for x, y in zip(ids, ids[1:]): E.add((min(x, y), max(x, y)))
def grado():
    g = {}
    for u, v in E: g[u] = g.get(u, 0) + 1; g[v] = g.get(v, 0) + 1
    return g
# unir nudos cercanos
def unir(R):
    global E
    usados = sorted({u for e in E for u in e})
    padre = {u: u for u in usados}
    def raiz(i):
        while padre[i] != i: i = padre[i]
        return i
    for i in usados:
        for j in usados:
            if i < j and math.dist(N[i], N[j]) < R: padre[raiz(i)] = raiz(j)
    grupos = {}
    for u in usados: grupos.setdefault(raiz(u), []).append(u)
    for k, g in grupos.items():
        N[k] = tuple(np.mean([N[u] for u in g], 0))
    E = {(min(raiz(u), raiz(v)), max(raiz(u), raiz(v))) for u, v in E if raiz(u) != raiz(v)}
unir(3.5)
# podar espigas cortas
for _ in range(4):
    g = grado()
    E = {(u, v) for u, v in E if not ((g[u] == 1 or g[v] == 1) and math.dist(N[u], N[v]) < 7)}
unir(4.5)
# enderezar: quitar nudos de grado 2 casi alineados
cambio = True
while cambio:
    cambio = False; g = grado()
    for n_, k in g.items():
        if k != 2: continue
        es = [e for e in E if n_ in e]
        a = es[0][0] if es[0][1] == n_ else es[0][1]; b = es[1][0] if es[1][1] == n_ else es[1][1]
        v1 = np.subtract(N[n_], N[a]); v2 = np.subtract(N[b], N[n_])
        cos = np.dot(v1, v2) / (np.linalg.norm(v1) * np.linalg.norm(v2) + 1e-9)
        if cos > math.cos(math.radians(14)):
            E -= set(es); E.add((min(a, b), max(a, b))); cambio = True; break
json.dump(dict(N={str(k): v for k, v in N.items()}, E=sorted(E)), open('/tmp/wolfcore-logo/limpio.json', 'w'))
print(len(E), 'aristas')
k = 3
img = Image.new('RGB', (400*k, 480*k), (16,17,22)); d = ImageDraw.Draw(img)
for u, v in E: d.line([(N[u][0]*k, N[u][1]*k), (N[v][0]*k, N[v][1]*k)], fill=(92,184,255), width=2*k)
img.resize((800, 960), Image.LANCZOS).save('/tmp/wolfcore-logo/limpio.png')
