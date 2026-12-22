"""The Coupe: a square-shouldered turbo two-door with four round tail lamps and a wing."""
from horizon_car import *
from kit import Kit, wheel as kit_wheel


def build(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = Kit(spec,
            deck=[(b, 0.33), (b + 0.12, 0.40), (-2.4, 0.415), (-1.95, 0.40), (-1.0, 0.27), (0.9, 0.29), (1.15, 0.365),
                  (1.7, 0.395), (2.3, 0.365), (2.7, 0.325), (f, 0.27)],
            roof=[(-1.98, 0.385), (-1.88, 0.44), (-1.38, 0.665), (-1.22, 0.708), (-0.6, 0.735), (0.0, 0.732), (0.32, 0.712),
                  (0.42, 0.690), (1.14, 0.350)],
            tuck=[(-1.98, 1.02), (-1.3, 0.90), (0.35, 0.89), (1.14, 1.00)],
            cabin=(-1.98, 1.14), screen=(0.40, 1.14, 0.03, 0.93), rear=(-1.24, -1.96, 0.05, 0.93),
            sides=[(-0.42, 0.88), (-1.26, -0.52)], pillars=[(-0.52, -0.42)],
            inner=0.76, under=0.8, crown=0.75, shoulder=0.80, haunch=1.1, nose=(0.17, 0.10), tail=(0.07, 0.06))
    # A tall lower face: one wide mouth, a duct each side, and the lamps slim above them.
    k.recess(1, 0.085, 1.94, 0.125, 0.10, bevel=0.03)
    k.recess(1, -0.265, 1.12, 0.21, 0.13, bevel=0.04)
    k.recess(1, -0.290, 0.30, 0.15, 0.10, x=0.79, bevel=0.03)
    k.recess(-1, 0.075, 1.86, 0.255, 0.035, bevel=0.03, mat=BODY)
    k.recess(-1, -0.485, 1.10, 0.13, 0.12, bevel=0.03)
    k.skin()
    k.arches(lip=0.014)
    k.house()

    k.lens(1, 0.70, 0.088, 0.48, 0.085, HEAD, out=-0.030)
    k.bars(1, 0.088, 0.86, 0.10, 2, TRIM, out=-0.03)
    k.bars(1, -0.265, 1.08, 0.18, 4, TRIM, out=-0.05)
    k.lens(1, 0.79, -0.290, 0.17, 0.06, HEAD, out=-0.045)
    k.plate(1, -0.120, out=0.004)
    # The splitter and the skirts: one dark line right round the bottom of the car.
    k.bumper(1, -0.500, 0.060, run=0.20, mat=TRIM, proud=0.050)
    k.side_line([(k.sill(0) + 0.055, 1.05), (k.sill(0) + 0.055, -1.05)], 0.060)

    for x, core in ((0.80, None), (0.50, REVERSE)):
        k.round_lamp(-1, x, 0.075, 0.100, TAIL, out=-0.022, ring=TRIM, core=core)
    k.plate(-1, -0.215)
    k.bumper(-1, -0.345, 0.045, run=0.30, mat=TRIM, proud=0.006)
    k.exhausts(0.075, 18)
    k.wing(-2.52, 0.685, 0.94, chord=0.29, stalk=0.60)

    k.door(1.00, -0.62)
    k.handle(-0.42)
    k.hood(1.16, f - 0.10)
    k.top_line([(0, -2.06), (0.90, -2.06), (0.90, b + 0.05)])
    k.mirror(0.80)
    k.wipers(1.10, 0.385)
    k.cap(-2.05, 0.16)
    # Two slots in the bonnet, over the turbo.
    for sg in (1, -1):
        p, _ = k.lay.top(sg * 0.42, 1.95)
        k.car.box((sg * 0.42, p.z + 0.004, 1.95), (0.26, 0.016, 0.16), TRIM, bevel=0.006)
        k.car.box((sg * 0.42, p.z + 0.014, 1.98), (0.24, 0.010, 0.03), BODY, bevel=0.003)
    k.cabin_furniture(0.86, -0.14, rear=(-0.98,))
    return k.finish()


def wheel(spec):
    return kit_wheel(spec, "ten")
