"""Calca las líneas del logo original (imagen del usuario) y las guarda como polilíneas en trazos.json.

Requiere: pip install opencv-python-headless scikit-image
Uso: python3 herramientas/logo/trazar.py ruta/imagen.jpg
Después: python3 herramientas/logo/lobo.py (genera SVG, PNG, ICO y la geometría de la app).
"""
import numpy as np, cv2, json, sys, os
from PIL import Image
from skimage.morphology import skeletonize, remove_small_objects
im=np.array(Image.open(sys.argv[1]).convert('RGB')).astype(float)
K=4
im=cv2.resize(im,None,fx=K,fy=K,interpolation=cv2.INTER_CUBIC)
r,g,b=im[...,0],im[...,1],im[...,2]
lum=.299*r+.587*g+.114*b; sat=im.max(2)-im.min(2)
negro=((lum<85)&(sat<45)).astype(np.uint8)
negro=cv2.morphologyEx(negro,cv2.MORPH_CLOSE,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(7,7)))
# rellena huecos pequeños (dan anillos falsos en el esqueleto); los botones de la camisa se añaden aparte
inv=(1-negro).astype(np.uint8)
n_,lab_,st_,_=cv2.connectedComponentsWithStats(inv,connectivity=4)
for k in range(1,n_):
    if st_[k,cv2.CC_STAT_AREA]<900: negro[lab_==k]=1
dist=cv2.distanceTransform(negro,cv2.DIST_L2,5)
# zonas gruesas (orejas, ojos, nariz, boca): se dibujan por su borde
grueso=(dist>11).astype(np.uint8)
grueso=cv2.dilate(grueso,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(25,25)))&negro
n_,lab_,st_,_=cv2.connectedComponentsWithStats(grueso)
for k in range(1,n_):
    if st_[k,cv2.CC_STAT_AREA]<4000: grueso[lab_==k]=0  # cruces de líneas y botones: no son zonas
fino=negro.copy(); fino[grueso>0]=0
sk=skeletonize(fino>0)
sk=remove_small_objects(sk,max_size=30,connectivity=2)
# borde de zonas gruesas como líneas
cont_g,_=cv2.findContours(grueso,cv2.RETR_EXTERNAL,cv2.CHAIN_APPROX_NONE)
# silueta exterior (todo lo que no es fondo blanco)
fondo=((lum>232)&(sat<25)).astype(np.uint8)
cuerpo=(1-fondo).astype(np.uint8)
cuerpo=cv2.morphologyEx(cuerpo,cv2.MORPH_OPEN,np.ones((5,5),np.uint8))
n,lab,st,_=cv2.connectedComponentsWithStats(cuerpo)
mayor=1+np.argmax(st[1:,cv2.CC_STAT_AREA]); cuerpo=(lab==mayor).astype(np.uint8)
cont_s,_=cv2.findContours(cuerpo,cv2.RETR_EXTERNAL,cv2.CHAIN_APPROX_NONE)

# ---- esqueleto a polilíneas ----
H,W=sk.shape
pts=set(zip(*np.nonzero(sk)))
V=[(-1,-1),(-1,0),(-1,1),(0,-1),(0,1),(1,-1),(1,0),(1,1)]
def vec(p): return [(p[0]+a,p[1]+c) for a,c in V if (p[0]+a,p[1]+c) in pts]
grado={p:len(vec(p)) for p in pts}
nodos={p for p in pts if grado[p]!=2}
usadas=set(); lineas=[]
def arista(a,b): return (a,b) if a<b else (b,a)
for n0 in nodos:
    for v in vec(n0):
        if arista(n0,v) in usadas: continue
        camino=[n0,v]; usadas.add(arista(n0,v)); prev,cur=n0,v
        while cur not in nodos:
            sig=[w for w in vec(cur) if w!=prev and arista(cur,w) not in usadas]
            if not sig: break
            # prefiere vecinos ortogonales
            sig.sort(key=lambda w: abs(w[0]-cur[0])+abs(w[1]-cur[1]))
            w=sig[0]; usadas.add(arista(cur,w)); camino.append(w); prev,cur=cur,w
        lineas.append(camino)
# ciclos sin nodos
resto=pts-{p for l in lineas for p in l}
while resto:
    p=resto.pop(); camino=[p]; prev=None; cur=p
    while True:
        sig=[w for w in vec(cur) if w!=prev and w in resto]
        if not sig: break
        w=sig[0]; resto.discard(w); camino.append(w); prev,cur=cur,w
    camino.append(p); lineas.append(camino)

def rdp(P,eps):
    P=np.array(P,float)
    if len(P)<3: return P
    a,b=P[0],P[-1]; d=b-a; L=np.hypot(*d)
    if L==0: dd=np.hypot(*(P-a).T)
    else: dd=np.abs(d[0]*(P[:,1]-a[1])-d[1]*(P[:,0]-a[0]))/L
    i=np.argmax(dd)
    if dd[i]>eps: return np.vstack([rdp(P[:i+1],eps)[:-1],rdp(P[i:],eps)])
    return np.array([a,b])
def largo(P): return float(np.sum(np.hypot(*np.diff(P,axis=0).T))) if len(P)>1 else 0
polis=[]
for l in lineas:
    P=np.array([(c,f) for f,c in l],float)  # x,y
    if largo(P)<22: continue  # espinas cortas del esqueleto
    polis.append(rdp(P,2.2))
# une polilíneas que terminan casi en el mismo punto y siguen la misma dirección
def unir(polis,tol=6):
    cambiado=True
    while cambiado:
        cambiado=False
        for i in range(len(polis)):
            for j in range(i+1,len(polis)):
                A,B=polis[i],polis[j]
                for a_fin in (False,True):
                    for b_ini in (True,False):
                        pa=A[-1] if a_fin else A[0]; pb=B[0] if b_ini else B[-1]
                        if np.hypot(*(pa-pb))<tol:
                            AA=A if a_fin else A[::-1]; BB=B if b_ini else B[::-1]
                            if len(AA)>1 and len(BB)>1:
                                d1=AA[-1]-AA[-2]; d2=BB[1]-BB[0]
                                c=np.dot(d1,d2)/(np.linalg.norm(d1)*np.linalg.norm(d2)+1e-9)
                                if c>0.97:
                                    polis[i]=rdp(np.vstack([AA,BB[1:]]),2.2); polis.pop(j); cambiado=True; break
                    if cambiado: break
                if cambiado: break
            if cambiado: break
    return polis
polis=unir(polis)
cerradas=[]
for c in cont_g:
    if cv2.contourArea(c)<150: continue
    P=c[:,0,:].astype(float); cerradas.append(rdp(np.vstack([P,P[:1]]),2.5))
sil=cont_s[0][:,0,:].astype(float); sil=rdp(np.vstack([sil,sil[:1]]),3.0)
out={'K':K,'W':W,'H':H,'lineas':[p.tolist() for p in polis],'zonas':[p.tolist() for p in cerradas],'silueta':sil.tolist()}
json.dump(out,open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'trazos.json'),'w'))
print(len(polis),'lineas',len(cerradas),'zonas',len(sil),'pts silueta', sum(len(p) for p in polis))
