"""Modelagem procedural low-poly em coordenadas da Unity (x direita, y cima, z frente)."""
import json, math, os
import numpy as np

def rot(euler):
    x, y, z = [math.radians(a) for a in euler]
    cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z)
    Rx = np.array([[1,0,0],[0,cx,-sx],[0,sx,cx]]); Ry = np.array([[cy,0,sy],[0,1,0],[-sy,0,cy]]); Rz = np.array([[cz,-sz,0],[sz,cz,0],[0,0,1]])
    return Ry @ Rx @ Rz   # mesma ordem da Unity (Z, X, Y)

def earclip(poly):
    pts = [tuple(p) for p in poly]; idx = list(range(len(pts))); out = []
    area = sum(pts[i][0]*pts[(i+1)%len(pts)][1]-pts[(i+1)%len(pts)][0]*pts[i][1] for i in range(len(pts)))
    if area < 0: idx.reverse()
    def cross(a,b,c): return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
    guard = 0
    while len(idx) > 3 and guard < 2000:
        guard += 1
        for k in range(len(idx)):
            i, j, l = idx[k-1], idx[k], idx[(k+1) % len(idx)]
            a, b, c = pts[i], pts[j], pts[l]
            if cross(a,b,c) <= 1e-12: continue
            if any(cross(a,b,pts[m])>=0 and cross(b,c,pts[m])>=0 and cross(c,a,pts[m])>=0 for m in idx if m not in (i,j,l)): continue
            out.append((i,j,l)); idx.pop(k); break
        else: break
    if len(idx) == 3: out.append(tuple(idx))
    return out

class Part:
    """Peça rígida. O pivô é a origem local; pos é relativo ao pai."""
    def __init__(self, name, parent=None, pos=(0,0,0), rotation=(0,0,0), mat=0):
        self.name, self.parent, self.pos, self.rotation, self.mat = name, parent, tuple(pos), tuple(rotation), mat
        self.v, self.n, self.uv, self.c, self.t = [], [], [], [], []
        self.xf = [(np.eye(3), np.zeros(3))]; self.grid = 4; self.mirror = 1.0; self.tint = 1.0; self.tex = ""; self.wuv = 0.0

    # --- pilha de transformações locais ---
    def push(self, pos=(0,0,0), r=(0,0,0), s=1.0):
        R, T = self.xf[-1]; S = np.diag(s if hasattr(s, '__len__') else (s,)*3)
        self.xf.append((R @ rot(r) @ S, R @ np.array(pos, float) + T)); return self
    def pop(self): self.xf.pop(); return self
    def _p(self, p):
        R, T = self.xf[-1]; q = R @ np.array(p, float) + T; q[0] *= self.mirror; return q

    def _uv(self, tile, u, v, rep=1.0):
        g = self.grid; e = 0.5/64
        u = e + (u % 1.0001) * (1-2*e); v = e + min(max(v,0),1) * (1-2*e)
        return ((tile[0]+u)/g, 1 - (tile[1]+1-v)/g)

    def tri(self, a, b, c, uvs, center=None, normals=None, col=1.0):
        a, b, c = np.array(a), np.array(b), np.array(c)
        n = np.cross(b-a, c-a); L = np.linalg.norm(n)
        if L < 1e-10: return
        n /= L; flip = False
        if center is not None: flip = np.dot(n, (a+b+c)/3 - center) < 0
        elif self.mirror < 0: flip = True
        if flip: b, c = c, b; uvs = (uvs[0], uvs[2], uvs[1]); n = -n; normals = (normals[0], normals[2], normals[1]) if normals else None
        k = len(self.v)
        for i, p in enumerate((a, b, c)):
            self.v.append(p); m = normals[i] if normals else n
            if np.dot(m, n) < 0: m = -np.array(m)
            self.n.append(m); self.uv.append(uvs[i]); self.c.append(col*self.tint)
        self.t += [k, k+1, k+2]
    def quad(self, a, b, c, d, uv, center=None, normals=None, col=1.0):
        N = normals or (None,)*4
        self.tri(a, b, c, (uv[0],uv[1],uv[2]), center, None if normals is None else (N[0],N[1],N[2]), col)
        self.tri(a, c, d, (uv[0],uv[2],uv[3]), center, None if normals is None else (N[0],N[2],N[3]), col)

    def box(self, c, s, tile, taper=(1,1), r=(0,0,0), shear=(0,0), col=1.0, bevel=0.0):
        """Caixa com topo afunilado; bevel cria chanfro nas arestas verticais e horizontais."""
        self.push(c, r); hx, hy, hz = s[0]/2, s[1]/2, s[2]/2
        ctr = self._p((shear[0]/2, 0, shear[1]/2))
        def ring(y, k, tx, tz, dx, dz):
            b = min(bevel, hx*0.9, hz*0.9)
            if bevel <= 0: pts = [(-hx,-hz),(hx,-hz),(hx,hz),(-hx,hz)]
            else: pts = [(-hx+b,-hz),(hx-b,-hz),(hx,-hz+b),(hx,hz-b),(hx-b,hz),(-hx+b,hz),(-hx,hz-b),(-hx,-hz+b)]
            return [self._p((x*k*tx+dx, y, z*k*tz+dz)) for x, z in pts]
        if bevel > 0:
            kx = 1 - bevel/max(hx,hz)
            rings = [ring(-hy,kx,1,1,0,0), ring(-hy+bevel,1,1,1,0,0), ring(hy-bevel,1,taper[0],taper[1],*shear), ring(hy,kx,taper[0],taper[1],*shear)]
        else: rings = [ring(-hy,1,1,1,0,0), ring(hy,1,taper[0],taper[1],*shear)]
        m = len(rings[0]); per = np.cumsum([0]+[np.linalg.norm(rings[0][(i+1)%m]-rings[0][i]) for i in range(m)]); tot = per[-1]
        ys = np.linspace(0,1,len(rings))
        if bevel > 0: ys = [0,0.08,0.92,1]
        for a in range(len(rings)-1):
            for i in range(m):
                j = (i+1) % m
                f0, f1 = (i/m, (i+1)/m) if bevel <= 0 else (per[i]/tot, per[i+1]/tot)
                u0, u1 = (f0*4) % 1 if bevel <= 0 else f0, 1.0 if bevel <= 0 else f1
                self.quad(rings[a][i], rings[a][j], rings[a+1][j], rings[a+1][i], [self._uv(tile,u0,ys[a]), self._uv(tile,u1,ys[a]), self._uv(tile,u1,ys[a+1]), self._uv(tile,u0,ys[a+1])], ctr, col=col)
        for rg in (rings[0], rings[-1]):
            mid = sum(rg)/m; mx = max(np.linalg.norm(p-mid) for p in rg)
            inv = np.linalg.pinv(self.xf[-1][0])
            uvp = [self._uv(tile, 0.5+(inv@(p-mid))[0]/(2.1*mx), 0.5+(inv@(p-mid))[2]/(2.1*mx)) for p in rg]
            for i in range(1, m-1): self.tri(rg[0], rg[i], rg[i+1], (uvp[0],uvp[i],uvp[i+1]), ctr, col=col)
        self.pop(); return self

    def loft(self, secs, tile, n=8, axis='y', caps=True, smooth=True, sq=2.0, phase=0.0, col=None, rep=1, vrange=(0,1)):
        """Seções (centro, raioA, raioB) ao longo de um eixo; sq>2 deixa o corte mais quadrado."""
        rings, cs = [], []
        for s in secs:
            c, ra, rb = s[0], s[1], s[2] if len(s) > 2 and s[2] is not None else s[1]; cs.append(self._p(c)); rg = []
            for i in range(n):
                a = 2*math.pi*(i/n + phase); ca, sa = math.sin(a), math.cos(a)
                k = (abs(ca)**sq + abs(sa)**sq) ** (-1/sq)
                p, q = ca*k*ra, sa*k*rb
                off = {'y': (p,0,q), 'z': (p,q,0), 'x': (0,p,q)}[axis]
                rg.append(self._p((c[0]+off[0], c[1]+off[1], c[2]+off[2])))
            rings.append(rg)
        lens = [0]+list(np.cumsum([max(1e-4, np.linalg.norm(cs[i+1]-cs[i]) + abs(secs[i+1][1]-secs[i][1])*0.6) for i in range(len(cs)-1)])); tot = lens[-1]
        cols = col if col is not None else [1.0]*len(secs)
        def nrm(a, i): 
            d = rings[a][i]-cs[a]; L = np.linalg.norm(d)
            t = cs[min(a+1,len(cs)-1)]-cs[max(a-1,0)]; tl = np.linalg.norm(t)
            r0, r1 = np.linalg.norm(rings[max(a-1,0)][i]-cs[max(a-1,0)]), np.linalg.norm(rings[min(a+1,len(cs)-1)][i]-cs[min(a+1,len(cs)-1)])
            if L < 1e-6 or tl < 1e-6: v = t if a else -t
            else: v = d/L - (t/tl)*((r1-r0)/tl)
            return v/max(np.linalg.norm(v),1e-9)
        for a in range(len(rings)-1):
            mid = (cs[a]+cs[a+1])/2; v0, v1 = [vrange[0]+(vrange[1]-vrange[0])*x/tot for x in (lens[a], lens[a+1])]
            for i in range(n):
                j = (i+1) % n; u0, u1 = i/n*rep, (i+1)/n*rep
                if rep != 1: u0 %= 1.0; u1 = u0 + rep/n
                N = [nrm(a,i), nrm(a,j), nrm(a+1,j), nrm(a+1,i)] if smooth else None
                k0 = len(self.v)
                self.quad(rings[a][i], rings[a][j], rings[a+1][j], rings[a+1][i], [self._uv(tile,u0,v0), self._uv(tile,min(u1,1),v0), self._uv(tile,min(u1,1),v1), self._uv(tile,u0,v1)], mid, N)
        if caps:
            for e, inner in ((0,1),(-1,-2)):
                if secs[e][1] < 1e-4: continue
                rg = rings[e]; ctr = cs[inner]
                for i in range(1, n-1):
                    uvp = [self._uv(tile, 0.5+0.45*math.sin(2*math.pi*q/n), 0.5+0.45*math.cos(2*math.pi*q/n)) for q in (0,i,i+1)]
                    self.tri(rg[0], rg[i], rg[i+1], uvp, ctr)
        return self

    def ball(self, c, r, tile, n=8, m=5, axis='y', **k):
        rx, ry, rz = r if hasattr(r,'__len__') else (r,r,r); secs = []
        for i in range(m+1):
            t = math.pi*i/m; o, s = -math.cos(t), max(math.sin(t),1e-5)
            secs.append({'y': ((c[0],c[1]+o*ry,c[2]), rx*s, rz*s), 'z': ((c[0],c[1],c[2]+o*rz), rx*s, ry*s), 'x': ((c[0]+o*rx,c[1],c[2]), ry*s, rz*s)}[axis])
        return self.loft(secs, tile, n, axis, caps=False, **k)

    def cyl(self, a, b, r0, r1, tile, n=8, smooth=True, caps=True, rep=1):
        """Cilindro ou cone entre dois pontos quaisquer."""
        a, b = np.array(a,float), np.array(b,float); d = b-a; L = np.linalg.norm(d); d /= L
        up = np.array([0,0,1.0]) if abs(d[1]) > 0.9 else np.array([0,1.0,0]); x = np.cross(up,d); x /= np.linalg.norm(x); y = np.cross(d,x)
        R, T = self.xf[-1]; M = np.stack([x,d,y],1)
        self.xf.append((R@M, R@a+T)); self.loft([((0,0,0),r0,r0),((0,L,0),r1,r1)], tile, n, 'y', caps, smooth, rep=rep); self.xf.pop(); return self

    def tube(self, pts, radii, tile, n=6, caps=True, smooth=True):
        """Tubo que segue um caminho; útil para tentáculos, dedos e mangueiras."""
        for i in range(len(pts)-1): self.cyl(pts[i], pts[i+1], radii[i], radii[i+1], tile, n, smooth, caps and True)
        for i in range(1, len(pts)-1): self.ball(pts[i], radii[i]*0.98, tile, n, 4)
        return self

    def extrude(self, poly, width, tile, axis='x', bevel=0.0, center=0.0, scale_uv=None, col=1.0):
        """Perfil 2D (z,y) extrudado em x, com chanfro. Base das armas e móveis."""
        P = [np.array(p,float) for p in poly]; mid = sum(P)/len(P); h = width/2
        lo = np.min(P,0); hi = np.max(P,0); ext = max(hi-lo)
        area = sum(P[i][0]*P[(i+1)%len(P)][1]-P[(i+1)%len(P)][0]*P[i][1] for i in range(len(P)))
        def inset(b):
            if b <= 0: return P
            out = []; m = len(P)
            for i in range(m):
                a, q, c = P[i-1], P[i], P[(i+1)%m]; e1, e2 = q-a, c-q; e1 = e1/max(np.linalg.norm(e1),1e-9); e2 = e2/max(np.linalg.norm(e2),1e-9)
                s = 1 if area > 0 else -1; n1, n2 = np.array([-e1[1],e1[0]])*s, np.array([-e2[1],e2[0]])*s
                nn = n1+n2; d = max(0.35, 1+np.dot(n1,n2)); out.append(q+nn/d*b)
            return out
        def pt(x, q): return self._p((x+center, q[1], q[0]) if axis == 'x' else ((q[0], q[1], x+center) if axis == 'z' else (q[0], x+center, q[1])))
        def uv(q): return self._uv(tile, min((q[0]-lo[0])/ext,0.999), (q[1]-lo[1])/ext)
        I = inset(bevel); b = bevel; tris = earclip([tuple(p) for p in I]); C = pt(0, mid); m = len(P)
        for sx in (-1,1):
            nrm = pt(sx*h, mid)-pt(0, mid)
            for i,j,k in tris:
                A, B, D = pt(sx*h,I[i]), pt(sx*h,I[j]), pt(sx*h,I[k])
                self.tri(A, B, D, (uv(I[i]),uv(I[j]),uv(I[k])), (A+B+D)/3-nrm, col=col)
        per = 0
        for i in range(m):
            j = (i+1)%m; L = np.linalg.norm(P[j]-P[i]); u0 = (per/ext)%0.7; u1 = min(u0+L/ext, 0.999); per += L
            e = P[j]-P[i]; s = 1 if area > 0 else -1; out2 = np.array([e[1],-e[0]])*s; m2 = (P[i]+P[j])/2
            ref = pt(0, m2) - (pt(0, m2+out2*1e-3/max(np.linalg.norm(out2),1e-9))-pt(0, m2))*50
            q0, q1 = [min(x,0.999) for x in (0.02, width/ext)]
            self.quad(pt(-h+b,P[i]), pt(-h+b,P[j]), pt(h-b,P[j]), pt(h-b,P[i]), [self._uv(tile,u0,q0),self._uv(tile,u1,q0),self._uv(tile,u1,q1),self._uv(tile,u0,q1)], ref, col=col)
            if b > 0:
                for sx in (-1,1):
                    self.quad(pt(sx*(h-b),P[i]), pt(sx*(h-b),P[j]), pt(sx*h,I[j]), pt(sx*h,I[i]), [self._uv(tile,u0,.9),self._uv(tile,u1,.9),self._uv(tile,u1,.97),self._uv(tile,u0,.97)], C, col=min(1.25,col*1.18))
        return self

    def jitter(self, amount, seed=0, freq=9.0):
        """Deforma vértices com ruído contínuo (vértices coincidentes continuam unidos)."""
        rs = np.random.RandomState(seed); d = rs.normal(size=(6,3)); ph = rs.uniform(0,6.28,(6,3))
        for i, p in enumerate(self.v):
            o = np.zeros(3)
            for k in range(6): o += np.sin(np.dot(d[k],p)*freq + ph[k])
            self.v[i] = p + o/6*amount*1.6
        return self

class Model:
    def __init__(self, name, texture, emission=None): self.name, self.texture, self.emission = name, texture, emission; self.parts = []; self.by = {}
    def part(self, name, parent=None, pos=(0,0,0), rotation=(0,0,0)):
        p = Part(name, parent, pos, rotation); self.parts.append(p); self.by[name] = p; return p
    def world(self, name):
        p = self.by[name]; R, T = rot(p.rotation), np.array(p.pos, float)
        if p.parent: PR, PT = self.world(p.parent); return PR@R, PR@T+PT
        return R, T
    def bake_ao(self, radius=0.3, strength=0.62, rays=22, skip=()):
        """Oclusão ambiente por vértice, calculada com a BVH do Blender."""
        from mathutils.bvhtree import BVHTree
        from mathutils import Vector
        V, T = [], []
        for p in self.parts:
            if not p.v or p.name in skip: continue
            R, O = self.world(p.name); k = len(V); V += [Vector(R@x+O) for x in p.v]; T += [(p.t[i]+k,p.t[i+1]+k,p.t[i+2]+k) for i in range(0,len(p.t),3)]
        if not T: return self
        bvh = BVHTree.FromPolygons(V, T); rs = np.random.RandomState(4); D = rs.normal(size=(rays,3)); D /= np.linalg.norm(D,axis=1)[:,None]; cache = {}
        for p in self.parts:
            R, O = self.world(p.name)
            for i in range(len(p.v)):
                w = R@p.v[i]+O; n = R@p.n[i]; key = tuple(np.round(np.concatenate([w,n]),3))
                if key not in cache:
                    occ = 0
                    for d in D:
                        d = d if np.dot(d,n) > 0 else -d
                        h = bvh.ray_cast(Vector(w+n*0.004), Vector(d), radius)
                        if h[0] is not None: occ += 1 - h[3]/radius*0.7
                    cache[key] = 1 - strength*min(1, occ/rays*1.35)
                p.c[i] *= cache[key]
        return self
    def world_uv(self):
        """Projeção triplanar com densidade constante de texels (peças de cenário)."""
        for p in self.parts:
            if not p.wuv: continue
            for i in range(0, len(p.t), 3):
                a, b, c = [np.array(p.v[j]) for j in p.t[i:i+3]]; n = np.abs(np.cross(b-a, c-a)); k = int(np.argmax(n*np.array([1.02,1.01,1])))
                ax = {0:(2,1),1:(0,2),2:(0,1)}[k]
                for j in p.t[i:i+3]: q = p.v[j]; p.uv[j] = (q[ax[0]]/p.wuv, q[ax[1]]/p.wuv)
        return self
    def save(self, folder):
        self.world_uv()
        out = {"name": self.name, "texture": self.texture, "emission": self.emission or "", "parts": []}
        for p in self.parts:
            f = lambda a, d=5: [round(float(x),d) for v in a for x in v]
            out["parts"].append({"name": p.name, "parent": p.parent or "", "pos": [round(float(x),5) for x in p.pos], "rot": list(map(float,p.rotation)), "v": f(p.v), "n": f(p.n,4), "uv": f(p.uv), "c": [round(float(min(1.3,x)),3) for x in p.c], "t": p.t, "tex": p.tex})
        os.makedirs(folder, exist_ok=True)
        with open(os.path.join(folder, self.name+".json"), "w") as fh: json.dump(out, fh, separators=(",",":"))
        return sum(len(p.t) for p in self.parts)//3
