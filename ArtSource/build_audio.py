"""Sintetiza todos os sons do jogo (nenhuma amostra externa). blender -b --python build_audio.py -- [parte/total]"""
import sys, os, json, wave
import numpy as np
SR = 32000; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Audio"); RS = np.random.RandomState(1)
def T(d): return np.arange(int(d*SR))/SR
def noise(d): return RS.normal(size=int(d*SR))*0.35
def filt(x, lo=0, hi=1e9, order=3):
    n = len(x); m = n+2048; F = np.fft.rfft(x, m); f = np.fft.rfftfreq(m, 1/SR)+1e-6
    g = np.ones_like(f)
    if lo > 0: g /= np.sqrt(1+(lo/f)**(2*order))
    if hi < SR/2: g /= np.sqrt(1+(f/hi)**(2*order))
    return np.fft.irfft(F*g, m)[:n]
def env(d, dec, atk=0.002): t = T(d); return np.minimum(1, t/atk)*np.exp(-t/dec)
def sweep(d, f0, f1, k=30, phase=0): t = T(d); f = f1+(f0-f1)*np.exp(-t*k); return np.sin(2*np.pi*np.cumsum(f)/SR+phase)
def modal(d, freqs, decs, amps=None):
    t = T(d); amps = amps or [1/(i+1)**0.5 for i in range(len(freqs))]
    return sum(a*np.sin(2*np.pi*f*t+RS.rand()*6)*np.exp(-t/q) for f,q,a in zip(freqs,decs,amps))*np.minimum(1,t/0.0008)
def sat(x, k=2.0): return np.tanh(x*k)/np.tanh(k)
def mix(d, *L):
    o = np.zeros(int(d*SR))
    for at, x, g in L:
        i = int(at*SR); n = min(len(x), len(o)-i)
        if n > 0: o[i:i+n] += x[:n]*g
    return o
def reverb(x, d=0.5, wet=0.25, lo=150, hi=3500, tail=None):
    ir = filt(noise(d)*np.exp(-T(d)/(d*0.24)), lo, hi); ir /= np.sqrt(np.sum(ir**2)); n = len(x)+len(ir); m = 1 << int(np.ceil(np.log2(n)))
    w = np.fft.irfft(np.fft.rfft(x,m)*np.fft.rfft(ir,m), m)[:n]; o = w*wet; o[:len(x)] += x; return o[:int((len(x)/SR+(tail if tail is not None else d))*SR)]
def norm(x, p=0.92): x = x-np.mean(x); k = min(200,len(x)//8); x[-k:] *= np.linspace(1,0,k); return x/max(1e-6,np.max(np.abs(x)))*p
def click(f=2600, d=0.05, dec=0.006, metal=True): return modal(d,[f,f*1.51,f*2.27,f*3.3],[dec*1.6,dec,dec*0.8,dec*0.5])*0.6 + filt(noise(d),1500,9000)*env(d,dec*0.6,0.0003)*(1.2 if metal else 2)
def clunk(f=420, d=0.16, dec=0.03): return modal(d,[f,f*1.73,f*2.9,f*4.7,f*7.1],[dec*1.6,dec*1.2,dec,dec*0.7,dec*0.5])+filt(noise(d),200,5000)*env(d,dec*0.4,0.0005)*1.6+sweep(d,f*0.6,f*0.3,40)*env(d,dec*0.9)*0.9
def lfo_noise(d, rate): n = max(4,int(d*rate)+3); p = RS.uniform(-1,1,n); return np.interp(np.linspace(0,n-1.01,int(d*SR)), np.arange(n), p)
def formant(x, F, Q=7):
    m = len(x)+2048; X = np.fft.rfft(x,m); f = np.fft.rfftfreq(m,1/SR); g = sum(a/(1+((f-c)/(c/Q))**2) for c,a in F); return np.fft.irfft(X*g,m)[:len(x)]
def voice(d, pitch, F, rasp=0.5, bub=0.0, jit=0.05, contour=None, dist=2.5, atk=0.03, sub=0.5):
    t = T(d); k = t/d; c = np.interp(k,*zip(*contour)) if contour else 1.0
    f = pitch*c*(1+jit*lfo_noise(d,26)+jit*0.6*lfo_noise(d,70)); ph = np.cumsum(f)/SR
    saw = 2*(ph%1)-1; s2 = 2*((ph*0.5)%1)-1; am = 1-0.5*rasp*(0.5+0.5*np.sin(2*np.pi*ph*0.5+3*lfo_noise(d,9)))
    x = (saw*(1-sub*0.4)+s2*sub)*am + noise(d)*2.4*rasp*(0.4+0.6*np.abs(saw)); y = formant(x,F)+0.15*filt(x,0,900)
    if bub: y *= 1-bub*(0.5+0.5*np.sin(2*np.pi*np.cumsum(14+10*lfo_noise(d,7))/SR))
    e = np.minimum(1,t/atk)*np.minimum(1,(d-t)/(d*0.4))**1.2; return sat(y/np.max(np.abs(y))*e,dist)
def splat(d=0.3, lo=200, hi=2600, wet=1.0):
    x = filt(noise(d),lo,hi)*env(d,0.05,0.001)*2; t0 = 0.0
    for _ in range(int(9*wet)): t0 = RS.uniform(0.0,d*0.6); q = 0.035; x = x+mix(d,(t0,sweep(q,RS.uniform(500,1500),RS.uniform(150,350),60)*env(q,0.012),RS.uniform(.15,.5)*np.exp(-t0*6)))
    return x
def gun(body, thump, tail, dur, crack=1.0, dark=2600):
    x = mix(dur,(0,filt(noise(0.03),2500,14000)*env(0.03,0.0035,0.0002),3.4*crack),(0,filt(noise(dur),60,dark)*env(dur,body,0.0004),3.6),(0,filt(noise(dur),40,420)*env(dur,body*1.7,0.001),3.6),(0,sweep(dur,190,38,26)*env(dur,thump,0.0008),2.1),(0.0,filt(noise(dur),250,1800)*env(dur,tail,0.01),0.5))
    return reverb(sat(x,2.6),0.9,0.3,120,2600,0.55)
S = {}; META = {}
def snd(key, vol=1.0, pv=0.05, mn=2, mx=30, n=1, loop=False):
    def deco(fn): S[key] = (fn,n); META[key] = dict(key=key,volume=vol,pitch=pv,min=mn,max=mx,n=n,loop=loop); return fn
    return deco
# ---------------------------------------------------------------- armas
snd("revolver_fire",1,.03,4,70,3)(lambda i: mix(1.0,(0,gun(.055,.11,.2,.45,1.2,3400),1),(0.004,clunk(900,.1,.02),.25)))
snd("shotgun_fire",1,.03,4,80,3)(lambda i: mix(1.35,(0,gun(.1,.2,.32,.7,1.0,2300),1.1),(0,sweep(.4,110,30,14)*env(.4,.14),.9),(0.006,clunk(500,.15,.03),.25)))
snd("enemy_revolver",.9,.06,4,60,2)(lambda i: filt(gun(.05,.09,.2,.4,.9,2600),70,6000))
snd("enemy_shotgun",1,.06,4,65,2)(lambda i: filt(gun(.09,.16,.3,.6,.8,1900),50,5000))
snd("dry_fire",.6)(lambda i: mix(.12,(0,click(2100,.08,.008),1),(.012,clunk(1300,.08,.01),.5)))
snd("revolver_cock",.6,.04,2,20,2)(lambda i: mix(.16,(0,click(2400,.05,.006),.7),(.035,click(1700,.07,.009),1),(.05,clunk(1100,.08,.012),.5)))
snd("revolver_open",.8)(lambda i: mix(.32,(0,click(1900,.06,.008),.8),(.05,clunk(700,.15,.03),1),(.09,modal(.2,[1450,2210,3380],[.05,.04,.03]),.35)))
snd("revolver_close",.9)(lambda i: mix(.42,(0,clunk(620,.18,.03),1.2),(.012,click(2300,.06,.008),1),*[(.07+k*k*.0042+k*.017,click(2600,.03,.004),.45*np.exp(-k*.22)) for k in range(9)]))
snd("revolver_eject",.8)(lambda i: mix(.7,(0,clunk(850,.1,.02),.9),(.02,filt(noise(.08),1800,7000)*env(.08,.02),.8),*[(RS.uniform(.1,.55),modal(.16,[f:=RS.uniform(2700,4200),f*1.62,f*2.4],[.05,.03,.02]),RS.uniform(.2,.45)) for _ in range(8)]))
snd("revolver_insert",.7,.05,2,20,3)(lambda i: mix(.14,(0,filt(noise(.05),1200,6000)*env(.05,.012,.004),.6),(.028,click(1900+150*i,.07,.009),1),(.03,clunk(1000,.08,.012),.5)))
snd("revolver_draw",.6)(lambda i: mix(.4,(0,filt(noise(.3),500,3500)*env(.3,.07,.05),.9),(.2,click(1700,.08,.01),.7),(.22,clunk(700,.12,.02),.6)))
snd("shotgun_lever_open",.9,.03,2,25,2)(lambda i: mix(.3,(0,clunk(520,.16,.03),1.1),(.03,filt(noise(.12),900,5200)*env(.12,.04,.01),.9),(.09,click(1500,.09,.013),1)))
snd("shotgun_lever_close",1,.03,2,25,2)(lambda i: mix(.36,(0,filt(noise(.06),900,5000)*env(.06,.02,.01),.7),(.03,clunk(380,.22,.045),1.5),(.032,click(1350,.1,.016),1.2),(.05,modal(.25,[980,1630,2510],[.06,.045,.03]),.35)))
snd("enemy_lever",.8,.06,2,30)(lambda i: mix(.6,(0,clunk(500,.16,.03),1),(.05,click(1500,.09,.013),.9),(.27,clunk(370,.22,.045),1.4),(.275,click(1300,.1,.016),1)))
snd("shotgun_insert",.8,.05,2,20,3)(lambda i: mix(.24,(0,filt(noise(.1),700,4000)*env(.1,.03,.02),.8),(.075,clunk(640+40*i,.13,.022),1.1),(.08,click(1700,.07,.009),.8)))
snd("shotgun_draw",.7)(lambda i: mix(.5,(0,filt(noise(.35),350,2600)*env(.35,.09,.06),1),(.24,clunk(430,.2,.035),1),(.25,click(1500,.08,.01),.6)))
snd("enemy_reload",.7,.08,2,25)(lambda i: mix(1.1,(0,clunk(700,.15,.03),.9),(.25,filt(noise(.08),1800,7000)*env(.08,.02),.6),*[(.42+k*.09,click(1900,.07,.008),.6) for k in range(5)],(.95,clunk(600,.15,.03),1)))
snd("casing_brass",.55,.12,1.5,16,4)(lambda i: mix(.7,*[(a:=[0,.13,.22,.28,.32][k],modal(.3,[f:=(3300+260*i)*(1+.02*k),f*1.52,f*2.31,f*2.9],[.09,.06,.04,.02]),.8*.55**k) for k in range(5)]))
snd("casing_shell",.55,.1,1.5,16,3)(lambda i: mix(.5,*[([0,.12,.2,.25][k],filt(noise(.05),400,2600)*env(.05,.012,.0005)*1.4+modal(.05,[720+60*i,1500],[.014,.008]),.9*.5**k) for k in range(4)]))
snd("bullet_whiz",.7,.15,2,14,3)(lambda i: filt(noise(.32),1500+500*i,6500)*np.exp(-((T(.32)-.1)/.045)**2)+0.3*sweep(.32,2600,900,9)*np.exp(-((T(.32)-.1)/.05)**2))
# ---------------------------------------------------------------- impactos
snd("impact_metal",.8,.12,2,30,3)(lambda i: mix(.5,(0,filt(noise(.03),2000,12000)*env(.03,.004,.0002),2),(0,modal(.5,[f:=900+230*i,f*1.47,f*2.09,f*2.83,f*4.1],[.13,.1,.07,.05,.03]),.7),(.01,sweep(.3,3800,2100,8)*env(.3,.06),.22)))
snd("impact_concrete",.8,.12,2,28,3)(lambda i: mix(.4,(0,filt(noise(.05),900,8000)*env(.05,.008,.0003),2.2),(0,filt(noise(.3),150,1500)*env(.3,.035,.001),1.5),*[(RS.uniform(.05,.3),filt(noise(.03),1500,6000)*env(.03,.006),.35) for _ in range(7)]))
snd("impact_wood",.8,.12,2,28,2)(lambda i: mix(.32,(0,clunk(330+60*i,.2,.022),1.3),(0,filt(noise(.12),700,5000)*env(.12,.018,.0004),1.5)))
snd("impact_glass",.8,.12,2,30,2)(lambda i: mix(.6,(0,filt(noise(.04),3000,14000)*env(.04,.008,.0002),1.6),*[(RS.uniform(0,.3)**1.5,modal(.2,[f:=RS.uniform(2800,7000),f*1.4],[.04,.025]),RS.uniform(.15,.5)) for _ in range(16)]))
snd("impact_water",.7,.15,2,22,2)(lambda i: mix(.45,(0,filt(noise(.35),400,5000)*env(.35,.07,.004),1.4),*[(RS.uniform(.02,.3),sweep(.06,RS.uniform(300,700),RS.uniform(900,1600),-0.0+30)*env(.06,.018),.4) for _ in range(6)]))
snd("impact_ice",.8,.12,2,28,2)(lambda i: mix(.4,(0,filt(noise(.05),2500,12000)*env(.05,.008,.0002),1.6),*[(RS.uniform(0,.16),modal(.15,[f:=RS.uniform(1900,5200),f*1.33,f*2.1],[.03,.02,.015]),RS.uniform(.2,.5)) for _ in range(10)]))
snd("impact_flesh",.95,.12,2,28,4)(lambda i: mix(.3,(0,splat(.28,220,2400),1.1),(0,sweep(.16,220,70,40)*env(.16,.035),1.6),(0,filt(noise(.02),2000,9000)*env(.02,.003,.0002),.9)))
snd("impact_head",1,.07,2,32,3)(lambda i: mix(.42,(0,filt(noise(.03),1800,11000)*env(.03,.005,.0002),2.2),(0,modal(.12,[1150+90*i,1900,3100],[.02,.014,.009]),1.1),(.004,splat(.32,260,3200,1.4),1.2),(0,sweep(.2,260,60,36)*env(.2,.045),1.6)))
snd("impact_armor",.85,.1,2,28,2)(lambda i: mix(.32,(0,clunk(560+90*i,.25,.04),1.2),(0,filt(noise(.03),2500,10000)*env(.03,.005,.0002),1.3),(0,sweep(.12,200,80,40)*env(.12,.03),1)))
snd("head_burst",1,.06,3,35,2)(lambda i: mix(.7,(0,filt(noise(.05),900,9000)*env(.05,.01,.0003),2.2),(0,sweep(.3,240,45,24)*env(.3,.08),2),(.005,splat(.6,200,3000,2.6),1.5),(.02,splat(.5,350,4200,2),.8),(.0,modal(.1,[820,1420,2500],[.018,.012,.008]),1)))
snd("gore_burst",.95,.08,3,32,2)(lambda i: mix(.65,(0,sweep(.3,180,42,22)*env(.3,.09),1.9),(0,splat(.6,150,2200,2.4),1.5),(.05,splat(.4,300,3000,1.5),.7)))
snd("gore_tear",.9,.1,3,28,2)(lambda i: mix(.5,(0,filt(noise(.4),350,3200)*env(.4,.1,.02)*(0.6+0.4*np.sign(lfo_noise(.4,90))),1.4),(.05,splat(.4,200,2200,2),1.1),(.02,modal(.08,[640,1200],[.015,.01]),1)))
snd("gib_land",.6,.2,1.5,16,3)(lambda i: mix(.25,(0,splat(.22,180,1700,.8),1.1),(0,sweep(.1,160,70,40)*env(.1,.022),1)))
snd("body_fall",.85,.1,2,26,2)(lambda i: mix(.55,(0,sweep(.3,110,45,20)*env(.3,.07),2),(0,filt(noise(.3),90,900)*env(.3,.06,.004),2),(.13,filt(noise(.3),120,1100)*env(.3,.05,.004),1.1),(.02,filt(noise(.3),600,3000)*env(.3,.08,.03),.35)))
snd("ice_shatter",1,.06,3,38,2)(lambda i: mix(1.1,(0,filt(noise(.08),1500,13000)*env(.08,.014,.0003),2.2),(0,sweep(.2,300,80,30)*env(.2,.05),1.2),*[(RS.uniform(0,.85)**1.7,modal(.25,[f:=RS.uniform(1500,6500),f*1.37,f*2.2],[.05,.03,.02]),RS.uniform(.15,.6)) for _ in range(44)]))
snd("prop_hit",.6,.2,1.5,20,3)(lambda i: clunk(300+160*i,.3,.045))
snd("break_wood",.9,.08,2,30,2)(lambda i: mix(.7,*[(RS.uniform(0,.25)**1.3,clunk(RS.uniform(240,620),.15,.02),RS.uniform(.5,1.2)) for _ in range(11)],(0,filt(noise(.4),500,5500)*env(.4,.06,.001),1.8)))
snd("break_glass",.9,.08,2,30,2)(lambda i: mix(.9,(0,filt(noise(.08),2500,13000)*env(.08,.016,.0002),2),*[(RS.uniform(0,.7)**1.6,modal(.2,[f:=RS.uniform(2500,7500),f*1.4],[.05,.03]),RS.uniform(.15,.5)) for _ in range(36)]))
snd("break_metal",.9,.08,2,32,2)(lambda i: mix(.8,*[(RS.uniform(0,.3),clunk(RS.uniform(260,800),.35,.06),RS.uniform(.4,1)) for _ in range(6)],(0,filt(noise(.2),900,7000)*env(.2,.03,.0004),1.6)))
snd("melee_swing",.7,.1,2,18,2)(lambda i: filt(noise(.34),250,1900)*np.exp(-((T(.34)-.14)/.06)**2))
snd("melee_hit",1,.08,2,22,2)(lambda i: mix(.35,(0,sweep(.2,190,55,30)*env(.2,.05),2),(0,splat(.3,200,2000),1),(0,clunk(420,.2,.025),.8)))
snd("dog_bite",1,.08,2,22,2)(lambda i: mix(.35,(0,click(1500,.05,.007),1),(.0,splat(.3,300,3000,1.6),1.2),(0,sweep(.15,200,70,30)*env(.15,.04),1.3)))
# ---------------------------------------------------------------- poderes
def elec(d, dens=70, hum=1.0): t = T(d); g = np.repeat(RS.rand(int(d*dens)+2)>0.45, SR//dens+1)[:len(t)]; return sat(filt(noise(d)*3*g,1200,11000)+hum*0.7*np.sign(np.sin(2*np.pi*100*t))*filt(g*1.0,0,200)*0.5+0.5*filt(np.sign(np.sin(2*np.pi*(180+60*lfo_noise(d,30))*t))*g,300,5000),1.6)
snd("shock_cast",.95,.05,3,34,3)(lambda i: reverb(mix(.6,(0,filt(noise(.03),1500,14000)*env(.03,.006,.0002),2.6),(0,elec(.5)*env(.5,.12,.001),1.5),(0,sweep(.3,900,70,16)*env(.3,.07),1.1)),.4,.2))
snd("shock_hit",.85,.08,3,30,3)(lambda i: mix(.5,(0,elec(.45,110)*env(.45,.11,.001),1.4),(0,sweep(.15,500,80,26)*env(.15,.04),1)))
snd("water_electric",.95,.05,4,36)(lambda i: elec(1.6,45,1.4)*np.minimum(1,(1.6-T(1.6))/.6))
snd("spark",.6,.15,2,20,3)(lambda i: elec(.35,130,.3)*env(.35,.08,.001))
snd("power_switch",.6)(lambda i: mix(.3,(0,sweep(.25,300,900,9)*env(.25,.07,.01),.8),(0,filt(noise(.25),1500,7000)*env(.25,.05,.02),.5)))
def ring(d, fs, vib=5): t = T(d); return sum(np.sin(2*np.pi*f*t+1.6*np.sin(2*np.pi*(vib+i*.7)*t))/(i+1)**.6 for i,f in enumerate(fs))
snd("levitate_cast",.95,.03,3,34)(lambda i: reverb(mix(1.0,(0,np.sin(2*np.pi*np.cumsum(60+260*(T(.9)/.9)**1.7)/SR)*np.minimum(1,T(.9)/.05)*np.exp(-T(.9)/.4),1.5),(0,ring(.9,[220,331,440,662])*np.sin(np.pi*T(.9)/.9)**1.5,.45),(0,filt(noise(.9),200,1600)*np.sin(np.pi*T(.9)/.9)**2,1.2)),.6,.35))
snd("levitate_wave",.9,.04,3,34)(lambda i: mix(1.0,(0,sweep(.9,48,95,-1.2+3)*env(.9,.35,.04),1.8),(0,filt(noise(.9),60,700)*env(.9,.25,.05),1.8),(.05,ring(.8,[165,247,370],3)*env(.8,.3,.08),.4)))
snd("freeze_cast",.95,.05,3,34,2)(lambda i: reverb(mix(.8,(0,filt(noise(.7),1800,12000)*env(.7,.17,.012),2),(0,filt(noise(.7),300,1400)*env(.7,.1,.004),1),*[(RS.uniform(0,.45),modal(.15,[f:=RS.uniform(2200,6000),f*1.5],[.04,.02]),.3) for _ in range(12)]),.4,.2,900,9000))
snd("freeze_hit",.95,.06,3,32,2)(lambda i: mix(.7,*[(RS.uniform(0,.35)**1.2,mix(.05,(0,filt(noise(.05),1200,9000)*env(.05,.007,.0003),1.4)),RS.uniform(.4,1)) for _ in range(20)],(0,modal(.6,[1320,1980,2790],[.16,.12,.08]),.35)))
# ---------------------------------------------------------------- criaturas
MU = [(620,1),(1250,.7),(2500,.35)]; GU = [(420,1),(900,.6),(1700,.2)]; BR = [(330,1),(700,.8),(1500,.25)]; DG = [(700,1),(1500,.8),(2900,.4)]
def creature(pre, F, p, bub, rasp, mx):
    v = lambda d,pk,c,**k: voice(d,p*pk,F,k.pop("rasp",rasp),bub,contour=c,**k)
    snd(pre+"hurt",.9,.09,2,mx,3)(lambda i: v(.32,1.25+.1*i,[(0,1.1),(.2,1.35),(1,.7)],atk=.008))
    snd(pre+"death",1,.07,2,mx,2)(lambda i: mix(1.2,(0,v(1.0,1.2-.12*i,[(0,1.2),(.15,1.5),(.5,.9),(1,.45)],atk=.01),1),(.5,splat(.5,200,1500,1.2),.3)))
    snd(pre+"alert",1,.06,3,mx+10,2)(lambda i: v(.85,1.15+.1*i,[(0,.7),(.25,1.35),(.7,1.2),(1,.8)],jit=.08,dist=4))
    snd(pre+"idle",.6,.12,2,mx-8,3)(lambda i: v(1.0+.2*i,.72,[(0,.9),(.5,1.05),(1,.8)],atk=.25,rasp=.8,dist=1.5))
    snd(pre+"chase",.8,.1,2,mx,3)(lambda i: v(.5,.95+.1*i,[(0,.9),(.4,1.15),(1,.9)],atk=.03))
    snd(pre+"attack",1,.08,2,mx,2)(lambda i: v(.45,1.3+.1*i,[(0,.8),(.3,1.4),(1,1)],atk=.012,dist=4.5))
creature("mutant_",MU,125,.15,.7,30); creature("gunner_",GU,105,.65,.45,30); creature("brute_",BR,62,.2,.55,36)
def bark(p, d=.22, r=.6): return voice(d,p,DG,r,contour=[(0,.7),(.18,1.5),(1,.6)],atk=.006,dist=4)
snd("dog_hurt",.9,.1,2,30,2)(lambda i: voice(.3,520+60*i,DG,.4,contour=[(0,1),(.3,1.5),(1,.8)],atk=.006))
snd("dog_death",1,.08,2,32)(lambda i: voice(.9,430,DG,.5,contour=[(0,1.2),(.2,1.5),(1,.35)],atk=.01))
snd("dog_alert",1,.08,3,42,2)(lambda i: mix(.75,(0,bark(190+20*i),1),(.3,bark(215+20*i,.28),1)))
snd("dog_idle",.6,.1,2,20,2)(lambda i: voice(1.1,78,DG,.9,.3,atk=.25,dist=2)); snd("dog_chase",.85,.12,2,30,3)(lambda i: bark(180+25*i,.2))
snd("dog_attack",1,.1,2,30,2)(lambda i: voice(.4,150,DG,.9,.2,contour=[(0,.8),(.4,1.4),(1,1)],atk=.01,dist=5)); snd("dog_leap",1,.08,3,34)(lambda i: voice(.7,110,DG,.95,.35,contour=[(0,.7),(.6,1.1),(1,1.6)],atk=.12,dist=5))
snd("brute_ready",1,.05,3,34)(lambda i: mix(.75,(0,voice(.6,58,BR,.7,.2,contour=[(0,.8),(.6,1.2),(1,1)],atk=.04,dist=4),1),(.05,clunk(400,.2,.035),.7)))
# ---------------------------------------------------------------- jogador
VO = [(520,1),(1100,.6),(2400,.3)]
snd("player_hurt",.8,.08,2,20,3)(lambda i: voice(.28,135+12*i,VO,.45,contour=[(0,1.2),(.3,1.1),(1,.7)],atk=.01,dist=1.6,sub=.1,jit=.02))
snd("player_death",.95)(lambda i: voice(1.3,140,VO,.5,contour=[(0,1.2),(.2,1.25),(1,.4)],atk=.01,dist=1.8,sub=.15,jit=.03))
def breath(d, hard): t = T(d); a = np.sin(np.pi*np.clip(t/(d*.4),0,1))**1.4*.8+np.sin(np.pi*np.clip((t-d*.48)/(d*.5),0,1))**1.2; return filt(noise(d),450,2400 if hard else 1700)*a+filt(noise(d),2500,6000)*a*(.35 if hard else .12)
snd("breath",.35,.08)(lambda i: breath(2.0,False)); snd("breath_hard",.55,.06,2,20,2)(lambda i: breath(1.05,True))
snd("heartbeat",.8,.02)(lambda i: mix(.6,(0,sweep(.2,85,42,24)*env(.2,.055,.004),1.6),(.2,sweep(.2,70,38,24)*env(.2,.05,.004),1.1)))
def step(lo, hi, dec, g, extra=None): x = mix(.22,(0,sweep(.1,130,60,40)*env(.1,.022),1.1),(0,filt(noise(.12),lo,hi)*env(.12,dec,.002),g),(.035,filt(noise(.12),lo*1.3,hi*1.2)*env(.12,dec*.8,.004),g*.45)); return x if extra is None else x+mix(.22,(0,extra,1))
snd("step_concrete",.5,.1,1.5,18,4)(lambda i: step(250,2600,.018,1.6)); snd("step_wood",.55,.1,1.5,18,3)(lambda i: step(160,1500,.02,1.2,clunk(190+20*i,.15,.022)*.8))
snd("step_metal",.55,.1,1.5,20,4)(lambda i: step(350,4000,.012,1.1,modal(.2,[f:=310+45*i,f*1.71,f*2.63,f*4.0],[.05,.04,.03,.02])*.55)); snd("step_water",.6,.12,1.5,18,3)(lambda i: mix(.4,(0,filt(noise(.35),350,4200)*env(.35,.07,.012),1.5),*[(RS.uniform(.03,.25),sweep(.05,RS.uniform(350,600),RS.uniform(900,1500),30)*env(.05,.015),.35) for _ in range(5)]))
snd("jump",.45,.08)(lambda i: filt(noise(.25),200,1400)*env(.25,.06,.02))
snd("use_medkit",.8)(lambda i: mix(.8,(0,click(1600,.07,.009),.8),(.12,filt(noise(.35),900,5000)*env(.35,.1,.04),.9),(.35,sweep(.4,420,840,4)*env(.4,.13,.03),.5)))
snd("use_potion",.8)(lambda i: mix(.9,(0,click(2400,.06,.008),.8),*[(.1+k*.06,sweep(.07,300+k*40,700+k*60,30)*env(.07,.022),.7) for k in range(6)],(.4,ring(.5,[440,660,880])*env(.5,.16,.06),.3)))
# ---------------------------------------------------------------- itens, interface
def tone(d, f, dec, w=1.0): t = T(d); return (np.sin(2*np.pi*f*t)+.35*np.sin(2*np.pi*f*2.01*t)+.12*w*np.sin(2*np.pi*f*3.98*t))*env(d,dec,.003)
snd("pickup_item",.7,.03)(lambda i: mix(.45,(0,click(1900,.05,.006),.5),(.0,tone(.3,520,.07),.7),(.08,tone(.35,780,.1),.7)))
snd("pickup_ammo",.7,.05)(lambda i: mix(.4,*[(k*.035,click(1700+k*190,.07,.01),.8) for k in range(4)],(.13,clunk(700,.15,.02),.7)))
snd("pickup_major",.9,.0)(lambda i: reverb(mix(1.5,*[(k*.11,tone(1.1,f,.34),.6) for k,f in enumerate((196,294,392,587))],(0,sweep(.8,60,110,3)*env(.8,.3,.02),1)),.9,.4))
snd("ui_click",.5,0)(lambda i: click(1800,.06,.008)); snd("ui_hover",.22,0)(lambda i: click(2900,.03,.004)); snd("ui_deny",.5,0)(lambda i: mix(.25,(0,np.sign(np.sin(2*np.pi*150*T(.09)))*.4,1),(.11,np.sign(np.sin(2*np.pi*120*T(.12)))*.4,1)))
snd("secret",.8,0)(lambda i: reverb(mix(1.3,*[(k*.13,tone(.9,f,.25),.6) for k,f in enumerate((392,466,587,784,932))]),.8,.4)); snd("checkpoint",.6,0)(lambda i: reverb(mix(.9,(0,tone(.6,330,.18),.7),(.12,tone(.7,495,.22),.7)),.6,.3)); snd("objective",.6,0)(lambda i: reverb(mix(.8,(0,tone(.5,440,.1),.6),(.1,tone(.5,440,.1),.4),(.2,tone(.6,660,.2),.6)),.6,.3))
snd("hit_normal",.45,.03)(lambda i: mix(.07,(0,click(2600,.05,.005),1),(0,filt(noise(.03),2500,9000)*env(.03,.004),.8)))
snd("hit_head",.65,.02)(lambda i: mix(.2,(0,click(3400,.06,.007),1),(0,modal(.18,[2350,3525,4700],[.05,.035,.02]),.9)))
snd("hit_kill",.65,.02)(lambda i: mix(.2,(0,clunk(520,.15,.022),1.3),(0,click(1900,.06,.008),.8)))
snd("hit_headkill",.8,.02)(lambda i: mix(.34,(0,clunk(420,.2,.03),1.4),(0,modal(.32,[1975,2960,3950,5200],[.1,.07,.05,.03]),1),(.004,filt(noise(.03),2500,11000)*env(.03,.004),1)))
# ---------------------------------------------------------------- cenário
snd("door_open",.8,.05,2,26)(lambda i: mix(.9,(0,filt(noise(.3),700,6000)*env(.3,.08,.004),1.3),(.05,filt(noise(.6),90,700)*np.sin(np.pi*T(.6)/.6),1.6),(.62,clunk(240,.25,.05),1.2)))
snd("door_close",.8,.05,2,26)(lambda i: mix(.95,(0,filt(noise(.5),90,700)*np.sin(np.pi*T(.5)/.5),1.6),(.48,clunk(200,.35,.07),1.7),(.5,filt(noise(.3),900,6000)*env(.3,.05,.002),.9)))
snd("door_locked",.7,.04,2,20)(lambda i: mix(.4,(0,clunk(300,.15,.03),1),(.12,clunk(280,.2,.03),1))); snd("door_unlock",.9,.03,2,24)(lambda i: mix(.8,(0,click(1200,.1,.014),1),(.15,clunk(350,.25,.05),1.4),(.3,filt(noise(.4),800,6000)*env(.4,.1,.01),.9)))
snd("lever_big",1,.03,3,34)(lambda i: reverb(mix(1.0,(0,modal(.4,[430,690,1040],[.05,.04,.03])*(.6+.4*np.sign(lfo_noise(.4,40))),.5),(.28,clunk(160,.45,.1),2),(.29,click(900,.12,.02),1)),.8,.35))
snd("light_buzz",.5,.1,1.5,12,2)(lambda i: filt(np.sign(np.sin(2*np.pi*120*T(.4)))*.4+noise(.4)*.4,300,5000)*(np.repeat(RS.rand(20)>.4,SR//40)[:len(T(.4))])*np.minimum(1,(.4-T(.4))/.1))
snd("pipe_burst",1,.04,4,45)(lambda i: reverb(mix(1.6,(0,clunk(140,.5,.12),2.2),(0,filt(noise(1.5),500,9000)*env(1.5,.5,.004),2.4),(0,sweep(.4,160,35,16)*env(.4,.12),1.6)),.8,.25))
snd("drip",.5,.18,1.5,14,4)(lambda i: reverb(mix(.12,(0,sweep(.08,700+130*i,1500+150*i,-10+45)*env(.08,.016,.001),1),(.03,sweep(.05,1200,1900,40)*env(.05,.01),.4)),.7,.5,500,5000))
def groan(d, f): t = T(d); ph = np.cumsum(f*(1+.18*lfo_noise(d,3)+.05*lfo_noise(d,14)))/SR; x = np.sin(2*np.pi*ph)+.6*np.sin(2*np.pi*ph*2.76+1)+.4*np.sin(2*np.pi*ph*5.4)+.3*(2*(ph*1.0%1)-1); return x*np.sin(np.pi*t/d)**1.3*(0.6+.4*np.abs(lfo_noise(d,11)))
snd("metal_groan",.8,.15,5,50,3)(lambda i: reverb(filt(groan(2.6+.5*i,72+23*i),60,2200),1.6,.6,80,1500))
snd("whale",.8,.08,10,120,2)(lambda i: reverb(np.sin(2*np.pi*np.cumsum(np.interp(T(4.2)/4.2,[0,.25,.6,1],[70+20*i,150+30*i,95,48]))/SR+1.2*np.sin(2*np.pi*3.1*T(4.2)))*np.sin(np.pi*T(4.2)/4.2)**1.2,2.6,.9,50,900))
snd("elevator_arrive",1,0,4,45)(lambda i: reverb(mix(1.6,(0,clunk(110,.7,.16),2.4),(.25,filt(noise(.9),500,6000)*env(.9,.25,.02),1),(.8,tone(.7,660,.2),.5)),.8,.3)); snd("elevator_go",1,0)(lambda i: mix(3.2,(0,clunk(130,.6,.12),1.6),(.3,filt(noise(2.9),40,400)*np.minimum(1,T(2.9)/1.2),2.2),(.3,np.sin(2*np.pi*np.cumsum(40+30*T(2.9)/2.9)/SR)*np.minimum(1,T(2.9)/1),1)))
snd("pod_hiss",.9,.03,4,40)(lambda i: filt(noise(1.2),900,9000)*np.minimum(1,T(1.2)/.05)*np.exp(-T(1.2)/.4)); snd("pod_ready",1,0,5,60)(lambda i: reverb(mix(1.5,*[(k*.28,tone(.5,f,.16),.8) for k,f in enumerate((523,523,784))],(.8,clunk(160,.5,.1),1.4)),.8,.3))
snd("pod_launch",1,0)(lambda i: mix(3.0,(0,clunk(100,.8,.18),2),(.1,filt(noise(2.9),50,900)*np.minimum(1,T(2.9)/.3)*np.exp(-T(2.9)/2),2.6),(.1,filt(noise(2.9),900,7000)*np.exp(-T(2.9)/.7),1.2)))
snd("alarm_far",.55,.02,8,70)(lambda i: reverb(filt(np.sign(np.sin(2*np.pi*np.cumsum(np.where(T(1.4)%.7<.35,392,311))/SR))*.4*np.minimum(1,(1.4-T(1.4))/.2),250,1500),1.8,.8,200,1300)); snd("distant_boom",.8,.15,10,90,2)(lambda i: reverb(mix(1.0,(0,sweep(.9,70,26,6)*env(.9,.3,.02),2),(0,filt(noise(.9),30,220)*env(.9,.3,.02),2)),1.8,.6,40,400))
# ---------------------------------------------------------------- laços (emendados por fusão cruzada)
def loop(x, f=0.5): n = int(f*SR); k = np.linspace(0,1,n); y = x[:-n].copy(); y[:n] = y[:n]*np.sqrt(k)+x[-n:]*np.sqrt(1-k); return y
def L(key, vol, fn, mn=3, mx=22): snd(key,vol,0,mn,mx,1,True)(lambda i: loop(fn()))
def drone(d, fs, seed=0): t = T(d); return sum(np.sin(2*np.pi*f*t+2*lfo_noise(d,.6))*(.7+.3*lfo_noise(d,.5))/(i+1)**.7 for i,f in enumerate(fs))
L("amb_deep",.8,lambda: filt(noise(14),25,190)*2.4*(.75+.25*lfo_noise(14,.5))+.35*drone(14,[36.7,55,73.4])+filt(noise(14),300,900)*.12)
L("amb_lab",.6,lambda: .5*drone(12,[60,120,180,240.4])+filt(noise(12),40,300)*1.2+filt(noise(12),2000,5000)*.08+.1*np.sin(2*np.pi*1975*T(12))*(.5+.5*lfo_noise(12,1)))
L("amb_flood",.7,lambda: filt(noise(12),120,1400)*(.6+.4*lfo_noise(12,1.6))*1.2+filt(noise(12),30,170)*2.2+.25*drone(12,[41,61.5]))
L("amb_menu",.8,lambda: reverb(filt(noise(22),25,150)*1.6+.55*drone(22,[55,82.4,110,164.8])*(.6+.4*lfo_noise(22,.25))+mix(22,*[(k*2.6,tone(4.5,f,1.4,0),.16) for k,f in enumerate((220,261.6,329.6,246.9,220,196,261.6,207.7))]),2.5,.5,60,1800,0))
L("generator",.8,lambda: sat(filt(np.sign(np.sin(2*np.pi*47*T(6)))*.5,30,600)+.6*np.sin(2*np.pi*94*T(6))+filt(noise(6),80,1500)*(.6+.4*np.sin(2*np.pi*11.75*T(6)))*1.6,1.2),4,30)
L("leak",.6,lambda: filt(noise(5),700,8000)*(.85+.15*lfo_noise(5,9)),2,16); L("steam",.5,lambda: filt(noise(5),1500,10000)*(.8+.2*lfo_noise(5,12)),2,14)
L("alarm",.55,lambda: filt(np.sign(np.sin(2*np.pi*np.cumsum(np.interp(T(6.5)%1.0,[0,.5,.51,1],[440,620,0,0]))/SR))*(T(6.5)%1.0<.5)*.5,250,2600),6,45); L("hum",.45,lambda: filt(np.sign(np.sin(2*np.pi*60*T(5)))*.4,60,900)+.2*np.sin(2*np.pi*240*T(5)),1.5,12); L("fire",.6,lambda: filt(noise(6),120,900)*(.7+.3*lfo_noise(6,7))+filt((RS.rand(int(6*SR))>.9993)*3.0,900,7000)*1.6,2,16)
@snd("ending_theme",.9,0)
def ending(i):
    d = 36; x = filt(noise(d),25,160)*.7; ch = [(0,(110,164.8,220,261.6)),(6,(87.3,130.8,174.6,220)),(12,(98,146.8,196,246.9)),(18,(110,164.8,246.9,329.6)),(24,(87.3,174.6,261.6,349.2)),(30,(130.8,196,261.6,392))]
    for at, fs in ch:
        q = 8.5; t = T(q); e = np.sin(np.pi*np.clip(t/q,0,1))**.8
        x = x+mix(d,*[(at,sum(np.sin(2*np.pi*f*(1+dt)*t+RS.rand()*6) for dt in (-.0025,0,.003))*e,.13) for f in fs])
    for k,(at,f) in enumerate(((2,440),(3.5,523.3),(5,493.9),(8,440),(9.5,349.2),(13,392),(14.5,493.9),(16,587.3),(20,659.3),(22,587.3),(23.5,523.3),(26,523.3),(28,698.5),(31,659.3),(32.5,784))): x = x+mix(d,(at,tone(3,f,.9,0),.2))
    x = reverb(x,3,.55,70,3000,0); t = T(len(x)/SR); return x*np.minimum(1,t/2)*np.minimum(1,(t[-1]-t+.01)/4)
# Sons novos entram sempre no fim: a semente depende da posição na lista.
BL = [(380,1),(820,.9),(1300,.4)]; creature("bloater_",BL,88,.85,.6,32)
snd("bloater_swell",1,.03,4,36)(lambda i: mix(1.0,(0,voice(.95,70,BL,.8,.9,contour=[(0,.7),(.6,1.5),(1,3.4)],atk=.05,dist=4),1),(0,sweep(.95,70,520,-1.7)*np.minimum(1,T(.95)/.7)**2,.7),(0,filt(noise(.95),300,2600)*(T(.95)/.95)**2*(.5+.5*np.sign(np.sin(2*np.pi*np.cumsum(8+34*(T(.95)/.95)**2)/SR))),1.2)))
snd("explosion_wet",1,.06,5,70,2)(lambda i: reverb(mix(1.5,(0,filt(noise(.05),700,9000)*env(.05,.012,.0002),2.4),(0,sweep(.7,120,28,12)*env(.7,.2,.001),2.6),(0,filt(noise(.9),60,1300)*env(.9,.13,.001),3),(.01,splat(.9,180,2600,3),1.6),(.1,splat(.8,300,3000,2),.8)),.8,.25,120,2400,.5))
snd("explosion",1,.05,6,95,2)(lambda i: reverb(sat(mix(2.2,(0,filt(noise(.04),1500,14000)*env(.04,.006,.0002),3),(0,sweep(1.2,95,22,8)*env(1.2,.36,.001),3),(0,filt(noise(2.0),35,900)*env(2.0,.32,.001),4.2),(0,filt(noise(.6),400,4200)*env(.6,.07,.0006),1.8),*[(RS.uniform(.12,1.1),clunk(RS.uniform(300,900),.25,.04),RS.uniform(.08,.3)) for _ in range(9)]),2.4),1.2,.35,90,2200,.7))
snd("rifle_fire",1,.02,5,95,3)(lambda i: reverb(mix(1.7,(0,gun(.07,.2,.4,.9,1.6,3800),1.1),(0,filt(noise(.02),3500,15000)*env(.02,.002,.0001),2.2),(0,sweep(.6,150,30,16)*env(.6,.18,.0006),1.6),(.18,filt(noise(1.3),200,1500)*env(1.3,.35,.06),.5)),1.1,.4,150,2800,.7))
snd("rifle_bolt_open",.95,.03,2,25,2)(lambda i: mix(.42,(0,click(1700,.06,.008),.9),(.02,clunk(820,.12,.02),.8),(.1,filt(noise(.16),1100,6500)*env(.16,.05,.03),1.1),(.25,clunk(560,.16,.03),1.2),(.255,click(1450,.08,.012),.9)))
snd("rifle_bolt_close",1,.03,2,25,2)(lambda i: mix(.4,(0,filt(noise(.12),1000,6000)*env(.12,.04,.02),1),(.1,clunk(480,.2,.035),1.4),(.105,click(1600,.08,.011),1),(.2,clunk(720,.12,.022),1.1),(.21,click(2100,.05,.007),.8)))
snd("rifle_insert",.85,.05,2,20,3)(lambda i: mix(.24,(0,filt(noise(.06),1200,6500)*env(.06,.016,.004),.7),(.05,clunk(760+50*i,.12,.02),1),(.055,click(2000,.06,.008),.9),(.09,modal(.14,[1900,3050],[.03,.02]),.3)))
snd("rifle_draw",.75)(lambda i: mix(.55,(0,filt(noise(.36),320,2600)*env(.36,.1,.07),1),(.26,clunk(420,.2,.035),.9),(.28,click(1700,.07,.01),.6)))
if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--")+1] if "--" in sys.argv else "0/1"; k, n = map(int,a.split("/")); os.makedirs(OUT,exist_ok=True); bad = []
    only = sys.argv[sys.argv.index("--")+2:] if "--" in sys.argv else []
    for j,(key,(fn,cnt)) in enumerate(S.items()):
        if j % n != k or (only and not any(key.startswith(o) for o in only)): continue
        RS.seed(1000+j)
        for i in range(cnt):
            x = norm(np.asarray(fn(i),float)); assert np.all(np.isfinite(x)), key
            with wave.open(os.path.join(OUT,f"{key}_{i}.wav"),"wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x*32767).astype("<i2").tobytes())
    if k == 0: json.dump(list(META.values()),open(os.path.join(os.path.dirname(os.path.abspath(__file__)),"Export","_sounds.json"),"w"),indent=0)
    print("SOUNDS part",k,"ok")
