"""Objetos de cenário. Base em y=0, frente em +Z. Peças Mv_* são móveis; Glass_* são translúcidas."""
import math, random
from meshlib import Model
O = (0,0); R = random.Random(11)
class Prop:
    def __init__(s, name, wuv=0.8): s.m = Model(name, "metal_trim"); s.m.ao = 0.4; s.w = wuv; s.c = {}
    def __call__(s, tex, parent=None, pos=(0,0,0), rot=(0,0,0), name=None, wuv=None):
        k = name or tex
        if k not in s.c: p = s.m.part(k, parent, pos, rot); p.tex = tex; p.grid = 1; p.wuv = wuv or s.w; s.c[k] = p
        return s.c[k]
    def box(s, tex, c, size, taper=(1,1), **k): s(tex).box(c, size, O, taper, **k); return s
    def cyl(s, tex, a, b, r0, r1=None, n=8, **k): s(tex).cyl(a, b, r0, r0 if r1 is None else r1, O, n, **k); return s
    def tube(s, tex, pts, r, n=6): s(tex).tube(pts, [r]*len(pts), O, n); return s
    def ball(s, tex, c, r, n=8, m=5): s(tex).ball(c, r, O, n, m); return s

def bed():
    p = Prop("bed"); [p.cyl("metal_trim",(x,0,z),(x,0.62 if z<0 else 0.5,z),0.022) for x in (-.42,.42) for z in (-.95,.95)]
    p.box("metal_trim",(0,.42,0),(.88,.05,1.94)); p.box("fabric",(0,.52,0),(.84,.15,1.88),bevel=.03); p.box("fabric",(0.03,.62,-.7),(.5,.09,.32),bevel=.03,r=(0,8,0)); p.box("fabric",(.04,.605,.25),(.9,.03,1.1),bevel=.01,r=(0,2,0))
    [p.tube("metal_trim",[(x,.62,-.95),(x*.8,.95,-.97),(-x*.8,.95,-.97),(-x,.62,-.95)],.018) for x in (.42,)]; [p.cyl("metal_trim",(x,.7,-.97),(x,.95,-.97),.01,n=5) for x in (-.2,0,.2)]; p.tube("metal_trim",[(.45,.45,-.5),(.45,.72,-.45),(.45,.72,.15),(.45,.45,.2)],.014); return p.m
def bunk():
    p = Prop("bunk"); [p.cyl("metal_trim",(x,0,z),(x,1.75,z),.028) for x in (-.45,.45) for z in (-.98,.98)]
    for y in (.35,1.25): p.box("metal_trim",(0,y,0),(.92,.06,1.96)); p.box("fabric",(0,y+.1,0),(.86,.14,1.88),bevel=.03); p.box("fabric",(0,y+.2,-.72),(.55,.09,.32),bevel=.03)
    p.box("leather",(.05,1.4,.35),(.9,.04,1.0),bevel=.01); [p.cyl("brass",(.47,y,.5),(.47,y,.85),.012,n=5) for y in (.6,.85,1.1)]; return p.m
def locker(open_=False):
    p = Prop("locker_open" if open_ else "locker"); p.box("wall_rust",(0,.95,-.22),(.56,1.9,.04)); [p.box("wall_rust",(x,.95,0),(.03,1.9,.46)) for x in (-.265,.265)]; [p.box("wall_rust",(0,y,0),(.56,.03,.46)) for y in (.05,1.55,1.89)]
    d = p("metal_trim",None,(-.25,0,.235),(0,-105 if open_ else 0,0),"Door"); d.box((.25,.96,0),(.49,1.82,.025),O,bevel=.006); [d.box((.25,1.62-i*.05,.015),(.3,.015,.01),O) for i in range(4)]; d.cyl((.42,.95,.01),(.42,1.05,.03),.012,.012,O,5); p.box("dark",(0,.95,-.18),(.5,1.8,.02))
    if open_: p.box("fabric",(-.08,1.15,-.05),(.2,.7,.16),bevel=.03); p.box("leather",(.1,.12,0),(.14,.12,.3),bevel=.02)
    return p.m
def shelf():
    p = Prop("shelf"); [p.box("metal_trim",(x,.95,z),(.04,1.9,.04)) for x in (-.6,.6) for z in (-.2,.2)]
    for y in (.12,.68,1.24,1.8): p.box("metal_trim",(0,y,0),(1.24,.03,.44))
    for y in (.68,1.24):
        for i in range(6): x = -.5+i*.2+R.uniform(-.03,.03); h = R.uniform(.12,.26); t = R.choice(["brass","glass","wood","wall_tile","leather"]); (p.cyl("brass" if t=="glass" else t,(x,y+.015,R.uniform(-.1,.1)),(x,y+.015+h,0),R.uniform(.035,.06),n=7) if i%2 else p.box(t,(x,y+.015+h/2,0),(.13,h,.2)))
    p.box("wood",(-.25,.3,0),(.5,.32,.36),bevel=.01); p.box("leather",(.35,.24,0),(.35,.2,.3),bevel=.03); return p.m
def desk():
    p = Prop("desk"); p.box("wood",(0,.74,0),(1.4,.05,.7),bevel=.012); p.box("wood",(-.45,.37,0),(.42,.7,.62),bevel=.01); p.box("wood",(.66,.36,0),(.05,.7,.6)); [p.box("brass",(-.45,.15+i*.22,.317),(.36,.18,.012)) for i in range(3)]; [p.cyl("dark",(-.5,.15+i*.22,.33),(-.4,.15+i*.22,.33),.009,n=5) for i in range(3)]
    p.box("fabric",(.1,.775,.05),(.3,.012,.22),r=(0,14,0)); p.box("leather",(.42,.79,-.1),(.2,.05,.27),r=(0,-20,0)); p.cyl("brass",(-.5,.765,-.18),(-.5,.78,-.18),.07); p.tube("brass",[(-.5,.77,-.18),(-.5,1.02,-.2),(-.42,1.12,-.08)],.012); p.cyl("wall_deco",(-.42,1.05,-.03),(-.41,1.15,-.1),.1,.03); p.ball("glow_warm",(-.42,1.06,-.04),.035,6,4); return p.m
def chair():
    p = Prop("chair"); [p.box("wood",(x,.22,z),(.045,.45,.045)) for x in (-.19,.19) for z in (-.19,.19)]; p.box("leather",(0,.47,0),(.45,.06,.45),bevel=.015); [p.box("wood",(x,.75,-.2),(.045,.55,.04),r=(-6,0,0)) for x in (-.19,.19)]; p.box("wood",(0,.88,-.225),(.42,.2,.03),r=(-6,0,0),bevel=.008); return p.m
def stool(): p = Prop("stool"); p.cyl("metal_trim",(0,0,0),(0,.03,0),.17); p.cyl("metal_trim",(0,0,0),(0,.44,0),.03); p.cyl("leather",(0,.42,0),(0,.5,0),.18,.17,10); return p.m
def mess_table():
    p = Prop("mess_table"); p.box("metal_trim",(0,.76,0),(2.2,.05,.85),bevel=.015); [p.box("metal_trim",(x,.38,0),(.06,.74,.5)) for x in (-.85,.85)]; [(p.box("wood",(0,.44,z),(2.1,.05,.28),bevel=.01), [p.box("metal_trim",(x,.21,z),(.05,.42,.2)) for x in (-.8,.8)]) for z in (-.72,.72)]
    p.box("brass",(-.5,.795,.15),(.36,.02,.26),r=(0,9,0)); p.cyl("brass",(.1,.785,-.1),(.1,.88,-.1),.04,n=7); p.cyl("wall_tile",(.6,.785,.1),(.6,.8,.1),.12,.13,9); return p.m
def crate():
    p = Prop("crate"); p.box("wood",(0,.45,0),(.86,.86,.86)); 
    for sx in (-1,1):
        for y in (.07,.83): p.box("wall_rust",(0,y,sx*.43),(.9,.1,.04)); p.box("wall_rust",(sx*.43,y,0),(.04,.1,.9))
        for x in (-.41,.41): p.box("wall_rust",(x,.45,sx*.43),(.09,.9,.04)); p.box("wall_rust",(sx*.43,.45,x),(.04,.9,.09))
    return p.m
def crate_small(): p = Prop("crate_small"); p.box("wood",(0,.26,0),(.56,.5,.46)); [p.box("metal_trim",(x,.26,0),(.05,.53,.49)) for x in (-.2,.2)]; return p.m
def crate_metal():
    p = Prop("crate_metal"); p.box("metal_trim",(0,.55,0),(1.5,1.06,1.0),bevel=.05); p.box("hazard",(0,.55,.5),(1.3,.16,.02)); p.box("hazard",(0,.55,-.5),(1.3,.16,.02)); [p.box("wall_rust",(x,.55,z),(.1,1.1,.1)) for x in (-.7,.7) for z in (-.45,.45)]; [p.cyl("brass",(x,.85,.5),(x,.85,.54),.05) for x in (-.4,.4)]; return p.m
def barrel():
    p = Prop("barrel"); p.cyl("wall_rust",(0,0,0),(0,.92,0),.3,n=12); [p.cyl("metal_trim",(0,y-.02,0),(0,y+.02,0),.315,n=12) for y in (.03,.32,.62,.9)]; p.cyl("dark",(.12,.92,0),(.12,.935,0),.05,n=6); p.box("hazard",(0,.47,.27),(.3,.16,.08)); return p.m
def barrel_red():
    p = Prop("barrel_red"); p.cyl("red",(0,0,0),(0,.94,0),.31,n=12); [p.cyl("metal_trim",(0,y-.02,0),(0,y+.02,0),.325,n=12) for y in (.03,.32,.64,.92)]; p.cyl("hazard",(0,.38,0),(0,.58,0),.316,n=12)
    p.cyl("glow_red",(0,.94,0),(0,.965,0),.2,n=10); p.cyl("dark",(.0,.965,0),(.0,1.0,0),.07,n=6); [p.box("glow_amber",(.318*math.sin(a),.79,.318*math.cos(a)),(.1,.1,.02),r=(0,math.degrees(a),45)) for a in (0,2.09,4.19)]; return p.m
def cylinder_gas(): p = Prop("gas"); p.cyl("wall_panel",(0,0,0),(0,1.15,0),.12,n=9); p.ball("wall_panel",(0,1.15,0),(.12,.1,.12),9,4); p.cyl("brass",(0,1.22,0),(0,1.33,0),.03,n=6); p.cyl("red",(0,1.33,0),(0,1.35,0),.06,n=7); p.cyl("hazard",(0,.75,0),(0,.86,0),.123,n=9); return p.m
def lab_tank(broken=False):
    p = Prop("lab_tank_broken" if broken else "lab_tank"); p.cyl("metal_trim",(0,0,0),(0,.35,0),.72,.62,14); p.cyl("brass",(0,.35,0),(0,.42,0),.64,.6,14); p.cyl("metal_trim",(0,2.45,0),(0,2.9,0),.6,.72,14); p.cyl("brass",(0,2.38,0),(0,2.46,0),.6,.64,14)
    [p.cyl("wall_rust",(.62*math.sin(a),.35,.62*math.cos(a)),(.62*math.sin(a),2.5,.62*math.cos(a)),.03,n=5) for a in (.8,2.35,3.9,5.5)]; p.tube("metal_trim",[(.3,2.9,0),(.3,3.2,0),(.9,3.25,-.2)],.07); p.box("metal_trim",(0,.2,.7),(.4,.26,.14),r=(-20,0,0)); p.box("screens",(0,.235,.775),(.28,.13,.02),r=(-20,0,0)); p.cyl("glow_green",(0,.42,0),(0,.44,0),.5,n=12); p.cyl("glow_green",(0,2.36,0),(0,2.38,0),.5,n=12)
    g = p("glass",name="Glass_a")
    if broken:
        for i in range(12):
            a, b = i/12*6.283, (i+1)/12*6.283; h = .5+R.random()*.7; A,B,C,D = [(.55*math.sin(q),y,.55*math.cos(q)) for q,y in ((a,.42),(b,.42),(b,h*R.uniform(.6,1.1)+.3),(a,h+.3))]; uv=[(0,0)]*4; g.quad(A,B,C,D,uv); g.quad(A,D,C,B,uv)
        p.box("glass",(.3,.44,.2),(.3,.01,.2),r=(8,30,4))
    else:
        g.cyl((0,.42,0),(0,2.38,0),.56,.56,O,14,caps=False)
        f = p("rock",name="Specimen"); f.loft([((0,.8,0),.05),((.03,1.0,.02),.14),((0,1.25,0),.19),((-.02,1.5,.0),.17),((0,1.68,.06),.12),((.01,1.8,.12),.06)],O,9); [f.tube([(.1*math.sin(a),1.0,.1*math.cos(a)),(.2*math.sin(a+.4),.8,.2*math.cos(a+.4)),(.16*math.sin(a+1),.58,.16*math.cos(a+1))],[.05,.03,.01],O,5) for a in (0,1.2,2.4,3.7,5)]; p.ball("glow_cyan",(.07,1.72,.15),.02,5,3); p.ball("glow_cyan",(-.05,1.72,.16),.02,5,3)
    return p.m
def op_table():
    p = Prop("op_table"); p.cyl("metal_trim",(0,0,0),(0,.06,0),.36,n=10); p.cyl("metal_trim",(0,0,0),(0,.78,0),.09); p.box("metal_trim",(0,.82,0),(.72,.07,1.95),bevel=.02); p.box("leather",(0,.88,0),(.66,.06,1.86),bevel=.02); p.box("leather",(0,.94,-.78),(.36,.07,.24),bevel=.02); [p.box("leather",(x,.9,z),(.05,.02,.36),r=(0,0,0)) for x in (-.36,.36) for z in (-.3,.4)]; p.box("red",(.05,.913,.1),(.35,.004,.7),r=(0,12,0))
    p.box("metal_trim",(.75,.8,-.1),(.4,.03,.55)); p.cyl("metal_trim",(.75,0,-.1),(.75,.8,-.1),.025); p.cyl("metal_trim",(.75,0,-.1),(.75,.03,-.1),.2); [p.box("brass",(.65+i*.06,.825,-.15+.05*(i%2)),(.015,.01,.2),r=(0,i*9,0)) for i in range(4)]; return p.m
def op_lamp(): p = Prop("op_lamp"); p.cyl("metal_trim",(0,0,0),(0,-.7,0),.035); p.tube("metal_trim",[(0,-.7,0),(0,-.8,.25),(0,-1.0,.3)],.03); p.cyl("metal_trim",(0,-1.12,.3),(0,-.98,.3),.36,.14,12); p.cyl("glow_warm",(0,-1.13,.3),(0,-1.12,.3),.3,n=12); return p.m
def console():
    p = Prop("console"); p.box("metal_trim",(0,.4,0),(1.7,.8,.7),(1,.8),bevel=.02); p.box("wall_panel",(0,.86,.05),(1.7,.1,.66),r=(18,0,0),bevel=.02); p.box("metal_trim",(0,1.25,-.24),(1.7,.72,.24),(1,.8),bevel=.03)
    for i in range(3): p.box("dark",(-.55+i*.55,1.28,-.12),(.48,.42,.03)); p.box("screens",(-.55+i*.55,1.28,-.1),(.42,.36,.02))
    for i in range(12): p.cyl(["glow_red","glow_amber","glow_green","brass"][i%4],(-.7+i*.127,.93,.1+.08*(i%3)),(-.7+i*.127,.955,.11+.08*(i%3)),.022,n=6)
    [p.box("brass",(-.3+i*.3,.94,.28),(.03,.1,.03),r=(20,0,0)) for i in range(3)]; p.box("brass",(0,.03,.32),(1.72,.06,.03)); return p.m
def monitor_wall():
    p = Prop("monitor_wall"); p.box("metal_trim",(0,1.1,0),(2.4,1.9,.25),bevel=.04)
    for i in range(4):
        for j in range(3): p.box("dark",(-.87+i*.58,.52+j*.58,.12),(.52,.5,.05)); (p.box("screens",(-.87+i*.58,.52+j*.58,.15),(.44,.42,.02)) if (i*3+j*5)%4 else None)
    [p.tube("dark",[(x,.2,.05),(x+.1,.05,.2),(x+.3,.02,.5)],.02,5) for x in (-.8,.3,.7)]; return p.m
def generator():
    p = Prop("generator",1.1); p.box("wall_rust",(0,.2,0),(2.6,.4,4.6),bevel=.05); p("metal_trim").cyl((0,1.45,-1.9),(0,1.45,1.3),1.05,1.05,O,16); [p("brass").cyl((0,1.45,z-.08),(0,1.45,z+.08),1.13,1.13,O,16) for z in (-1.8,-.9,0,.9)]; p("wall_rust").cyl((0,1.45,1.3),(0,1.45,1.9),1.05,.6,O,16); p("metal_trim").cyl((0,1.45,1.9),(0,1.45,2.3),.25,.25,O,10)
    [p.box("metal_trim",(x,.7,z),(.35,.7,.5)) for x in (-.8,.8) for z in (-1.4,.6)]; [p.tube("brass",[(x,2.3,-1.2),(x,2.9,-1.2),(x*2.2,3.0,-1.2),(x*2.2,3.8,-1.2)],.12,8) for x in (-.5,.5)]; p.box("wall_panel",(1.2,1.2,.2),(.3,1.0,.9),bevel=.03); p.box("screens",(1.36,1.4,.2),(.02,.3,.5)); [p.cyl("glow_amber",(1.35,1.05,-.1+i*.2),(1.37,1.05,-.1+i*.2),.05,n=8) for i in range(4)]
    r = p("brass",None,(0,1.45,2.35),(0,0,0),"Mv_Rotor"); [r.push((0,0,0),(0,0,i*60)).box((.38,0,0),(.7,.24,.05),O,r=(28,0,0)).pop() for i in range(6)]; r.cyl((0,0,-.08),(0,0,.12),.16,.1,O,10); return p.m
def boiler(): p = Prop("boiler",1.0); p.cyl("wall_rust",(0,0,0),(0,2.6,0),.8,n=14); p.ball("wall_rust",(0,2.6,0),(.8,.45,.8),14,6); [p.cyl("metal_trim",(0,y-.05,0),(0,y+.05,0),.85,n=14) for y in (.3,1.2,2.1,2.6)]; p.cyl("brass",(0,.8,.74),(0,.8,.9),.28,.24,10); p.cyl("glow_amber",(0,.8,.89),(0,.8,.91),.16,n=10); p.tube("brass",[(0,2.95,0),(0,3.5,0),(0,3.6,-1)],.14,8); [p.cyl("brass",(x,1.65,.78),(x,1.65,.86),.1,n=9) for x in (-.25,.25)]; return p.m
def pump(): p = Prop("pump"); p.box("wall_rust",(0,.12,0),(1.2,.24,.8),bevel=.03); p("wall_panel").cyl((-.35,.62,0),(.4,.62,0),.34,.34,O,12); p("brass").cyl((.4,.62,0),(.5,.62,0),.4,.4,O,12); p.tube("metal_trim",[(-.1,.9,0),(-.1,1.5,0),(-.1,1.6,-.5)],.09,8); p.cyl("red",(-.1,1.25,.16),(-.1,1.25,.19),.2,n=10); p.cyl("metal_trim",(-.1,1.25,0),(-.1,1.25,.19),.03,n=6); return p.m
def valve(): p = Prop("valve"); p.cyl("metal_trim",(0,0,-.2),(0,0,.06),.04,n=7); w = p("red",None,(0,0,.08),(0,0,0),"Mv_Wheel"); [w.cyl((.2*math.sin(i*.785),.2*math.cos(i*.785),0),(.2*math.sin(i*.785+.785),.2*math.cos(i*.785+.785),0),.02,.02,O,5) for i in range(8)]; [w.push((0,0,0),(0,0,i*60)).cyl((-.2,0,0),(.2,0,0),.012,.012,O,5).pop() for i in range(3)]; return p.m
def pipes():
    p = Prop("pipes"); 
    for x,y,r,t in ((0,0,.11,"wall_rust"),(.28,.05,.07,"brass"),(-.24,-.02,.08,"metal_trim")): p(t).cyl((x,y,-1),(x,y,1),r,r,O,8); [p("metal_trim").cyl((x,y,z-.05),(x,y,z+.05),r*1.3,r*1.3,O,8) for z in (-.94,.0)]
    [p.box("metal_trim",(0,.14,z),(.8,.04,.06)) for z in (-.5,.5)]; return p.m
def pipe_v(): p = Prop("pipe_v"); [p.cyl(t,(x,0,0),(x,3,0),r,n=8) for x,r,t in ((-.18,.09,"wall_rust"),(.08,.06,"brass"),(.25,.045,"metal_trim"))]; [p.box("metal_trim",(0,y,-.02),(.62,.06,.16)) for y in (.5,1.6,2.6)]; return p.m
def sink(): p = Prop("sink"); p.box("wall_tile",(0,.78,.05),(.55,.16,.42),bevel=.04); p.box("dark",(0,.862,.07),(.4,.005,.28)); p.cyl("wall_tile",(0,0,0),(0,.72,0),.09); p.tube("brass",[(0,.86,-.12),(0,1.02,-.12),(0,1.02,.04)],.017); p.box("metal_trim",(0,1.55,-.17),(.55,.7,.02)); p.box("glass",(0,1.55,-.155),(.48,.62,.01)); return p.m
def toilet(): p = Prop("toilet"); p.cyl("wall_tile",(0,0,.05),(0,.38,.08),.15,.22,10); p.cyl("wall_tile",(0,.38,.08),(0,.43,.08),.24,n=10); p.cyl("dark",(0,.43,.08),(0,.435,.08),.16,n=10); p.box("wall_tile",(0,.68,-.2),(.42,.42,.18),bevel=.03); return p.m
def stove(): p = Prop("stove"); p.box("metal_trim",(0,.45,0),(1.6,.9,.75),bevel=.02); p.box("dark",(-.4,.42,.38),(.6,.45,.02)); p.cyl("brass",(-.65,.68,.41),(-.15,.68,.41),.015,n=5); [p.cyl("dark",(-.5+i*.5,.9,z),(-.5+i*.5,.92,z),.13,n=9) for i in range(3) for z in (-.17,.17)]; p.cyl("brass",(-.5,.92,-.17),(-.5,1.14,-.17),.15,n=9); p.cyl("wall_rust",(.5,.92,.17),(.5,1.02,.17),.14,n=9); p.box("metal_trim",(0,2.2,-.05),(1.7,.5,.7),(.6,.7)); return p.m
def counter(): p = Prop("counter"); p.box("wall_panel",(0,.5,0),(2,1.0,.6),bevel=.015); p.box("metal_trim",(0,1.03,.04),(2.04,.06,.72),bevel=.015); p.box("brass",(0,.12,.31),(2,.05,.02)); return p.m
def column(): p = Prop("column",1.1); p.box("wall_deco",(0,.15,0),(.95,.3,.95),bevel=.03); p.box("brass",(0,.33,0),(.8,.06,.8)); p.cyl("wall_deco",(0,.36,0),(0,3.0,0),.3,n=10,smooth=False); [p.box("brass",(.29*math.sin(a),1.7,.29*math.cos(a)),(.05,2.6,.05),r=(0,math.degrees(a),0)) for a in (0,1.571,3.142,4.712)]; p.box("brass",(0,3.02,0),(.7,.06,.7)); p.box("wall_deco",(0,3.13,0),(1.0,.24,1.0),bevel=.02); p.box("brass",(0,3.3,0),(1.1,.1,1.1)); return p.m
def rib(): p = Prop("rib"); p.box("wall_rust",(0,1.6,0),(.22,3.2,.24),bevel=.02); [p.cyl("metal_trim",(0,.2+i*.35,.12),(0,.2+i*.35,.135),.022,n=6) for i in range(9)]; p.box("wall_rust",(0,.08,.04),(.36,.16,.34),bevel=.02); return p.m
def railing(): p = Prop("railing"); [p.cyl("wall_rust",(x,0,0),(x,1.05,0),.025,n=6) for x in (-1,0,1)]; [p.cyl("metal_trim" if y<1 else "brass",(-1,y,0),(1,y,0),.022 if y<1 else .03,n=6) for y in (.35,.7,1.05)]; p.box("metal_trim",(0,.06,0),(2,.1,.02)); return p.m
def lamp_wall(): p = Prop("lamp_wall"); p.box("brass",(0,0,.02),(.2,.42,.04),bevel=.01); p.box("brass",(0,-.16,.08),(.14,.05,.12)); p.cyl("glow_warm",(0,-.13,.1),(0,.16,.1),.045,.085,8); [p.box("brass",(x,.02,.1),(.012,.32,.2)) for x in (-.09,.09)]; p.box("brass",(0,.19,.1),(.22,.03,.2)); return p.m
def lamp_tube(): p = Prop("lamp_tube"); p.box("metal_trim",(0,-.05,0),(1.5,.1,.28),bevel=.02); [p.cyl("glow_warm",(-.66,-.12,z),(.66,-.12,z),.028,n=6) for z in (-.07,.07)]; [p.box("metal_trim",(x,-.12,0),(.06,.09,.24)) for x in (-.7,.7)]; return p.m
def lamp_dome(): p = Prop("lamp_dome"); p.cyl("brass",(0,0,0),(0,-.45,0),.02,n=6); p.cyl("wall_panel",(0,-.68,0),(0,-.42,0),.32,.06,12); p.ball("glow_warm",(0,-.64,0),(.12,.1,.12),8,5); p.cyl("brass",(0,-.7,0),(0,-.67,0),.33,n=12); return p.m
def lamp_cage(): p = Prop("lamp_cage"); p.cyl("metal_trim",(0,0,0),(0,0,.05),.12,n=10); p.ball("glow_red",(0,0,.1),(.07,.07,.09),8,5); [p.tube("metal_trim",[(.1*math.cos(a),.1*math.sin(a),.04),(.09*math.cos(a),.09*math.sin(a),.16),(0,0,.21)],.009,4) for a in (0,1.571,3.142,4.712)]; return p.m
def door_frame(): p = Prop("door_frame"); [(p.box("metal_trim",(x,1.3,0),(.24,2.6,.5),bevel=.03),p.box("hazard",(x*.905,1.2,0),(.03,1.6,.38))) for x in (-1.22,1.22)]; p.box("metal_trim",(0,2.7,0),(2.68,.3,.56),bevel=.04); p.box("brass",(0,2.7,.29),(1.6,.12,.02)); p.box("brass",(0,2.7,-.29),(1.6,.12,.02)); p.box("metal_trim",(0,.015,0),(2.4,.03,.5)); l = p("glow_red",name="Mv_Lamp"); [l.box((0,2.86,z),(.26,.07,.05),O) for z in (-.27,.27)]; return p.m
def door_leaf(): p = Prop("door_leaf"); p.box("wall_panel",(0,1.27,0),(1.1,2.54,.12),bevel=.02); [p.box("metal_trim",(0,y,0),(1.08,.12,.16),bevel=.01) for y in (.25,1.0,2.3)]; [p.cyl("brass",(0,1.72,z),(0,1.72,z+.02*(1 if z>0 else -1)),.24,n=12) for z in (-.07,.07)]; [p.cyl("glass",(0,1.72,z),(0,1.72,z+.008*(1 if z>0 else -1)),.17,n=12) for z in (-.088,.088)]; p.box("hazard",(0,.62,0),(1.06,.16,.135)); return p.m
def hatch_frame(): p = Prop("vent_cover"); p.box("metal_trim",(0,0,0),(.9,.9,.05),bevel=.02); [p.box("dark",(0,-.3+i*.12,.026),(.7,.05,.01)) for i in range(6)]; [p.cyl("brass",(x,y,.02),(x,y,.04),.02,n=5) for x in (-.39,.39) for y in (-.39,.39)]; return p.m
def switch_lever():
    p = Prop("switch_lever"); p.box("wall_rust",(0,1.25,.06),(.6,.9,.12),bevel=.03); p.box("hazard",(0,1.62,.125),(.5,.1,.01)); p.box("dark",(0,1.2,.125),(.12,.5,.01)); h = p("brass",None,(0,1.2,.13),(-35,0,0),"Mv_Handle"); h.cyl((0,0,0),(0,0,.34),.022,.022,O,6); h.cyl((-.11,0,.34),(.11,0,.34),.032,.032,O,7); l = p("glow_red",name="Mv_Lamp"); l.ball((.2,1.45,.14),.045,O,7,4); p.box("metal_trim",(0,.4,.05),(.14,.8,.08)); return p.m
def panel_button(): p = Prop("panel_button"); p.box("metal_trim",(0,.5,0),(.4,1.0,.35),bevel=.03); p.box("wall_panel",(0,1.05,.02),(.55,.08,.45),r=(25,0,0),bevel=.015); p.cyl("red",(0,1.08,.05),(0,1.14,.08),.07,n=9); l = p("glow_red",name="Mv_Lamp"); l.box((.17,1.13,-.02),(.07,.03,.07),O,r=(25,0,0)); p.box("screens",(-.14,1.115,-.03),(.18,.01,.14),r=(25,0,0)); return p.m
def fuse_box(): p = Prop("fuse_box"); p.box("wall_rust",(0,0,.09),(.6,.85,.18),bevel=.02); p.box("dark",(0,.05,.182),(.42,.5,.01)); [p.cyl("brass",(-.13+i*.13,-.12,.2),(-.13+i*.13,.2,.2),.03,n=6) for i in range(3)]; p.box("glow_cyan",(0,.3,.19),(.3,.03,.01)); p.box("hazard",(0,-.32,.182),(.45,.1,.01)); [p.tube("dark",[(x,.42,.09),(x*1.3,.8,.06),(x*1.2,1.4,.04)],.022,5) for x in (-.15,.1)]; return p.m
def fan(): p = Prop("fan"); [p.cyl("metal_trim",(.62*math.sin(i*.5236),.62*math.cos(i*.5236),0),(.62*math.sin(i*.5236+.5236),.62*math.cos(i*.5236+.5236),0),.07,n=5) for i in range(12)]; p.cyl("dark",(0,0,-.2),(0,0,-.18),.6,n=12); r = p("wall_rust",None,(0,0,0),(0,0,0),"Mv_Rotor"); [r.push((0,0,0),(0,0,i*90)).box((.3,0,0),(.52,.24,.02),O,(1,1),r=(26,0,0)).pop() for i in range(4)]; r.cyl((0,0,-.06),(0,0,.08),.09,.06,O,8); return p.m
def statue():
    """Mergulhador art déco segurando um farol: marco visual do saguão."""
    p = Prop("statue",1.1); p.box("wall_deco",(0,.4,0),(1.8,.8,1.8),bevel=.05); p.box("brass",(0,.84,0),(1.5,.08,1.5)); p.box("wall_deco",(0,1.02,0),(1.2,.3,1.2),bevel=.04)
    b = p("brass",name="body"); b.wuv = 0.9; [b.loft([((x,1.17,.05),.17,.24),((x,1.35,0),.15,.17),((x,2.1,0),.19,.2)],O,9) for x in (-.2,.2)]; b.loft([((0,2.0,0),.38,.26),((0,2.5,0),.36,.27),((0,3.0,0),.5,.32),((0,3.25,0),.34,.28)],O,10); b.ball((0,3.6,0),(.36,.38,.36),O,12,7); b.cyl((0,3.25,0),(0,3.35,0),.36,.36,O,12); b.cyl((0,3.6,.3),(0,3.6,.42),.19,.17,O,10); p.cyl("glow_amber",(0,3.6,.41),(0,3.6,.43),.13,n=10)
    b.tube([(.48,3.05,0),(.72,3.55,.1),(.62,4.15,.2)],[.15,.12,.09],O,8); b.tube([(-.48,3.05,0),(-.7,2.55,.05),(-.5,2.15,.25)],[.15,.12,.09],O,8); p.cyl("brass",(.62,4.15,.2),(.62,4.35,.2),.09,.16); p.cyl("glow_amber",(.62,4.35,.2),(.62,4.62,.2),.12,n=8); p.cyl("brass",(.62,4.62,.2),(.62,4.8,.2),.17,.02); return p.m
def elevator():
    p = Prop("elevator",1.0); p.box("floor_plate",(0,-.08,0),(4.4,.16,4.4)); p.box("ceiling",(0,3.1,0),(4.4,.2,4.4)); p.box("wall_panel",(0,1.5,-2.15),(4.4,3.0,.12)); [p.box("wall_panel",(x,1.5,0),(.12,3.0,4.4)) for x in (-2.15,2.15)]; [p.box("brass",(x,1.5,2.1),(.2,3.1,.2)) for x in (-2.1,2.1)]; [p.box("hazard",(0,.02,z),(4.2,.02,.2)) for z in (2.05,)]; p.box("glow_warm",(0,2.98,0),(1.6,.04,.5)); [p.cyl("brass",(-2,1,-2.0),(2,1,-2.0),.03,n=6)]; [p.cyl("wall_rust",(x,3.2,0),(x,14,0),.06,n=6) for x in (-.6,.6)]; p.box("metal_trim",(1.2,1.3,-2.05),(.5,.7,.1)); p.box("glow_green",(1.2,1.45,-1.99),(.3,.1,.02)); return p.m
def pod():
    p = Prop("pod",1.0); s = p("wall_panel",name="Shell"); s.loft([((0,-1.55,0),.55),((0,-1.35,0),1.05),((0,-.6,0),1.45),((0,.4,0),1.48),((0,1.2,0),1.15),((0,1.65,0),.55)],O,14); p.cyl("brass",(0,-.65,0),(0,-.45,0),1.52,n=14); p.cyl("brass",(0,.95,0),(0,1.1,0),1.32,n=14); p.cyl("metal_trim",(0,1.65,0),(0,1.95,0),.5,.4,10); p.ball("glow_warm",(0,2.0,0),.18,8,5)
    [p.tube("metal_trim",[(1.3*math.sin(a),-.9,1.3*math.cos(a)),(1.75*math.sin(a),-1.5,1.75*math.cos(a)),(1.8*math.sin(a),-1.95,1.8*math.cos(a))],.09,6) for a in (.785,2.356,3.927,5.498)]; [(p.cyl("brass",(1.44*math.sin(a),.25,1.44*math.cos(a)),(1.56*math.sin(a),.25,1.56*math.cos(a)),.34,n=12),p.cyl("glow_cyan",(1.55*math.sin(a),.25,1.55*math.cos(a)),(1.57*math.sin(a),.25,1.57*math.cos(a)),.24,n=12)) for a in (1.571,4.712,3.142)]
    h = p("metal_trim",None,(0,-.75,1.42),(0,0,0),"Mv_Hatch"); h.box((0,.75,.06),(1.0,1.5,.14),O,bevel=.06); h.cyl((0,1.0,.12),(0,1.0,.17),.25,.25,O,10); h.cyl((-.3,.45,.16),(.3,.45,.16),.03,.03,O,6); g = p("glow_red",name="Mv_Gauge"); return p.m
def submarine():
    p = Prop("submarine",1.6); h = p("wall_rust",name="Hull"); h.loft([((0,0,-6.4),.15),((0,0,-5.6),.75),((0,0,-3.5),1.45),((0,0,0),1.65),((0,0,3),1.6),((0,0,4.8),1.25),((0,0,5.6),.6)],O,14,'z'); [p("brass").cyl((0,0,z-.1),(0,0,z+.1),1.7,1.7,O,14) for z in (-1.6,1.4)]; p.box("wall_rust",(0,1.9,-.3),(1.1,1.3,2.4),(.8,.75),bevel=.1); p.cyl("brass",(0,2.5,.2),(0,3.5,.2),.06); p.ball("glow_warm",(0,.15,5.35),(.75,.65,.5),12,6); [p.cyl("glow_warm",(x,.35,z),(x*1.03,.35,z),.22,n=10) for x in (-1.62,1.62) for z in (-.8,.6,2.2)]; [p.box("metal_trim",c,s) for c,s in (((0,0,-5.7),(3.0,.1,.8)),((0,0,-5.7),(.1,3.0,.8)))]; r = p("brass",None,(0,0,-6.45),(0,0,0),"Mv_Rotor"); [r.push((0,0,0),(0,0,i*90)).box((.5,0,0),(.9,.35,.05),O,r=(30,0,0)).pop() for i in range(4)]; return p.m
def dressing_small():
    out = []
    def mk(n, f, w=.4): p = Prop(n,w); f(p); out.append(p.m)
    mk("bottle",lambda p:(p.cyl("glass",(0,0,0),(0,.17,0),.04,n=7),p.cyl("glass",(0,.17,0),(0,.27,0),.035,.014,7),p.cyl("brass",(0,.27,0),(0,.29,0),.017,n=6)))
    mk("can",lambda p:(p.cyl("brass",(0,0,0),(0,.12,0),.042,n=8),p.cyl("red",(0,.025,0),(0,.095,0),.0435,n=8)))
    mk("bucket",lambda p:(p.cyl("metal_trim",(0,0,0),(0,.3,0),.12,.16,9,caps=True),p.cyl("dark",(0,.3,0),(0,.303,0),.145,n=9)))
    mk("toolbox",lambda p:(p.box("red",(0,.12,0),(.46,.22,.22),bevel=.015),p.cyl("metal_trim",(-.12,.28,0),(.12,.28,0),.014,n=5),[p.cyl("metal_trim",(x,.22,0),(x,.28,0),.01,n=5) for x in (-.12,.12)]))
    mk("extinguisher",lambda p:(p.cyl("red",(0,0,0),(0,.5,0),.085,n=9),p.cyl("dark",(0,.5,0),(0,.58,0),.04,n=6),p.tube("dark",[(0,.56,.03),(.1,.48,.05),(.1,.2,.06)],.014,5)))
    mk("debris",lambda p:[(p.box(R.choice(["wall_concrete","metal_trim","wall_rust"]),(R.uniform(-.6,.6),R.uniform(.03,.12),R.uniform(-.5,.5)),(R.uniform(.1,.4),R.uniform(.05,.2),R.uniform(.1,.35)),r=(R.uniform(-20,20),R.uniform(0,90),R.uniform(-20,20)))) for _ in range(11)])
    mk("papers",lambda p:[p.box("white",(R.uniform(-.5,.5),.004+i*.0012,R.uniform(-.4,.4)),(.21,.001,.29),r=(0,R.uniform(0,90),0)) for i in range(8)])
    mk("cable",lambda p:p.tube("dark",[(0,0,0),(.05,-.4,.02),(-.02,-.85,.05),(.08,-1.2,0)],.018,5))
    mk("trolley",lambda p:([p.box("metal_trim",(0,y,0),(.75,.03,.45)) for y in (.2,.8)],[p.cyl("metal_trim",(x,.06,z),(x,.95,z),.015,n=5) for x in (-.36,.36) for z in (-.2,.2)],[p.cyl("dark",(x-.02,.05,z),(x+.02,.05,z),.05,n=7) for x in (-.36,.36) for z in (-.2,.2)],p.box("glass",(-.15,.86,0),(.1,.1,.1)),p.box("brass",(.15,.83,.05),(.25,.03,.16))),.8)
    mk("board",lambda p:(p.box("wood",(0,0,0),(1.8,.22,.05)),),.8)
    mk("iv_stand",lambda p:(p.cyl("metal_trim",(0,0,0),(0,1.9,0),.014,n=5),p.cyl("metal_trim",(0,0,0),(0,.03,0),.2,n=8),p.box("glow_cyan",(.1,1.65,0),(.12,.2,.03)),p.cyl("metal_trim",(-.14,1.88,0),(.14,1.88,0),.01,n=5)),.8)
    mk("rock_a",lambda p:p("rock").ball((0,.3,0),(1.0,.65,.8),O,9,6).jitter(.35,3,3.0),1.4); mk("rock_b",lambda p:p("rock").loft([((0,-.2,0),1.2,1.0),((.1,1.2,0),.8,.7),((0,2.6,.2),.5,.4),((.2,3.6,.1),.12,.1)],O,9).jitter(.4,7,2.0),1.4)
    mk("coral",lambda p:[p("red").tube([(0,0,0),(.12*math.sin(a),.35,.12*math.cos(a)),(.4*math.sin(a+.3),.75+.1*(i%3),.4*math.cos(a+.3))],[.06,.045,.015],O,5) for i,a in enumerate((0,1.1,2.1,3.3,4.4,5.5))]+[p.ball("glow_cyan",(.4*math.sin(a+.3),.78+.1*(i%3),.4*math.cos(a+.3)),.03,5,3) for i,a in enumerate((0,1.1,2.1,3.3,4.4,5.5))],1.0)
    mk("vent_smoker",lambda p:(p("rock").loft([((0,-.3,0),1.1),((.1,1.4,0),.6),((0,2.8,.1),.4),((.05,3.4,.1),.3)],O,9).jitter(.3,5,2.5),p.cyl("glow_amber",(.05,3.38,.1),(.05,3.42,.1),.22,n=8)),1.4)
    return out
def pickups():
    out = []
    def mk(n, f, w=.35): p = Prop(n,w); f(p); out.append(p.m)
    mk("pk_medkit",lambda p:(p.box("white",(0,.13,0),(.42,.24,.17),bevel=.02),p.box("glow_green",(0,.13,.088),(.055,.16,.006)),p.box("glow_green",(0,.13,.0885),(.16,.055,.006)),p.box("glow_green",(0,.251,0),(.16,.004,.05)),p.box("glow_green",(0,.251,0),(.05,.004,.13)),p.box("brass",(0,.27,0),(.14,.03,.03)),[p.box("brass",(x,.2,.088),(.04,.04,.01)) for x in (-.14,.14)]))
    mk("pk_potion",lambda p:(p.cyl("brass",(0,0,0),(0,.035,0),.075,n=9),p.cyl("glow_cyan",(0,.035,0),(0,.2,0),.062,n=9),p.cyl("brass",(0,.2,0),(0,.235,0),.075,.05,9),p.cyl("glass",(0,.235,0),(0,.28,0),.03,n=7),p.cyl("brass",(0,.28,0),(0,.31,0),.036,n=7),[p.cyl("brass",(.067*math.sin(a),.03,.067*math.cos(a)),(.067*math.sin(a),.21,.067*math.cos(a)),.007,n=4) for a in (0,1.571,3.142,4.712)]))
    mk("pk_ammo_revolver",lambda p:(p.box("wall_deco",(0,.07,0),(.26,.13,.17),bevel=.01),p.box("glow_amber",(0,.07,.0865),(.2,.035,.004)),[p.cyl("brass",(-.09+i*.036,.13,-.03+.06*(j)),(-.09+i*.036,.165,-.03+.06*j),.013,n=6) for i in range(6) for j in range(2)]))
    mk("pk_ammo_shotgun",lambda p:(p.box("red",(0,.07,0),(.3,.13,.2),bevel=.01),p.box("glow_amber",(0,.07,.1015),(.22,.035,.004)),[(p.cyl("red",(-.1+i*.05,.13,0),(-.1+i*.05,.19,0),.019,n=7),p.cyl("brass",(-.1+i*.05,.19,0),(-.1+i*.05,.21,0),.021,n=7)) for i in range(5)]))
    def vial(g): return lambda p:(p.cyl("brass",(0,0,0),(0,.08,0),.16,.12,10),p.cyl(g,(0,.08,0),(0,.42,0),.09,n=10),p.cyl("brass",(0,.42,0),(0,.5,0),.12,.07,10),p.cyl("metal_trim",(0,.5,0),(0,.62,0),.02,n=6),p.box("brass",(0,.62,0),(.14,.025,.04)),[p.tube("brass",[(.12*math.sin(a),.06,.12*math.cos(a)),(.135*math.sin(a),.25,.135*math.cos(a)),(.1*math.sin(a),.45,.1*math.cos(a))],.011,5) for a in (0,2.094,4.189)])
    mk("pk_levitate",vial("glow_purple")); mk("pk_freeze",vial("glow_ice"))
    mk("pk_ammo_rifle",lambda p:(p.box("wood",(0,.055,0),(.3,.1,.15),bevel=.01),p.box("glow_warm",(0,.055,.0765),(.22,.03,.004)),p.box("brass",(0,.112,0),(.24,.012,.03)),[(p.cyl("brass",(-.08+i*.08,.1,0),(-.08+i*.08,.19,0),.02,n=8),p.cyl("brass",(-.08+i*.08,.19,0),(-.08+i*.08,.24,0),.013,.003,8)) for i in range(3)]))
    return out
def corpses():
    import models_chars as C; out = []
    pose = {"corpse_sit":dict(Hips=((0,.2,0),(-14,0,0)),Spine=(12,0,6),Head=(28,10,14),UpperArmL=(10,0,-14),UpperArmR=(18,0,12),ForeArmL=(-30,0,0),ForeArmR=(-22,0,0),ThighL=(-78,-12,0),ThighR=(-74,16,0),ShinL=(18,0,0),ShinR=(52,0,0)),
            "corpse_prone":dict(Hips=((0,.13,0),(88,0,0)),Spine=(4,8,5),Head=(-14,50,0),UpperArmL=(-150,0,-25),UpperArmR=(-20,0,30),ForeArmL=(-40,0,0),ForeArmR=(-60,0,0),ThighL=(-6,0,-9),ThighR=(-24,0,18),ShinL=(6,0,0),ShinR=(46,0,0)),
            "corpse_back":dict(Hips=((0,.13,0),(-88,0,0)),Spine=(3,-6,0),Head=(-6,-38,0),UpperArmL=(12,0,-62),UpperArmR=(4,0,34),ForeArmL=(-22,0,0),ForeArmR=(-70,0,0),ThighL=(-12,0,-14),ThighR=(4,0,8),ShinL=(30,0,0),ShinR=(4,0,0))}
    for i,(n,q) in enumerate(pose.items()):
        m, _ = C.humanoid("gunner",limb=.92,skin_arm=True,chest_tile=C.C2 if i else C.C1,waist_tile=C.C1); m.name = n; m.ao = .25; h = m.by["Head"]; C.headloft(h,[((0,-.05,.02),.05,.055),((0,0,.03),.078,.088),((0,.08,.02),.09,.103),((0,.16,.0),.09,.105),((0,.215,-.005),.065,.075),((0,.24,-.005),.03,.035)])
        for s in (("L",-1),("R",1)): C.hand(m.by["Hand"+s[0]],s[1],C.SK,False)
        for k,v in q.items():
            if k == "Hips": m.by[k].pos, m.by[k].rotation = v
            else: m.by[k].rotation = v
        m.parts = [p for p in m.parts if not p.name.startswith(("Stump_","Cap_"))]; out.append(m)
    return out
def creatures():
    out = []; p = Prop("whale",5.0); m = p.m; prev = None
    secs = [(1.0,1.7),(2.3,2.6),(2.9,2.9),(2.7,2.5),(1.9,1.8),(1.1,1.1),(.5,.6)]
    for i in range(6):
        s = p("rock",prev,(0,0,0 if i==0 else -5),(0,0,0),f"Mv_S{i}"); a, b = secs[i], secs[i+1]; s.loft([((0,0,.6),a[0],a[1]),((0,0,-2.5),(a[0]+b[0])/2*1.03,(a[1]+b[1])/2*1.03),((0,0,-5.2),b[0],b[1])],O,12,'z')
        if i == 0: s.loft([((0,-.5,5.5),.3,.25),((0,-.3,4),1.0,.9),((0,0,.6),1.0,1.7)],O,12,'z')
        if i == 1: [s.loft([((sd*2.4,-1.0,-.5),.5,1.6),((sd*5.5,-2.0,-2.6),.3,1.1),((sd*7.6,-2.4,-4.6),.06,.3)],O,7,'x') for sd in (-1,1)]
        if i == 5: [s.loft([((sd*.3,0,-4.6),.15,.9),((sd*2.6,.1,-6.6),.12,.9),((sd*4.2,.2,-8.3),.04,.2)],O,7,'x') for sd in (-1,1)]
        prev = f"Mv_S{i}"
    p2 = p("glow_cyan","Mv_S0",(0,0,0),(0,0,0),"eyes"); [p2.ball((sd*.95,.1,2.6),.12,O,6,4) for sd in (-1,1)]; out.append(m)
    p = Prop("angler",3.0); prev = None
    for i,(r0,r1) in enumerate(((2.0,2.2),(2.2,1.3),(1.3,.5))):
        s = p("rock",prev,(0,0,0 if i==0 else -2.8),(0,0,0),f"Mv_S{i}"); s.loft([((0,0,1.4 if i==0 else .2),r0*.7,r0*.8),((0,0,-1.2),r0*.85,r0),((0,0,-3.0),r1*.75,r1)],O,11,'z'); prev = f"Mv_S{i}"
        if i == 0: s.loft([((0,-1.5,2.4),1.2,.22),((0,-1.6,1.0),1.5,.4),((0,-1.4,-.6),1.3,.6)],O,10,'z'); s.tube([(0,1.7,.4),(0,3.0,1.6),(0,3.0,3.4),(0,2.3,4.2)],[.14,.1,.07,.05],O,5); w = p("white","Mv_S0",(0,0,0),(0,0,0),"teeth"); [w.cyl((x,-1.45,2.2-abs(x)*.6),(x*1.05,-.5-.25*(k%2),2.4-abs(x)*.6),.07,.01,O,4) for k,x in enumerate((-1.1,-.8,-.5,-.2,.1,.4,.7,1.0))]
        if i == 2: s.loft([((0,0,-2.6),.12,.6),((0,.1,-4.2),.06,1.7)],O,8,'z')
    g = p("glow_cyan","Mv_S0",(0,0,0),(0,0,0),"lure"); g.ball((0,2.2,4.3),.3,O,8,5); [g.ball((sd*1.25,.6,1.0),.16,O,6,4) for sd in (-1,1)]; out.append(p.m); return out
def station():
    """Exterior da estação para a sequência final."""
    p = Prop("station",3.0); p.cyl("wall_panel",(0,0,0),(0,7,0),6,5.2,16); p.ball("wall_panel",(0,7,0),(5.2,3.2,5.2),16,7); p.cyl("brass",(0,4.6,0),(0,5.1,0),5.8,n=16); p.cyl("wall_rust",(0,9.6,0),(0,13,0),1.0,.6,10); p.ball("glow_red",(0,13.2,0),.4,8,5)
    for k,(x,z,h,r) in enumerate(((14,3,5,3.4),(-12,7,4,3),(-9,-12,6,3.6),(9,-13,4,2.8))):
        p.cyl("wall_rust",(x,0,z),(x,h,z),r,r*.92,12); p.ball("wall_rust",(x,h,z),(r*.92,r*.5,r*.92),12,5); d = math.hypot(x,z); p("wall_panel").cyl((x*.35,2.2,z*.35),(x*(1-r/d*.7),2.2,z*(1-r/d*.7)),1.1,1.1,O,10); [p.cyl("glow_warm",(x+r*.95*math.sin(a),h*.6,z+r*.95*math.cos(a)),(x+r*.99*math.sin(a),h*.6,z+r*.99*math.cos(a)),.35,n=8) for a in (0,1,2,3,4,5)]
    [p.cyl("glow_warm",(5.45*math.sin(a),3.2,5.45*math.cos(a)),(5.65*math.sin(a),3.2,5.65*math.cos(a)),.45,n=8) for a in [i*.6283 for i in range(10)]]; return p.m
def world_weapons():
    import models_weapons as W; out = []
    for f, n in ((W.revolver,"revolver_world"),(W.shotgun,"shotgun_world"),(W.rifle,"rifle_world")):
        m = f(); m.name = n; m.parts = [p for p in m.parts if p.tex != "hands" and not p.name.startswith("Round")]; m.by = {p.name:p for p in m.parts}; out.append(m)
    return out
ALL = [bed,bunk,locker,lambda:locker(True),shelf,desk,chair,stool,mess_table,crate,crate_small,crate_metal,barrel,barrel_red,cylinder_gas,lab_tank,lambda:lab_tank(True),op_table,op_lamp,console,monitor_wall,generator,boiler,pump,valve,pipes,pipe_v,sink,toilet,stove,counter,column,rib,railing,lamp_wall,lamp_tube,lamp_dome,lamp_cage,door_frame,door_leaf,hatch_frame,switch_lever,panel_button,fuse_box,fan,statue,elevator,pod,submarine,dressing_small,pickups,corpses,creatures,station,world_weapons]
