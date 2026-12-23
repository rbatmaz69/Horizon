"""The Prototype: wings over the wheels, a narrow cabin between them, a fin down the back and a wing the width of the car."""
import bmesh
from horizon_car import *
from kit import Kit, wheel as kit_wheel


def build(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = Kit(spec,
            deck=[(b, 0.270), (b + 0.10, 0.310), (-2.4, 0.335), (-1.9, 0.350), (-1.0, 0.26), (0.8, 0.19), (1.29, 0.228), (1.75, 0.268),
                  (2.15, 0.228), (2.6, 0.110), (f, 0.030)],
            roof=[(-1.95, 0.365), (-1.3, 0.418), (-0.7, 0.478), (-0.1, 0.516), (0.20, 0.513), (0.33, 0.492), (1.30, 0.228)],
            tuck=[(-1.95, 0.62), (-0.9, 0.66), (0.0, 0.72), (0.33, 0.74), (1.30, 0.96)],
            cabin=(-1.95, 1.30), screen=(0.31, 1.30, 0.03, 0.94), sides=[(-0.40, 0.90)], pillars=[(-0.54, -0.40)],
            inner=0.60, under=0.8, crown=1.10, shoulder=0.80, scoop=0.080, haunch=1.0, nose=(0.26, 0.42), tail=(0.08, -0.04),
            roof_crown=0.040)
    k.recess(1, -0.250, 1.00, 0.170, 0.16, bevel=0.04)
    k.recess(1, -0.110, 0.46, 0.190, 0.090, x=0.86, bevel=0.05)
    k.recess(-1, 0.070, 2.40, 0.240, 0.070, bevel=0.03)
    k.recess(-1, -0.225, 1.90, 0.150, 0.16, bevel=0.03)
    for sg in (1, -1):
        k.cut(lambda p: p.box((sg * 1.42, -0.110, -0.86), (0.40, 0.300, 0.52), TRIM, bevel=0.05, segments=2))
    k.skin()
    k.arches(lip=0.010)
    k.house()

    for x in (0.780, 0.950):
        k.round_lamp(1, x, -0.090, 0.066, HEAD, out=-0.035, ring=TRIM)
    k.lens(1, 0.865, -0.185, 0.36, 0.022, HEAD, out=-0.020, edge=0.008, bevel=0.006)
    k.bars(1, -0.250, 0.94, 0.13, 3, TRIM, out=-0.08)
    k.bumper(1, -0.425, 0.034, run=0.34, mat=TRIM, proud=0.085)
    k.plate(1, -0.100, out=0.006, w=0.42, t=0.10)

    k.lens(-1, 1.120, 0.070, 0.070, 0.200, TAIL, out=-0.040, edge=0.012)
    k.lens(-1, 0.980, 0.070, 0.070, 0.200, TAIL, out=-0.040, edge=0.012)
    k.lens(-1, 0.905, 0.070, 0.070, 0.110, REVERSE, out=-0.040, edge=0.012)
    k.bars(-1, 0.070, 1.50, 0.20, 5, TRIM, out=-0.055, thick=0.010)
    k.plate(-1, -0.100, out=0.004, w=0.42, t=0.09)
    for x in (-0.90, -0.60, -0.30, 0.0, 0.30, 0.60, 0.90):
        k.car.box((x, -0.270, b + 0.020), (0.016, 0.200, 0.24), TRIM, bevel=0.004)
    k.exhausts(0.088, 18)
    # The fin, from behind the cabin to the wing. It belongs to the wing, and goes when another is fitted.
    fin = [(-0.70, 0.475), (-1.00, 0.560), (-2.70, 0.560), (-2.78, 0.310), (-1.90, 0.330)]
    t = Part()
    for x in (0.011, -0.011):
        face = [t.bm.verts.new(P(x, h, l)) for l, h in fin]
        t.bm.faces.new(face).material_index = BODY
    t.bm.verts.ensure_lookup_table()
    n = len(fin)
    for i in range(n):
        j = (i + 1) % n
        t.bm.faces.new([t.bm.verts[q] for q in (i, j, n + j, n + i)]).material_index = BODY
    bmesh.ops.recalc_face_normals(t.bm, faces=t.bm.faces)
    k.fin.take(t.bm, None)
    k.wing(-2.74, 0.720, 1.14, chord=0.34, stalk=0.46, plate_h=0.20, thick=0.034)

    k.door(1.10, -0.56)
    k.hood(1.33, f - 0.22)
    k.side_line([(k.sill(0) + 0.045, 1.18), (k.sill(0) + 0.045, -1.18)], 0.060)
    # Louvres over the front wheels, to let the air out again.
    for sg in (1, -1):
        for i in range(4):
            l = 1.62 + i * 0.075
            p, _ = k.lay.top(sg * 1.06, l)
            k.car.box((sg * 1.06, p.z + 0.004, l), (0.30, 0.014, 0.040), TRIM, bevel=0.004)
    k.mirror(0.94, mat=TRIM, size=(0.16, 0.080, 0.080))
    k.wipers(1.26, 0.250, width=0.46)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "lock")
