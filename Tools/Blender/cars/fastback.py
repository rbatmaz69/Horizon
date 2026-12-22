"""The Fastback: a long-hooded two-door whose roof runs unbroken to the tail.

An original design in the proportions CarProfile already gives this car, so the hull, the wheels, the
lamps and the exhaust all still stand where the game puts them.
"""
import bmesh, math
from mathutils import Vector
from horizon_car import *


# Rows along the lower body. remote.py asks for fewer.
ROWS = 52


def build(spec):
    st = spec["stations"]
    half = curve([(s["z"], s["halfWidth"]) for s in st])
    belt = curve([(s["z"], s["beltY"]) for s in st])
    fl, wb = spec["flareWidth"], spec["wheelBaseHalf"]
    axle_h = -spec["suspensionRestLength"]
    arch_r = spec["archTop"] - axle_h
    front, back = st[-1]["z"], st[0]["z"]
    sill = curve([(back, -0.50), (back + 0.25, -0.61), (-2.55, -0.70), (2.2, -0.70), (front - 0.15, -0.66),
                  (front, -0.61)])

    # The deck line is the hood, the cowl, the tray under the glass and the boot, in one curve.
    top = curve([(back, 0.27), (back + 0.10, 0.325), (back + 0.24, 0.335), (-2.72, 0.315), (-2.2, 0.30),
                 (-1.0, 0.27), (0.9, 0.29), (1.12, 0.345), (1.7, 0.36), (2.3, 0.352), (2.62, 0.338),
                 (front, 0.31)])
    CABIN = (-2.66, 1.08)

    # --- The lower body: a closed solid, so that cutting the arches out of it leaves real wheel wells.
    ls = [back, back + 0.035, back + 0.10, back + 0.24]
    ls += [back + 0.24 + (front - 0.10 - back - 0.24) * i / ROWS for i in range(1, ROWS)]
    ls += [front - 0.10, front - 0.035, front]

    def section(l):
        w, b, s, t = half(l), belt(l), sill(l), top(l)
        # The hips are wider over the rear axle than the front: that is where this car's weight sits.
        f = max(bump(l, wb, 1.05), bump(l, -wb, 1.30) * 1.12) * fl
        # A scallop pressed into the door, deepening rearwards until it ends at the haunch.
        scoop = 0.050 * bump(l, -0.55, 1.5) * (1 if l > -0.55 else max(0, 1 - ((-0.55 - l) / 0.62)) ** 0.5)
        h = b - s
        end = min((l - back) / 0.075, (front - l) / 0.075, 1.0)
        tuck = (1 - max(end, 0) ** 0.5) * 0.034
        w -= tuck
        inner = 0.70 * w
        return [
            (0.0, s), (w * 0.60, s), (w - 0.15 + f * 0.3, s), (w - 0.105 + f * 0.6, s + 0.030),
            (w - 0.078 + f * 0.75, s + 0.15 * h), (w - 0.040 + f * 0.9 - scoop * 0.5, s + 0.27 * h),
            (w - 0.030 + f - scoop, s + 0.52 * h), (w - 0.012 + f - scoop * 0.7, s + 0.70 * h),
            (w + f, s + 0.775 * h), (w - 0.030 + f, s + 0.86 * h), (w - 0.066 + f * 0.9, b - 0.012),
            (w - 0.125 + f * 0.6, b + (t - b) * 0.55), (inner + 0.05, b + (t - b) * 0.80),
            (inner, t - 0.012), (inner * 0.52, t + 0.006), (inner * 0.45, t + 0.018), (0.0, t + 0.026),
        ]

    hull = Part()
    rows = []
    for l in ls:
        sec = section(l)
        # The face leans back a little towards the hood and the tail panel leans in, both by height.
        lean = 0.0
        ring = [P(x, h, l) for x, h in sec] + [P(-x, h, l) for x, h in sec[-2:0:-1]]
        rows.append(ring)

    def skin(i, j):
        n = 2 * (17 - 1)
        jj = j if j < 16 else n - 1 - j
        l = (ls[i] + ls[i + 1]) / 2
        if jj < 2:
            return TRIM
        if jj >= 12 and CABIN[0] < l < CABIN[1]:
            return INTERIOR
        return BODY
    v, _ = hull.grid(rows, skin, close=True)
    hull.cap(v[0], BODY)
    hull.cap(v[-1], BODY, flip=True)
    bmesh.ops.recalc_face_normals(hull.bm, faces=hull.bm.faces)
    shell = hull.to_object("shell", SLOTS)

    def cut(build_cutter):
        p = Part()
        build_cutter(p)
        bmesh.ops.recalc_face_normals(p.bm, faces=p.bm.faces)
        boolean(shell, p.to_object("cutter", SLOTS))

    for al in (wb, -wb):
        for sg in (1, -1):
            def well(p):
                x0, x1 = (0.70, 1.6) if sg > 0 else (-1.6, -0.70)
                p.revolve((0, axle_h, al), 'x', [(0, x0), (arch_r, x0), (arch_r, x1), (0, x1)], TRIM, 36)
            cut(well)

    # --- The face: one full-width recess holding the lamps and the grille.
    fw = half(front) - 0.11
    gh, gt = -0.02, 0.285          # recess centre and height
    cut(lambda p: p.box((0, gh + 0.03, front), (fw * 2, gt, 0.26), TRIM, bevel=0.045, segments=2))
    cut(lambda p: p.box((0, -0.435, front), (1.10, 0.100, 0.20), TRIM, bevel=0.02))
    # --- The tail: a shallow panel, dished into the body.
    tw = half(back) - 0.09
    cut(lambda p: p.box((0, 0.055, back), (tw * 2, 0.25, 0.09), TRIM, bevel=0.03, segments=2))
    # --- Scoops behind the doors.
    for sg in (1, -1):
        cut(lambda p: p.box((sg * (half(-1.0) + 0.03), -0.075, -1.02), (0.13, 0.17, 0.20), TRIM, bevel=0.018,
                            taper=(1, 0.75)))
    shade(shell, 20)
    lay = Skin(shell)

    car = Part()

    # --- Wheel-arch lips: a rolled edge standing just proud of the skin.
    for al in (wb, -wb):
        for sg in (1, -1):
            strips = [[], [], [], []]
            a0 = math.asin(max(-1, min(1, (sill(al) + 0.03 - axle_h) / arch_r)))
            n = 26
            for i in range(n + 1):
                a = a0 + (math.pi - 2 * a0) * i / n
                for k, (dr, lift) in enumerate(((-0.004, -0.03), (-0.004, 0.016), (0.022, 0.016), (0.040, 0.0))):
                    r = arch_r + dr
                    p, nn = lay.side(sg, axle_h + (arch_r + 0.012 + max(dr, 0)) * math.sin(a),
                                     al + (arch_r + 0.012 + max(dr, 0)) * math.cos(a))
                    x = (p.x if p else sg * half(al)) + sg * lift
                    strips[k].append(P(x, axle_h + r * math.sin(a), al + r * math.cos(a)))
            car.grid(strips, BODY, flip=sg > 0)

    # --- Shut lines.
    W, LIFT = 0.013, 0.004

    def side_line(pts, width=W, mat=TRIM):
        for sg in (1, -1):
            ribbon(car, [lay.side(sg, h, l) for h, l in path(pts, 0.035)], width, LIFT, mat)

    def top_line(pts, width=W, mirror=True, mat=TRIM):
        for sg in ((1, -1) if mirror else (1,)):
            ribbon(car, [lay.top(sg * x, l) for x, l in path(pts)], width, LIFT, mat)

    door_f, door_r = 0.98, -0.80
    side_line([(belt(door_f) - 0.03, door_f), (-0.10, door_f + 0.01), (-0.46, door_f - 0.02), (-0.565, door_f - 0.10)])
    side_line([(-0.565, door_f - 0.10), (-0.565, door_r + 0.08)])
    side_line([(-0.565, door_r + 0.08), (-0.46, door_r), (belt(door_r) - 0.03, door_r - 0.02)])
    hood_x = 0.70 * half(1.8) + 0.02
    top_line([(hood_x, 1.12), (hood_x - 0.005, 2.0), (0.70 * half(2.7) + 0.02, front - 0.05)])
    top_line([(0, front - 0.075), (0.70 * half(2.7) + 0.02, front - 0.075)])
    boot_x = 0.70 * half(-2.8) + 0.01
    top_line([(0, -2.70), (boot_x, -2.70), (boot_x, back + 0.03)])
    # Rocker strip and a belt of brightwork.
    side_line([(sill(0) + 0.085, 1.02), (sill(0) + 0.085, -1.02)], 0.026, CHROME)

    # --- The greenhouse. Rows run from the beltline to the centre of the roof.
    roof = curve([(-2.72, 0.325), (-2.30, 0.415), (-1.80, 0.545), (-1.30, 0.655), (-0.85, 0.725), (-0.45, 0.752),
                  (0.0, 0.757), (0.24, 0.748), (0.34, 0.725), (0.75, 0.555), (1.10, 0.350)])
    tuck = curve([(-2.72, 0.93), (-2.0, 0.90), (-1.3, 0.855), (-0.56, 0.815), (0.24, 0.805), (0.7, 0.865), (1.10, 0.95)])
    gl = [-2.72, -2.60, -2.35, -2.05, -1.75, -1.50, -1.36, -1.02, -0.68, -0.60, -0.56, -0.30, 0.0, 0.22, 0.30, 0.36,
          0.58, 0.80, 0.90, 1.03, 1.10]

    def green(l):
        base_w = half(l) - 0.105 + max(bump(l, wb, 1.05), bump(l, -wb, 1.3)) * fl * 0.35
        b, r, t = belt(l) + 0.012, roof(l), tuck(l)
        r = max(r, b + 0.012)
        t = min(t, base_w - 0.01)
        q = lambda u: (base_w + (t + 0.035 - base_w) * u, b + (r - 0.050 - b) * u)
        return [(base_w, b - 0.03), q(0.0), q(0.10), q(0.93), q(1.0), (t + 0.018, r - 0.022), (t - 0.045, r - 0.004),
                (t * 0.52, r + 0.018), (0.0, r + 0.026)]
    grows = []
    for l in gl:
        g = green(l)
        grows.append([P(x, h, l) for x, h in g] + [P(-x, h, l) for x, h in g[-2::-1]])
    house = Part()
    gv, gf = house.grid(grows, BODY)
    ncol = len(grows[0]) - 1

    def region(cols, l0, l1):
        out = []
        for (i, j), f in gf.items():
            m = (gl[i] + gl[i + 1]) / 2
            if j in cols and l0 < m < l1:
                out.append(f)
        return out
    glass_sets = [region(range(6, 10), 0.36, 1.03), region(range(6, 10), -2.35, -0.60)]
    for cols in ((2,), (ncol - 1 - 2,)):
        glass_sets += [region(cols, -0.60 + 0.04, 0.80 + 0.001), region(cols, -1.36, -0.68)]
    bmesh.ops.recalc_face_normals(house.bm, faces=house.bm.faces)
    if gf[(12, 7)].normal.z < 0:
        bmesh.ops.reverse_faces(house.bm, faces=house.bm.faces)
    house.bm.normal_update()
    for s in glass_sets:
        edge = bmesh.ops.inset_region(house.bm, faces=s, thickness=0.020, depth=0.0, use_even_offset=True)["faces"]
        for f in edge:
            f.material_index = CHROME
        inner = bmesh.ops.inset_region(house.bm, faces=s, thickness=0.007, depth=-0.012, use_even_offset=True)["faces"]
        for f in inner:
            f.material_index = TRIM
        for f in s:
            f.material_index = GLASS
    # A headliner, so that looking in through the glass does not look straight out through the roof.
    lining = [f for f in house.bm.faces if f.material_index == BODY]
    dup = bmesh.ops.duplicate(house.bm, geom=lining)["geom"]
    df = [g for g in dup if isinstance(g, bmesh.types.BMFace)]
    dv = [g for g in dup if isinstance(g, bmesh.types.BMVert)]
    norm = {vv: vv.normal.copy() for vv in dv}
    for vv in dv:
        vv.co -= norm[vv] * 0.018
    bmesh.ops.reverse_faces(house.bm, faces=df)
    for f in df:
        f.material_index = INTERIOR
    hobj = house.to_object("house", SLOTS)
    glasshouse = Skin(hobj)

    # --- Louvres over the rear quarter: four slots lying in the skin, each leaning with the roofline.
    for sg in (1, -1):
        for i in range(4):
            l0 = -1.50 - i * 0.125
            lo, hi = belt(l0) + 0.055, roof(l0 - 0.05) - 0.085
            pts = [(lo + (hi - lo) * k / 5, l0 - 0.05 * k / 5) for k in range(6)]
            ribbon(car, [glasshouse.side(sg, h, l) for h, l in pts], 0.058, 0.004, TRIM)
            ribbon(car, [glasshouse.side(sg, h, l + 0.036) for h, l in pts], 0.012, 0.007, CHROME)

    # --- The face.
    lamp_x, lamp_r = fw - 0.155, 0.118
    for sg in (1, -1):
        c = (sg * lamp_x, gh + 0.03, front - 0.125)
        car.revolve(c, 'l', [(lamp_r + 0.026, 0.0), (lamp_r + 0.026, 0.085), (lamp_r + 0.010, 0.100), (lamp_r - 0.002, 0.075)][::-1],
                    CHROME, 24)
        car.revolve(c, 'l', [(lamp_r, 0.070), (lamp_r * 0.82, 0.092), (lamp_r * 0.45, 0.106), (0.0, 0.110)][::-1], HEAD, 24)
        # Amber-less running lamps in the lower bumper corners share the headlight slot.
        car.box((sg * 0.78, -0.435, front - 0.008), (0.22, 0.060, 0.03), HEAD, bevel=0.010)
        car.box((sg * 0.78, -0.435, front - 0.012), (0.25, 0.088, 0.03), CHROME, bevel=0.008)
    gw = lamp_x - lamp_r - 0.05
    for i in range(5):
        car.box((0, gh - 0.075 + i * 0.053, front - 0.095), (gw * 2, 0.014, 0.05), CHROME if i in (0, 4) else TRIM, bevel=0.004)
    for sg in (1, -1):
        car.box((sg * gw, gh + 0.03, front - 0.09), (0.016, 0.235, 0.055), CHROME, bevel=0.005)
        car.box((sg * gw * 0.42, gh + 0.03, front - 0.085), (0.012, 0.21, 0.045), CHROME, bevel=0.004)

    # --- Bumpers: blades that wrap the corners.
    def bumper(l_end, direction, h, height, run):
        """A blade across the face that turns the corner and dies into the flank `run` further on."""
        corner, r = half(l_end) + 0.012, 0.10
        face = l_end + direction * 0.070
        spine = [(u * (corner - r) / 6, face, 0.0) for u in range(7)]
        spine += [(corner - r + r * math.sin(a), face - direction * (r - r * math.cos(a)), a)
                  for a in (math.pi / 2 * k / 6 for k in range(1, 7))]
        start = spine[-1][1]
        for k in range(1, 6):
            l = start - direction * run * k / 5
            spine.append((half(l) + 0.016 - 0.012 * (k == 5) + max(bump(l, wb, 1.05), bump(l, -wb, 1.3)) * fl, l, math.pi / 2))
        spine = [(-x, l, -a) for x, l, a in spine[:0:-1]] + spine
        rows = []
        for x, l, a in spine:
            nx, nl = math.sin(a), direction * math.cos(a)
            rows.append([P(x + nx * o, h + dh * height, l + nl * o) for dh, o in (
                (-0.5, -0.075), (-0.5, -0.010), (-0.36, 0.006), (0.0, 0.014), (0.36, 0.006), (0.5, -0.010), (0.5, -0.075))])
        tmp = Part()
        tmp.grid(rows, CHROME)
        tmp.bm.normal_update()
        if sum(f.normal.y * f.calc_area() for f in tmp.bm.faces) * direction < 0:
            bmesh.ops.reverse_faces(tmp.bm, faces=tmp.bm.faces)
        car.take(tmp.bm, None)
    bumper(front, 1, -0.235, 0.115, 0.36)
    bumper(back, -1, -0.170, 0.115, 0.42)
    for sg in (1, -1):
        car.box((sg * 0.46, -0.225, front + 0.075), (0.06, 0.18, 0.05), CHROME, bevel=0.016, segments=2)
        car.box((sg * 0.46, -0.160, back - 0.075), (0.06, 0.18, 0.05), CHROME, bevel=0.016, segments=2)

    # --- The tail.
    for sg in (1, -1):
        for i in range(3):
            x = sg * (tw - 0.10 - i * 0.150)
            car.box((x, 0.055, back + 0.022), (0.128, 0.195, 0.05), CHROME, bevel=0.010)
            inner = i == 2
            if inner:
                car.box((x, 0.085, back - 0.002), (0.100, 0.108, 0.03), TAIL, bevel=0.012)
                car.box((x, 0.002, back - 0.002), (0.100, 0.050, 0.03), REVERSE, bevel=0.010)
            else:
                car.box((x, 0.055, back - 0.002), (0.100, 0.168, 0.03), TAIL, bevel=0.012)
    car.revolve((0, 0.055, back + 0.02), 'l', [(0.070, 0), (0.070, -0.035), (0.052, -0.045), (0, -0.045)], CHROME, 20)
    car.box((0, -0.365, back - 0.012), (0.50, 0.125, 0.02), PLATE, bevel=0.006)
    car.box((0, -0.365, back - 0.004), (0.54, 0.160, 0.02), TRIM, bevel=0.006)
    # Lip on the deck.
    lip = []
    for k in range(17):
        u = -1 + k / 8
        x = u * (half(back) - 0.12)
        e = 1 - abs(u) ** 8
        z0 = 0.285 + 0.028 * (1 - u * u)
        lip.append([P(x, z0 - 0.02, back + 0.005), P(x, z0 + 0.055 * e, back - 0.012), P(x, z0 + 0.060 * e, back + 0.012),
                    P(x, z0 + 0.030, back + 0.17)])
    t = Part()
    t.grid(lip, BODY)
    bmesh.ops.recalc_face_normals(t.bm, faces=t.bm.faces)
    if sum(f.normal.z * f.calc_area() for f in t.bm.faces) < 0:
        bmesh.ops.reverse_faces(t.bm, faces=t.bm.faces)
    car.take(t.bm, None)

    # --- Exhausts, where the smoke comes out.
    for x, h, l in spec.get("exhausts", [(0.42, -0.507, back - 0.05), (-0.42, -0.507, back - 0.05)]):
        for o in (0.0,):
            car.revolve((x, h, l), 'l', [(0.045, 0.34), (0.052, 0.02), (0.052, 0.0), (0.040, 0.0), (0.036, 0.10), (0, 0.10)],
                        [CHROME, CHROME, CHROME, TRIM, TRIM], 14)

    # --- Mirrors, handles, wipers, cap, hood scoop.
    for sg in (1, -1):
        mx = half(0.72) - 0.05
        car.box((sg * (mx + 0.055), 0.315, 0.70), (0.12, 0.022, 0.035), CHROME, bevel=0.006)
        car.box((sg * (mx + 0.155), 0.355, 0.69), (0.155, 0.105, 0.075), BODY, bevel=0.024, segments=2)
        car.box((sg * (mx + 0.155), 0.355, 0.650), (0.128, 0.080, 0.012), CHROME, bevel=0.004)
        p, _ = lay.side(sg, 0.155, door_r + 0.17)
        if p:
            car.box((p.x + sg * 0.012, 0.155, door_r + 0.17), (0.026, 0.026, 0.135), CHROME, bevel=0.008)
        for i, x in enumerate((0.42, -0.14)):
            car.box((sg * x if i == 0 else -0.14, 0.385, 1.03), (0.52, 0.012, 0.016), TRIM, bevel=0.003) if sg > 0 else None
    p, _ = lay.side(-1, 0.10, -2.32)
    if p:
        car.revolve((p.x - 0.004, 0.10, -2.32), 'x', [(0.062, 0.02), (0.062, -0.006), (0.050, -0.012), (0, -0.012)], CHROME, 18)
    scoop_l = 1.72
    p, _ = lay.top(0, scoop_l)
    car.box((0, p.z + 0.018, scoop_l), (0.52, 0.085, 0.62), BODY, bevel=0.022, taper=(0.86, 0.80), segments=2)
    car.box((0, p.z + 0.030, scoop_l + 0.283), (0.36, 0.028, 0.03), TRIM, bevel=0.004)

    # --- The cabin.
    car.box((0, 0.325, 0.80), (1.62, 0.11, 0.34), INTERIOR, bevel=0.03, segments=2)
    for x in (0.42, -0.42):
        car.box((x, 0.30, -0.22), (0.56, 0.13, 0.56), INTERIOR, bevel=0.04, segments=2)
        car.box((x, 0.44, -0.50), (0.54, 0.46, 0.14), INTERIOR, bevel=0.045, rot=0.22, segments=2)
    car.box((0, 0.36, -1.12), (1.30, 0.20, 0.16), INTERIOR, bevel=0.05, rot=0.3, segments=2)
    wheel_c = P(-0.42, 0.47, 0.50)
    tmp = bmesh.new()
    R, r, n, m = 0.175, 0.016, 18, 6
    tilt = math.radians(62)
    ring = []
    for i in range(n):
        a = 2 * math.pi * i / n
        ring.append([tmp.verts.new(wheel_c + P((R + r * math.cos(b)) * math.cos(a),
                    (R + r * math.cos(b)) * math.sin(a) * math.sin(tilt) + r * math.sin(b) * math.cos(tilt),
                    (R + r * math.cos(b)) * math.sin(a) * math.cos(tilt) - r * math.sin(b) * math.sin(tilt)))
                     for b in [2 * math.pi * k / m for k in range(m)]])
    for i in range(n):
        for k in range(m):
            tmp.faces.new([ring[i][k], ring[i][(k + 1) % m], ring[(i + 1) % n][(k + 1) % m], ring[(i + 1) % n][k]])
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
    car.take(tmp, TRIM)
    car.box((-0.42, 0.45, 0.56), (0.30, 0.03, 0.03), TRIM, bevel=0.006)

    car.add_object(shell)
    car.add_object(hobj)
    for o in (shell, hobj):
        bpy.data.objects.remove(o)
    return car.to_object("Body", SLOTS, 24)


def wheel(spec):
    R, w = spec["wheelRadius"], spec["tyreWidth"] / 2
    rim = R * (spec["rimFraction"] + 0.09)
    TYRE, RIM = 0, 1
    p = Part()
    sides = 36
    p.revolve((0, 0, 0), 'x', [(rim, -w * 0.86), (rim + 0.012, -w * 0.97), (R - 0.055, -w), (R - 0.016, -w * 0.93), (R, -w * 0.78),
                               (R, -w * 0.10), (R - 0.010, -w * 0.07), (R - 0.010, w * 0.07), (R, w * 0.10),
                               (R, w * 0.78), (R - 0.016, w * 0.93), (R - 0.055, w), (rim + 0.012, w * 0.97), (rim, w * 0.86)][::-1],
              TYRE, sides)
    for sg in (1, -1):
        prof = [(rim + 0.002, sg * w * 0.90), (rim - 0.012, sg * w * 0.92), (rim - 0.026, sg * w * 0.80), (rim - 0.040, sg * w * 0.10)]
        p.revolve((0, 0, 0), 'x', prof if sg < 0 else prof[::-1], RIM, sides)
        d = [(rim * 0.80, sg * w * 0.14), (rim * 0.80, sg * w * 0.24), (0.06, sg * w * 0.24)]
        p.revolve((0, 0, 0), 'x', d if sg < 0 else d[::-1], TYRE, 28)
        # Five broad spokes, each one a tapered bar with a raised spine.
        for i in range(5):
            a = 2 * math.pi * i / 5 + math.pi / 2
            ca, sa = math.cos(a), math.sin(a)
            tmp = bmesh.new()
            rows = []
            for r, hw, x in ((0.035, 0.040, 0.56), (0.085, 0.046, 0.62), (rim * 0.60, 0.040, 0.70), (rim - 0.020, 0.056, 0.80)):
                row = []
                for u, dx in ((-1, -0.16), (-0.62, 0.0), (0, 0.055), (0.62, 0.0), (1, -0.16)):
                    y = r * ca - u * hw * sa
                    z = r * sa + u * hw * ca
                    row.append(tmp.verts.new(P(sg * w * (x + dx), z, y)))
                rows.append(row)
            for q in range(3):
                for k in range(4):
                    f = [rows[q][k], rows[q][k + 1], rows[q + 1][k + 1], rows[q + 1][k]]
                    tmp.faces.new(f)
            tmp.normal_update()
            if sum(f.normal.x for f in tmp.faces) * sg < 0:
                bmesh.ops.reverse_faces(tmp, faces=tmp.faces)
            p.take(tmp, RIM)
        cap = [(0.070, sg * w * 0.50), (0.066, sg * w * 0.76), (0.050, sg * w * 0.82), (0, sg * w * 0.84)]
        p.revolve((0, 0, 0), 'x', cap if sg < 0 else cap[::-1], RIM, 18)
    return p.to_object("Wheel", WHEEL_SLOTS, 34)
