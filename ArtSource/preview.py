"""Renderiza modelos exportados para inspeção. blender -b --python preview.py -- saida.png modelo[:azimute[:elev]] ..."""
import bpy, sys, os, json, math
from mathutils import Vector, Matrix, Euler
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from meshlib import rot
import numpy as np
H = os.path.dirname(os.path.abspath(__file__)); args = sys.argv[sys.argv.index("--")+1:]; out, specs = args[0], args[1:]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
def load(name):
    d = json.load(open(f"{H}/Export/{name}.json")); mats = {}; W = {}; objs = []
    def mat(tex, em):
        if tex in mats: return mats[tex]
        m = bpy.data.materials.new(tex); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]; b.inputs["Roughness"].default_value = 0.75
        G = {"glow_warm":(1,.75,.35),"glow_red":(1,.1,.06),"glow_green":(.2,1,.5),"glow_cyan":(.1,.8,1),"glow_purple":(.6,.2,1),"glow_ice":(.6,.9,1),"glow_amber":(1,.5,.1),"dark":(.01,.01,.012),"liquid":(.1,.5,.4),"white":(.8,.8,.75),"red":(.5,.04,.03)}
        if tex in G:
            b.inputs["Base Color"].default_value = (*G[tex],1)
            if tex[:4] == "glow": b.inputs["Emission Color"].default_value = (*G[tex],1); b.inputs["Emission Strength"].default_value = 2
            mats[tex] = m; return m
        for fd in ("Characters","Environment"):
            f = f"{H}/../Assets/Art/Textures/{fd}/{tex}.png"
            if os.path.exists(f): break
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(f); t.interpolation = 'Closest'; a = nt.nodes.new("ShaderNodeVertexColor"); a.layer_name = "Col"; mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1
        nt.links.new(t.outputs[0], mx.inputs[6]); nt.links.new(a.outputs[0], mx.inputs[7]); nt.links.new(mx.outputs[2], b.inputs["Base Color"])
        if em:
            e = nt.nodes.new("ShaderNodeTexImage"); e.image = bpy.data.images.load(f.replace(tex+".png",em+".png")); e.interpolation = 'Closest'; nt.links.new(e.outputs[0], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = 3
        mats[tex] = m; return m
    for p in d["parts"]:
        R, T = rot(p["rot"]), np.array(p["pos"]); 
        if p["parent"]: PR, PT = W[p["parent"]]; R, T = PR@R, PR@T+PT
        W[p["name"]] = (R, T)
        if not p["t"] or p["name"].startswith(("Stump_","Cap_")): continue
        V = np.array(p["v"]).reshape(-1,3)@R.T+T; me = bpy.data.meshes.new(p["name"]); t = p["t"]
        me.from_pydata([(v[0],v[2],v[1]) for v in V], [], [(t[i],t[i+2],t[i+1]) for i in range(0,len(t),3)])
        uv = me.uv_layers.new(); col = me.color_attributes.new("Col","FLOAT_COLOR","CORNER")
        for l in me.loops: uv.data[l.index].uv = p["uv"][l.vertex_index*2:l.vertex_index*2+2]; k = p["c"][l.vertex_index]; col.data[l.index].color = (k,k,k,1)
        N = np.array(p["n"]).reshape(-1,3)@R.T; me.normals_split_custom_set_from_vertices([(n[0],n[2],n[1]) for n in N]); tx = p.get("tex") or d["texture"]; me.materials.append(mat(tx, d["emission"] and os.path.exists(f"{H}/../Assets/Art/Textures/Characters/{tx}_e.png") and tx+"_e")); o = bpy.data.objects.new(p["name"], me); sc.collection.objects.link(o); objs.append(o)
    return objs
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.16,0.2,0.24,1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.8
for d, e, c in ((( 50,0,35),3.2,(1,.93,.8)),((60,0,-120),2.2,(.5,.8,1))): l = bpy.data.lights.new("s",'SUN'); l.energy = e; l.color = c; o = bpy.data.objects.new("s",l); o.rotation_euler = [math.radians(x) for x in d]; sc.collection.objects.link(o)
cam = bpy.data.cameras.new("c"); cam.type = 'ORTHO'; co = bpy.data.objects.new("c",cam); sc.collection.objects.link(co); sc.camera = co; sc.view_settings.view_transform = 'Standard'
S = 420; sc.render.resolution_x = sc.render.resolution_y = S; tiles = []; cache = {}
for i, sp in enumerate(specs):
    q = sp.split(":"); az, el = float(q[1]) if len(q)>1 else 205, float(q[2]) if len(q)>2 else 12
    if q[0] not in cache: cache[q[0]] = load(q[0])
    for k, v in cache.items(): 
        for o in v: o.hide_render = k != q[0]
    P = [o.matrix_world@Vector(b) for o in cache[q[0]] for b in o.bound_box]; lo = Vector([min(p[a] for p in P) for a in range(3)]); hi = Vector([max(p[a] for p in P) for a in range(3)]); c = (lo+hi)/2; size = (hi-lo).length*0.82
    a, e = math.radians(az-90), math.radians(el); dr = Vector((math.cos(a)*math.cos(e), math.sin(a)*math.cos(e), math.sin(e))); co.location = c+dr*30; co.rotation_euler = (-dr).to_track_quat('-Z','Y').to_euler(); cam.ortho_scale = size; cam.clip_end = 100
    sc.render.filepath = f"{out}.{i}.png"; bpy.ops.render.render(write_still=True); im = bpy.data.images.load(sc.render.filepath); tiles.append(np.array(im.pixels[:]).reshape(S,S,-1)[...,:4]); os.remove(sc.render.filepath)
n = min(len(tiles),4 if len(tiles)<=8 else 6); rows = (len(tiles)+n-1)//n; sheet = np.zeros((rows*S,n*S,4)); sheet[...,3] = 1
for i,t in enumerate(tiles): y = rows-1-i//n; sheet[y*S:y*S+S,(i%n)*S:(i%n)*S+S] = t
im = bpy.data.images.new("o",n*S,rows*S); im.pixels = sheet.ravel().tolist(); im.filepath_raw = out; im.file_format = 'PNG'; im.save(); print("SAVED", out)
