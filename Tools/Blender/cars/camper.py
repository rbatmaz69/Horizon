"""The Camper: the van with windows all round, a round-eyed face, a bed on the roof and two boards on the bed."""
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
            sides=[(0.78, 1.90), (-0.86, 0.62), (-2.66, -1.02)],
            inner=lambda l: 0.86 if l < 2.0 else 0.74, under=0.8, crown=0.8, shoulder=0.82,
            nose=(0.20, 0.05), tail=(0.03, 0.0), well=0.88, arch_drop=0.02)
    k.skin()
    k.arches(lip=0.018, width=0.050)
    k.house()

    # A plain face with two round eyes and one bright line between them.
    k.round_lamp(1, 0.84, 0.130, 0.150, HEAD, out=-0.012)
    k.lens(1, 0.84, -0.105, 0.17, 0.060, HEAD, out=0.002)
    k.end_line(1, [(0.0, 0.130), (0.64, 0.130)], 0.030, mat=CHROME)
    k.bars(1, -0.105, 0.90, 0.10, 3, TRIM, out=0.006, thick=0.014)
    k.bumper(1, -0.290, 0.150, run=0.34, mat=CHROME, proud=0.075, strip=TRIM)
    k.plate(1, -0.290, out=0.090, t=0.12)

    k.lens(-1, 1.120, 0.330, 0.120, 0.260, TAIL, out=0.004, frame=CHROME)
    k.lens(-1, 1.120, 0.156, 0.120, 0.080, REVERSE, out=0.004, frame=CHROME)
    k.end_line(-1, [(0.98, 0.60), (0.98, -0.30), (0, -0.30)], 0.016)
    k.bumper(-1, -0.420, 0.150, run=0.34, mat=CHROME, proud=0.075, strip=TRIM)
    k.gate_top(0.670, 0.14)
    k.plate(-1, -0.190, out=0.006)
    # The spare, in a cover painted like the car.
    k.car.revolve((-0.42, 0.290, b - 0.02), 'l', [(0.335, 0.03), (0.335, -0.125), (0.29, -0.160), (0.0, -0.165)], BODY, 28)
    k.car.revolve((-0.42, 0.290, b - 0.02), 'l', [(0.11, -0.160), (0.10, -0.172), (0.0, -0.175)], CHROME, 20)
    k.exhausts(0.042)

    k.door(1.92, 0.70, low=-0.55)
    k.handle(0.84, drop=0.16, mat=CHROME)
    k.side_line([(0.60, 0.64), (-0.55, 0.64), (-0.55, -0.94), (0.60, -0.94)], 0.015)
    k.handle(0.50, drop=0.16, mat=CHROME)
    # The bright line round the waist.
    k.side_line([(0.430, 2.50), (0.430, -3.00)], 0.026, mat=CHROME)
    k.hood(2.27, f - 0.12)
    k.mirror(1.86, mat=CHROME, size=(0.17, 0.20, 0.09), up=0.16)
    k.wipers(2.20, 0.655, width=0.66)
    k.cap(-2.45, -0.02, side=1, r=0.070)

    # The bed on the roof, standing a hand clear of it on its canvas.
    k.car.box((0, 1.445, -0.95), (1.90, 0.08, 2.80), TRIM, bevel=0.01)
    k.car.box((0, 1.525, -0.95), (2.00, 0.100, 2.96), BODY, bevel=0.040, segments=2)
    for l in (-1.85, -0.05):
        k.tube([(0.0, 1.605, l), (0.86, 1.605, l), (0.90, 1.560, l)], 0.018, CHROME)
    for x, stripe in ((0.30, BODY), (-0.34, TRIM)):
        rows = []
        for i in range(17):
            u = i / 8 - 1
            half = 0.235 * (1 - abs(u) ** 2.6) + 0.012
            lift = 0.085 * max(0.0, u) ** 3
            rows.append([P(x + dx * half, 1.640 + lift + dy, -0.95 + u * 1.18)
                         for dx, dy in ((-1, 0.022), (-0.7, 0.045), (0, 0.050), (0.7, 0.045), (1, 0.022), (0.7, 0.0), (-0.7, 0.0))])
        t = Part()
        t.grid(rows, CHROME, close=True)
        bmesh.ops.recalc_face_normals(t.bm, faces=t.bm.faces)
        k.car.take(t.bm, None)
        k.car.box((x, 1.688, -1.05), (0.045, 0.012, 1.90), stripe)
    k.tube([(1.17, 1.300, 0.40), (1.17, 1.300, -2.60)], 0.050, BODY, mirror=False)

    k.cabin_furniture(1.86, 0.92, rear=(-0.60, -1.70), width=0.50)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "moon")
