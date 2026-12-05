# Paso 1 de 4: líneas negras del original → esqueleto. Orden: esqueleto.py, red.py, limpio.py, armar.py (mkdir /tmp/wolfcore-logo antes); al final copiar /tmp/wolfcore-logo/armado.json a ../geometria.json
import cv2, numpy as np, json, math, sys
from skimage.morphology import skeletonize
im = cv2.imread(__import__('os').path.join(__import__('os').path.dirname(__import__('os').path.abspath(__file__)), '..', 'original.jpg'))
H, W = im.shape[:2]; S = 4
big = cv2.resize(im, (W*S, H*S), interpolation=cv2.INTER_CUBIC)
gris = cv2.cvtColor(big, cv2.COLOR_BGR2GRAY)
T = int(sys.argv[1]) if len(sys.argv) > 1 else 50
linea = (gris < T).astype(np.uint8)
linea = cv2.morphologyEx(linea, cv2.MORPH_OPEN, np.ones((3,3),np.uint8))
dist = cv2.distanceTransform(linea, cv2.DIST_L2, 5)
relleno = (dist > 3.2*S).astype(np.uint8)
relleno = cv2.dilate(relleno, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (int(7*S), int(7*S))))
cv2.imwrite('/tmp/wolfcore-logo/relleno.png', relleno*255)
lin = linea & (1 - relleno)
sk = skeletonize(lin > 0).astype(np.uint8)
cv2.imwrite('/tmp/wolfcore-logo/sk.png', cv2.resize(sk*255, (W*2, H*2), interpolation=cv2.INTER_AREA))
np.save('/tmp/wolfcore-logo/sk.npy', sk)
print(sk.sum())
