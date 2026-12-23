"""Builds car models.  blender -b --factory-startup -P build.py -- <specs> <models> [car ...] [--preview dir [--inside]]

specs is the folder Tools > Horizon > Export Car Dimensions writes; models is where the FBX files go.
"""
import importlib, json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True
import horizon_car as hc
import cockpit
import kit
import indicators

args = sys.argv[sys.argv.index("--") + 1:]
preview = None
if "--preview" in args:
    i = args.index("--preview")
    preview = args[i + 1]
    del args[i:i + 2]
inside = "--inside" in args
args = [a for a in args if a != "--inside"]
specs, models, names = args[0], args[1], args[2:]
for name in names or [f[:-5] for f in sorted(os.listdir(specs)) if f.endswith(".json")]:
    module = importlib.import_module(name.lower())
    spec = json.load(open(os.path.join(specs, name + ".json")))
    hc.reset()
    kit.SPLIT, kit.WING = True, None
    body, wheel = module.build(spec), module.wheel(spec)
    lenses = indicators.add(name, body)
    if min(lenses.values()) == 0:
        print(f"[car] ERROR {name}: a corner without an indicator: {lenses}")
    driver = cockpit.Cockpit(name, cockpit.Cab.latest)
    parts, numbers = driver.build()
    cabin, steering = parts[:2]
    hc.export([body, wheel, *([kit.WING] if kit.WING else []), *parts], os.path.join(models, name + ".fbx"))
    json.dump(numbers, open(os.path.join(models, name + ".cockpit.json"), "w"), indent=1)
    lo = [min(v.co[i] for v in body.data.vertices) for i in range(3)]
    hi = [max(v.co[i] for v in body.data.vertices) for i in range(3)]
    print(f"[car] {name}: body {hc.triangles(body)} tris, wheel {hc.triangles(wheel)} tris, "
          f"x {lo[0]:.2f}..{hi[0]:.2f} l {lo[1]:.2f}..{hi[1]:.2f} h {lo[2]:.2f}..{hi[2]:.2f}")
    road, glass, up, down, rim = cockpit.view(driver, body)
    print(f"[cockpit] {name}: {hc.triangles(cabin)} tris, wheel {hc.triangles(steering)}, eye {driver.eye[1]:.2f} at {driver.eye[2]:.2f}, "
          f"cowl {driver.cowl:.2f}, road from {road:.1f} m, {glass:.0%} glass ({up:.1f} up, {down:.1f} down), rim {rim * 100:.0f} cm under the eye")
    if road > 12.0 or glass < 0.45 or rim < 0.05:
        print(f"[cockpit] ERROR {name}: the driver cannot see enough of the road.")
    if preview and inside:
        cockpit.picture(preview, name, driver, body)
    elif preview:
        hc.studio(preview, name, body, wheel, spec)
