import numpy as np, json, math
from scipy import ndimage
sk = np.load('/tmp/wolfcore-logo/sk.npy').astype(bool); S = 4
nb = ndimage.convolve(sk.astype(int), np.ones((3,3),int), mode='constant') - 1
nb[~sk] = 0
esp_nodo = sk & ((nb >= 3) | (nb == 1))
lab, n = ndimage.label(ndimage.binary_dilation(esp_nodo, iterations=3) & sk)
# cada grupo de píxeles de nudo -> un nudo
centros = ndimage.center_of_mass(sk, lab, range(1, n+1))
nodo_px = lab  # >0 si es píxel de nudo
H, W = sk.shape
vecinos = [(-1,-1),(-1,0),(-1,1),(0,-1),(0,1),(1,-1),(1,0),(1,1)]
visit = np.zeros_like(sk)
aristas = []
ys, xs = np.nonzero(sk & (lab == 0))
pend = set(zip(ys.tolist(), xs.tolist()))
def vec(y, x):
    for dy, dx in vecinos:
        yy, xx = y+dy, x+dx
        if 0 <= yy < H and 0 <= xx < W and sk[yy, xx]: yield yy, xx
# recorrer cada tramo de píxeles que no son nudo
while pend:
    y, x = pend.pop()
    camino = [(y, x)]; extremos = []
    for sentido in (0, 1):
        cy, cx_ = y, x; prev = None
        seg = []
        while True:
            sig = None
            for yy, xx in vec(cy, cx_):
                if (yy, xx) == prev: continue
                if lab[yy, xx] > 0:
                    if sig is None: extremos.append(int(lab[yy, xx])); 
                    sig = 'nudo'; break
                if (yy, xx) in pend:
                    sig = (yy, xx); break
            if sig is None or sig == 'nudo': break
            pend.discard(sig); seg.append(sig); prev = (cy, cx_); cy, cx_ = sig
        camino = (seg[::-1] + camino) if sentido == 0 else (camino + seg)
        if sentido == 0: extremos = extremos[::-1]
    aristas.append(dict(nudos=extremos, px=[(x_/S, y_/S) for y_, x_ in camino]))
nodos = [(c[1]/S, c[0]/S) for c in centros]
json.dump(dict(nodos=nodos, aristas=aristas), open('/tmp/wolfcore-logo/red.json', 'w'))
print(len(nodos), 'nudos', len(aristas), 'tramos', sum(len(a['nudos']) == 2 for a in aristas), 'con 2 nudos')
