from PIL import Image, ImageDraw
S=4; N=512*S
def P(pts): return [(x*S,y*S) for x,y in pts]
def grad(w,h,c1,c2):
    g=Image.new('RGB',(w,h)); d=ImageDraw.Draw(g)
    for i in range(w+h):
        t=i/(w+h); c=tuple(int(c1[k]+(c2[k]-c1[k])*t) for k in range(3))
        d.line([(i,0),(0,i)],fill=c,width=2)
    return g
img=Image.new('RGBA',(N,N),(0,0,0,0))
bg=grad(N,N,(11,19,32),(27,58,91)).convert('RGBA')
mask=Image.new('L',(N,N),0); ImageDraw.Draw(mask).rounded_rectangle([0,0,N-1,N-1],radius=110*S,fill=255)
img.paste(bg,(0,0),mask)
d=ImageDraw.Draw(img)
# cabeza low-poly
L=lambda pts,c: d.polygon(P(pts),fill=c)
# orejas
L([(118,62),(206,168),(108,214)],'#2B8FD0'); L([(394,62),(306,168),(404,214)],'#1F78B8')
L([(132,100),(186,166),(124,196)],'#0E2A44'); L([(380,100),(326,166),(388,196)],'#0E2A44')
# frente
L([(206,168),(256,150),(306,168),(256,250)],'#8FD8FF')
L([(108,214),(206,168),(256,250),(180,262)],'#4FC3F7')
L([(404,214),(306,168),(256,250),(332,262)],'#38A9E6')
# mejillas
L([(108,214),(180,262),(140,330),(70,272)],'#3BB0EC'); L([(404,214),(332,262),(372,330),(442,272)],'#2A93D4')
L([(180,262),(256,250),(212,400),(140,330)],'#6FD0FA'); L([(332,262),(256,250),(300,400),(372,330)],'#4DB8EE')
# hocico
L([(256,250),(300,400),(256,452),(212,400)],'#E3F6FF')
L([(256,250),(256,452),(212,400)],'#CDEEFF')
# ojos y nariz
L([(176,262),(232,276),(198,292)],'#0B1320'); L([(336,262),(280,276),(314,292)],'#0B1320')
L([(234,410),(278,410),(256,440)],'#0B1320')
out=img.resize((512,512),Image.LANCZOS)
out.save('logo.png')
out.resize((256,256),Image.LANCZOS).save('logo256.png')
out.save('icono.ico',sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
