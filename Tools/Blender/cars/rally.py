"""The Rally: the hatchback with its arches boxed out, four lamps across the nose, a scoop and a tall wing."""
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
            inner=0.76, under=0.7, crown=0.65, shoulder=0.80, nose=(0.11, 0.06), tail=(0.09, 0.0))
    k.recess(1, 0.085, 1.92, 0.205, 0.075, bevel=0.03)
    k.recess(1, -0.300, 1.50, 0.22, 0.12, bevel=0.03)
    k.skin()
    # Boxed arches in the car's own colour, which is what a works car had and a shopping car did not.
    k.arches(lip=0.062, width=0.110)
    k.house()

    k.lens(1, 0.78, 0.085, 0.34, 0.150, HEAD, out=-0.012)
    k.bars(1, 0.085, 1.00, 0.17, 4, TRIM, out=-0.030, thick=0.012)
    k.bars(1, -0.300, 1.45, 0.18, 4, TRIM, out=-0.05)
    # The four that see round a corner in the dark, on a bar of their own.
    k.tube([(0.80, -0.060, f + 0.035), (0.0, -0.060, f + 0.055)], 0.020, TRIM)
    for x in (0.62, 0.225):
        k.car.revolve((x, 0.055, f + 0.075), 'l', [(0.140, 0.03), (0.140, 0.0), (0.10, -0.06), (0.0, -0.09)], TRIM, 20)
        k.car.revolve((-x, 0.055, f + 0.075), 'l', [(0.140, 0.03), (0.140, 0.0), (0.10, -0.06), (0.0, -0.09)], TRIM, 20)
        k.round_lamp(1, x, 0.055, 0.125, HEAD, out=0.105, ring=TRIM)
    k.bumper(1, -0.165, 0.100, run=0.26, mat=BODY, proud=0.050)
    k.bumper(1, -0.450, 0.060, run=0.24, mat=TRIM, proud=0.075)
    k.plate(1, -0.200, out=0.060, t=0.11)
    k.cladding(k.sill(0) + 0.045, k.sill(0) + 0.110)

    k.lens(-1, 0.840, 0.150, 0.250, 0.110, TAIL, out=0.004)
    k.lens(-1, 0.905, 0.045, 0.120, 0.060, TAIL, out=0.004)
    k.lens(-1, 0.775, 0.045, 0.120, 0.060, REVERSE, out=0.004)
    k.car.box((0, 0.100, b - 0.002), (1.36, 0.19, 0.02), TRIM, bevel=0.008)
    k.plate(-1, 0.095, out=0.010)
    k.bumper(-1, -0.170, 0.160, run=0.26, mat=BODY, proud=0.060)
    k.gate_top(0.255, 0.10)
    k.exhausts(0.070, 18)
    # The wing hangs off the top of the tailgate, over the roof line and behind it.
    for sg in (1, -1):
        k.car.box((sg * 0.74, 0.770, -2.40), (0.030, 0.15, 0.34), BODY, bevel=0.010)
    k.car.box((0, 0.835, -2.46), (1.60, 0.030, 0.30), BODY, bevel=0.010, rot=0.12)
    k.car.box((0, 0.735, -2.400), (1.44, 0.024, 0.20), BODY, bevel=0.008, rot=0.08)

    # The scoop on the roof, two louvres in the bonnet and four flaps behind the wheels.
    k.car.box((0, 0.815, -0.12), (0.46, 0.075, 0.44), BODY, bevel=0.022, taper=(0.86, 0.80), segments=2)
    k.car.box((0, 0.815, 0.095), (0.36, 0.046, 0.03), TRIM, bevel=0.004)
    for sg in (1, -1):
        p, _ = k.lay.top(sg * 0.42, 1.70)
        for i in range(4):
            k.car.box((sg * 0.42, p.z + 0.008, 1.54 + i * 0.085), (0.34, 0.020, 0.040), TRIM, bevel=0.004, rot=0.25)
        for al in (k.wb, -k.wb):
            k.car.box((sg * (k.half(al) - 0.06), -0.560, al - k.arch_r - 0.045), (0.30, 0.34, 0.018), TRIM, bevel=0.004)

    k.door(0.94, -0.60)
    k.handle(-0.42)
    k.hood(1.05, f - 0.05)
    k.mirror(0.72)
    k.wipers(1.01, 0.396)
    k.cap(-1.98, 0.17, side=1)
    k.cabin_furniture(0.78, -0.14, width=0.41)
    # The cage, seen through the glass.
    k.tube([(0.76, 0.30, -0.62), (0.70, 0.690, -0.62), (0.0, 0.715, -0.62)], 0.022, CHROME)
    k.tube([(0.70, 0.690, -0.62), (0.76, 0.28, -1.70)], 0.022, CHROME)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "eight")
