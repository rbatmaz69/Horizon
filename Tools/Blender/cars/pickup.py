"""The Pickup: a crew cab, an open bed with a liner in it, and a face that is mostly grille."""
from horizon_car import *
from kit import Kit, wheel as kit_wheel

BED = (-3.74, -1.86)


def build(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = Kit(spec,
            deck=[(b, 0.665), (-3.0, 0.685), (-1.80, 0.685), (-1.60, 0.60), (1.2, 0.56), (1.62, 0.655), (2.3, 0.640),
                  (3.0, 0.595), (f, 0.520)],
            roof=[(-1.76, 0.50), (-1.735, 0.66), (-1.61, 1.190), (-1.52, 1.225), (-0.6, 1.262), (0.2, 1.260), (0.62, 1.235),
                  (0.72, 1.205), (1.60, 0.640)],
            tuck=[(-1.76, 1.17), (-1.5, 1.09), (0.6, 1.07), (1.60, 1.18)],
            cabin=(-1.76, 1.60), screen=(0.70, 1.60, 0.03, 0.94), rear=(-1.60, -1.745, 0.06, 0.82),
            sides=[(0.02, 1.28), (-1.44, -0.07)], pillars=[(-0.07, 0.02)],
            # The suspension leaves this body a long way off the road, so the sill comes down to meet it.
            sill=[(b, -0.40), (b + 0.4, -0.52), (-1.3, -0.60), (1.3, -0.60), (2.9, -0.60), (f, -0.52)],
            inner=lambda l: 0.93 if l < -1.80 else 0.80, under=0.55, crown=0.55, shoulder=0.80,
            nose=(0.12, 0.03), tail=(0.03, 0.0), well=0.88, arch_drop=0.05)
    # The bed stops above the wheel wells: they are part of the same solid.
    k.cut(lambda p: p.box((0, 0.56, sum(BED) / 2), (2.26, 0.56, BED[1] - BED[0]), TRIM, bevel=0.03))
    k.recess(1, 0.165, 1.60, 0.50, 0.080, bevel=0.05)
    k.recess(1, 0.190, 0.36, 0.40, 0.050, x=1.00, bevel=0.04)
    k.recess(1, -0.395, 1.30, 0.13, 0.10, bevel=0.03)
    k.skin()
    k.arches(lip=0.034, width=0.090, mat=TRIM)
    k.house()

    # Three broad bars inside a frame.
    k.surround(1, 0.165, 1.52, 0.455, CHROME, out=0.018, thick=0.052)
    k.bars(1, 0.165, 1.48, 0.42, 3, CHROME, out=-0.008, thick=0.048)
    k.bars(1, 0.165, 1.44, 0.42, 15, TRIM, out=-0.035, thick=0.012, upright=True)
    # The lamps are brackets round the end of the grille.
    k.lens(1, 1.000, 0.325, 0.27, 0.075, HEAD, out=-0.010)
    k.lens(1, 1.085, 0.190, 0.10, 0.180, HEAD, out=-0.010)
    k.lens(1, 1.000, 0.055, 0.27, 0.075, HEAD, out=-0.010)
    k.bumper(1, -0.225, 0.200, run=0.34, mat=CHROME, proud=0.100)
    k.plate(1, -0.225, out=0.116, t=0.12)
    k.bumper(1, -0.455, 0.120, run=0.30, mat=TRIM, proud=0.070)
    k.lens(1, 0.88, -0.395, 0.18, 0.075, HEAD, out=0.076)
    for sg in (1, -1):
        k.car.box((sg * 0.42, -0.385, f + 0.075), (0.07, 0.07, 0.08), CHROME, bevel=0.02)

    k.lens(-1, 1.205, 0.300, 0.150, 0.170, TAIL, out=0.004)
    k.lens(-1, 1.205, 0.160, 0.150, 0.080, REVERSE, out=0.004)
    k.lens(-1, 1.205, 0.060, 0.150, 0.090, TAIL, out=0.004)
    k.end_line(-1, [(0, 0.600), (1.09, 0.600), (1.09, -0.12), (0, -0.12)], 0.018)
    k.car.box((0, 0.500, b - 0.004), (0.34, 0.075, 0.03), TRIM, bevel=0.012)
    k.car.box((0, 0.250, b - 0.002), (1.50, 0.20, 0.02), BODY, bevel=0.010)
    k.bumper(-1, -0.255, 0.170, run=0.36, mat=CHROME, proud=0.100)
    k.plate(-1, -0.255, out=0.116, t=0.12)
    k.exhausts(0.055)

    # Bed: ribs on the floor, caps on the rails.
    for i in range(9):
        k.car.box((-0.96 + i * 0.24, 0.288, sum(BED) / 2), (0.10, 0.022, BED[1] - BED[0] - 0.08), TRIM, bevel=0.008)
    for sg in (1, -1):
        k.car.box((sg * 1.205, 0.705, sum(BED) / 2), (0.125, 0.026, BED[1] - BED[0] + 0.12), TRIM, bevel=0.010)
    # Steps, on brackets.
    k.tube([(1.20, -0.60, 1.55), (1.36, -0.665, 1.42), (1.36, -0.665, -1.42), (1.20, -0.60, -1.55)], 0.050)

    k.door(1.42, -0.03, low=-0.47)
    k.door(-0.03, -1.52, low=-0.47)
    k.handle(0.16, drop=0.14, size=(0.032, 0.036, 0.18), mat=CHROME)
    k.handle(-1.30, drop=0.14, size=(0.032, 0.036, 0.18), mat=CHROME)
    k.side_line([(0.60, -1.80), (0.10, -1.80), (-0.50, -1.80)])
    k.hood(1.64, f - 0.07)
    for sg in (1, -1):
        p, _ = k.lay.top(sg * 0.58, 2.35)
        k.car.box((sg * 0.58, p.z + 0.004, 2.35), (0.30, 0.040, 1.10), BODY, bevel=0.016, taper=(0.7, 0.92), segments=2)
    for x in (-0.55, -0.28, 0.0, 0.28, 0.55):
        k.car.box((x, 1.268, 0.52), (0.10, 0.026, 0.06), HEAD, bevel=0.008)
    k.mirror(1.16, mat=TRIM, size=(0.20, 0.26, 0.10), up=0.15)
    k.wipers(1.58, 0.682, width=0.62)
    k.cap(-2.95, 0.36, side=-1, r=0.075)
    k.cabin_furniture(1.34, 0.34, rear=(-0.98,), width=0.48)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "block")
