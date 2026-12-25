"""Exporta modelos. blender -b --python build_models.py -- [chars|weapons|props]"""
import sys, os
H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H)
which = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else ["chars","weapons","props"]
import importlib
for w in which:
    for fn in importlib.import_module("models_"+w).ALL:
        m = fn()
        for x in (m if isinstance(m, list) else [m]): x.bake_ao(radius=getattr(x,"ao",0.3), skip=[p.name for p in x.parts if p.name.startswith(("Stump_","Cap_","Glass"))]); print("MODEL", x.name, x.save(H+"/Export"), "tris")
