"""Placas, avisos e pichações em português (PIL + fontes OFL). python build_signs.py"""
import os, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
R = os.path.join(os.path.dirname(os.path.abspath(__file__)),"..","Assets"); OUT = R+"/Art/Textures/Signs"; os.makedirs(OUT,exist_ok=True)
V = lambda s: ImageFont.truetype(R+"/Art/Fonts/VT323-Regular.ttf",s); L = lambda s: ImageFont.truetype(R+"/Art/Fonts/Limelight-Regular.ttf",s); rnd = random.Random(5)
def grime(im, k=46):
    px = im.load(); w,h = im.size; n = Image.effect_noise((w//6+1,h//6+1),70).resize((w,h),Image.BICUBIC).load(); m = Image.effect_noise((w,h),30).load()
    for y in range(h):
        for x in range(w):
            r,g,b,a = px[x,y]; d = max(0,(n[x,y]-128))/127*k+(m[x,y]-128)*.12; e = 26 if n[x,y] > 196 else 0; px[x,y] = tuple(int(max(0,min(255,c-d*1.6+q))) for c,q in ((r,e),(g,e*.2),(b,-e)))+(a,)
    return im
def fit(d, txt, F, w, s):
    while max(d.textlength(t,font=F(s)) for t in txt.split("\n")) > w: s -= 1
    return F(s)
def plate(name, txt, bg="#1c3a3c", fg="#d9b562", size=(256,64), F=L, sub=None):
    w,h = size; im = Image.new("RGBA",size,bg); d = ImageDraw.Draw(im); d.rectangle((2,2,w-3,h-3),outline=fg,width=2); d.rectangle((6,6,w-7,h-7),outline=fg)
    f = fit(d,txt,F,w-34,int(h*(.5 if not sub else .42)/(txt.count("\n")*.8+1))); d.multiline_text((w/2,h/2-(h*.14 if sub else 1)),txt,font=f,fill=fg,anchor="mm",align="center",spacing=1)
    if sub: d.text((w/2,h*.77),sub,font=V(max(16,int(h*.24))),fill=fg,anchor="mm")
    for x in (10,w-11): d.ellipse((x-2,h//2-2,x+2,h//2+2),fill="#0c1212")
    grime(im).save(f"{OUT}/sign_{name}.png")
def warn(name, txt, col="#c9a227"):
    im = Image.new("RGBA",(256,96),col); d = ImageDraw.Draw(im)
    for x in range(-20,280,24): d.polygon([(x,0),(x+12,0),(x+4,12),(x-8,12)],fill="#15120c"); d.polygon([(x,84),(x+12,84),(x+4,96),(x-8,96)],fill="#15120c")
    f = fit(d,txt,V,236,40 if "\n" not in txt else 32); d.multiline_text((128,48),txt,font=f,fill="#14110a",anchor="mm",align="center",spacing=-2); grime(im).save(f"{OUT}/warn_{name}.png")
def blood(name, txt, size=(256,96), col=(122,10,8)):
    w,h = size; m = Image.new("L",size,0); d = ImageDraw.Draw(m); lines = txt.split("\n"); s = int(h/len(lines)*.92); f = fit(d,txt,V,w-24,s)
    for i,l in enumerate(lines):
        x = (w-d.textlength(l,font=f))/2; y = (i+.5)*h/len(lines)-4
        for ch in l: yy = y+rnd.uniform(-3,3); [d.text((x+a,yy+b),ch,font=f,fill=255,anchor="lm") for a in (0,1,2) for b in (0,1)]; x += d.textlength(ch,font=f)
    px = m.load()
    for _ in range(w//7):
        x = rnd.randrange(8,w-8); ys = [y for y in range(h) if px[x,y] > 128]
        if ys: d.line((x,ys[-1],x,min(h-1,ys[-1]+rnd.randrange(6,26))),fill=235,width=rnd.choice((1,2)))
    n = Image.effect_noise(size,60); a = ImageChops.multiply(m,n.point(lambda v:255 if v>86 else 90)); im = Image.new("RGBA",size,col+(0,)); im.putalpha(a.point(lambda v:0 if v<70 else 255 if v>150 else 190)); im.save(f"{OUT}/wall_{name}.png")
def poster(name, title, body, c1, c2, art):
    w,h = 128,192; im = Image.new("RGBA",(w,h),c1); d = ImageDraw.Draw(im); [d.polygon([(64,104),(64+260*__import__('math').cos(a*.349),104-260*__import__('math').sin(a*.349)),(64+260*__import__('math').cos(a*.349+.17),104-260*__import__('math').sin(a*.349+.17))],fill=c2) for a in range(9)]
    d.rectangle((0,112,w,h),fill="#10201f"); art(d); d.rectangle((3,3,w-4,h-4),outline="#d9b562",width=2); d.multiline_text((64,130),title,font=fit(d,title,L,112,20),fill="#d9b562",anchor="mm",align="center"); d.multiline_text((64,164),body,font=fit(d,body,V,112,17),fill="#cfc7a5",anchor="mm",align="center",spacing=0); grime(im,60).save(f"{OUT}/poster_{name}.png")
for n,t,s in (("enfermaria","ENFERMARIA",None),("residencial","ALA RESIDENCIAL","CABINES 01 – 12"),("laboratorio","LABORATÓRIO","PESQUISA PELÁGICA"),("refeitorio","REFEITÓRIO",None),("maquinas","SALA DE MÁQUINAS","ACESSO RESTRITO"),("elevador","ELEVADOR INDUSTRIAL","SETOR 02 – ESTAÇÃO HADAL"),("seguranca","POSTO DE SEGURANÇA",None),("cirurgia","CIRURGIA",None),("criogenia","CRIOGENIA","AMOSTRA Z-0"),("cozinha","COZINHA",None),("amostras","SALA DE AMOSTRAS","MARÉ GRAVITACIONAL"),("transferencia","ESTAÇÃO DE TRANSFERÊNCIA","SETOR 02"),("galeria","GALERIA PANORÂMICA","PROFUNDIDADE 4.000 M"),("eletrica","CENTRAL ELÉTRICA","ALTA TENSÃO"),("manutencao","ALA DE MANUTENÇÃO",None),("hangar","HANGAR SUBMARINO",None),("evacuacao","CÂMARA DE EVACUAÇÃO","CÁPSULA 03"),("vestiario","VESTIÁRIO",None),("oficina","OFICINA",None),("caldeiras","CALDEIRAS",None),("sanitarios","SANITÁRIOS",None),("deposito","DEPÓSITO",None),("trava1","TRAVA DE SEGURANÇA 1",None),("trava2","TRAVA DE SEGURANÇA 2",None),("setor01","COMPLEXO DE PESQUISA PELÁGICA","SETOR 01")): plate(n,t,sub=s,size=(256,72) if s else (256,56))
for n,t in (("contencao","FALHA DE CONTENÇÃO\nEVACUE O SETOR"),("agua","PERIGO: ÁGUA ENERGIZADA"),("pressao","TUBULAÇÃO SOB\nALTA PRESSÃO"),("biologico","RISCO BIOLÓGICO"),("tensao","ALTA TENSÃO"),("energia","SEM ENERGIA – ACIONE\nO GERADOR PRINCIPAL"),("travas","SAÍDA BLOQUEADA\nDUAS TRAVAS ATIVAS"),("capsula","ÚNICA CÁPSULA\nRESTANTE")): warn(n,t)
for n,t in (("respiram","ELES RESPIRAM\nÁGUA AGORA"),("nao","NÃO BEBA\nA ÁGUA"),("luz","APAGUE A LUZ\nELES VEEM"),("mar","O MAR ENTROU\nEM NÓS"),("cabeca","MIRE NA CABEÇA"),("perdao","PERDÃO, LÍVIA"),("fundo","NÃO EXISTE\nSUPERFÍCIE"),("canta","ELA CANTA\nLÁ FORA"),("corra","CORRA"),("raio","RAIO + ÁGUA"),("saida","A SAÍDA É\nPARA BAIXO"),("fome","AINDA TEM FOME"),("doze","ÉRAMOS DOZE"),("mao","MINHA MÃO\nNÃO É MINHA"),("suba","SUBA")): blood(n,t)
def fish(d): d.ellipse((34,48,94,88),fill="#0f2f33"); d.polygon([(90,68),(112,50),(112,86)],fill="#0f2f33"); d.ellipse((46,60,54,68),fill="#d9b562")
def diver(d): d.ellipse((42,34,86,78),fill="#8a6a2c"); d.ellipse((50,42,78,70),fill="#0f2f33"); d.rectangle((36,78,92,112),fill="#8a6a2c")
def hand(d): d.rectangle((54,62,78,108),fill="#0f3a3c"); [d.rectangle((50+i*8,34+abs(i-1)*5,56+i*8,66),fill="#0f3a3c") for i in range(4)]; d.line((40,30,60,52),fill="#7de0e6",width=2); d.line((88,30,72,52),fill="#7de0e6",width=2)
def flask(d): d.polygon([(56,36),(72,36),(72,60),(94,106),(34,106),(56,60)],fill="#0f3a3c"); d.polygon([(48,80),(80,80),(92,104),(36,104)],fill="#5cc7b0")
poster("oceano","O OCEANO\nNOS UNE","Trabalhe. Mergulhe.\nPertença.","#2d5a58","#3f7a70",fish); poster("mergulho","CORAGEM A\n4.000 METROS","Inscreva-se na\nequipe hadal","#5b4a22","#87692e",diver); poster("evolua","EVOLUA","Voluntários recebem\nração dobrada","#4c1f1c","#7a322a",hand); poster("ciencia","CIÊNCIA SEM\nMEDO","Relate sintomas\nao seu supervisor","#31463a","#476553",flask)
print(len(os.listdir(OUT)),"placas")
