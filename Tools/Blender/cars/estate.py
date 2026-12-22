"""The Estate: a long roof with rails on it, glass to the back and lamps standing in the corners."""
from horizon_car import *
from kit import Kit, wheel as kit_wheel


def build(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = Kit(spec,
            deck=[(b, 0.29), (-2.0, 0.30), (0.8, 0.27), (1.12, 0.345), (1.75, 0.360), (2.4, 0.345), (f, 0.300)],
            roof=[(b + 0.02, 0.33), (-2.78, 0.800), (-2.70, 0.838), (-2.2, 0.856), (-1.4, 0.855), (-0.6, 0.822), (0.0, 0.800),
                  (0.26, 0.778), (0.35, 0.752), (1.10, 0.345)],
            tuck=[(b + 0.02, 0.90), (-2.7, 0.86), (-1.4, 0.84), (0.3, 0.80), (1.10, 0.94)],
            cabin=(b + 0.02, 1.10), screen=(0.33, 1.10, 0.03, 0.93), rear=(-2.76, b + 0.02, 0.06, 0.86),
            sides=[(-0.14, 0.84), (-1.12, -0.22), (-2.60, -1.20)], pillars=[(-0.22, -0.14), (-1.20, -1.12)],
            inner=0.78, under=0.85, crown=0.8, shoulder=0.80, nose=(0.09, 0.05), tail=(0.05, 0.0))
    k.recess(1, 0.065, 1.92, 0.215, 0.075, bevel=0.025)
    k.recess(1, -0.385, 1.20, 0.11, 0.08, bevel=0.02)
    k.skin()
    k.arches(lip=0.013)
    k.house()

    k.lens(1, 0.720, 0.065, 0.40, 0.165, HEAD, out=-0.016)
    k.bars(1, 0.065, 0.92, 0.17, 9, CHROME, out=-0.020, thick=0.012, upright=True)
    k.surround(1, 0.065, 0.95, 0.185, CHROME, out=0.004, thick=0.020)
    k.bumper(1, -0.200, 0.140, run=0.38, mat=TRIM, proud=0.080, strip=CHROME)
    k.lens(1, 0.76, -0.385, 0.16, 0.060, HEAD, out=-0.012)
    k.plate(1, -0.200, out=0.098, t=0.11)
    k.side_line([(-0.10, 1.05), (-0.10, -1.05)], 0.05)

    # The corner lamps: red, white, red, one above another.
    k.lens(-1, 0.875, 0.150, 0.155, 0.150, TAIL, out=0.004)
    k.lens(-1, 0.875, 0.022, 0.155, 0.075, REVERSE, out=0.004)
    k.lens(-1, 0.875, -0.050, 0.155, 0.040, TAIL, out=0.004)
    k.plate(-1, 0.075, out=0.006)
    k.car.box((0, 0.165, b - 0.012), (0.62, 0.030, 0.04), CHROME, bevel=0.008)
    k.bumper(-1, -0.190, 0.140, run=0.42, mat=TRIM, proud=0.078, strip=CHROME)
    k.end_line(-1, [(0, 0.215), (0.75, 0.215), (0.76, -0.10), (0, -0.10)])
    k.gate_top(0.300, 0.10)
    k.exhausts(0.042)

    k.door(1.00, -0.18)
    k.door(-0.18, -1.08, low=k.sill(0) + 0.115)
    k.handle(0.00, mat=CHROME)
    k.handle(-0.90, mat=CHROME)
    k.hood(1.12, f - 0.05)
    k.rails(-2.45, 0.10, mat=CHROME)
    k.car.box((0, 0.665, -2.93), (0.60, 0.018, 0.05), TRIM, bevel=0.005)
    k.mirror(0.78)
    k.wipers(1.07, 0.372)
    k.cap(-2.36, 0.12, side=1)
    k.cabin_furniture(0.84, 0.00, rear=(-0.98,), width=0.40)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "turbine")
