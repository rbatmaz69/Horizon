"""The Compact: a short low hatchback with its roof run out flat over a chopped tail."""
from horizon_car import *
from kit import Kit, wheel as kit_wheel


def build(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = Kit(spec,
            deck=[(b, 0.31), (b + 0.09, 0.395), (-2.15, 0.420), (-1.9, 0.405), (-1.0, 0.26), (0.6, 0.26), (0.96, 0.335), (1.5, 0.335),
                  (1.95, 0.292), (2.2, 0.250), (f, 0.185)],
            roof=[(-2.22, 0.430), (-2.0, 0.466), (-1.2, 0.556), (-0.6, 0.600), (0.0, 0.608), (0.17, 0.602), (0.28, 0.578), (0.97, 0.335)],
            tuck=[(-2.22, 0.92), (-1.2, 0.85), (0.2, 0.82), (0.97, 0.97)],
            cabin=(-2.22, 0.97), screen=(0.26, 0.97, 0.03, 0.93), rear=(-1.22, -2.20, 0.05, 0.92),
            sides=[(-0.46, 0.74), (-1.12, -0.55)], pillars=[(-0.55, -0.46)],
            inner=0.72, under=0.95, crown=0.95, shoulder=0.785, nose=(0.16, 0.08), tail=(0.08, 0.02),
            # Flat until close behind the back wheel: there is not much car after it.
            sill=[(b, -0.50), (b + 0.14, -0.58), (b + 0.30, -0.632), (f - 0.36, -0.632), (f - 0.12, -0.60), (f, -0.55)])
    k.recess(1, 0.060, 1.80, 0.110, 0.075, bevel=0.03)
    k.recess(1, -0.290, 1.06, 0.170, 0.12, bevel=0.05)
    k.recess(1, -0.285, 0.26, 0.110, 0.08, x=0.74, bevel=0.03)
    k.recess(-1, 0.105, 1.92, 0.190, 0.035, bevel=0.03)
    k.skin()
    k.arches(lip=0.012)
    k.house()

    k.lens(1, 0.655, 0.060, 0.44, 0.076, HEAD, out=-0.022)
    k.bars(1, 0.060, 0.82, 0.08, 2, TRIM, out=-0.03)
    k.bars(1, -0.290, 1.00, 0.14, 3, TRIM, out=-0.05)
    k.lens(1, 0.74, -0.285, 0.19, 0.060, HEAD, out=-0.030)
    k.plate(1, -0.130, out=0.004)
    k.bumper(1, -0.440, 0.050, run=0.20, mat=TRIM, proud=0.036)

    k.lens(-1, 0.700, 0.105, 0.44, 0.140, TAIL, out=-0.018)
    k.lens(-1, 0.405, 0.105, 0.14, 0.140, REVERSE, out=-0.018)
    k.car.box((0, 0.105, b + 0.012), (0.60, 0.150, 0.03), TRIM, bevel=0.008)
    # The second window, standing up in the tail.
    k.car.box((0, 0.268, b + 0.006), (1.46, 0.085, 0.022), GLASS, bevel=0.008)
    k.plate(-1, -0.140, out=0.004)
    k.bumper(-1, -0.300, 0.050, run=0.28, mat=TRIM, proud=0.006)
    k.exhausts(0.062, 16)
    k.lip(b + 0.05, 0.395, 0.84, height=0.075, depth=0.18, loose=True)

    k.door(0.90, -0.60)
    k.handle(-0.42)
    k.hood(0.99, f - 0.09)
    k.side_line([(k.sill(0) + 0.055, 0.92), (k.sill(0) + 0.055, -0.92)], 0.040)
    k.mirror(0.68)
    k.wipers(0.94, 0.352)
    k.cap(-1.85, 0.12)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "three")
