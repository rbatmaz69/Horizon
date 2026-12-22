"""The Liftback: no straight line anywhere, a long nose, a glass tail and a hooped wing."""
from horizon_car import *
from kit import Kit, wheel as kit_wheel


def build(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = Kit(spec,
            deck=[(b, 0.26), (b + 0.12, 0.335), (-2.35, 0.345), (-1.9, 0.30), (-1.0, 0.22), (0.8, 0.24), (1.10, 0.345),
                  (1.6, 0.395), (2.1, 0.365), (2.5, 0.300), (f, 0.17)],
            roof=[(-2.32, 0.325), (-2.05, 0.375), (-1.5, 0.485), (-1.0, 0.560), (-0.5, 0.598), (0.0, 0.604), (0.24, 0.590),
                  (0.36, 0.568), (0.7, 0.470), (1.12, 0.330)],
            tuck=[(-2.32, 0.98), (-1.6, 0.90), (-0.8, 0.83), (0.3, 0.81), (1.12, 0.98)],
            cabin=(-2.32, 1.12), screen=(0.34, 1.12, 0.04, 0.93), rear=(-0.92, -2.30, 0.03, 0.93),
            sides=[(-0.52, 0.78), (-1.30, -0.60)], pillars=[(-0.60, -0.52)],
            inner=0.68, under=1.3, crown=1.35, shoulder=0.76, scoop=0.035, haunch=1.15, nose=(0.27, 0.14), tail=(0.17, 0.04),
            roof_crown=0.036)
    k.recess(1, -0.285, 1.16, 0.20, 0.14, bevel=0.06)
    k.recess(1, -0.300, 0.26, 0.13, 0.10, x=0.79, bevel=0.05)
    k.recess(1, 0.020, 0.44, 0.165, 0.075, x=0.72, bevel=0.07)
    k.recess(-1, 0.055, 0.60, 0.235, 0.040, x=0.66, bevel=0.09)
    k.skin()
    k.arches(lip=0.012)
    k.house()

    for x, r in ((0.83, 0.066), (0.65, 0.054)):
        k.round_lamp(1, x, 0.020, r, HEAD, out=-0.040, ring=CHROME)
    k.bars(1, -0.285, 1.10, 0.16, 3, TRIM, out=-0.06)
    k.lens(1, 0.79, -0.300, 0.13, 0.055, HEAD, out=-0.050)
    k.plate(1, -0.135, out=0.002)
    k.bumper(1, -0.505, 0.050, run=0.18, mat=TRIM, proud=0.042)

    for x, core in ((0.80, None), (0.55, REVERSE)):
        k.round_lamp(-1, x, 0.055, 0.088, TAIL, out=-0.026, ring=TRIM, core=core)
    k.plate(-1, -0.190)
    k.bumper(-1, -0.470, 0.090, run=0.22, mat=TRIM, proud=0.004)
    k.exhausts(0.092, 20)
    k.wing(-2.46, 0.645, 0.92, chord=0.27, stalk=0.80, plate_h=0, thick=0.034, sweep=0.235)

    k.door(0.98, -0.66)
    k.handle(-0.46, drop=0.10, mat=BODY)
    k.hood(1.13, f - 0.13)
    k.top_line([(0, -2.38), (0.84, -2.38), (0.86, b + 0.06)])
    k.mirror(0.74, size=(0.17, 0.10, 0.10))
    k.wipers(1.09, 0.360)
    k.cap(-2.02, 0.10)
    # The duct behind the door.
    for sg in (1, -1):
        p, _ = k.lay.side(sg, -0.20, -0.86)
        k.car.box((p.x - sg * 0.004, -0.20, -0.86), (0.020, 0.24, 0.10), TRIM, bevel=0.008)
    k.cabin_furniture(0.80, -0.20, rear=(-1.02,), width=0.40)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "six")
