"""crop.py saida.png colunas largura x0 y0 x1 y1 arquivos… — folha de recortes (coordenadas de 0 a 1)"""
import sys
from PIL import Image, ImageDraw
o,c,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); b=[float(x) for x in sys.argv[4:8]]; f=sys.argv[8:]; ims=[]
for p in f:
    i=Image.open(p).convert('RGB'); W,H=i.size; i=i.crop((int(b[0]*W),int(b[1]*H),int(b[2]*W),int(b[3]*H))); i=i.resize((w,int(i.height*w/i.width))); ImageDraw.Draw(i).text((3,3),p.replace('\\','/').split('/')[-1][:-4],(255,255,0)); ims.append(i)
h=ims[0].height; s=Image.new('RGB',(c*w,-(-len(ims)//c)*h))
for k,i in enumerate(ims): s.paste(i,((k%c)*w,(k//c)*h))
s.save(o)
