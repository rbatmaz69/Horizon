"""The Rotary: no straight line on it, lamps that hide under lids and one dark band across the tail."""
from horizon_car import *
from kit import Kit, wheel as kit_wheel


def build(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = Kit(spec,
            deck=[(b, 0.250), (b + 0.12, 0.345), (-2.35, 0.375), (-1.95, 0.385), (-1.0, 0.26), (0.7, 0.24), (0.96, 0.308), (1.5, 0.318),
                  (2.0, 0.280), (2.4, 0.212), (f, 0.105)],
            roof=[(-2.05, 0.405), (-1.6, 0.466), (-1.1, 0.528), (-0.6, 0.570), (-0.1, 0.584), (0.16, 0.578), (0.28, 0.554), (0.97, 0.308)],
            tuck=[(-2.05, 0.90), (-1.2, 0.82), (-0.4, 0.78), (0.25, 0.77), (0.97, 0.94)],
            cabin=(-2.05, 0.97), screen=(0.26, 0.97, 0.03, 0.93), rear=(-0.98, -2.03, 0.04, 0.93),
            sides=[(-0.46, 0.72), (-0.98, -0.55)], pillars=[(-0.55, -0.46)],
            inner=0.66, under=1.25, crown=1.40, shoulder=0.76, scoop=0.040, haunch=1.2, nose=(0.30, 0.14), tail=(0.20, 0.05),
            roof_crown=0.042)
    k.recess(1, -0.265, 0.96, 0.190, 0.14, bevel=0.07)
    k.recess(1, -0.270, 0.24, 0.120, 0.09, x=0.70, bevel=0.05)
    k.recess(1, -0.045, 0.42, 0.092, 0.055, x=0.62, bevel=0.035)
    k.recess(-1, 0.075, 1.66, 0.190, 0.040, bevel=0.085)
    k.skin()
    k.arches(lip=0.012)
    k.house()

    # What shines when the lids are down, and the lids.
    k.lens(1, 0.620, -0.045, 0.36, 0.062, HEAD, out=-0.024)
    k.lens(1, 0.700, -0.270, 0.15, 0.070, HEAD, out=-0.045)
    k.top_line([(0.44, 2.02), (0.80, 2.02), (0.76, 2.34), (0.42, 2.38), (0.44, 2.02)])
    k.bars(1, -0.265, 0.90, 0.15, 3, TRIM, out=-0.06)
    k.plate(1, -0.120, out=0.004)
    k.bumper(1, -0.445, 0.046, run=0.18, mat=TRIM, proud=0.040)

    k.car.box((0, 0.075, b + 0.020), (1.58, 0.155, 0.03), TRIM, bevel=0.012)
    for x, r in ((0.660, 0.066), (0.490, 0.066)):
        k.round_lamp(-1, x, 0.075, r, TAIL, out=-0.008, ring=TRIM)
    k.round_lamp(-1, 0.370, 0.075, 0.046, REVERSE, out=-0.008, ring=TRIM)
    k.plate(-1, -0.150)
    k.bumper(-1, -0.375, 0.060, run=0.22, mat=TRIM, proud=0.004)
    k.exhausts(0.082, 18)
    k.wing(-2.44, 0.475, 0.80, chord=0.20, stalk=0.66, plate_h=0, thick=0.026, sweep=0.10)

    k.door(0.90, -0.62)
    k.handle(-0.44, drop=0.09, mat=BODY)
    k.hood(0.99, f - 0.12)
    k.top_line([(0, -2.12), (0.80, -2.12), (0.82, b + 0.07)])
    k.mirror(0.66, size=(0.16, 0.095, 0.095))
    k.wipers(0.94, 0.326)
    k.cap(-1.90, 0.12)
    # Where the heat of it comes out, behind the front wheel.
    for sg in (1, -1):
        for i in range(3):
            l = 0.86 - i * 0.055
            p, _ = k.lay.side(sg, -0.16, l)
            k.car.box((p.x - sg * 0.004, -0.16, l), (0.020, 0.20, 0.024), TRIM, bevel=0.006)
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "blade")
