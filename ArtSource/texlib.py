"""Pintura procedural de texturas pixeladas em paletas limitadas."""
import struct, zlib, os
import numpy as np

def png(path, a):
    """a: HxWx3 ou HxWx4 em 0..1, primeira linha = topo."""
    a = (np.clip(a,0,1)*255+0.5).astype(np.uint8); h, w, ch = a.shape
    raw = b"".join(b"\0"+a[y].tobytes() for y in range(h))
    def chunk(t, d): return struct.pack(">I",len(d))+t+d+struct.pack(">I",zlib.crc32(t+d)&0xffffffff)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path,"wb") as f: f.write(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",w,h,8,{3:2,4:6}[ch],0,0,0))+chunk(b"IDAT",zlib.compress(raw,9))+chunk(b"IEND",b""))

def noise(w, h, cells, seed):
    """Ruído de valor que se repete sem emendas."""
    cx, cy = (cells, cells) if not hasattr(cells,'__len__') else cells
    g = np.random.RandomState(seed).rand(cy, cx); x = np.arange(w)/w*cx; y = np.arange(h)/h*cy
    xi, yi = x.astype(int), y.astype(int); xf, yf = x-xi, y-yi; xf = xf*xf*(3-2*xf); yf = yf*yf*(3-2*yf)
    a = g[yi%cy][:,xi%cx]; b = g[yi%cy][:,(xi+1)%cx]; c = g[(yi+1)%cy][:,xi%cx]; d = g[(yi+1)%cy][:,(xi+1)%cx]
    return (a*(1-xf)+b*xf)*(1-yf)[:,None] + (c*(1-xf)+d*xf)*yf[:,None]
def fbm(w, h, cells, seed, oct=4, gain=0.5):
    o = np.zeros((h,w)); amp, tot = 1, 0; cx, cy = (cells,cells) if not hasattr(cells,'__len__') else cells
    for i in range(oct):
        if cx*2**i > w or cy*2**i > h: break
        o += noise(w,h,(cx*2**i,cy*2**i),seed+i*17)*amp; tot += amp; amp *= gain
    o /= tot; return np.clip((o-0.5)*1.7+0.5,0,1)

BAYER = np.array([[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]])/16.0
def hexc(s): s = s.lstrip('#'); return np.array([int(s[i:i+2],16)/255 for i in (0,2,4)])
def ramp(v, cols, dither=0.55):
    """Quantiza um mapa 0..1 em uma rampa de cores com dithering ordenado."""
    C = np.array([hexc(c) if isinstance(c,str) else c for c in cols]); n = len(C); h, w = v.shape
    b = np.tile(BAYER,(h//4+1,w//4+1))[:h,:w]-0.47
    return C[np.clip(np.floor(v*n+b*dither),0,n-1).astype(int)]
def mix(a, b, m): return a*(1-m[...,None])+b*m[...,None]

class Tex:
    def __init__(self, w=128, h=None, base=None): self.w, self.h = w, h or w; self.a = np.zeros((self.h,self.w,3)); 
    def fill(self, img): self.a = img.copy(); return self
    def rect(self, x0, y0, x1, y1, c, alpha=1.0):
        s = np.s_[max(0,int(y0)):max(0,int(y1)), max(0,int(x0)):max(0,int(x1))]; self.a[s] = self.a[s]*(1-alpha)+(hexc(c) if isinstance(c,str) else np.array(c))*alpha; return self
    def shade(self, x0, y0, x1, y1, k): s = np.s_[max(0,int(y0)):max(0,int(y1)), max(0,int(x0)):max(0,int(x1))]; self.a[s] *= k; return self
    def panel(self, x0, y0, x1, y1, hi=1.35, lo=0.55):
        """Chapa em relevo: luz em cima e à esquerda, sombra embaixo e à direita."""
        self.shade(x0,y0,x1,y0+1,hi); self.shade(x0,y0,x0+1,y1,hi*0.93); self.shade(x0,y1-1,x1,y1,lo); self.shade(x1-1,y0,x1,y1,lo); return self
    def disc(self, cx, cy, r, c, alpha=1.0, ry=None):
        y, x = np.mgrid[0:self.h,0:self.w]; m = ((x-cx)/r)**2+((y-cy)/(ry or r))**2 <= 1; self.a[m] = self.a[m]*(1-alpha)+(hexc(c) if isinstance(c,str) else np.array(c))*alpha; return self
    def rivet(self, x, y): self.shade(x,y,x+2,y+2,1.5); self.shade(x+1,y+1,x+2,y+2,0.6); self.shade(x,y+2,x+3,y+3,0.55); return self
    def line(self, x0, y0, x1, y1, c, alpha=1.0, width=1):
        n = int(max(abs(x1-x0),abs(y1-y0)))+1
        for i in range(n+1):
            x = x0+(x1-x0)*i/max(1,n); y = y0+(y1-y0)*i/max(1,n); self.rect(x,y,x+width,y+width,c,alpha)
        return self
    def stain(self, col, seed, cells=4, thr=0.62, soft=0.12, alpha=0.8, drip=False):
        n = fbm(self.w,self.h,(cells*3,cells) if drip else cells,seed,4)
        if drip: n = n*0.5 + fbm(self.w,self.h,(cells*4,1),seed+3,2)*0.5
        self.a = mix(self.a, np.ones_like(self.a)*(hexc(col) if isinstance(col,str) else np.array(col)), np.clip((n-thr)/soft,0,1)*alpha); return self
    def grime(self, seed, k=0.35): self.a *= (1-k+k*1.5*fbm(self.w,self.h,3,seed,5))[...,None]; return self
    def speck(self, seed, k=0.12): self.a *= (1+(np.random.RandomState(seed).rand(self.h,self.w)-0.5)*k)[...,None]; return self
    def scratches(self, seed, n=10, c='#c9cdc4', alpha=0.35):
        r = np.random.RandomState(seed)
        for _ in range(n):
            x, y, L, a = r.rand()*self.w, r.rand()*self.h, r.randint(3,14), r.rand()*6.28; self.line(x,y,x+np.cos(a)*L,y+np.sin(a)*L,c,alpha*r.rand())
        return self
    def paste(self, img, x, y): h, w = img.shape[:2]; self.a[y:y+h,x:x+w] = img; return self
