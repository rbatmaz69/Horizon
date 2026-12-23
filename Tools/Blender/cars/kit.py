"""What nine cars have in common, so that each car's own file is only what makes it that car.

The order of work is the Fastback's: a closed lower body with real wheel wells cut out of it, a
greenhouse of its own standing on top, then everything that lies on the two of them. The one thing
added is the last step. Faces and tails are built flat, because lamps, grilles and recesses are easy to
place on a plane, and Kit.finish() then bends the whole end of the car round in plan at once.
"""
import bmesh, math
from mathutils import Vector
from horizon_car import *
import cockpit


# A wing the works put on is a piece of its own where the car can be fitted with another: Kit.finish leaves it in WING.
SPLIT = False
WING = None


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


class Kit:
    # How far apart the rows of the lower body and of the greenhouse stand. remote.py opens both up.
    ROW, HOUSE_ROW = 0.105, 0.32

    def __init__(k, spec, deck, roof, tuck, cabin, screen, sides, rear=None, sill=None, inner=0.70,
                 under=1.0, crown=1.0, shoulder=0.775, scoop=0.0, haunch=1.0, nose=(0.10, 0.04),
                 tail=(0.05, 0.0), well=0.70, frame=TRIM, pillars=(), roof_crown=0.026, arch_drop=0.0, seats=None):
        """deck, roof, tuck and sill are (l, value) keys. screen and rear are (l at the roof, l at the
        base, from, to) with the glass running between those two fractions of the slope. sides are the
        (l0, l1) of the side windows. nose and tail are (set-back at the corner, lean per metre up).
        arch_drop lowers the arch over the wheel on a car whose suspension leaves it standing high.
        seats is the stretch the driver sits in, where that is not the greenhouse: an open car."""
        st = spec["stations"]
        k.spec = spec
        k.half = curve([(s["z"], s["halfWidth"]) for s in st])
        k.belt = curve([(s["z"], s["beltY"]) for s in st])
        k.front, k.back = st[-1]["z"], st[0]["z"]
        low = min(s["sillY"] for s in st)
        k.sill = curve(sill or [(k.back, low + 0.17), (k.back + 0.25, low + 0.06), (k.back + 0.55, low),
                                (k.front - 0.6, low), (k.front - 0.15, low + 0.03), (k.front, low + 0.08)])
        k.deck, k.roof, k.tuck = curve(deck), curve(roof), curve(tuck)
        k.fl, k.wb = spec["flareWidth"], spec["wheelBaseHalf"]
        k.axle_h = -spec["suspensionRestLength"]
        k.arch_r = spec["archTop"] - arch_drop - k.axle_h
        k.cabin, k.screen, k.rear, k.sides, k.pillars = cabin, screen, rear, sides, pillars
        k.inner = inner if callable(inner) else (lambda l: inner)
        k.under, k.crown, k.shoulder, k.scoop_d, k.haunch = under, crown, shoulder, scoop, haunch
        k.nose, k.tail, k.well, k.frame, k.roof_crown = nose, tail, well, frame, roof_crown
        k.car = Part()
        k.fin = Part() if SPLIT else k.car
        k.shell = k._lower()
        base = lambda l: k.half(l) - 0.105 * k.crown + k.swell(l) * 0.35
        k.cab = cockpit.Cab(spec, k.half, k.belt, k.deck, k.roof, k.sill, base, seats or cabin, screen, k.arch_r)
        if cockpit.HOLLOW:
            k.cab.hollow(k.cut)

    # --- The lower body.

    def swell(k, l):
        return max(bump(l, k.wb, 1.05), bump(l, -k.wb, 1.15) * k.haunch) * k.fl

    def _section(k, l):
        w, b, s, f = k.half(l), k.belt(l), k.sill(l), k.swell(l)
        t = max(k.deck(l), b - 0.03)
        u, c, sh, h = k.under, k.crown, k.shoulder, b - s
        d = k.scoop_d * bump(l, -0.1, 1.5)
        end = min((l - k.back) / 0.075, (k.front - l) / 0.075, 1.0)
        w -= (1 - max(end, 0) ** 0.5) * 0.034
        edge = w - 0.125 * c + f * 0.6
        inner = min(k.inner(l) * w, edge - 0.02)
        return [
            (0.0, s), (w * 0.60, s), (w - 0.15 * u + f * 0.3, s), (w - 0.105 * u + f * 0.6, s + 0.030),
            (w - 0.078 * u + f * 0.75, s + 0.15 * h), (w - 0.040 * u + f * 0.9 - d * 0.5, s + 0.27 * h),
            (w - 0.030 * u + f - d, s + 0.52 * h), (w - 0.012 * u + f - d * 0.7, s + (sh - 0.075) * h),
            (w + f, s + sh * h), (w - 0.030 * c + f, s + (sh + 0.085) * h),
            (w - 0.066 * c + f * 0.9, b - 0.012), (edge, b + (t - b) * 0.55),
            (inner + min(0.05, (edge - inner) * 0.5), b + (t - b) * 0.80), (inner, t - 0.012),
            (inner * 0.52, t + 0.006), (inner * 0.45, t + 0.012), (0.0, t + 0.018),
        ]

    def _lower(k):
        a, z = k.back + 0.24, k.front - 0.10
        n = int((z - a) / k.ROW)
        ls = [k.back, k.back + 0.035, k.back + 0.10] + [a + (z - a) * i / n for i in range(n + 1)]
        ls += [k.front - 0.035, k.front]
        hull = Part()
        rows = []
        for l in ls:
            sec = k._section(l)
            rows.append([P(x, h, l) for x, h in sec] + [P(-x, h, l) for x, h in sec[-2:0:-1]])

        def skin(i, j):
            jj = j if j < 16 else 31 - j
            if jj < 2:
                return TRIM
            return INTERIOR if jj >= 12 and k.cabin[0] < (ls[i] + ls[i + 1]) / 2 < k.cabin[1] else BODY
        v, _ = hull.grid(rows, skin, close=True)
        hull.cap(v[0], BODY)
        hull.cap(v[-1], BODY, flip=True)
        bmesh.ops.recalc_face_normals(hull.bm, faces=hull.bm.faces)
        k.shell = hull.to_object("shell", SLOTS)
        for al in (k.wb, -k.wb):
            for sg in (1, -1):
                x0, x1 = (k.well, 1.8) if sg > 0 else (-1.8, -k.well)
                k.cut(lambda p: p.revolve((0, k.axle_h, al), 'x',
                                          [(0, x0), (k.arch_r, x0), (k.arch_r, x1), (0, x1)], TRIM, 32))
        return k.shell

    def cut(k, build):
        p = Part()
        build(p)
        bmesh.ops.recalc_face_normals(p.bm, faces=p.bm.faces)
        boolean(k.shell, p.to_object("cutter", SLOTS))

    def recess(k, end, h, width, height, depth, x=0.0, mat=TRIM, bevel=0.03):
        """A pocket in the face (end 1) or the tail (end -1). x mirrors it when it is not nought."""
        l = k.front if end > 0 else k.back
        for sg in ((1, -1) if x else (1,)):
            k.cut(lambda p: p.box((sg * x, h, l), (width, height, depth * 2), mat, bevel=bevel, segments=2))

    def skin(k):
        """Call once every cut is made. Everything after this lies on the finished surface."""
        shade(k.shell, 20)
        k.lay = Skin(k.shell)

    def arches(k, lip=0.016, width=0.040, mat=BODY):
        """The rolled edge round each wheel. A wide proud one in plastic is an off-roader's flare."""
        for al in (k.wb, -k.wb):
            for sg in (1, -1):
                strips = [[], [], [], []]
                a0 = math.asin(max(-1, min(1, (k.sill(al) + 0.03 - k.axle_h) / k.arch_r)))
                n = 24
                for i in range(n + 1):
                    a = a0 + (math.pi - 2 * a0) * i / n
                    for q, (dr, up) in enumerate(((-0.004, -0.03), (-0.004, lip), (width * 0.55, lip), (width, -0.004))):
                        r, probe = k.arch_r + dr, k.arch_r + 0.012 + max(dr, 0)
                        p, _ = k.lay.side(sg, k.axle_h + probe * math.sin(a), al + probe * math.cos(a))
                        x = (p.x if p and abs(p.x) > k.half(al) - 0.25 else sg * k.half(al)) + sg * up
                        strips[q].append(P(x, k.axle_h + r * math.sin(a), al + r * math.cos(a)))
                k.car.grid(strips, mat, flip=sg > 0)

    # --- Lines on the skin.

    def side_line(k, pts, width=0.013, mat=TRIM, on=None):
        for sg in (1, -1):
            ribbon(k.car, [(on or k.lay).side(sg, h, l) for h, l in path(pts, 0.035)], width, 0.004, mat)

    def top_line(k, pts, width=0.013, mat=TRIM, on=None):
        for sg in (1, -1):
            ribbon(k.car, [(on or k.lay).top(sg * x, l) for x, l in path(pts)], width, 0.004, mat)

    def end_line(k, end, pts, width=0.013, mat=TRIM):
        for sg in (1, -1):
            ribbon(k.car, [k.lay.hit(P(sg * x, h, end * 6), Vector((0, -end, 0))) for x, h in path(pts, 0.05)],
                   width, 0.004, mat)

    def door(k, f, r, low=None):
        low = k.sill(0) + 0.115 if low is None else low
        k.side_line([(k.belt(f) - 0.03, f), (-0.10, f + 0.01), (low + 0.10, f - 0.02), (low, f - 0.10)])
        k.side_line([(low, f - 0.10), (low, r + 0.08)])
        k.side_line([(low, r + 0.08), (low + 0.10, r), (k.belt(r) - 0.03, r - 0.01)])

    def handle(k, l, drop=0.12, mat=TRIM, size=(0.026, 0.026, 0.135)):
        h = k.belt(l) - drop
        for sg in (1, -1):
            p, _ = k.lay.side(sg, h, l)
            if p:
                k.car.box((p.x + sg * 0.010, h, l), size, mat, bevel=0.008)

    def hood(k, l0, l1, edge=0.02):
        x0, x1 = k.inner(l0) * k.half(l0) + edge, k.inner(l1) * k.half(l1) + edge
        k.top_line([(x0, l0), ((x0 + x1) / 2, (l0 + l1) / 2), (x1, l1)])
        k.top_line([(0, l1), (x1, l1)])

    # --- The greenhouse.

    def _green(k, l):
        base = k.half(l) - 0.105 * k.crown + k.swell(l) * 0.35
        b = k.belt(l) + 0.012
        r = max(k.roof(l), b + 0.012)
        t = min(k.tuck(l), base - 0.01)
        q = lambda u: (base + (t + 0.035 - base) * u, b + (r - 0.050 - b) * u)
        return [(base, b - 0.03), q(0.0), q(0.10), q(0.93), q(1.0), (t + 0.018, r - 0.022), (t - 0.045, r - 0.004),
                (t * 0.52, r + k.roof_crown * 0.7), (0.0, r + k.roof_crown)]

    def house(k):
        slopes = []
        # A window ending a hand short of the roof's own corner leaves a row too thin to inset, which
        # comes out as a spike standing off the car. It ends on the corner instead.
        corners = [s[0] for s in (k.screen, k.rear) if s]
        snap = lambda v: next((c for c in corners if abs(c - v) < 0.06), v)
        k.sides = [(snap(a), snap(b)) for a, b in k.sides]
        marks = [k.cabin[0], k.cabin[1]] + [v for s in k.sides for v in s]
        for s in (k.screen, k.rear):
            if s:
                top, base, a, b = s
                g = (top + (base - top) * a, top + (base - top) * b)
                slopes.append(g)
                marks += [top, base, g[0], g[1], (g[0] + g[1]) / 2]
        marks = sorted(marks)
        gl = [marks[0]]
        for m in marks[1:]:
            if m - gl[-1] < 0.012:
                continue
            n = max(1, int((m - gl[-1]) / k.HOUSE_ROW + 0.5))
            gl += [gl[-1] + (m - gl[-1]) * i / n for i in range(1, n)] + [m]
        rows = []
        for l in gl:
            g = k._green(l)
            rows.append([P(x, h, l) for x, h in g] + [P(-x, h, l) for x, h in g[-2::-1]])
        house = Part()
        _, gf = house.grid(rows, BODY)
        last = len(rows[0]) - 2

        def region(cols, l0, l1):
            l0, l1 = min(l0, l1) - 0.013, max(l0, l1) + 0.013
            return [f for (i, j), f in gf.items() if j in cols and l0 <= gl[i] and gl[i + 1] <= l1]
        bmesh.ops.recalc_face_normals(house.bm, faces=house.bm.faces)
        mid = max(range(len(gl) - 1), key=lambda i: k.roof(gl[i]) - 0.01 * abs(gl[i]))
        if gf[(mid, 7)].normal.z < 0:
            bmesh.ops.reverse_faces(house.bm, faces=house.bm.faces)
        house.bm.normal_update()
        for p in k.pillars:
            for cols in ((2,), (last - 2,)):
                for f in region(cols, *p):
                    f.material_index = TRIM
        glass = [region(range(6, 10), *s) for s in slopes]
        for s in k.sides:
            glass += [region((2,), *s), region((last - 2,), *s)]
        for s in glass:
            if not s:
                raise RuntimeError("a window has no rows to stand in")
            for thick, deep, mat in ((0.020, 0.0, k.frame), (0.007, -0.012, TRIM)):
                for f in bmesh.ops.inset_region(house.bm, faces=s, thickness=thick, depth=deep,
                                                use_even_offset=True)["faces"]:
                    f.material_index = mat
            for f in s:
                f.material_index = GLASS
        # A headliner, so that looking in through the glass does not look straight out through the roof. The garage's
        # car has the cockpit's.
        if not cockpit.HOLLOW:
            dup = bmesh.ops.duplicate(house.bm, geom=[f for f in house.bm.faces if f.material_index == BODY])["geom"]
            df = [g for g in dup if isinstance(g, bmesh.types.BMFace)]
            dv = [g for g in dup if isinstance(g, bmesh.types.BMVert)]
            for co, v in [(v.co - v.normal * 0.018, v) for v in dv]:
                v.co = co
            bmesh.ops.reverse_faces(house.bm, faces=df)
            for f in df:
                f.material_index = INTERIOR
        # The cockpit's own lining is these faces again, a little further in, with the frames of the windows.
        house.bm.normal_update()
        k.cab.lining = [[v.co - v.normal * cockpit.LINING for v in reversed(f.verts)] for f in house.bm.faces
                        if f.material_index not in (GLASS, INTERIOR)]
        k.cab.glass = [[v.co - v.normal * 0.004 for v in reversed(f.verts)] for f in house.bm.faces
                       if f.material_index == GLASS and f.normal.y > 0.25]
        k.hobj = house.to_object("house", SLOTS)
        k.glasshouse = Skin(k.hobj)

    # --- Lamps, grilles, bumpers.

    def at(k, end, out=0.0):
        """l of something standing `out` proud of the face or the tail."""
        return (k.front + out) if end > 0 else (k.back - out)

    def round_lamp(k, end, x, h, r, mat=HEAD, out=0.0, ring=CHROME, core=None):
        d = end
        turn = (lambda p: p[::-1]) if d > 0 else (lambda p: p)
        for sg in (1, -1):
            c = (sg * x, h, k.at(end, out))
            k.car.revolve(c, 'l', turn([(r + 0.016, -0.05 * d), (r + 0.016, 0.004 * d), (r + 0.004, 0.012 * d),
                                        (r - 0.002, -0.004 * d)]), ring, 20)
            k.car.revolve(c, 'l', turn([(r, -0.006 * d), (r * 0.82, 0.010 * d), (r * 0.45, 0.020 * d), (0, 0.023 * d)]), mat, 20)
            if core is not None:
                k.car.revolve(c, 'l', turn([(r * 0.46, 0.012 * d), (r * 0.42, 0.028 * d), (0, 0.031 * d)]), core, 16)

    def lens(k, end, x, h, w, t, mat, out=0.0, frame=TRIM, edge=0.018, bevel=0.012):
        for sg in ((1, -1) if x else (1,)):
            if frame is not None:
                k.car.box((sg * x, h, k.at(end, out - 0.022)), (w + edge * 2, t + edge * 2, 0.05), frame, bevel=bevel)
            k.car.box((sg * x, h, k.at(end, out - 0.006)), (w, t, 0.04), mat, bevel=bevel)

    def bars(k, end, h, w, t, count, mat, out=-0.05, thick=0.014, upright=False, x=0.0):
        for sg in ((1, -1) if x else (1,)):
            for i in range(count):
                u = (i + 0.5) / count - 0.5
                c, s = ((sg * x + u * w, h), (thick, t)) if upright else ((sg * x, h + u * t), (w, thick))
                k.car.box((*c, k.at(end, out)), (*s, 0.04), mat, bevel=0.004)

    def surround(k, end, h, w, t, mat=CHROME, out=0.0, thick=0.022, x=0.0):
        for sg in ((1, -1) if x else (1,)):
            for s in (1, -1):
                k.car.box((sg * x, h + s * t / 2, k.at(end, out)), (w + thick, thick, 0.05), mat, bevel=0.006)
                k.car.box((sg * x + s * w / 2, h, k.at(end, out)), (thick, t, 0.05), mat, bevel=0.006)

    def bumper(k, end, h, height, run=0.38, mat=CHROME, proud=0.070, strip=None, corner=0.10):
        """A blade across the end that turns the corner and dies into the flank `run` further on."""
        face_l = k.front if end > 0 else k.back
        wide, r = k.half(face_l) + 0.012, corner
        face = face_l + end * proud

        def blade(height, off, mat):
            spine = [(u * (wide - r) / 6, face, 0.0) for u in range(7)]
            spine += [(wide - r + r * math.sin(a), face - end * (r - r * math.cos(a)), a)
                      for a in (math.pi / 2 * q / 6 for q in range(1, 7))]
            # A blade barely proud of the face would otherwise cut the corner through the bodywork.
            for q in range(7, len(spine)):
                x, l, a = spine[q]
                p, _ = k.lay.side(1, h, l)
                spine[q] = (max(x, p.x + 0.008) if p else x, l, a)
            start = spine[-1][1]
            for q in range(1, 6):
                l = start - end * run * q / 5
                # Off the finished flank, not off the plan width: low down the body has already tucked in.
                p, _ = k.lay.side(1, h, l)
                x = p.x if p and p.x > k.half(l) - 0.25 else k.half(l) + k.swell(l)
                spine.append((x + 0.012 - 0.010 * (q == 5), l, math.pi / 2))
            spine = [(-x, l, -a) for x, l, a in spine[:0:-1]] + spine
            rows = []
            for x, l, a in spine:
                nx, nl = math.sin(a), end * math.cos(a)
                rows.append([P(x + nx * (o + off), h + dh * height, l + nl * (o + off)) for dh, o in (
                    (-0.5, -0.075), (-0.5, -0.010), (-0.36, 0.006), (0.0, 0.010), (0.36, 0.006), (0.5, -0.010), (0.5, -0.075))])
            k._facing(rows, mat, lambda n: n.y * end)
        blade(height, 0.0, mat)
        if strip is not None:
            blade(height * 0.24, 0.012, strip)

    def _facing(k, rows, mat, score, into=None):
        t = Part()
        t.grid(rows, mat)
        t.bm.normal_update()
        if sum(score(f.normal) * f.calc_area() for f in t.bm.faces) < 0:
            bmesh.ops.reverse_faces(t.bm, faces=t.bm.faces)
        (into or k.car).take(t.bm, None)

    def plate(k, end, h, out=0.0, w=0.50, t=0.12):
        k.car.box((0, h, k.at(end, out + 0.012)), (w, t, 0.02), PLATE, bevel=0.006)
        k.car.box((0, h, k.at(end, out + 0.004)), (w + 0.04, t + 0.035, 0.02), TRIM, bevel=0.006)

    def exhausts(k, r=0.050, sides=14):
        for x, h, l in k.spec["exhausts"]:
            k.car.revolve((x, h, l), 'l', [(r * 0.86, 0.34), (r, 0.02), (r, 0.0), (r * 0.78, 0.0), (r * 0.70, 0.024), (0, 0.024)],
                          [CHROME, CHROME, CHROME, TRIM, TRIM], sides)

    def gate_top(k, h, t):
        """The rail under a tailgate's glass, where the greenhouse ends and the lower body has not begun."""
        k.car.box((0, h, k.back + 0.050), (2 * k.half(k.back) - 0.30, t, 0.10), BODY, bevel=0.012)

    # --- What sticks out, and what sits inside.

    def mirror(k, l, mat=BODY, size=(0.155, 0.105, 0.075), up=0.075):
        h = k.belt(l) + up
        for sg in (1, -1):
            m = k.half(l) - 0.05
            k.car.box((sg * (m + 0.040), h - size[1] * 0.3, l + 0.01), (0.12, 0.022, 0.035), TRIM, bevel=0.006)
            k.car.box((sg * (m + 0.06 + size[0] / 2), h, l), size, mat, bevel=0.022, segments=2)
            k.car.box((sg * (m + 0.06 + size[0] / 2), h, l - size[2] / 2 - 0.002),
                      (size[0] - 0.027, size[1] - 0.025, 0.012), CHROME, bevel=0.004)

    def wipers(k, l, h, width=0.52):
        if cockpit.HOLLOW:
            return  # These move, and are objects of their own.
        for x in (0.40, -0.16):
            k.car.box((x, h, l), (width, 0.012, 0.016), TRIM, bevel=0.003)

    def cap(k, l, h, side=-1, r=0.062, mat=BODY):
        p, _ = k.lay.side(side, h, l)
        if p:
            o = -side
            prof = [(r, 0.02 * o), (r, -0.004 * o), (r - 0.012, -0.008 * o), (0, -0.008 * o)]
            k.car.revolve((p.x, h, l), 'x', prof if side < 0 else prof[::-1], mat, 16)

    def wing(k, l, h, half, chord=0.27, stalk=0.55, plate_h=0.11, thick=0.028, sweep=0.0, mat=BODY):
        """A blade on two stalks. sweep drops its ends into the deck, which makes a hoop of it."""
        rows = []
        n = 14
        for i in range(n + 1):
            u = -1 + 2 * i / n
            y = h - sweep * abs(u) ** 6
            rows.append([P(u * half, y + dy, l + dl) for dl, dy in (
                (chord / 2, -0.012), (chord * 0.30, thick * 0.35), (-chord * 0.2, thick * 0.55), (-chord / 2, thick),
                (-chord / 2, thick - 0.012), (-chord * 0.1, -thick * 0.3), (chord / 2, -0.012))])
        t = Part()
        t.grid(rows, mat)
        bmesh.ops.recalc_face_normals(t.bm, faces=t.bm.faces)
        k.fin.take(t.bm, None)
        for sg in (1, -1):
            if plate_h:
                k.fin.box((sg * half, h + 0.004, l), (0.020, plate_h, chord + 0.05), mat, bevel=0.006)
            p, _ = k.lay.top(sg * stalk, l)
            base = (p.z if p else k.deck(l)) - 0.01
            k.fin.box((sg * stalk, (base + h) / 2, l), (0.032, h - base + 0.01, 0.15), mat, bevel=0.010)

    def lip(k, l, h, width, height=0.05, depth=0.16, mat=BODY, loose=False):
        """A small upstand along the end of the deck. A loose one comes off when the car is given a wing."""
        rows = []
        for q in range(17):
            u = -1 + q / 8
            e = 1 - abs(u) ** 8
            rows.append([P(u * width, h - 0.03, l), P(u * width, h + height * e, l - 0.016),
                         P(u * width, h + height * 1.08 * e, l + 0.010), P(u * width, h, l + depth)])
        k._facing(rows, mat, lambda n: n.z, k.fin if loose else k.car)

    def tube(k, pts, r=0.018, mat=TRIM, mirror=True, sides=8):
        """A bar through (x, h, l) points: roof rails, side steps, bull bars."""
        for sg in ((1, -1) if mirror else (1,)):
            ps = [P(sg * x, h, l) for x, h, l in pts]
            rows = []
            for i, p in enumerate(ps):
                t = (ps[min(i + 1, len(ps) - 1)] - ps[max(i - 1, 0)]).normalized()
                a = t.cross(Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0))).normalized()
                b = a.cross(t)
                rows.append([p + (a * math.cos(q) + b * math.sin(q)) * r
                             for q in (2 * math.pi * j / sides for j in range(sides))])
            t = Part()
            v, _ = t.grid(rows, mat, close=True)
            t.cap(v[0], mat)
            t.cap(v[-1], mat, flip=True)
            bmesh.ops.recalc_face_normals(t.bm, faces=t.bm.faces)
            k.car.take(t.bm, None)

    def rails(k, l0, l1, inset=0.05, up=0.055, r=0.018, mat=TRIM):
        n = 6
        pts = [(k.tuck(l) - inset, k.roof(l) + up, l) for l in (l0 + (l1 - l0) * i / n for i in range(n + 1))]
        k.tube([(pts[0][0], pts[0][1] - up, l0 - 0.06)] + pts + [(pts[-1][0], pts[-1][1] - up, l1 + 0.06)], r, mat)

    def cladding(k, h0, h1, mat=TRIM, gap=0.015):
        """A band of plastic along the flank between the wheels."""
        a = k.wb - k.arch_r - gap
        for sg in (1, -1):
            rows = []
            for j in range(4):
                hh = h0 + (h1 - h0) * j / 3
                row = []
                for i in range(17):
                    l = a * (i / 8 - 1)
                    p, _ = k.lay.side(sg, hh, l)
                    row.append(P(sg * (k.half(l) if p is None else abs(p.x) + 0.010), hh, l))
                rows.append(row)
            k._facing(rows, mat, lambda n: n.x * sg)

    # --- The end of it.

    def finish(k):
        for o in (k.shell, k.hobj):
            k.car.add_object(o)
            bpy.data.objects.remove(o)
        bm = k.car.bm
        for end, (back_, lean), room in ((1, k.nose, k.front - k.wb - k.arch_r), (-1, k.tail, -k.back - k.wb - k.arch_r)):
            tip = k.front if end > 0 else -k.back
            reach = max(0.12, room - 0.05)
            low = tip - reach
            if back_:
                for x in (-0.9, -0.68, -0.45, -0.22, 0, 0.22, 0.45, 0.68, 0.9):
                    near = [f for f in bm.faces if max(v.co.y * end for v in f.verts) > low]
                    geom = list({e for f in near for e in f.edges} | {v for f in near for v in f.verts}) + near
                    bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-4, plane_co=(x * k.half(k.front if end > 0 else k.back), 0, 0),
                                           plane_no=(1, 0, 0))
            wide, mid = k.half(k.front if end > 0 else k.back), -0.15
            for v in list(bm.verts) + (list(k.fin.bm.verts) if SPLIT else []):
                l = v.co.y * end
                if l > low:
                    f = smooth((l - low) / reach)
                    u = min(1.15, abs(v.co.x) / wide)
                    v.co.y -= end * f * (back_ * u ** 2.4 + lean * (v.co.z - mid))
        global WING
        WING = k.fin.to_object("Wing", SLOTS, 24) if SPLIT and k.fin.bm.faces else None
        return k.car.to_object("Body", SLOTS, 24)


def wheel(spec, kind="five"):
    """One wheel, the same on both faces. The kinds are CarMeshBuilder's RimStyle, drawn properly."""
    R, w = spec["wheelRadius"], spec["tyreWidth"] / 2
    rim = R * (spec["rimFraction"] + 0.09)
    TYRE, RIM = 0, 1
    p, sides = Part(), 32
    p.revolve((0, 0, 0), 'x', [(rim, -w * 0.86), (rim + 0.012, -w * 0.97), (R - 0.055, -w), (R - 0.016, -w * 0.93), (R, -w * 0.78),
                               (R, -w * 0.10), (R - 0.010, -w * 0.07), (R - 0.010, w * 0.07), (R, w * 0.10),
                               (R, w * 0.78), (R - 0.016, w * 0.93), (R - 0.055, w), (rim + 0.012, w * 0.97), (rim, w * 0.86)][::-1],
              TYRE, sides)
    if kind == "block":
        # Tread blocks, because an off-road tyre is recognised by its edge.
        for i in range(20):
            for sg in (1, -1):
                a = 2 * math.pi * (i + (0.25 if sg > 0 else -0.25)) / 20
                tmp = Part()
                tmp.box((sg * w * 0.62, 0, 0), (w * 0.62, 0.030, 0.070), TYRE, bevel=0.006)
                for v in tmp.bm.verts:
                    y, z = v.co.y, v.co.z + R - 0.004
                    v.co.y, v.co.z = y * math.cos(a) - z * math.sin(a), y * math.sin(a) + z * math.cos(a)
                p.take(tmp.bm, None)

    def turn(sg, prof, mat, n):
        p.revolve((0, 0, 0), 'x', prof if sg < 0 else prof[::-1], mat, n)

    def spoke(sg, a, keys, twist=0.0):
        """keys: (radius, half width, depth as a share of the half tyre, and how far round it has gone by there)."""
        tmp = bmesh.new()
        rows = []
        for r, hw, x, *round_ in keys:
            b = a + twist * (r / rim) + (round_[0] if round_ else 0.0)
            ca, sa = math.cos(b), math.sin(b)
            rows.append([tmp.verts.new(P(sg * w * (x + dx), r * sa + u * hw * ca, r * ca - u * hw * sa))
                         for u, dx in ((-1, -0.16), (-0.62, 0.0), (0, 0.05), (0.62, 0.0), (1, -0.16))])
        for q in range(len(rows) - 1):
            for c in range(4):
                tmp.faces.new([rows[q][c], rows[q][c + 1], rows[q + 1][c + 1], rows[q + 1][c]])
        tmp.normal_update()
        if sum(f.normal.x for f in tmp.faces) * sg < 0:
            bmesh.ops.reverse_faces(tmp, faces=tmp.faces)
        p.take(tmp, RIM)

    for sg in (1, -1):
        turn(sg, [(rim + 0.002, sg * w * 0.90), (rim - 0.012, sg * w * 0.92), (rim - 0.026, sg * w * 0.80),
                  (rim - 0.040, sg * w * 0.10)], RIM, sides)
        turn(sg, [(rim * 0.80, sg * w * 0.14), (rim * 0.80, sg * w * 0.24), (0.06, sg * w * 0.24)], TYRE, 24)
        hub = 0.070
        if kind == "moon":
            # One polished dome from the hub to the rim, with a painted ring round it.
            turn(sg, [(rim - 0.030, sg * w * 0.62), (rim * 0.86, sg * w * 0.58), (rim * 0.80, sg * w * 0.58)], TYRE, sides)
            turn(sg, [(rim * 0.82, sg * w * 0.56), (rim * 0.78, sg * w * 0.74), (rim * 0.55, sg * w * 0.92),
                      (rim * 0.25, sg * w * 1.00), (0, sg * w * 1.02)], RIM, sides)
            continue
        if kind in ("steel", "disc"):
            # A plain dish with a ring of holes. The holes are dark discs standing on it.
            holes, at, size = (8, 0.66, 0.036) if kind == "steel" else (15, 0.80, 0.020)
            face = 0.50 if kind == "steel" else 0.74
            turn(sg, [(rim - 0.030, sg * w * 0.62), (rim * 0.90, sg * w * face), (rim * 0.45, sg * w * (face + 0.05)),
                      (0, sg * w * (face + 0.05))], RIM, sides)
            for i in range(holes):
                a = 2 * math.pi * i / holes
                c = (sg * w * (face + 0.055), rim * at * math.sin(a), rim * at * math.cos(a))
                prof = [(size, 0), (0, sg * 0.001)]
                p.revolve(c, 'x', prof if sg < 0 else prof[::-1], TYRE, 10)
            hub = 0.095 if kind == "steel" else 0.060
        elif kind == "y":
            # Five spokes that part halfway.
            for i in range(5):
                a = 2 * math.pi * i / 5 + math.pi / 2
                spoke(sg, a, ((0.035, 0.044, 0.56), (0.085, 0.040, 0.62), (rim * 0.52, 0.030, 0.68)))
                for way in (1, -1):
                    spoke(sg, a, ((rim * 0.46, 0.020, 0.68), (rim * 0.62, 0.020, 0.71, way * 0.10), (rim - 0.020, 0.024, 0.80, way * 0.30)))
        elif kind == "three":
            for i in range(3):
                for way in (1, -1):
                    spoke(sg, 2 * math.pi * i / 3 + math.pi / 2, ((0.035, 0.030, 0.56, way * 0.55), (0.085, 0.032, 0.62, way * 0.34),
                          (rim * 0.60, 0.034, 0.70, way * 0.19), (rim - 0.020, 0.046, 0.80, way * 0.17)))
        elif kind == "petal":
            # Narrow at the hub, broad in the middle, round at the end.
            for i in range(5):
                spoke(sg, 2 * math.pi * i / 5 + math.pi / 2, ((0.035, 0.028, 0.58), (0.085, 0.040, 0.64), (rim * 0.45, 0.078, 0.74),
                      (rim * 0.70, 0.092, 0.80), (rim * 0.86, 0.074, 0.80), (rim - 0.020, 0.040, 0.78)))
        else:
            n, hw, twist = {"five": (5, 1.0, 0), "six": (6, 0.62, 0), "ten": (10, 0.46, 0), "turbine": (14, 0.42, 0.35),
                            "mesh": (10, 0.24, 0.42), "block": (6, 1.0, 0), "eight": (8, 0.80, 0), "wire": (18, 0.11, 0.55),
                            "blade": (7, 0.86, 0.45), "lock": (12, 0.34, 0)}[kind]
            keys = ((0.035, 0.040 * hw, 0.56), (0.085, 0.046 * hw, 0.62), (rim * 0.60, 0.040 * hw, 0.70), (rim - 0.020, 0.056 * hw, 0.80))
            for i in range(n):
                a = 2 * math.pi * i / n + math.pi / 2
                spoke(sg, a, keys, twist)
                if kind in ("mesh", "wire"):
                    spoke(sg, a, keys, -twist)
        if kind == "lock":
            # One big nut and no bolts.
            p.revolve((0, 0, 0), 'x', [(0.045, sg * w * 0.80), (0.042, sg * w * 1.02), (0.0, sg * w * 1.03)][::1 if sg < 0 else -1], TYRE, 6)
        turn(sg, [(hub, sg * w * 0.50), (hub - 0.004, sg * w * 0.80), (hub - 0.020, sg * w * 0.86), (0, sg * w * 0.88)], RIM, 16)
    return p.to_object("Wheel", WHEEL_SLOTS, 34)
