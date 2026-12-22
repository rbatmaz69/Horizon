"""The Notchback: a small upright eighties two-door with four round lamps in a black band."""
from horizon_car import *
from kit import Kit, wheel as kit_wheel


def build(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = Kit(spec,
            deck=[(b, 0.335), (b + 0.10, 0.375), (-2.2, 0.385), (-1.85, 0.375), (-1.0, 0.26), (0.8, 0.26), (1.04, 0.370),
                  (1.6, 0.385), (2.1, 0.355), (f, 0.285)],
            roof=[(-1.86, 0.355), (-1.78, 0.40), (-1.27, 0.680), (-1.13, 0.728), (-0.5, 0.758), (0.0, 0.757), (0.24, 0.742),
                  (0.33, 0.720), (1.02, 0.350)],
            tuck=[(-1.86, 0.93), (-1.2, 0.83), (0.28, 0.80), (1.02, 0.92)],
            cabin=(-1.86, 1.02), screen=(0.31, 1.02, 0.03, 0.93), rear=(-1.15, -1.84, 0.05, 0.92),
            sides=[(-0.44, 0.74), (-1.18, -0.53)], pillars=[(-0.53, -0.44)],
            sill=[(b, -0.52), (b + 0.3, -0.62), (b + 0.6, -0.66), (f - 0.6, -0.66), (f, -0.57)],
            inner=0.80, under=0.7, crown=0.60, shoulder=0.83, nose=(0.07, -0.10), tail=(0.05, 0.03), frame=CHROME)
    k.recess(1, 0.115, 1.90, 0.215, 0.09, bevel=0.02)
    k.recess(1, -0.360, 1.10, 0.12, 0.08, bevel=0.02)
    k.skin()
    k.arches(lip=0.014)
    k.house()

    for x, r in ((0.80, 0.088), (0.585, 0.082)):
        k.round_lamp(1, x, 0.115, r, HEAD, out=-0.030)
    k.bars(1, 0.115, 0.80, 0.18, 5, TRIM, out=-0.045, thick=0.010)
    # A pair of upright chrome frames in the middle.
    k.surround(1, 0.115, 0.105, 0.195, CHROME, out=0.004, thick=0.020, x=0.078)
    k.bars(1, 0.115, 0.09, 0.17, 4, TRIM, out=-0.02, thick=0.008, upright=True, x=0.078)
    k.bumper(1, -0.165, 0.135, run=0.40, mat=BODY, proud=0.085, strip=TRIM)
    k.lens(1, 0.62, -0.360, 0.22, 0.075, HEAD, out=-0.020)
    k.plate(1, -0.150, out=0.096, t=0.11)
    k.bumper(1, -0.470, 0.050, run=0.16, mat=TRIM, proud=0.045)

    # The tail is flat: its lamps stand on it.
    k.lens(-1, 0.725, 0.135, 0.40, 0.175, TAIL, out=0.004)
    k.lens(-1, 0.450, 0.135, 0.13, 0.175, REVERSE, out=0.004)
    k.car.box((0, 0.135, b - 0.004), (0.72, 0.21, 0.02), TRIM, bevel=0.008)
    k.plate(-1, 0.135, out=0.008)
    k.bumper(-1, -0.130, 0.135, run=0.44, mat=BODY, proud=0.080, strip=TRIM)
    k.exhausts(0.040)
    k.lip(b + 0.02, 0.370, 0.88, height=0.045)

    k.door(0.90, -0.58)
    k.handle(-0.42, drop=0.10)
    k.hood(1.05, f - 0.05)
    k.top_line([(0, -1.93), (0.90, -1.93), (0.90, b + 0.03)])
    k.side_line([(-0.06, f - 0.32), (-0.06, k.wb + k.arch_r + 0.02)], 0.045)
    k.side_line([(-0.06, k.wb - k.arch_r - 0.05), (-0.06, -k.wb + k.arch_r + 0.05)], 0.045)
    k.side_line([(-0.06, -k.wb - k.arch_r - 0.02), (-0.06, b + 0.36)], 0.045)
    k.mirror(0.70)
    k.wipers(0.99, 0.392)
    k.cap(-2.10, 0.10, side=1)
    k.cabin_furniture(0.76, -0.18, rear=(-0.96,), width=0.39)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "mesh")
