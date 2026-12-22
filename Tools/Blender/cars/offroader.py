"""The Offroader: a box drawn with a ruler, everything bolted on and the spare hanging off the back."""
from horizon_car import *
from kit import Kit, wheel as kit_wheel


def build(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = Kit(spec,
            deck=[(b, 0.52), (0.9, 0.52), (1.30, 0.500), (1.8, 0.495), (2.5, 0.480), (f, 0.440)],
            roof=[(b + 0.005, 0.56), (-3.02, 1.255), (-2.97, 1.292), (-2.4, 1.318), (0.0, 1.318), (0.88, 1.305), (1.00, 1.272),
                  (1.32, 0.500)],
            tuck=[(b + 0.005, 1.24), (-2.9, 1.215), (0.95, 1.205), (1.32, 1.23)],
            cabin=(b + 0.005, 1.32), screen=(0.97, 1.32, 0.10, 0.93), rear=(-3.00, b + 0.005, 0.10, 0.70),
            sides=[(0.10, 0.90), (-0.88, 0.00), (-2.76, -1.10)], pillars=[(0.00, 0.10)],
            sill=[(b, -0.44), (b + 0.4, -0.52), (-1.2, -0.54), (1.2, -0.54), (2.6, -0.52), (f, -0.46)],
            inner=lambda l: 0.90 if l < 1.25 else 0.78, under=0.45, crown=0.45, shoulder=0.84,
            nose=(0.03, 0.0), tail=(0.02, 0.0), well=0.84, arch_drop=0.05, roof_crown=0.018)
    k.recess(1, 0.120, 0.98, 0.33, 0.060, bevel=0.02)
    k.recess(1, -0.330, 1.10, 0.10, 0.08, bevel=0.02)
    k.skin()
    k.arches(lip=0.060, width=0.120, mat=TRIM)
    k.house()

    k.round_lamp(1, 0.780, 0.130, 0.150, HEAD, out=0.010, ring=TRIM)
    k.surround(1, 0.120, 0.96, 0.31, TRIM, out=0.008, thick=0.040)
    k.bars(1, 0.120, 0.92, 0.29, 3, BODY, out=-0.010, thick=0.045)
    k.bumper(1, -0.235, 0.190, run=0.24, mat=TRIM, proud=0.085, corner=0.06)
    k.plate(1, -0.235, out=0.100, t=0.12)
    k.lens(1, 0.88, -0.235, 0.20, 0.075, HEAD, out=0.100, frame=None)
    # A bar across the face, and the indicators on top of the wings.
    k.tube([(0.50, -0.22, f + 0.10), (0.50, 0.26, f + 0.12)], 0.024)
    k.tube([(-0.50, 0.20, f + 0.12), (0.50, 0.20, f + 0.12)], 0.024, mirror=False)
    for sg in (1, -1):
        k.car.box((sg * 1.10, 0.515, 2.52), (0.105, 0.050, 0.17), HEAD, bevel=0.016, taper=(0.8, 0.7))
        k.car.box((sg * 1.10, 0.492, 2.52), (0.125, 0.030, 0.19), TRIM, bevel=0.006)

    k.lens(-1, 1.110, -0.010, 0.135, 0.150, TAIL, out=0.006)
    k.lens(-1, 1.110, -0.130, 0.135, 0.070, REVERSE, out=0.006)
    k.bumper(-1, -0.300, 0.150, run=0.26, mat=TRIM, proud=0.075, corner=0.06)
    k.plate(-1, -0.300, out=0.090, t=0.11)
    k.end_line(-1, [(0, 0.50), (0.98, 0.50), (0.98, -0.20), (0, -0.20)], 0.016)
    # The spare, in a painted cover with a steel band.
    k.car.revolve((0.10, 0.265, b), 'l', [(0.40, 0.02), (0.44, -0.02), (0.44, -0.150), (0.415, -0.175), (0.30, -0.185), (0, -0.185)],
                  [TRIM, TRIM, CHROME, BODY, BODY], 28)
    for h in (0.42, 0.14):
        k.car.box((-1.00, h, b - 0.015), (0.13, 0.05, 0.04), TRIM, bevel=0.008)
    # The ladder up to the rack.
    k.car.box((-0.84, 0.62, b - 0.045), (0.022, 1.10, 0.022), TRIM, bevel=0.004)
    k.car.box((-0.60, 0.62, b - 0.045), (0.022, 1.10, 0.022), TRIM, bevel=0.004)
    for i in range(5):
        k.car.box((-0.72, 0.18 + i * 0.22, b - 0.045), (0.24, 0.022, 0.022), TRIM, bevel=0.004)
    k.gate_top(0.535, 0.12)
    k.exhausts(0.050)

    # A strip along the flank between the arches, and steps under the doors.
    k.side_line([(0.02, 1.16), (0.02, -1.14)], 0.075)
    k.side_line([(0.02, -2.46), (0.02, b + 0.12)], 0.075)
    k.car.box((1.23, -0.575, 0), (0.24, 0.045, 2.24), TRIM, bevel=0.012)
    k.car.box((-1.23, -0.575, 0), (0.24, 0.045, 2.24), TRIM, bevel=0.012)

    k.door(1.10, 0.05, low=-0.42)
    k.door(0.05, -0.98, low=-0.42)
    k.handle(0.20, drop=0.13)
    k.handle(-0.82, drop=0.13)
    for l in (1.06, 0.02):
        for h in (0.36, -0.22):
            for sg in (1, -1):
                p, _ = k.lay.side(sg, h, l)
                k.car.box((p.x, h, l), (0.036, 0.075, 0.050), BODY, bevel=0.006)
    k.hood(1.34, f - 0.05)
    k.top_line([(0.42, 1.40), (0.40, f - 0.08)], 0.020)
    # The rack.
    for x in (0.98, -0.98):
        k.car.box((x, 1.372, -0.98), (0.030, 0.030, 3.00), TRIM, bevel=0.006)
    for i in range(7):
        k.car.box((0, 1.362, -2.42 + i * 0.48), (1.96, 0.022, 0.045), TRIM, bevel=0.005)
    k.mirror(0.84, mat=TRIM, size=(0.17, 0.21, 0.08), up=0.13)
    k.wipers(1.35, 0.520, width=0.60)
    k.cap(-2.62, 0.30, side=1, r=0.070)
    k.cabin_furniture(0.98, 0.10, rear=(-0.72, -1.75), width=0.46)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "block")
