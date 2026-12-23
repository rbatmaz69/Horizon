"""The Roadster: a small open car with a long nose, round lamps, wire wheels and the hood folded behind the seats."""
import bmesh
from horizon_car import *
import cockpit
from kit import Kit, wheel as kit_wheel

OPEN = True


def build(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = Kit(spec,
            deck=[(b, 0.17), (b + 0.15, 0.235), (-2.0, 0.275), (-1.4, 0.290), (-1.0, 0.285), (0.7, 0.285), (1.2, 0.290), (1.8, 0.275),
                  (2.25, 0.230), (f, 0.130)],
            roof=[(0.12, 0.560), (0.20, 0.555), (0.30, 0.525), (0.80, 0.285)],
            tuck=[(0.12, 0.74), (0.80, 0.86)],
            cabin=(0.12, 0.80), screen=(0.22, 0.80, 0.06, 0.92), sides=[(0.20, 0.66)],
            inner=0.66, under=0.9, crown=1.25, shoulder=0.74, scoop=0.022, haunch=1.3,
            nose=(0.26, 0.05), tail=(0.20, 0.03), frame=CHROME, seats=(-1.12, 0.80))
    # The place for two, let into the top of the car. The garage's car has a cockpit that makes its own.
    plain = not cockpit.HOLLOW
    if plain:
        k.cut(lambda p: p.box((0, 0.20, -0.42), (1.46, 0.86, 1.30), INTERIOR, bevel=0.06, segments=2))
    k.recess(1, -0.075, 1.02, 0.20, 0.10, bevel=0.08)
    k.skin()
    k.arches(lip=0.012)
    k.house()

    for i in range(13):
        k.car.box((-0.45 + i * 0.075, -0.075, f - 0.045), (0.012, 0.185, 0.03), CHROME, bevel=0.003)
    k.surround(1, -0.075, 1.02, 0.205, CHROME, out=0.004, thick=0.018)
    k.round_lamp(1, 0.620, 0.020, 0.112, HEAD, out=0.020)
    k.lens(1, 0.640, -0.150, 0.13, 0.055, HEAD, out=0.010, frame=CHROME)
    k.bumper(1, -0.255, 0.070, run=0.24, mat=CHROME, proud=0.070)
    for x in (0.36, -0.36):
        k.car.box((x, -0.240, f + 0.078), (0.045, 0.15, 0.04), CHROME, bevel=0.012)
    k.plate(1, -0.345, out=0.030, t=0.10)

    k.round_lamp(-1, 0.625, 0.000, 0.066, TAIL, out=0.006)
    k.round_lamp(-1, 0.625, -0.113, 0.042, REVERSE, out=0.006)
    k.plate(-1, -0.080, out=0.008)
    k.bumper(-1, -0.255, 0.070, run=0.24, mat=CHROME, proud=0.070)
    k.exhausts(0.045)

    k.door(0.62, -0.72)
    k.handle(-0.52, drop=0.09, mat=CHROME)
    k.hood(0.88, f - 0.20)
    k.top_line([(0, -1.42), (0.62, -1.42), (0.55, b + 0.12)])
    k.side_line([(k.sill(0) + 0.045, 0.95), (k.sill(0) + 0.045, -0.95)], 0.030, mat=CHROME)
    # A bright line down the middle of the nose.
    k.top_line([(0.004, 0.90), (0.004, f - 0.10)], 0.016, mat=CHROME)
    k.mirror(0.56, mat=CHROME, size=(0.13, 0.085, 0.06), up=0.075)
    k.wipers(0.84, 0.300, width=0.42)
    k.cap(-1.75, 0.10, side=-1, mat=CHROME)

    # The hood, folded, and the padded edge round the hole.
    k.car.box((0, 0.300, -1.20), (1.44, 0.115, 0.34), TRIM, bevel=0.045, segments=2)
    k.car.box((0, 0.345, -1.13), (1.38, 0.060, 0.14), TRIM, bevel=0.025, segments=2)
    k.tube([(0.735, 0.292, 0.20), (0.745, 0.290, -0.40), (0.735, 0.300, -1.02)], 0.022, TRIM)
    for x in (0.36, -0.36):
        k.tube([(x - 0.19, 0.27, -1.00), (x - 0.18, 0.43, -1.02), (x - 0.10, 0.490, -1.03), (x + 0.10, 0.490, -1.03),
                (x + 0.18, 0.43, -1.02), (x + 0.19, 0.27, -1.00)], 0.020, CHROME, mirror=False)

    if plain:
        k.car.box((0, 0.215, 0.24), (1.40, 0.13, 0.24), INTERIOR, bevel=0.03, segments=2)
        for x in (0.36, -0.36):
            k.car.box((x, -0.085, -0.40), (0.54, 0.14, 0.54), TRIM, bevel=0.045, segments=2)
            k.car.box((x, 0.120, -0.74), (0.52, 0.48, 0.14), TRIM, bevel=0.050, rot=0.20, segments=2)
        k.car.box((0, -0.04, -0.30), (0.16, 0.16, 0.90), INTERIOR, bevel=0.03)
        c, R, r, n, m, tilt = P(-0.36, 0.235, 0.03), 0.165, 0.014, 16, 5, math.radians(62)
        rows = []
        for i in range(n + 1):
            a = 2 * math.pi * i / n
            rows.append([c + P((R + r * math.cos(t)) * math.cos(a),
                               (R + r * math.cos(t)) * math.sin(a) * math.sin(tilt) + r * math.sin(t) * math.cos(tilt),
                               (R + r * math.cos(t)) * math.sin(a) * math.cos(tilt) - r * math.sin(t) * math.sin(tilt))
                         for t in [2 * math.pi * q / m for q in range(m + 1)]])
        k.car.grid(rows, TRIM)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "wire")
