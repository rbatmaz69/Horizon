"""The ten player cars as somebody else drives them: the garage car, at about a third of its triangles.

Not a second model and not a decimated one. Each car's own file runs unchanged over building blocks that
spend less: boxes without their bevels, round things with fewer sides, longer steps along a shut line, and
nothing at all inside the cabin, because the glass of these is not see-through. So the shape, the lamps
and the grille are the garage car's to the millimetre, which the traffic's are not.

blender -b --factory-startup -P remote.py -- <specs> <models> [name ...] [--preview dir]
"""
import bpy, bmesh, importlib, json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True
import horizon_car as hc

OPEN = False
box, revolve, to_object, path = hc.Part.box, hc.Part.revolve, hc.Part.to_object, hc.path


def plain_box(self, c, s, mat, bevel=0.0, taper=(1, 1), rot=0.0, segments=1):
    if mat != hc.INTERIOR or OPEN:
        # The big painted ones keep a single chamfer: a mirror or a bonnet scoop is seen against the sky.
        box(self, c, s, mat, bevel if mat == hc.BODY and min(s) > 0.06 else 0.0, taper, rot, 1)


def plain_revolve(self, c, axis, profile, mats, sides=24, phase=0.0, squash=1.0):
    if len(profile) == 14:
        # A tyre: the edge at the rim, the shoulder and the tread's own edge, and none of the groove.
        profile = [profile[i] for i in (0, 2, 4, 9, 11, 13)]
    revolve(self, c, axis, profile, mats, min(sides, 16 if axis == 'x' else 14), phase, squash)


def finished(self, name, slots, sharp=32):
    if name == "Body":
        # Nothing hides the tub of an open car, so it stays.
        inside = [] if OPEN else [f for f in self.bm.faces if f.material_index == hc.INTERIOR]
        bmesh.ops.delete(self.bm, geom=inside, context='FACES')
        # What is flat needs no rows across it.
        bmesh.ops.dissolve_limit(self.bm, angle_limit=0.03, verts=self.bm.verts, edges=self.bm.edges,
                                 delimit={'MATERIAL'})
        # Unity cuts a many-sided face up in its own way and loses whole pieces doing it: a ladder went missing.
        bmesh.ops.triangulate(self.bm, faces=self.bm.faces)
    elif name == "Wheel":
        # Only the face that looks out. PrototypeSetup hangs the left-hand wheels of these mirrored.
        back = [f for f in self.bm.faces if f.calc_center_median().x < 0 and (f.material_index == 1 or max(
            v.co.yz.length for v in f.verts) < 0.8 * max(v.co.yz.length for v in self.bm.verts))]
        bmesh.ops.delete(self.bm, geom=back, context='FACES')
        # One dark disc behind it. Under a tall car the far wheels are seen from inside, and were half a tyre.
        rim = [e for e in self.bm.edges if e.is_boundary and max(v.co.x for v in e.verts) < 0]
        tyre = next(f.material_index for f in self.bm.faces
                    if max(v.co.yz.length for v in f.verts) > 0.99 * max(v.co.yz.length for v in self.bm.verts))
        for f in bmesh.ops.edgeloop_fill(self.bm, edges=rim, mat_nr=tyre)['faces']:
            f.normal_update()
            if f.normal.x > 0:
                f.normal_flip()
    return to_object(self, name, slots, sharp)


hc.Part.box, hc.Part.revolve, hc.Part.to_object = plain_box, plain_revolve, finished
hc.path = lambda points, step=0.09: path(points, max(step, 0.03) * 4)

import cockpit, kit, fastback
kit.Kit.ROW, kit.Kit.HOUSE_ROW, fastback.ROWS = 0.21, 0.65, 26
cockpit.HOLLOW = False
kit.SPLIT = True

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
    OPEN = getattr(module, 'OPEN', False)
    hc.reset()
    kit.WING = None
    body, wheel = module.build(spec), module.wheel(spec)
    hc.export([body, wheel, *([kit.WING] if kit.WING else [])], os.path.join(models, f"Remote{name}.fbx"))
    by = {}
    for p in body.data.polygons:
        by[p.material_index] = by.get(p.material_index, 0) + len(p.vertices) - 2
    print(f"[car] {name}: body {hc.triangles(body)} tris, wheel {hc.triangles(wheel)} tris, by slot {sorted(by.items())}")
    if preview:
        hc.studio(preview, "R_" + name, body, wheel, spec)
