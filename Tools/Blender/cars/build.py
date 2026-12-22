"""Builds car models.  blender -b --factory-startup -P build.py -- <specs> <models> [car ...] [--preview dir]

specs is the folder Tools > Horizon > Export Car Dimensions writes; models is where the FBX files go.
"""
import importlib, json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True
import horizon_car as hc

args = sys.argv[sys.argv.index("--") + 1:]
preview = None
if "--preview" in args:
    i = args.index("--preview")
    preview = args[i + 1]
    del args[i:i + 2]
specs, models, names = args[0], args[1], args[2:]
for name in names or [f[:-5] for f in sorted(os.listdir(specs)) if f.endswith(".json")]:
    module = importlib.import_module(name.lower())
    spec = json.load(open(os.path.join(specs, name + ".json")))
    hc.reset()
    body, wheel = module.build(spec), module.wheel(spec)
    hc.export([body, wheel], os.path.join(models, name + ".fbx"))
    lo = [min(v.co[i] for v in body.data.vertices) for i in range(3)]
    hi = [max(v.co[i] for v in body.data.vertices) for i in range(3)]
    print(f"[car] {name}: body {hc.triangles(body)} tris, wheel {hc.triangles(wheel)} tris, "
          f"x {lo[0]:.2f}..{hi[0]:.2f} l {lo[1]:.2f}..{hi[1]:.2f} h {lo[2]:.2f}..{hi[2]:.2f}")
    if preview:
        hc.studio(preview, name, body, wheel, spec)
