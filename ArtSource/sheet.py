"""sheet.py saida.png colunas largura arquivo... — folha de contato"""
import sys; from PIL import Image, ImageDraw
out,c,w,fs=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),sys.argv[4:]; h=w*9//16; o=Image.new('RGB',(c*w,-(-len(fs)//c)*h))
for i,f in enumerate(fs):
    try: m=Image.open(f).convert('RGB').resize((w,h),Image.NEAREST if w>=1280 else Image.BOX)
    except Exception as e: print(f,e); continue
    o.paste(m,(i%c*w,i//c*h)); ImageDraw.Draw(o).text((i%c*w+4,i//c*h+h-12),f.split('/')[-1][:-4],fill=(255,255,0))
o.save(out)
