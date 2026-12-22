"""The Hatchback: short, upright and wide-footed, with black arches and a visor over the back glass."""
from horizon_car import *
from kit import Kit, wheel as kit_wheel


def build(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = Kit(spec,
            deck=[(b, 0.24), (-1.5, 0.28), (0.7, 0.28), (1.02, 0.375), (1.6, 0.390), (2.1, 0.365), (f, 0.300)],
            roof=[(b + 0.02, 0.28), (-2.34, 0.690), (-2.25, 0.728), (-1.7, 0.758), (-0.8, 0.772), (0.0, 0.770), (0.26, 0.755),
                  (0.35, 0.732), (1.04, 0.360)],
            tuck=[(b + 0.02, 0.96), (-2.2, 0.89), (-1.0, 0.85), (0.3, 0.83), (1.04, 0.96)],
            cabin=(b + 0.02, 1.04), screen=(0.33, 1.04, 0.03, 0.93), rear=(-2.31, b + 0.02, 0.06, 0.84),
            sides=[(-0.48, 0.78), (-1.62, -0.57)], pillars=[(-0.57, -0.48)],
            inner=0.76, under=0.8, crown=0.75, shoulder=0.80, nose=(0.11, 0.06), tail=(0.09, 0.0))
    k.recess(1, 0.085, 1.92, 0.205, 0.075, bevel=0.03)
    k.recess(1, -0.330, 1.30, 0.15, 0.10, bevel=0.03)
    k.skin()
    k.arches(lip=0.030, width=0.080, mat=TRIM)
    k.house()

    for x, r in ((0.800, 0.086), (0.590, 0.064)):
        k.round_lamp(1, x, 0.085, r, HEAD, out=-0.020)
    k.bars(1, 0.085, 0.92, 0.17, 4, TRIM, out=-0.030, thick=0.012)
    # A single bright line round the grille.
    k.surround(1, 0.085, 1.86, 0.190, CHROME, out=-0.004, thick=0.010)
    k.bumper(1, -0.165, 0.150, run=0.26, mat=TRIM, proud=0.066)
    k.bars(1, -0.330, 1.25, 0.12, 3, TRIM, out=-0.05)
    k.lens(1, 0.78, -0.330, 0.20, 0.075, HEAD, out=0.004)
    k.plate(1, -0.165, out=0.078, t=0.11)
    k.cladding(k.sill(0) + 0.045, k.sill(0) + 0.150)

    k.lens(-1, 0.840, 0.150, 0.250, 0.110, TAIL, out=0.004)
    k.lens(-1, 0.905, 0.045, 0.120, 0.060, TAIL, out=0.004)
    k.lens(-1, 0.775, 0.045, 0.120, 0.060, REVERSE, out=0.004)
    k.car.box((0, 0.100, b - 0.002), (1.36, 0.19, 0.02), TRIM, bevel=0.008)
    k.plate(-1, 0.095, out=0.010)
    k.bumper(-1, -0.170, 0.160, run=0.26, mat=TRIM, proud=0.066)
    k.gate_top(0.255, 0.10)
    k.exhausts(0.042)
    # The visor over the tailgate glass.
    k.car.box((0, 0.727, -2.375), (1.62, 0.036, 0.26), BODY, bevel=0.012, rot=0.10, segments=2)
    k.car.box((0, 0.49, -2.505), (0.50, 0.014, 0.03), TRIM, bevel=0.004)

    k.door(0.94, -0.60)
    k.handle(-0.42)
    k.hood(1.05, f - 0.05)
    k.mirror(0.72)
    k.wipers(1.01, 0.396)
    k.cap(-1.98, 0.17, side=1)
    k.tube([(0.30, 0.775, -1.90), (0.30, 0.875, -2.02)], 0.006, mirror=False)
    k.cabin_furniture(0.78, -0.14, rear=(-1.10,), width=0.41)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "five")
