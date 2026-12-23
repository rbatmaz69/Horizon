"""The Boxer: round lamps on the front wings, one line down to the back bumper, hips, and the engine under a grille."""
from horizon_car import *
from kit import Kit, wheel as kit_wheel


def build(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = Kit(spec,
            deck=[(b, 0.200), (b + 0.12, 0.290), (-2.4, 0.378), (-2.0, 0.425), (-1.2, 0.33), (0.7, 0.26), (0.96, 0.345), (1.5, 0.325),
                  (2.0, 0.280), (2.4, 0.232), (f, 0.180)],
            roof=[(-2.28, 0.402), (-1.9, 0.470), (-1.4, 0.552), (-0.8, 0.616), (-0.2, 0.646), (0.16, 0.640), (0.29, 0.614), (0.97, 0.345)],
            tuck=[(-2.28, 0.84), (-1.4, 0.80), (-0.4, 0.80), (0.25, 0.80), (0.97, 0.94)],
            cabin=(-2.28, 0.97), screen=(0.27, 0.97, 0.03, 0.93), rear=(-0.86, -1.86, 0.05, 0.94),
            sides=[(-0.46, 0.74), (-1.22, -0.54)], pillars=[(-0.54, -0.46)],
            inner=0.62, under=1.1, crown=1.30, shoulder=0.76, haunch=1.35, nose=(0.26, 0.40), tail=(0.20, 0.12), roof_crown=0.036)
    k.recess(1, -0.290, 0.92, 0.150, 0.11, bevel=0.05)
    k.recess(1, -0.290, 0.30, 0.130, 0.09, x=0.72, bevel=0.05)
    k.recess(-1, 0.085, 1.88, 0.110, 0.030, bevel=0.04)
    k.recess(-1, -0.395, 0.74, 0.090, 0.10, bevel=0.03)
    k.skin()
    k.arches(lip=0.014)
    k.house()

    k.round_lamp(1, 0.700, 0.040, 0.122, HEAD, out=0.012, ring=BODY)
    k.lens(1, 0.720, -0.200, 0.24, 0.040, HEAD, out=0.002)
    k.bars(1, -0.290, 0.86, 0.12, 3, TRIM, out=-0.05)
    k.bars(1, -0.290, 0.26, 0.10, 2, TRIM, out=-0.045, x=0.72)
    k.plate(1, -0.150, out=0.004)
    k.bumper(1, -0.445, 0.044, run=0.18, mat=TRIM, proud=0.034)

    # One red line from hip to hip, with the white in the middle of it.
    k.lens(-1, 0.585, 0.095, 0.66, 0.056, TAIL, out=-0.010)
    k.lens(-1, 0.150, 0.095, 0.19, 0.056, REVERSE, out=-0.010)
    k.plate(-1, -0.130)
    k.bumper(-1, -0.270, 0.050, run=0.26, mat=TRIM, proud=0.006)
    k.exhausts(0.080, 18)
    # The grille over the engine, and the tail that comes up behind it.
    for i in range(6):
        l = -1.98 - i * 0.062
        p, n = k.glasshouse.top(0.0, l)
        q, _ = k.lay.top(0.0, l)
        h = max(p.z if p else -9, q.z if q else -9)
        k.car.box((0, h + 0.004, l), (0.86, 0.018, 0.040), TRIM, bevel=0.005)
    k.lip(-2.52, 0.335, 0.86, height=0.115, depth=0.20, loose=True)

    k.door(0.90, -0.62)
    k.handle(-0.44, drop=0.10)
    k.hood(0.99, f - 0.16)
    k.mirror(0.68, size=(0.16, 0.105, 0.09))
    k.wipers(0.94, 0.362)
    k.cap(1.02, 0.16, side=1)
    k.side_line([(k.sill(0) + 0.055, 0.92), (k.sill(0) + 0.055, -0.90)], 0.036)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "petal")
