"""The Van: a tall panel van with a short sloping nose, a sliding door and steel wheels."""
import bmesh
from horizon_car import *
from kit import Kit, wheel as kit_wheel


def build(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = Kit(spec,
            deck=[(b, 0.60), (1.7, 0.60), (2.20, 0.585), (2.5, 0.540), (2.75, 0.485), (f, 0.400)],
            roof=[(b + 0.01, 0.70), (-3.06, 1.330), (-2.97, 1.375), (-2.3, 1.392), (0.0, 1.392), (1.30, 1.380), (1.50, 1.345),
                  (2.24, 0.600)],
            tuck=[(b + 0.01, 1.17), (-2.9, 1.155), (1.4, 1.13), (2.24, 1.19)],
            cabin=(b + 0.01, 2.24), screen=(1.47, 2.24, 0.05, 0.94), rear=(-3.04, b + 0.01, 0.12, 0.80),
            sides=[(0.78, 1.90)],
            inner=lambda l: 0.86 if l < 2.0 else 0.74, under=0.8, crown=0.8, shoulder=0.82,
            nose=(0.20, 0.05), tail=(0.03, 0.0), well=0.88, arch_drop=0.02)
    k.recess(1, 0.075, 1.30, 0.190, 0.070, bevel=0.05)
    k.recess(1, 0.130, 0.42, 0.240, 0.050, x=0.88, bevel=0.06)
    k.recess(1, -0.400, 1.20, 0.13, 0.08, bevel=0.03)
    k.skin()
    k.arches(lip=0.020, width=0.055, mat=TRIM)
    k.house()

    k.lens(1, 0.88, 0.130, 0.35, 0.180, HEAD, out=-0.010, bevel=0.030)
    k.bars(1, 0.075, 1.24, 0.17, 3, TRIM, out=-0.020, thick=0.030)
    k.surround(1, 0.075, 1.26, 0.175, CHROME, out=0.000, thick=0.016)
    k.bumper(1, -0.225, 0.240, run=0.30, mat=TRIM, proud=0.060)
    k.lens(1, 0.84, -0.225, 0.20, 0.080, HEAD, out=0.072)
    k.plate(1, -0.225, out=0.072, t=0.12)
    k.cladding(-0.36, -0.20)

    # Tall lamps in the corner posts, either side of two doors.
    k.lens(-1, 1.150, 0.420, 0.110, 0.200, TAIL, out=0.004)
    k.lens(-1, 1.150, 0.265, 0.110, 0.080, REVERSE, out=0.004)
    k.lens(-1, 1.150, 0.150, 0.110, 0.120, TAIL, out=0.004)
    k.end_line(-1, [(0.012, 0.62), (0.012, -0.34)], 0.022)
    k.end_line(-1, [(1.05, 0.62), (1.05, -0.34), (0, -0.34)], 0.016)
    # The post between the two back windows leans with the glass.
    k.car.box((0, 1.02, b + 0.060), (0.110, 0.66, 0.05), BODY, bevel=0.010, rot=-0.19)
    k.plate(-1, 0.300, out=0.006)
    k.car.box((0.10, 0.10, b - 0.016), (0.035, 0.16, 0.03), TRIM, bevel=0.008)
    for h in (0.52, -0.16):
        for sg in (1, -1):
            k.car.box((sg * 1.03, h, b - 0.010), (0.10, 0.055, 0.03), TRIM, bevel=0.008)
    k.bumper(-1, -0.420, 0.170, run=0.34, mat=TRIM, proud=0.075)
    k.gate_top(0.670, 0.14)
    k.exhausts(0.042)

    k.door(1.92, 0.66, low=-0.55)
    k.handle(0.84, drop=0.16)
    # The sliding door, its rail, and the panels pressed into the sides above it.
    k.side_line([(0.60, 0.58), (-0.55, 0.58), (-0.55, -0.98), (0.60, -0.98)], 0.015)
    k.side_line([(0.44, -1.04), (0.44, -2.50)], 0.030)
    k.handle(0.42, drop=0.16)
    g = k.glasshouse
    for a, c in ((0.54, -0.94), (-1.10, -2.84)):
        k.side_line([(0.82, a), (1.24, a), (1.24, c), (0.82, c), (0.82, a)], 0.018, on=g, mat=TRIM)
    k.hood(2.27, f - 0.12)
    k.mirror(1.86, mat=TRIM, size=(0.19, 0.27, 0.10), up=0.18)
    k.wipers(2.20, 0.655, width=0.66)
    k.cap(1.18, -0.02, side=-1, r=0.070)
    k.cabin_furniture(1.86, 0.92, width=0.50)
    # A bulkhead, so the windscreen does not look down an empty tube.
    k.car.box((0, 0.98, 0.42), (2.16, 0.74, 0.03), INTERIOR)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "steel")
