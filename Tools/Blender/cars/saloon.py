"""The Saloon: an upright four-door three-box with an honest square grille and clad flanks."""
from horizon_car import *
from kit import Kit, wheel as kit_wheel


def build(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = Kit(spec,
            deck=[(b, 0.38), (b + 0.10, 0.425), (-2.3, 0.445), (-1.98, 0.430), (-1.0, 0.27), (0.8, 0.27), (1.10, 0.370),
                  (1.7, 0.388), (2.2, 0.365), (f, 0.300)],
            roof=[(-1.98, 0.405), (-1.90, 0.45), (-1.52, 0.705), (-1.38, 0.748), (-0.6, 0.772), (0.0, 0.770), (0.26, 0.755),
                  (0.35, 0.732), (1.08, 0.350)],
            tuck=[(-1.98, 0.95), (-1.4, 0.85), (0.3, 0.83), (1.08, 0.94)],
            cabin=(-1.98, 1.08), screen=(0.33, 1.08, 0.03, 0.93), rear=(-1.40, -1.96, 0.05, 0.92),
            sides=[(-0.10, 0.82), (-0.98, -0.18), (-1.40, -1.03)], pillars=[(-0.18, -0.10), (-1.03, -0.98)],
            inner=0.80, under=0.75, crown=0.65, shoulder=0.82, nose=(0.08, 0.05), tail=(0.06, 0.02), frame=CHROME)
    k.recess(1, 0.075, 1.94, 0.235, 0.075, bevel=0.02)
    k.recess(1, -0.395, 1.00, 0.10, 0.08, bevel=0.02)
    k.skin()
    k.arches(lip=0.013)
    k.house()

    k.lens(1, 0.735, 0.075, 0.40, 0.185, HEAD, out=-0.016)
    k.surround(1, 0.085, 0.86, 0.225, CHROME, out=0.012, thick=0.030)
    k.bars(1, 0.085, 0.84, 0.21, 6, CHROME, out=-0.020, thick=0.008)
    k.car.box((0, 0.085, f - 0.004), (0.018, 0.21, 0.04), CHROME, bevel=0.004)
    k.bumper(1, -0.185, 0.165, run=0.36, mat=TRIM, proud=0.080, strip=CHROME)
    k.lens(1, 0.66, -0.395, 0.22, 0.065, HEAD, out=-0.012)
    k.plate(1, -0.185, out=0.098, t=0.11)
    k.cladding(-0.44, -0.17)

    # Ribbed blocks: three bands a side, the lowest one white at its inner end.
    for i in range(3):
        h = 0.200 - i * 0.075
        k.lens(-1, 0.720 if i < 2 else 0.790, h, 0.48 if i < 2 else 0.34, 0.058, TAIL, out=0.004, edge=0.012, bevel=0.008)
    k.lens(-1, 0.550, 0.050, 0.13, 0.058, REVERSE, out=0.004, edge=0.012, bevel=0.008)
    k.plate(-1, 0.125, out=0.006)
    k.car.box((0, 0.225, b - 0.004), (0.70, 0.022, 0.03), CHROME, bevel=0.006)
    k.bumper(-1, -0.155, 0.165, run=0.40, mat=TRIM, proud=0.078, strip=CHROME)
    k.exhausts(0.042)
    k.lip(b + 0.02, 0.408, 0.90, height=0.030)

    k.door(0.98, -0.14)
    k.door(-0.14, -1.06, low=k.sill(0) + 0.115)
    k.handle(0.04, mat=CHROME)
    k.handle(-0.88, mat=CHROME)
    k.hood(1.11, f - 0.05)
    k.top_line([(0, -2.05), (0.92, -2.05), (0.92, b + 0.03)])
    k.mirror(0.76)
    k.wipers(1.05, 0.392)
    k.cap(-2.24, 0.14, side=1)
    k.cabin_furniture(0.82, 0.02, rear=(-0.98,), width=0.40)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "disc")
