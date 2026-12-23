"""The Supersport: a wedge with the cabin at the front of it and ten cylinders under glass behind."""
from horizon_car import *
from kit import Kit, wheel as kit_wheel


def build(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = Kit(spec,
            deck=[(b, 0.300), (b + 0.10, 0.345), (-2.3, 0.372), (-1.75, 0.390), (-1.0, 0.28), (0.8, 0.20), (1.19, 0.240), (1.7, 0.250),
                  (2.1, 0.212), (2.5, 0.135), (f, 0.040)],
            roof=[(-1.80, 0.405), (-1.2, 0.462), (-0.6, 0.506), (-0.1, 0.522), (0.18, 0.516), (0.31, 0.494), (1.20, 0.240)],
            tuck=[(-1.80, 1.00), (-0.9, 0.88), (0.2, 0.85), (1.20, 1.08)],
            cabin=(-1.80, 1.20), screen=(0.29, 1.20, 0.03, 0.94), rear=(-0.72, -1.78, 0.06, 0.92),
            sides=[(-0.44, 0.92)], pillars=[(-0.62, -0.44)],
            inner=0.70, under=0.8, crown=0.80, shoulder=0.80, scoop=0.045, haunch=1.1, nose=(0.30, 0.34), tail=(0.10, -0.06),
            roof_crown=0.020)
    k.recess(1, -0.255, 0.60, 0.200, 0.14, x=0.66, bevel=0.04)
    k.recess(-1, 0.115, 2.26, 0.160, 0.055, bevel=0.03)
    k.recess(-1, -0.255, 1.60, 0.170, 0.12, bevel=0.03)
    # The mouths the engine breathes through, ahead of the back wheels.
    for sg in (1, -1):
        k.cut(lambda p: p.box((sg * 1.40, -0.070, -0.82), (0.36, 0.270, 0.40), TRIM, bevel=0.05, segments=2))
    k.skin()
    k.arches(lip=0.012)
    k.house()

    k.lens(1, 0.800, -0.040, 0.44, 0.052, HEAD, out=-0.004)
    k.lens(1, 0.800, -0.118, 0.34, 0.022, HEAD, out=0.002, edge=0.008, bevel=0.006)
    for x in (0.66,):
        k.bars(1, -0.255, 0.56, 0.16, 3, TRIM, out=-0.06, x=x)
    k.plate(1, -0.235, out=0.006, w=0.46)
    k.bumper(1, -0.420, 0.040, run=0.26, mat=TRIM, proud=0.070)

    k.lens(-1, 0.840, 0.130, 0.54, 0.042, TAIL, out=-0.030)
    k.lens(-1, 0.980, 0.076, 0.24, 0.030, TAIL, out=-0.030, edge=0.008)
    k.lens(-1, 0.475, 0.130, 0.18, 0.042, REVERSE, out=-0.030)
    k.bars(-1, 0.115, 2.10, 0.13, 4, TRIM, out=-0.045, thick=0.010)
    k.plate(-1, -0.075, out=0.002)
    k.bumper(-1, -0.375, 0.050, run=0.20, mat=TRIM, proud=0.020)
    for x in (-0.60, -0.30, 0.0, 0.30, 0.60):
        k.car.box((x, -0.300, b - 0.010), (0.016, 0.170, 0.22), TRIM, bevel=0.004)
    k.exhausts(0.094, 20)
    k.lip(b + 0.05, 0.335, 1.06, height=0.060, depth=0.20, mat=TRIM, loose=True)

    k.door(1.02, -0.58)
    k.hood(1.23, f - 0.16)
    k.top_line([(0.62, -1.82), (0.72, -2.2), (0.66, b + 0.10)])
    k.side_line([(k.sill(0) + 0.045, 1.08), (k.sill(0) + 0.045, -1.08)], 0.056)
    k.mirror(0.88, mat=TRIM, size=(0.17, 0.085, 0.085))
    k.wipers(1.16, 0.262)
    # Three slats over the glass the engine lies under.
    for l in (-1.10, -1.33, -1.56):
        p, _ = k.glasshouse.top(0.0, l)
        k.car.box((0, p.z + 0.012, l), (1.10, 0.014, 0.085), TRIM, bevel=0.005, rot=-0.06)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "y")
