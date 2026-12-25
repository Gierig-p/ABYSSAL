"""Gera todas as texturas do jogo. Uso: blender -b --python ArtSource/build_textures.py"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from texlib import *
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Art", "Textures")
S = 64

def skin(cols, seed, veins=None):
    t = Tex(S).fill(ramp(fbm(S,S,4,seed,4)*0.7+fbm(S,S,16,seed+5,1)*0.3, cols))
    if veins:
        v = np.abs(fbm(S,S,4,seed+9,3)-0.5); t.a = mix(t.a, np.ones_like(t.a)*hexc(veins), np.clip((0.035-v)/0.03,0,1)*0.75)
    return t.speck(seed)
def cloth(cols, seed, stripes=0):
    n = fbm(S,S,3,seed,4)*0.75+fbm(S,S,(4,16),seed+2,2)*0.25; t = Tex(S).fill(ramp(n,cols)); y, x = np.mgrid[0:S,0:S]; t.a *= (0.94+0.12*((x+y)%2))[...,None]
    return t
def metal(cols, seed, rust=0.0):
    t = Tex(S).fill(ramp(fbm(S,S,(2,12),seed,3)*0.6+fbm(S,S,6,seed+4,3)*0.4, cols)).scratches(seed,14)
    if rust: t.stain('#5a2c14',seed+7,4,1-rust*0.62,0.1,0.9).stain('#8a4a1c',seed+11,8,1-rust*0.5,0.08,0.7)
    return t.speck(seed)

SK_MUT = ['#1d2a2c','#33464a','#50696a','#73908a','#9db5a4']; SK_PALE = ['#2b2426','#4c3c3c','#755a55','#9c7d70','#c2a48e']; SK_DOG = ['#17171b','#2c2a30','#463e44','#6a5859','#927970']
FLESH = ['#2a0508','#560c10','#8a1a18','#b53a2c','#d46a50']; BONE = ['#6e6148','#988a66','#c2b48a','#e2d8b0']; METAL = ['#14181a','#262d30','#3f494b','#626d6c','#8f9a94']; DARK = ['#0c0e10','#171a1d','#25292c','#373c3e']

def head_tex(kind):
    """128x128, rosto centralizado em u=0.5."""
    T, E = Tex(128), Tex(128); W = 128
    base = {'mut':SK_MUT,'gun':SK_PALE,'bru':SK_PALE,'dog':SK_DOG}[kind]
    T.fill(ramp(fbm(W,W,5,len(kind)+ord(kind[0]),4)*0.75+fbm(W,W,20,8,1)*0.25, base))
    v = np.abs(fbm(W,W,6,91,3)-0.5); T.a = mix(T.a, np.ones_like(T.a)*hexc('#1c3c44' if kind!='dog' else '#3a1218'), np.clip((0.03-v)/0.03,0,1)*0.7)
    if kind == 'mut':
        for sx in (-1,1):
            T.disc(64+sx*13,52,8,'#0b1113',0.95,7); T.disc(64+sx*13,52,5,'#c9d65a'); T.disc(64+sx*13,52,2.4,'#f7ffc0'); E.disc(64+sx*13,52,5,'#8fae22'); E.disc(64+sx*13,52,2.4,'#f0ff90')
            for g in range(4): T.line(64+sx*34,60+g*7,64+sx*46,66+g*7,'#3a0a0e',0.95,2); T.line(64+sx*34,59+g*7,64+sx*46,65+g*7,'#a8bfae',0.4)
        T.disc(64,87,22,'#120406',1,15); T.disc(64,87,17,'#4a0a0e',1,10)
        for i in range(13): x = 44+i*3.3; h = 5+(i*7)%5; T.rect(x,76-(abs(i-6)*-0.5),x+2,76+h,BONEC); T.rect(x,99-h*0.8-abs(i-6)*0.4,x+2,99-abs(i-6)*0.4,BONEC)
        T.rect(61,62,63,68,'#0d1415'); T.rect(66,62,68,68,'#0d1415'); T.stain('#5c0d10',33,5,0.62,0.08,0.75)
    if kind == 'gun':
        T.disc(64,84,27,'#1a1c1b',1,22); T.disc(64,84,24,'#2e312d',1,19); T.disc(64,92,9,'#0d0e0e'); 
        for i in range(3): T.rect(58+i*5,87,60+i*5,97,'#565b52')
        for sx in (-1,1): T.disc(64+sx*10,56,12,'#1b1d1a')
        T.rect(0,60,46,66,'#2a231b'); T.rect(82,60,128,66,'#2a231b'); T.stain('#4a0b0d',12,5,0.66,0.08,0.7)
    if kind == 'bru':
        T.fill(ramp(fbm(W,W,(3,14),40,4),DARK)); T.scratches(8,30); 
        T.rect(26,44,102,66,'#070809'); T.rect(28,46,100,64,'#1c0a09')
        for sx in (-1,1): T.rect(64+sx*18-9,51,64+sx*18+9,59,'#d11a12'); T.rect(64+sx*18-5,53,64+sx*18+5,57,'#ff8a6a'); E.rect(64+sx*18-9,51,64+sx*18+9,59,'#c01008'); E.rect(64+sx*18-5,53,64+sx*18+5,57,'#ff7050')
        for y in (74,82,90,98): T.rect(48,y,80,y+3,'#050606'); T.rect(48,y+3,80,y+4,'#5a6162')
        T.rect(62,10,66,42,'#6f1f16'); [T.rivet(x,38) for x in range(8,124,14)]; [T.rivet(x,108) for x in range(8,124,14)]; T.stain('#6a3216',17,5,0.66,0.08,0.8)
    if kind == 'dog':
        for sx in (-1,1): T.disc(64+sx*24,46,8,'#08090b'); T.disc(64+sx*24,46,5,'#aef4ff'); E.disc(64+sx*24,46,5,'#50d8ff'); E.disc(64+sx*24,46,2.5,'#ffffff')
        T.stain('#6a1218',21,5,0.55,0.1,0.85)
    return T.speck(5), E
BONEC = '#d8cfa8'

def atlas(name, tiles, head):
    A, E = Tex(256), Tex(256)
    A.fill(ramp(fbm(256,256,8,3,3), DARK))
    for (c,r), t in tiles.items():
        em = None
        if isinstance(t, tuple): t, em = t
        A.paste(t.a, c*64, r*64)
        if em is not None: E.paste(em.a, c*64, r*64)
    if head: h, e = head_tex(head); A.paste(h.a,128,128); E.paste(e.a,128,128)
    png(f"{ROOT}/Characters/{name}.png", A.a); png(f"{ROOT}/Characters/{name}_e.png", E.a)

def ribs(sk, seed):
    t = skin(sk, seed, '#1c3c44')
    for y in range(8,54,8): t.shade(4,y,60,y+3,0.6); t.shade(4,y+3,60,y+5,1.22)
    t.shade(30,4,34,60,0.62); return t.stain('#5c0d10',seed+3,4,0.62,0.08,0.8)
def vest(seed):
    t = Tex(S).fill(ramp(fbm(S,S,4,seed,4),['#15191a','#222a2a','#333d3a','#48544c'])); 
    for (x0,y0,x1,y1) in ((3,3,31,30),(33,3,61,30),(3,34,20,60),(22,34,42,60),(44,34,61,60)): t.panel(x0,y0,x1,y1,1.5,0.45); t.rect(x0+2,(y0+y1)//2,x1-2,(y0+y1)//2+2,'#0d1010',0.7)
    return t.stain('#5c0d10',seed+3,4,0.68,0.08,0.7).scratches(seed,10)
def belt(seed):
    t = metal(['#1a130c','#2b2014','#40301d','#5a462b'],seed); t.rect(24,18,40,46,'#8f7a3a'); t.panel(24,18,40,46); t.rect(29,24,35,40,'#1a130c')
    for x in (4,14,46,56): t.rect(x,28,x+3,32,'#0b0805')
    return t
def emblem(cols, seed):
    t = cloth(cols, seed); t.disc(18,18,11,'#c8b070'); t.disc(18,18,9,'#1d3f46'); t.line(18,10,18,26,'#c8b070',1,2); t.line(12,22,24,22,'#c8b070',1,2); t.rect(36,12,58,24,'#c9c2a0'); t.rect(38,15,54,16,'#2a2a2a'); t.rect(38,19,50,20,'#2a2a2a')
    return t.stain('#5c0d10',seed+3,4,0.6,0.08,0.85).stain('#17130e',seed+8,3,0.6,0.15,0.6)
def glowskin(cols, seed, glow):
    t = skin(cols, seed); e = Tex(S); v = np.abs(fbm(S,S,3,seed+9,4)-0.5); m = np.clip((0.045-v)/0.04,0,1); t.a = mix(t.a, np.ones_like(t.a)*hexc(glow), m*0.8); e.a = np.ones_like(e.a)*m[...,None]
    return t, e
def shell(seed): 
    t = Tex(S).fill(ramp(fbm(S,S,(3,9),seed,4),['#2a1512','#4c211a','#7a3a28','#a8603e','#cf9566']))
    for y in range(6,64,11): t.shade(0,y,64,y+2,0.5); t.shade(0,y+2,64,y+3,1.35)
    return t

def lens():
    t, e = Tex(S), Tex(S); t.rect(0,0,64,64,'#b8620f'); t.disc(32,32,26,'#f09a2c'); t.disc(22,22,9,'#fff0c0'); e.rect(0,0,64,64,'#a04c08'); e.disc(32,32,26,'#d87014'); e.disc(22,22,9,'#ffd890'); return t, e
def characters():
    flesh = lambda s: skin(FLESH, s, '#f0b090'); bone = lambda s: skin(BONE, s)
    SUIT = ['#1b2320','#2d3a33','#445347','#5f6f5a','#7d8a6c']; MUST = ['#2a2110','#4a3917','#6f5522','#947434','#b59650']; NAVY = ['#0e1318','#192129','#27323b','#394650']
    atlas("mutant", {(0,0):skin(SK_MUT,1,'#1c3c44'),(1,0):ribs(SK_MUT,2),(2,0):emblem(SUIT,3),(3,0):cloth(SUIT,4).stain('#5c0d10',4,4,0.62,.08,.8),(0,1):flesh(5),(1,1):bone(6),(2,1):metal(METAL,7,0.75),(3,1):belt(8),(0,2):shell(9),(1,2):metal(['#3a120c','#6a1f14','#93301c','#b5502c'],10,0.4),(0,3):skin(['#2a3a30','#4c6450','#7d9672','#b8c79a'],11,'#20302a'),(1,3):cloth(DARK,12)}, 'mut')
    atlas("gunner", {(0,0):skin(SK_PALE,21,'#4a2a48'),(1,0):cloth(MUST,22).stain('#17130e',2,3,0.6,.15,.6),(2,0):emblem(MUST,23),(3,0):cloth(MUST,24).stain('#5c0d10',5,4,0.62,.08,.8),(0,1):flesh(25),(1,1):bone(26),(2,1):metal(METAL,27,0.4),(3,1):belt(28),(0,2):skin(['#30151c','#5a2832','#8a4450','#b96e6c'],29,'#e0a8a0'),(1,2):cloth(['#16110c','#2a2017','#443424','#5e4a34'],30),(0,3):lens(),(1,3):cloth(DARK,32)}, 'gun')
    atlas("brute", {(0,0):skin(SK_PALE,41,'#4a2a48'),(1,0):cloth(NAVY,42),(2,0):vest(43),(3,0):cloth(NAVY,44).stain('#5c0d10',5,4,0.66,.08,.8),(0,1):flesh(45),(1,1):bone(46),(2,1):metal(METAL,47,0.5),(3,1):belt(48),(0,2):shell(49),(1,2):metal(['#1f1512','#3b2318','#5c3520','#80502f'],50,0.5),(0,3):metal(DARK,51,0.3),(1,3):cloth(DARK,52)}, 'bru')
    atlas("dog", {(0,0):skin(SK_DOG,61,'#7a1c22'),(1,0):ribs(SK_DOG,62),(2,0):skin(SK_DOG,63),(3,0):flesh(64).stain('#d8cfa8',3,5,0.66,.08,.9),(0,1):flesh(65),(1,1):bone(66),(2,1):glowskin(SK_DOG,67,'#5ad8f0'),(3,1):belt(68),(0,2):shell(69),(1,2):skin(['#1c3036','#2f5058','#4c7c80','#82b4aa'],70),(0,3):skin(SK_DOG,71),(1,3):cloth(DARK,72)}, 'dog')
    SK_BLO = ['#3a3a1e','#6b6a36','#98934f','#c4bb72','#e3dba0']
    atlas("bloater", {(0,0):skin(SK_BLO,91,'#5c1a2c'),(1,0):ribs(SK_BLO,92),(2,0):glowskin(['#5a3a10','#94661c','#c79a30','#e8cc5c','#fff0a0'],93,'#d8ff50'),(3,0):cloth(SUIT,94).stain('#5c0d10',4,4,0.62,.08,.8),(0,1):flesh(95),(1,1):bone(96),(2,1):metal(METAL,97,0.75),(3,1):belt(98),(0,2):shell(99),(1,2):glowskin(['#4a1c10','#8a3418','#c0581c','#e88c2c','#ffc860'],100,'#ffb030'),(0,3):skin(SK_BLO,101,'#8a2030'),(1,3):cloth(DARK,102)}, 'mut')
    glove = lambda s: cloth(['#1c140d','#33251a','#4d3a28','#6b543a'],s).scratches(s,8,'#a08660',0.4)
    atlas("hands", {(0,0):skin(['#4a3028','#7a5243','#a87860','#cf9f82','#e6bfa0'],81),(1,0):glove(82),(2,0):cloth(['#262a24','#3c4238','#575e4e','#747a66'],83).stain('#5c0d10',4,4,0.64,.08,.8),(3,0):cloth(['#cfc8b0','#b5ad94','#938b74'],84).stain('#6a1010',4,4,0.55,.1,.8),(0,1):glowskin(['#18262c','#2b444a','#46676a','#6c918c','#9ab8a8'],85,'#c8ffff'),(1,1):skin(BONE,86),(2,1):shell(87),(3,1):skin(FLESH,88),(0,2):skin(['#18262c','#2b444a','#46676a','#6c918c','#9ab8a8'],89,'#16343c'),(1,2):metal(METAL,90,0.3)}, None)
    # armas
    gun = lambda s: metal(['#101315','#1e2326','#323a3d','#4d5759','#79837f'],s,0.28)
    wood = lambda s: Tex(S).fill(ramp(fbm(S,S,(2,14),s,4)*0.8+fbm(S,S,(1,28),s+3,1)*0.2,['#1d0f08','#371c0e','#573017','#7a4a24','#9c6a3a'])).scratches(s,9,'#c49a60',0.4)
    brass = lambda s: metal(['#3f2a0c','#6f4d16','#a07628','#cda544','#eed98a'],s)
    red = lambda s: metal(['#3a0a08','#66120e','#96201a','#bb3a2c'],s)
    fl = Tex(S); y, x = np.mgrid[0:S,0:S]; 
    atlas("weapons", {(0,0):gun(101),(1,0):metal(['#1a1d1f','#2e3437','#4a5356','#6f7a7a','#a5aea6'],102,0.15),(2,0):wood(103),(3,0):brass(104),(0,1):metal(['#1f140e','#3b2318','#5e3a22','#855a34'],105,0.7),(1,1):red(106),(2,1):Tex(S).fill(ramp(fbm(S,S,6,107,2)*0.4,['#040505','#0a0b0c','#121415'])),(3,1):cloth(['#16110c','#2a2017','#443424','#5e4a34'],108),(0,2):gun(109),(1,2):metal(['#5a4a2a','#8a7748','#b8a570','#ddd0a0'],110)}, None)

def T2(base, seed): t = Tex(128); t.fill(base); return t
def save(n, t): png(f"{ROOT}/Environment/{n}.png", t.a)
def environment():
    W = 128; F = lambda c, s, o=5: fbm(W,W,c,s,o)
    STEEL = ['#10171a','#1b2629','#2a393b','#3e4f4e','#566866']; TEAL = ['#0b1b1e','#12292c','#1c3b3d','#2a5150','#3d6a64']; CREAM = ['#2e2a20','#4d4736','#6f674e','#8f8667','#ada481']
    CONC = ['#16191a','#25292a','#383d3c','#4e534f','#686c65']; RUST = ['#1e0f09','#3a1a0d','#5c2c14','#83481f','#a96b34']
    # parede de painéis industriais com rebites
    t = T2(ramp(F((3,6),1)*0.7+F(24,2,1)*0.3,TEAL),1)
    for x0 in (0,64):
        t.panel(x0,0,x0+64,88,1.5,0.4); t.panel(x0,88,x0+64,128,1.5,0.4)
        for y in (5,80,93,120): t.rivet(x0+5,y); t.rivet(x0+56,y)
        for y in (30,55): t.rivet(x0+5,y); t.rivet(x0+56,y)
    t.stain('#33261c',5,4,0.64,0.16,0.55,True).stain('#6a3f20',9,8,0.76,0.08,0.45).grime(4); save("wall_panel", t.speck(3))
    # parede art déco: friso dourado e caneluras
    t = T2(ramp(F(4,11)*0.6+0.2,CREAM),1); 
    for x in range(0,128,8): t.shade(x,40,x+1,128,1.3); t.shade(x+5,40,x+8,128,0.62)
    t.rect(0,0,128,40,'#16302f'); t.a[:40] *= (0.7+0.6*F(6,12)[:40])[...,None]
    for cx in (32,96):
        for r,c in ((30,'#8a6a2a'),(27,'#16302f'),(22,'#b08a3c'),(19,'#16302f'),(13,'#8a6a2a'),(10,'#16302f')):
            y,x = np.mgrid[0:128,0:128]; m = (((x-cx)**2+(y-38)**2)<=r*r)&(y<38); t.a[m] = hexc(c)*(0.8+0.4*F(8,14)[m][:,None])
        for a in range(-2,3): t.line(cx,37,cx+a*13,6+abs(a)*4,'#b08a3c',0.9)
    t.rect(0,38,128,42,'#a88338'); t.shade(0,42,128,45,0.4); t.rect(0,1,128,4,'#a88338'); t.stain('#1c1a12',21,3,0.55,0.2,0.75,True).stain('#4a2410',22,5,0.68,0.08,0.6).grime(23); save("wall_deco", t.speck(4))
    # concreto manchado, azulejo hospitalar, ferrugem, chapa clara
    t = T2(ramp(F(4,31),CONC),1); t.shade(0,63,128,64,0.5); t.shade(63,0,64,128,0.5); [t.disc(x,y,2.4,'#0f1111') for x in (16,48,80,112) for y in (16,48,80,112)]; t.stain('#0f1714',32,3,0.6,0.12,0.8,True).stain('#b0b4a4',34,16,0.75,0.05,0.3); save("wall_concrete", t.speck(5,0.2))
    t = T2(ramp(F(8,41)*0.5+0.3,['#3a4a46','#5a6d66','#80948a','#a4b4a6','#bfcab8']),1)
    for y in range(0,128,16):
        for x in range(0,128,16): t.panel(x,y,x+16,y+16,1.16,0.5); k = 0.8+0.35*np.random.RandomState(x*7+y).rand(); t.shade(x,y,x+15,y+15,k)
    t.stain('#2a3420',44,3,0.56,0.14,0.8,True).stain('#4a0c0e',46,5,0.72,0.06,0.8); save("wall_tile", t.speck(6))
    t = T2(ramp(F((4,8),51)*0.75+F(20,52,2)*0.25,RUST),1); t.panel(0,0,128,64,1.3,0.5); t.panel(0,64,128,128,1.3,0.5); [t.rivet(x,y) for x in range(4,128,20) for y in (4,57,69,121)]; t.stain('#2f3533',55,5,0.66,0.18,0.45); save("wall_rust", t.speck(7,0.2))
    # pisos
    t = T2(ramp(F(5,61)*0.6+0.12,STEEL),1)
    for y in range(0,128,16):
        for x in range(0,128,16):
            o = 8 if (y//16)%2 else 0; cx, cy = (x+o)%128, y+8; s = 1 if ((x//16+y//16)%2) else -1; t.line(cx+4,cy+4*s,cx+11,cy-3*s,'#7d8c86',0.75,2); t.line(cx+4,cy+4*s+2,cx+11,cy-3*s+2,'#0c1213',0.7)
    t.shade(0,0,128,1,1.4); t.shade(0,127,128,128,0.4); t.shade(0,0,1,128,1.4); t.shade(127,0,128,128,0.4); t.stain('#4a2410',63,4,0.62,0.1,0.8).grime(64); save("floor_plate", t.speck(8))
    t = T2(ramp(F(6,71)*0.5+0.3,['#161c1c','#273030','#3a4643','#54605a']),1); L = ramp(F(6,72)*0.5+0.35,['#4e4a3a','#6d674f','#8f8769','#a9a081'])
    for y in range(4):
        for x in range(4):
            if (x+y)%2: t.a[y*32:y*32+32,x*32:x*32+32] = L[y*32:y*32+32,x*32:x*32+32]
            t.panel(x*32,y*32,x*32+32,y*32+32,1.12,0.5)
    t.stain('#0d1412',74,3,0.55,0.18,0.8).stain('#4a0c0e',75,4,0.74,0.06,0.6).grime(76); save("floor_check", t.speck(9))
    t = T2(ramp(F(4,81),['#121617','#1f2526','#303836','#454e49']),1); t.shade(0,0,128,1,0.45); t.shade(0,0,1,128,0.45); t.stain('#0a0f0e',83,3,0.55,0.15,0.8).stain('#6a6e60',84,16,0.74,0.05,0.35); save("floor_concrete", t.speck(10,0.25))
    al = np.ones((128,128,4)); g = ramp(F(6,91),STEEL); al[...,:3] = g
    y,x = np.mgrid[0:128,0:128]; hole = ((x%16)>=3)&((y%16)>=3); al[...,3] = np.where(hole,0,1); al[...,:3] *= np.where((x%16==0)|(y%16==0),1.5,1)[...,None]; png(f"{ROOT}/Environment/grate.png", al)
    # teto, vigas, faixa de perigo, madeira, tecido, vidro
    t = T2(ramp(F((8,3),101),STEEL)*0.7,1); [t.panel(0,y,128,y+32,1.3,0.4) for y in range(0,128,32)]; [t.rivet(x,y) for x in range(6,128,30) for y in range(6,128,32)]; t.stain('#4a2410',103,4,0.62,0.1,0.8); save("ceiling", t)
    t = T2(ramp(F((2,10),111),['#0f1416','#1d2628','#30403f','#4a5a56','#6d7d74']),1); t.scratches(112,40); t.stain('#5a2c14',113,6,0.6,0.1,0.85); save("metal_trim", t.speck(11))
    t = T2(ramp(F(5,121)*0.6+0.35,['#5c4410','#8d6a18','#bd9122','#dcb23a']),1); y,x = np.mgrid[0:128,0:128]; m = ((x+y)//16)%2==0; t.a[m] = ramp(F(5,122),['#0b0c0c','#161817','#242624'])[m]; t.stain('#3a1a0d',123,5,0.58,0.1,0.8).scratches(124,30); save("hazard", t.speck(12))
    t = T2(ramp(F((2,20),131)*0.8+F((1,60),132,1)*0.2,['#1b0f08','#35200f','#533519','#755026','#957040']),1); [t.shade(x,0,x+1,128,0.4) for x in range(0,128,32)]; t.scratches(133,30,'#c49a60',0.3).grime(134); save("wood", t)
    t = T2(ramp(F(5,141),['#26312f','#3c4b46','#5b6c62','#84917e','#a8b096']),1); y,x = np.mgrid[0:128,0:128]; t.a *= (0.92+0.16*((x//2+y//2)%2))[...,None]; t.stain('#4a0c0e',143,3,0.58,0.1,0.85).stain('#1f1c10',144,3,0.6,0.15,0.6); save("fabric", t)
    t = T2(ramp(F((3,9),151)*0.8,['#1a0a08','#3a1410','#602019','#8a3324']),1); [t.shade(x,0,x+3,128,0.55) for x in range(0,128,12)]; t.grime(152); save("leather", t)
    gl = np.zeros((128,128,4)); gl[...,:3] = ramp(F(4,161),['#0c2226','#16373b','#2a5254']); gl[...,3] = 0.16+0.3*np.clip((F(5,162)-0.55)*3,0,1); 
    for (x0,y0) in ((10,60),(40,20)): 
        for i in range(40): gl[(y0+i)%128,(x0+40-i)%128:(x0+44-i)%128+1,3] += 0.10
    png(f"{ROOT}/Environment/glass.png", gl)
    t = T2(ramp(F((2,12),171),['#201408','#42290f','#6d4818','#9b6f28','#c99c45']),1); t.scratches(172,24,'#f0d890',0.4); t.stain('#1d3a34',173,5,0.62,0.1,0.8); save("brass", t.speck(13))
    t = T2(ramp(F(4,181),['#050a0c','#0a1316','#121f22','#1c2d2f']),1); t.stain('#25382e',182,6,0.6,0.1,0.8); save("rock", t.speck(14,0.3))
    # telas e emissivos: texturas usadas também como mapa de emissão
    t = Tex(128); 
    for i in range(4):
        ox, oy = (i%2)*64, (i//2)*64; r = np.random.RandomState(200+i); t.rect(ox+2,oy+2,ox+62,oy+62,'#04110f'); col = ['#39d8a0','#e0a030','#d83828','#40b8d8'][i]
        for k in range(9): 
            y0 = oy+8+k*6; 
            for q in range(r.randint(1,5)): x0 = ox+6+r.randint(0,40); t.rect(x0,y0,min(ox+58,x0+r.randint(3,16)),y0+2,col,0.35+0.65*r.rand())
        if i in (1,2): t.disc(ox+32,oy+30,14,'#04110f'); t.line(ox+32,oy+18,ox+20,oy+40,col,1,2); t.line(ox+32,oy+18,ox+44,oy+40,col,1,2); t.line(ox+20,oy+40,ox+44,oy+40,col,1,2); t.rect(ox+31,oy+25,ox+34,oy+34,col); t.rect(ox+31,oy+36,ox+34,oy+38,col)
        if i == 3: [t.rect(ox+6+q,int(oy+30+10*np.sin(q*0.35)*np.exp(-((q-26)/14.0)**2)),ox+7+q,int(oy+32+10*np.sin(q*0.35)*np.exp(-((q-26)/14.0)**2)),col) for q in range(52)]
    for y in range(0,128,2): t.shade(0,y,128,y+1,0.72)
    save("screens", t)
    t = Tex(128); t.fill(np.ones((128,128,3))*0.92); t.speck(3,0.1); [t.shade(0,y,128,y+2,0.7) for y in range(0,128,16)]; save("bulb", t)
    w = F(8,191,3)*0.6+F(16,192,2)*0.4; png(f"{ROOT}/Environment/waves.png", np.repeat(w[...,None],3,2))

def decals():
    W = 128
    def quad4(fn): 
        a = np.zeros((W,W,4))
        for i in range(4): a[(1-i//2)*64:(1-i//2)*64+64,(i%2)*64:(i%2)*64+64] = fn(i)
        return a
    y, x = np.mgrid[0:64,0:64]; X, Y = (x-31.5)/32, (y-31.5)/32; R = np.sqrt(X*X+Y*Y); A = np.arctan2(Y,X)
    def splat(i):
        r = np.random.RandomState(300+i); lim = 0.36+0.12*np.sin(A*3+i)+sum(0.10*np.sin(A*k+r.rand()*6)*r.rand() for k in (5,8,13)); m = R < lim
        for _ in range(26): a, d, s = r.rand()*6.28, 0.35+r.rand()*0.55, 0.02+r.rand()*0.07; m |= (X-np.cos(a)*d)**2+(Y-np.sin(a)*d)**2 < s*s
        for _ in range(4): 
            a = -1.57+(r.rand()-0.5)*0.9; L = 0.5+r.rand()*0.45; proj = X*np.cos(a)+Y*np.sin(a); perp = np.abs(-X*np.sin(a)+Y*np.cos(a)+0.12*(r.rand()-0.5)); m |= (proj>0)&(proj<L)&(perp<0.05*(1-proj/L)+0.012)
        n = fbm(64,64,6,310+i,3); o = np.zeros((64,64,4)); o[...,:3] = ramp(n*0.9+(lim-R)*0.3,['#1c0304','#3a0608','#5e0a0b','#7e1010']); o[...,3] = m; return o
    png(f"{ROOT}/Decals/blood.png", quad4(splat))
    def pool(i): lim = 0.72+0.09*np.sin(A*2+i)+0.07*np.sin(A*5+i*2)+0.04*np.sin(A*9+i); n = fbm(64,64,3,330+i,3); o = np.zeros((64,64,4)); o[...,:3] = ramp(n*0.8+0.1,['#180203','#2c0405','#440708','#5a0b0b']); o[...,3] = R<lim; return o
    png(f"{ROOT}/Decals/pool.png", quad4(pool))
    def bullet(i): n = fbm(64,64,8,340+i,2); o = np.zeros((64,64,4)); r2 = R+0.28*(n-0.5); o[...,:3] = np.where((r2<0.26)[...,None],hexc('#020303'),np.where((r2<0.4)[...,None],hexc('#5c6460'),hexc('#1c2222'))); o[...,3] = (r2<0.62)&((r2<0.42)|(((x+y)%2)==0)); return o
    png(f"{ROOT}/Decals/bullet.png", quad4(bullet))
    def scorch(i): n = fbm(64,64,6,350+i,3); o = np.zeros((64,64,4)); o[...,:3] = hexc('#050607'); o[...,3] = ((1-R)*1.1+0.5*(n-0.5) > np.tile(BAYER,(16,16))*0.8+0.12)&(R<0.95); return o
    png(f"{ROOT}/Decals/scorch.png", quad4(scorch))
    def frost(i): n = fbm(64,64,7,360+i,3); st = np.abs(np.sin(A*3+i))**6*0.35; o = np.zeros((64,64,4)); o[...,:3] = ramp(n*0.8+0.2,['#5a8aa0','#8cbccc','#c4e8f0','#f2ffff']); o[...,3] = ((1-R)*1.0+st+0.45*(n-0.5) > np.tile(BAYER,(16,16))*0.7+0.18)&(R<0.96); return o
    png(f"{ROOT}/Decals/frost.png", quad4(frost))
    # atlas de partículas 4x4 de 32 px: linhas = disco, fumaça, estilhaço, gota
    P = np.zeros((128,128,4)); P[...,:3] = 1; yy, xx = np.mgrid[0:32,0:32]; U, V = (xx-15.5)/16, (yy-15.5)/16; r = np.sqrt(U*U+V*V)
    for i in range(4):
        P[0:32,i*32:i*32+32,3] = np.clip(1.15-r*1.25,0,1)
        n = fbm(32,32,4,400+i,3); P[32:64,i*32:i*32+32,3] = np.clip((1-r)*1.5*(0.35+n)-0.12,0,0.95); P[32:64,i*32:i*32+32,:3] = (0.72+0.4*n)[...,None]
        rs = np.random.RandomState(420+i); a = np.arctan2(V,U); lim = 0.5+0.35*np.sign(np.sin(a*rs.randint(2,4)+rs.rand()*6))*rs.rand(); sh = np.abs(U*np.cos(i)+V*np.sin(i))*1.7+np.abs(-U*np.sin(i)+V*np.cos(i))*0.9 < 0.85; P[64:96,i*32:i*32+32,3] = sh; P[64:96,i*32:i*32+32,:3] = (0.65+0.45*(U+V>0))[...,None]
        P[96:128,i*32:i*32+32,3] = r < 0.55+0.18*np.sin(a*3+i)
    png(f"{ROOT}/FX/particles.png", P)
    f = np.zeros((64,64,4)); star = np.clip(1.05-R*(1.5+1.5*np.abs(np.sin(A*2.5))**0.6),0,1); f[...,:3] = np.stack([np.ones_like(R),np.clip(0.45+star*0.9,0,1),np.clip(star*1.5-0.35,0,1)],-1); f[...,3] = np.floor(np.clip(star*1.9,0,1)*5)/5; png(f"{ROOT}/FX/muzzle.png", f)
    b = np.ones((16,16,4)); b[...,3] = np.clip(1-np.abs(np.arange(16)-7.5)/7.5,0,1)[:,None]**0.8; png(f"{ROOT}/FX/beam.png", b); png(f"{ROOT}/FX/white.png", np.ones((8,8,4)))

def ui():
    U = f"{ROOT}/UI"
    def frame(w, h, base, hi, lo, border, seed, rivets=True):
        t = Tex(w,h); t.fill(ramp(fbm(w,h,4,seed,3)*0.6+0.1, base)); t.panel(0,0,w,h,2.4,0.4); t.rect(border,border,w-border,h-border,lo,0.72); t.shade(border,border,w-border,border+1,0.35); t.shade(border,h-border-1,w-border,h-border,1.8)
        if rivets: [t.rivet(x,y) for x in (2,w-5) for y in (2,h-5)]
        a = np.ones((h,w,4)); a[...,:3] = t.a; 
        for cx, cy in ((0,0),(w-1,0),(0,h-1),(w-1,h-1)): a[cy,cx,3] = 0
        a[border:h-border,border:w-border,3] = 0.93; return a
    B = ['#2a2114','#4b3a1e','#75592c','#a07e40']; G = ['#1a2022','#2c3638','#455153']
    png(f"{U}/ui_panel.png", frame(48,48,B,1,'#070d0f',7,1)); png(f"{U}/ui_button.png", frame(48,32,B,1,'#14100a',5,2,False)); png(f"{U}/ui_bar.png", frame(48,24,G,1,'#030506',4,3,False))
    s = frame(32,32,B,1,'#05090a',4,4); png(f"{U}/ui_socket.png", s); png(f"{U}/ui_white.png", np.ones((8,8,4)))
    y, x = np.mgrid[0:90,0:160]; d = np.sqrt(((x-79.5)/80)**2+((y-44.5)/45)**2); v = np.ones((90,160,4)); v[...,3] = np.floor(np.clip((d-0.62)/0.7,0,1)*10+np.tile(BAYER,(23,40))[:90]*0.9)/10; png(f"{U}/vignette.png", v)
    def icon(name, w, h, draw): 
        t = Tex(w,h); m = Tex(w,h); draw(t,m); a = np.zeros((h,w,4)); a[...,:3] = t.a; a[...,3] = m.a[...,0] > 0.5; png(f"{U}/{name}.png", a)
    class D:
        def __init__(s,t,m): s.t, s.m = t, m
        def r(s,*a): s.t.rect(*a); s.m.rect(*a[:4],'#ffffff'); return s
        def d(s,cx,cy,r,c,ry=None): s.t.disc(cx,cy,r,c,1,ry); s.m.disc(cx,cy,r,'#ffffff',1,ry); return s
        def l(s,x0,y0,x1,y1,c,w=2): s.t.line(x0,y0,x1,y1,c,1,w); s.m.line(x0,y0,x1,y1,'#ffffff',1,w); return s
    icon("icon_medkit",24,24,lambda t,m: D(t,m).r(8,2,16,5,'#7a7f70').r(2,5,22,21,'#c8c2a4').r(2,18,22,21,'#8d876c').r(10,8,14,18,'#c4201a').r(7,11,17,15,'#c4201a'))
    icon("icon_potion",24,24,lambda t,m: D(t,m).r(10,1,14,4,'#8a5a2a').r(9,4,15,9,'#8fb8c0').d(12,15,7.5,'#1c58c0').d(12,16,5.5,'#3a90f0',4.5).r(8,11,10,14,'#d0f0ff'))
    icon("icon_shock",32,32,lambda t,m: D(t,m).l(19,2,9,17,'#58c8ff',4).l(9,16,21,15,'#a0e8ff',3).l(20,15,11,29,'#58c8ff',4).l(18,4,11,15,'#f0ffff',1).l(19,17,13,26,'#f0ffff',1))
    def lev(t,m):
        q = D(t,m); 
        for i in range(3): q.l(6+i*2,27-i*7,16,20-i*7,'#b060ff',3); q.l(16,20-i*7,25-i*2,27-i*7,'#f0c040',3)
    icon("icon_levitate",32,32,lev)
    def fr(t,m):
        q = D(t,m)
        for k in range(3): a = k*np.pi/3+np.pi/6; q.l(15.5-13*np.cos(a),15.5-13*np.sin(a),15.5+13*np.cos(a),15.5+13*np.sin(a),'#a8ecff',2)
        for k in range(6): a = k*np.pi/3+np.pi/6; bx, by = 15.5+8*np.cos(a), 15.5+8*np.sin(a); [q.l(bx,by,bx+4*np.cos(a+s),by+4*np.sin(a+s),'#e8ffff',1) for s in (-0.9,0.9)]
    icon("icon_freeze",32,32,fr)
    icon("icon_revolver",64,32,lambda t,m: D(t,m).r(18,8,58,13,'#c8c4b0').r(18,13,50,15,'#8a8878').r(54,5,57,8,'#c8c4b0').r(16,8,34,19,'#a8a494').r(20,10,31,18,'#605e54').r(12,6,18,16,'#c8c4b0').r(9,4,13,8,'#8a8878').l(14,16,7,28,'#8a6038',7).l(24,20,30,20,'#a8a494',2).l(30,20,30,16,'#a8a494',2))
    icon("icon_shotgun",64,32,lambda t,m: D(t,m).r(24,9,63,12,'#c8c4b0').r(26,13,60,15,'#8a8878').r(36,12,52,17,'#8a6038').r(16,8,30,17,'#a8a494').l(16,12,2,20,'#8a6038',6).l(18,18,24,25,'#c8c4b0',2).l(24,25,30,18,'#c8c4b0',2))
    icon("icon_rifle",64,32,lambda t,m: D(t,m).r(24,10,64,12,'#c8c4b0').r(14,12,50,16,'#8a6038').r(16,8,30,13,'#a8a494').l(16,15,2,22,'#8a6038',6).l(22,9,20,4,'#c8c4b0',2).d(20,4,2,'#e8e4d0').r(36,12,38,16,'#c8a040').r(48,11,50,15,'#c8a040').r(60,7,62,10,'#c8c4b0').l(18,17,22,20,'#c8c4b0',1))
    y,x = np.mgrid[0:64,0:64]; X,Y=(x-31.5)/32,(y-31.5)/32; R=np.sqrt(X*X+Y*Y); A=np.arctan2(Y,X); hb = np.ones((64,64,4)); hb[...,3] = (R>0.52)&(R<0.52+0.4*np.abs(np.sin(A*6))**5+0.05)&(np.abs(np.sin(A*2+1.57*0))>0.25); png(f"{U}/hit_burst.png", hb)
    y,x = np.mgrid[0:32,0:112]; da = np.ones((32,112,4)); R2 = np.sqrt((x-55.5)**2+(y-150.0)**2); k = np.clip(1-np.abs(x-55.5)/54,0,1); da[...,3] = np.floor(np.clip((R2>128)*(R2<128+18*k),0,1)*k*1.6*4)/4; da[...,3] = np.clip(da[...,3],0,1); png(f"{U}/damage_arc.png", da)

import sys
for f in (characters, environment, decals, ui):
    if '--' in sys.argv and f.__name__ not in sys.argv[sys.argv.index('--')+1:]: continue
    f(); print("ok", f.__name__)
