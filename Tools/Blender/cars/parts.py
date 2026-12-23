"""Everything that can be bolted on to a player's car, for every car, out of one file.

blender -b --factory-startup -P parts.py -- <specs> <models> [name ...] [--preview dir]

Nothing here knows a car by name. Each car's own script builds it, and what is bolted on is laid along the
finished bodywork: a splitter follows the nose it stands under, a scoop stands on the bonnet it is let into,
and a wing stands on the boot, or on the roof where there is none. So a new car gets its parts by existing.

One object per part, <kind><number>, in the slots of the car itself: paint, black and bright metal.
"""
import bpy, bmesh, importlib, json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True
from mathutils import Vector
import horizon_car as hc
from horizon_car import P, Part, BODY, TRIM, CHROME, GLASS, SLOTS
import cockpit
import kit

cockpit.HOLLOW = False
kit.SPLIT = True


class Fitter:
    def __init__(f, name, spec, body):
        f.name, f.spec, f.body = name, spec, body
        f.skin = hc.Skin(body)
        f.front, f.back = spec["noseZ"], spec["tailZ"]
        # A bumper is followed and a tailpipe is not.
        bare = bmesh.new()
        bare.from_mesh(body.data)
        pipes = [q for q in bare.faces if q.material_index in (CHROME, TRIM) and any(
            abs(q.calc_center_median().x - x) < 0.12 and abs(q.calc_center_median().z - h) < 0.12
            and q.calc_center_median().y < l + 0.12 for x, h, l in spec["exhausts"])]
        bmesh.ops.delete(bare, geom=pipes, context='FACES')
        f.plain = hc.Skin.__new__(hc.Skin)
        f.plain.tree = hc.BVHTree.FromBMesh(bare)
        bare.free()
        f.wb, f.ground = spec["wheelBaseHalf"], -spec["rideHeight"]
        f.axle = -spec["suspensionRestLength"]
        f.arch = spec["archTop"] - f.axle
        f.parts = {}
        verts, me = body.data.vertices, body.data
        glass = [me.polygons[i] for i in range(len(me.polygons)) if me.polygons[i].material_index == GLASS]
        ahead = [p for p in glass if p.normal.y > 0.2 and abs(p.center.x) < 0.5]
        f.cowl = max((verts[i].co.y for p in ahead for i in p.vertices), default=1.0)
        f.top = max(f.height(0.0, l / 20) for l in range(int(f.back * 20) + 4, int(f.front * 20) - 4))
        f.open = f.height(0.3, -0.2) < f.top - 0.25
        f.low = min(f.under(x, l) for x in (0.2, 0.5) for l in (-0.8, 0.0, 0.8))

    # --- Asking the bodywork.

    def height(f, x, l, default=-9.0):
        p, _ = f.skin.top(x, l)
        return p.z if p else default

    def under(f, x, l):
        p, _ = f.skin.hit(P(x, -4, l), Vector((0, 0, 1)))
        return p.z if p else 9.0

    def flank(f, h, l):
        p, _ = f.skin.side(1, h, l)
        return p.x if p and p.x > 0.3 else None

    def contour(f, end, h0, h1, steps=22):
        """Points round one end of the car, from the middle to where the wheel arch begins, for x >= 0.

        At each bearing it is the furthest anything stands out between the two heights, so a part laid along it
        bridges a grille and stands clear of a bumper."""
        tip = f.front if end > 0 else -f.back
        stop = f.wb + f.arch + 0.05
        wide = max(f.flank(h, end * (stop + 0.02)) or 0 for h in (h0, (h0 + h1) / 2, h1, h1 + 0.1)) or 0.8
        reach = tip - stop
        points = []
        # Along the front first, then back along the side.
        for i in range(steps + 1):
            x = wide * 0.90 * i / steps
            best = None
            for q in range(5):
                p, _ = f.plain.hit(P(x, h0 + (h1 - h0) * q / 4, end * 6), Vector((0, -end, 0)))
                if p and p.y * end > stop and (best is None or p.y * end > best):
                    best = p.y * end
            if best is not None:
                points.append((x, best))
        for i in range(8):
            l = points[-1][1] - 0.02 - (points[-1][1] - 0.02 - stop) * i / 7 if i == 0 else l - (start - stop) / 7
            if i == 0:
                start = l
            x = max((f.flank(h0 + (h1 - h0) * q / 4, end * l) or 0) for q in range(5))
            if x > points[-1][0] - 0.08:
                points.append((max(x, points[-1][0]) if i < 3 else x, l))
        # A bumper's own steps would come out as steps in the part.
        for _ in range(3):
            points = [points[0]] + [((a[0] + 2 * b[0] + c[0]) / 4, max(b[1], (a[1] + 2 * b[1] + c[1]) / 4))
                                    for a, b, c in zip(points, points[1:], points[2:])] + [points[-1]]
        return points

    # --- Making things.

    def sweep(f, part, end, points, profile, mat, cap=True):
        """profile is (out, up) from the inside top round to the inside bottom; mat one slot or one per strip."""
        full = [(-x, l) for x, l in points[:0:-1]] + points
        rows = []
        for i, (x, l) in enumerate(full):
            a, b = full[max(i - 1, 0)], full[min(i + 1, len(full) - 1)]
            t = Vector((b[0] - a[0], b[1] - a[1]))
            n = Vector((-t.y, t.x)).normalized() if t.length > 1e-6 else Vector((0, 1))
            rows.append([P(x + n.x * o, u, end * (l + n.y * o)) for o, u in profile])
        f.shell(part, rows, mat, cap)

    def shell(f, part, rows, mat, cap=True):
        t = Part()
        v, _ = t.grid(rows, mat if not isinstance(mat, (list, tuple)) else (lambda i, j: mat[j]), close=True)
        if cap:
            side = mat if not isinstance(mat, (list, tuple)) else mat[0]
            t.cap(v[0], side)
            t.cap(v[-1], side, flip=True)
        bmesh.ops.recalc_face_normals(t.bm, faces=t.bm.faces)
        part.take(t.bm, None)

    def slab(f, part, outline, thick, mat, along='x'):
        """A flat plate from an outline of (h, l) stood at x, or of (x, l) laid at h."""
        rows = [[P(at, h, l) for h, l in outline] if along == 'x' else [P(x, at, l) for x, l in outline] for at in thick]
        f.shell(part, rows, mat)

    def patch(f, part, x0, x1, l0, l1, lift, mat, nx=10, nl=10, edge=0.012):
        """A sheet lying on whatever is under it, raised by lift(u, v), closed down to the skin all round."""
        rows = []
        for i in range(-1, nl + 2):
            v = min(max(i / nl, 0), 1)
            row = []
            for j in range(-1, nx + 2):
                u = min(max(j / nx, 0), 1)
                out = i < 0 or i > nl or j < 0 or j > nx
                x, l = x0 + (x1 - x0) * u, l0 + (l1 - l0) * v
                h = f.height(x, l)
                row.append(P(x, h + (-0.006 if out else edge + lift(u, v)), l))
            rows.append(row)
        t = Part()
        t.grid(rows, mat if not callable(mat) else (lambda i, j: mat((j - 0.5) / nx, (i - 0.5) / nl)))
        t.bm.normal_update()
        if sum(q.normal.z * q.calc_area() for q in t.bm.faces) < 0:
            bmesh.ops.reverse_faces(t.bm, faces=t.bm.faces)
        part.take(t.bm, None)

    def add(f, name, build):
        part = Part()
        build(part)
        bmesh.ops.remove_doubles(part.bm, verts=part.bm.verts, dist=1e-5)
        if part.bm.faces:
            bmesh.ops.triangulate(part.bm, faces=part.bm.faces)
            f.parts[name] = part.to_object(name, SLOTS, 34)

    # --- What there is.

    def fronts(f):
        low = min(f.under(x, f.front - 0.30) for x in (0.0, 0.4))
        low = max(min(low, 0.0), f.ground + 0.17)
        line = f.contour(1, low + 0.03, low + 0.20)
        foot = max(low - 0.055, f.ground + 0.105)

        def one(p):
            f.sweep(p, 1, line, [(-0.06, low + 0.10), (0.012, low + 0.10), (0.030, low + 0.055), (0.052, foot + 0.022), (0.046, foot),
                                 (-0.10, foot)], [BODY, BODY, BODY, TRIM, TRIM, TRIM])

        def two(p):
            f.sweep(p, 1, line, [(-0.06, low + 0.13), (0.014, low + 0.13), (0.034, low + 0.05), (0.030, foot + 0.02), (-0.10, foot + 0.02)], BODY)
            f.sweep(p, 1, line, [(-0.10, foot + 0.022), (0.105, foot + 0.022), (0.112, foot + 0.010), (0.105, foot), (-0.10, foot)], TRIM)
            tip = line[0][1]
            for x in (0.42, -0.42):
                near = min(line, key=lambda q: abs(q[0] - abs(x)))[1]
                rod(p, P(x, foot + 0.02, near + 0.085), P(x, low + 0.20, near - 0.01), 0.007, CHROME)

        def three(p):
            f.sweep(p, 1, line, [(-0.06, low + 0.16), (0.016, low + 0.16), (0.052, low + 0.06), (0.046, foot + 0.02), (-0.10, foot + 0.02)], BODY)
            f.sweep(p, 1, line, [(-0.10, foot + 0.022), (0.150, foot + 0.022), (0.158, foot + 0.010), (0.150, foot), (-0.10, foot)], TRIM)
            # The mouth between two strakes, and a canard at each corner.
            tip = line[0][1]
            for i in range(5):
                x = -0.40 + 0.20 * i
                near = min(line, key=lambda q: abs(q[0] - abs(x)))[1]
                p.box((x, low + 0.085, near + 0.045), (0.016, 0.10, 0.05), TRIM)
            corner = max(range(2, len(line)), key=lambda i: line[i][0] * 0.7 + line[i][1] * 0.72)
            for up, size in ((0.17, 0.17), (0.29, 0.13)):
                for sg in (1, -1):
                    quads = []
                    for i in range(max(1, corner - 2), min(len(line), corner + 4)):
                        l = line[i][1] - 0.02 * (i - corner)
                        h = low + up + 0.028 * (i - corner + 2)
                        x = f.flank(h, l)
                        if x is None:
                            continue
                        t = (i - corner + 2) / 5
                        quads.append((x - 0.03, x + size * (0.35 + 0.65 * math.sin(math.pi * min(1, t + 0.25))) * 0.85, h, l))
                    if len(quads) > 2:
                        f.shell(p, [[P(sg * a, h + d, l), P(sg * b, h + d + 0.012, l), P(sg * b, h + d + 0.020, l), P(sg * a, h + d + 0.010, l)]
                                    for a, b, h, l in quads for d in (0,)], TRIM)
        for i, build in enumerate((one, two, three)):
            f.add(f"Front{i + 1}", build)

    def skirts(f):
        a = f.wb - f.arch - 0.05
        h = f.low + 0.07
        n = 14
        run = [-a + 2 * a * i / n for i in range(n + 1)]
        out = [max(f.flank(h + d, l) or 0 for d in (0.0, 0.05, 0.10)) for l in run]
        base = max(f.low - 0.045, f.ground + 0.10)

        def strip(p, profile, mat, ends=0.0):
            for sg in (1, -1):
                rows = []
                for l, x in zip(run, out):
                    grow = 1 - ends * (1 - math.sin(math.pi * (l + a) / (2 * a)) ** 0.5)
                    rows.append([P(sg * (x + (o * grow if o > 0 else o)), u, l) for o, u in profile])
                f.shell(p, rows, mat)

        def one(p):
            strip(p, [(-0.05, h + 0.05), (0.010, h + 0.05), (0.034, base + 0.03), (0.030, base), (-0.09, base)],
                  [BODY, BODY, BODY, TRIM, TRIM], 0.3)

        def two(p):
            strip(p, [(-0.05, h + 0.11), (0.008, h + 0.11), (0.048, h + 0.02), (0.052, base + 0.03), (-0.06, base + 0.03)], BODY, 0.4)
            strip(p, [(-0.09, base + 0.032), (0.080, base + 0.032), (0.086, base + 0.018), (0.080, base + 0.006), (-0.09, base + 0.006)], TRIM)

        def three(p):
            strip(p, [(-0.05, h + 0.15), (0.008, h + 0.15), (0.040, h + 0.07), (0.075, h + 0.02), (0.075, base + 0.03), (-0.06, base + 0.03)], BODY, 0.2)
            strip(p, [(-0.09, base + 0.032), (0.120, base + 0.032), (0.128, base + 0.016), (0.120, base), (-0.09, base)], TRIM)
            for sg in (1, -1):
                x = out[1]
                f.slab(p, [(base + 0.02, -a + 0.02), (base + 0.02, -a + 0.34), (h + 0.05, -a + 0.20), (h + 0.17, -a + 0.02)],
                       (sg * (x + 0.108), sg * (x + 0.122)), TRIM)
        for i, build in enumerate((one, two, three)):
            f.add(f"Skirts{i + 1}", build)

    def rears(f):
        low = min(f.under(x, f.back + 0.25) for x in (0.0, 0.5))
        low = max(min(low, 0.1), f.ground + 0.19)
        line = f.contour(-1, low + 0.02, low + 0.20)
        foot = max(low - 0.05, f.ground + 0.13)
        pipes = [(x, r) for x in ([x for x, _, _ in f.spec["exhausts"]] if min(l for _, _, l in f.spec["exhausts"]) < f.back + 0.6 else [-0.5, 0.5]) for r in (0.13,)]
        tip = -line[0][1]

        def fins(p, count, half, drop, reach):
            for i in range(count):
                x = -half + 2 * half * i / max(1, count - 1)
                if any(abs(x - e) < r for e, r in pipes):
                    continue
                near = -min(line, key=lambda q: abs(q[0] - abs(x)))[1]
                f.slab(p, [(foot + 0.05, near - 0.035), (foot - drop, near - reach), (foot - drop, near + 0.34), (foot + 0.06, near + 0.40)],
                       (x - 0.007, x + 0.007), TRIM)

        def one(p):
            f.sweep(p, -1, line, [(-0.06, low + 0.10), (0.012, low + 0.10), (0.030, low + 0.05), (0.040, foot + 0.02), (0.034, foot), (-0.10, foot)],
                    [BODY, BODY, BODY, TRIM, TRIM, TRIM])

        def two(p):
            f.sweep(p, -1, line, [(-0.06, low + 0.12), (0.012, low + 0.12), (0.034, low + 0.05), (0.032, foot + 0.03), (-0.10, foot + 0.03)], BODY)
            f.sweep(p, -1, line, [(-0.12, foot + 0.034), (0.050, foot + 0.034), (0.050, foot + 0.016), (-0.12, foot + 0.004)], TRIM)
            fins(p, 5, 0.46, 0.035, 0.050)

        def three(p):
            f.sweep(p, -1, line, [(-0.06, low + 0.15), (0.014, low + 0.15), (0.050, low + 0.06), (0.048, foot + 0.03), (-0.10, foot + 0.03)], BODY)
            f.sweep(p, -1, line, [(-0.12, foot + 0.034), (0.105, foot + 0.050), (0.110, foot + 0.034), (-0.12, foot + 0.004)], TRIM)
            fins(p, 9, 0.60, 0.040, 0.105)
            # A blade standing at each corner.
            for sg in (1, -1):
                q = line[int(len(line) * 0.62)]
                f.slab(p, [(foot + 0.02, -q[1] - 0.10), (foot + 0.02, -q[1] + 0.10), (low + 0.26, -q[1] + 0.04), (low + 0.24, -q[1] - 0.03)],
                       (sg * (q[0] + 0.012), sg * (q[0] + 0.026)), TRIM)
        for i, build in enumerate((one, two, three)):
            f.add(f"Rear{i + 1}", build)

    def edge(f):
        """Where the boot ends. A tail that falls away all the way down has it further forward than the bumper."""
        l = f.back + 0.05
        if f.height(0.2, l + 0.30) - f.height(0.2, l) > 0.12:
            while f.height(0.2, l + 0.05) - f.height(0.2, l) > 0.025 and l < f.back + 0.5:
                l += 0.01
        return l

    def stand(f):
        """Where a wing goes: (l, half width, on the roof or not)."""
        a, b = f.height(0.3, f.back + 0.12), f.height(0.3, f.back + 0.42)
        bed = f.height(0.3, f.back + 0.7) < a - 0.15
        if bed:
            return f.back + 0.42, 0.80, "bed"
        if b - a < 0.16 and a < f.top - 0.15:
            return f.edge() + 0.12, 0.62, "boot"
        l = f.back + 0.05
        while f.height(0.0, l) < f.top - 0.075 and l < 0.5:
            l += 0.02
        return l + 0.10, 0.55, "roof"

    def spoilers(f):
        l, half, kind = f.stand()
        edge = f.edge() if kind == "boot" else f.back + 0.05 if kind == "bed" else l - 0.08
        xs = []
        x = 0.0
        while x < 1.2 and f.height(x, edge + 0.02) > f.height(0, edge + 0.02) - 0.07:
            xs.append(x)
            x += 0.06
        wide = max(0.45, (xs[-1] if xs else 0.6) - 0.02)
        on = lambda x, at: f.height(x, at, f.height(0.2, at))
        foot = 0.80 if kind == "bed" else half * 0.92

        def lip(p, up, run):
            rows = []
            for i in range(17):
                u = -1 + i / 8
                e = 1 - abs(u) ** 6
                x = u * wide
                h0, h1 = on(x, edge + 0.01), on(x, edge + run)
                rows.append([P(x, h1 - 0.02, edge + run), P(x, h1 + 0.004, edge + run), P(x, h0 + up * e * 0.8 + 0.004, edge + 0.02),
                             P(x, h0 + up * e + 0.004, edge - 0.035), P(x, h0 + up * e * 0.75, edge - 0.030), P(x, h0 - 0.02, edge + 0.005)])
            f.shell(p, rows, BODY)

        def blade(p, h, at, span, chord, mat, camber=0.02, lean=0.10, tip=0.0):
            rows = []
            for i in range(19):
                u = -1 + i / 9
                y = h - tip * abs(u) ** 4
                rows.append([P(u * span, y + dy + dl * -lean, at + dl) for dl, dy in (
                    (chord / 2, -0.006), (chord * 0.32, 0.012), (0.0, camber), (-chord / 2, camber * 0.9), (-chord / 2, camber * 0.9 - 0.010),
                    (0.0, camber - 0.018), (chord * 0.32, -0.012))])
            f.shell(p, rows, mat)

        def stalk(p, x, h, at, mat, thick=0.012, long=0.14, rake=0.05):
            for sg in (1, -1):
                g = on(x, at)
                f.slab(p, [(g - 0.03, at + long / 2 + rake), (g - 0.03, at - long / 2 + rake), (h, at - long * 0.36), (h, at + long * 0.36)],
                       (sg * (x - thick / 2), sg * (x + thick / 2)), mat)

        def plate(p, x, h, at, tall, long, mat):
            for sg in (1, -1):
                f.slab(p, [(h - tall * 0.55, at + long * 0.42), (h - tall * 0.55, at - long / 2), (h + tall * 0.45, at - long / 2),
                           (h + tall * 0.45, at + long * 0.25), (h, at + long / 2)], (sg * x, sg * (x + 0.012)), mat)

        ground = on(foot, l)
        if kind == "bed":
            # On the rail along the bed, wherever that is on this one.
            rail = max((on(x / 50, l), x / 50) for x in range(33, 62))
            ground, foot = rail
        # Over a bed everything stands on the rails and reaches from one to the other.
        near = lambda part: foot if kind == "bed" else foot * part
        reach = lambda span: foot + 0.05 if kind == "bed" else span

        def one(p):
            if kind == "bed":
                # A pickup has no edge for a lip: it gets the bar over the bed instead.
                blade(p, ground + 0.16, l, reach(0.86), 0.20, BODY)
                stalk(p, foot, ground + 0.16, l, BODY, 0.03)
            else:
                lip(p, 0.055, 0.18)

        def two(p):
            h = ground + (0.13 if kind != "roof" else 0.09)
            span = reach(min(wide, 0.80))
            blade(p, h, l - 0.05, span, 0.22, BODY, 0.022, tip=0.05 if kind != "bed" else 0)
            stalk(p, near(0.9), h, l - 0.03, BODY, 0.030, 0.12)

        def three(p):
            h = ground + (0.27 if kind != "roof" else 0.15)
            blade(p, h, l - 0.06, reach(0.80), 0.27, TRIM, 0.028)
            stalk(p, near(0.72), h, l - 0.03, CHROME if kind == "bed" else TRIM)
            plate(p, reach(0.80), h, l - 0.06, 0.15, 0.31, BODY)

        def four(p):
            h = ground + (0.38 if kind != "roof" else 0.21)
            blade(p, h, l - 0.10, reach(0.90), 0.32, TRIM, 0.034, 0.14)
            blade(p, h + 0.075, l - 0.25, reach(0.90), 0.12, BODY, 0.016, 0.42)
            # Held from above: the stays pass behind the blade and take it by its back.
            for sg in (1, -1):
                g = on(near(0.70), l)
                f.slab(p, [(g - 0.03, l + 0.12), (g - 0.03, l - 0.04), (h - 0.03, l + 0.005), (h + 0.06, l - 0.06), (h + 0.075, l - 0.12), (h + 0.105, l - 0.10),
                           (h + 0.085, l + 0.02), (h - 0.02, l + 0.09)], (sg * near(0.70), sg * (near(0.70) - 0.014)), TRIM)
            plate(p, reach(0.90), h + 0.02, l - 0.13, 0.22, 0.42, TRIM)
        for i, build in enumerate((one, two, three, four)):
            f.add(f"Spoiler{i + 1}", build)

    def bonnets(f):
        l0, l1 = f.cowl + 0.09, f.front - 0.16
        mid = f.height(0, (l0 + l1) / 2)
        # A van's bonnet falls away at once. What is left of it is what there is.
        while l1 > l0 + 0.2 and f.height(0, l1) < mid - 0.16:
            l1 -= 0.03
        wide = 0.70
        while wide > 0.3 and min(f.height(wide, l) - f.height(0, l) for l in (l0 + 0.03, (l0 + l1) / 2, l1 - 0.03)) < -0.075:
            wide -= 0.03
        run = l1 - l0
        hump = lambda u, v, w, p=2.0: max(0.0, 1 - abs(2 * u - 1) ** p / w ** p) if abs(2 * u - 1) < w else 0.0

        def one(p):
            f.patch(p, -0.30, 0.30, l0, l1 - 0.04, lambda u, v: 0.042 * hc.bump(u, 0.5, 0.62) * math.sin(math.pi * min(1, 0.12 + v * 0.88)) ** 0.6, BODY, 12, 10, 0.004)

        def louvres(p, x, at, width, count, pitch):
            for i in range(count):
                l = at + (i - (count - 1) / 2) * pitch
                h = f.height(x, l)
                p.box((x, h + 0.010, l), (width, 0.016, pitch * 0.82), TRIM)
                p.box((x, h + 0.026, l + pitch * 0.20), (width * 0.96, 0.012, pitch * 0.62), BODY, rot=0.20)

        def two(p):
            f.patch(p, -0.17, 0.17, l0, l1 - 0.03, lambda u, v: 0.034 * hc.bump(u, 0.5, 0.60) * (1 - 0.6 * v), BODY, 8, 10, 0.004)
            for sg in (1, -1):
                louvres(p, sg * min(0.42, wide - 0.12), l0 + run * 0.52, 0.27, 4, min(0.085, run * 0.12))

        def three(p):
            f.patch(p, -wide, wide, l0, l1, lambda u, v: 0.0, TRIM, 14, 12, 0.006)
            w, at, long = 0.23, l0 + run * 0.40, min(0.62, run * 0.62)
            top = f.height(0, at) + 0.115
            rows = []
            for i in range(9):
                v = i / 8
                l = at - long / 2 + long * v
                up = 0.105 * hc.bump(v, 0.92, 0.95)
                base = f.height(0, l)
                rows.append([P(-w - 0.03, base - 0.01, l), P(-w, base + up * 0.75, l), P(-w * 0.7, base + up, l), P(w * 0.7, base + up, l),
                             P(w, base + up * 0.75, l), P(w + 0.03, base - 0.01, l)])
            f.shell(p, rows, BODY)
            # The mouth, dark and a little inside.
            l = at + long / 2 + 0.003
            base = f.height(0, l)
            f.shell(p, [[P(x, base + a, l + d) for x, a in ((-w * 0.92, 0.012), (-w * 0.92, 0.066), (-w * 0.66, 0.088), (w * 0.66, 0.088), (w * 0.92, 0.066), (w * 0.92, 0.012))]
                        for d in (-0.05, 0.002)], TRIM)
            for sg in (1, -1):
                louvres(p, sg * min(0.48, wide - 0.10), l0 + run * 0.60, 0.22, 3, min(0.09, run * 0.13))
        for i, build in enumerate((one, two, three)):
            f.add(f"Bonnet{i + 1}", build)

    def scoop(f):
        if f.open:
            return
        l = f.cowl
        while f.height(0, l) < f.top - 0.045 and l > f.back + 0.5:
            l -= 0.02

        def one(p):
            long, w, tall = 0.46, 0.20, 0.105
            rows = []
            for i in range(8):
                v = i / 7
                at = l - 0.04 - long * v
                base = f.height(0, at)
                up = tall * (1 - v) ** 0.7
                side = f.height(w, at)
                rows.append([P(-w - 0.02, side - 0.01, at), P(-w, base + up * 0.7, at), P(-w * 0.75, base + up, at), P(w * 0.75, base + up, at),
                             P(w, base + up * 0.7, at), P(w + 0.02, side - 0.01, at)])
            f.shell(p, rows, BODY)
            base = f.height(0, l - 0.04)
            f.shell(p, [[P(x, base + a, l - 0.036 + d) for x, a in ((-w * 0.90, 0.016), (-w * 0.90, 0.064), (-w * 0.68, 0.088), (w * 0.68, 0.088), (w * 0.90, 0.064), (w * 0.90, 0.016))]
                        for d in (-0.05, 0.0)], TRIM)
            p.box((0, base + 0.05, l - 0.034), (0.012, 0.07, 0.012), BODY)
        f.add("Scoop1", one)

    def fenders(f):
        def one(p):
            for al in (f.wb, -f.wb):
                for sg in (1, -1):
                    low = f.low + 0.05
                    a0 = math.asin(max(-1.0, min(1.0, (low - f.axle) / f.arch)))
                    n = 18
                    rows = []
                    for i in range(n + 1):
                        a = a0 + (math.pi - 2 * a0) * i / n
                        c, s = math.cos(a), math.sin(a)
                        at = lambda r: (f.axle + r * s, al + r * c)
                        h, l = at(f.arch + 0.02)
                        x = f.flank(h, l) or f.spec["trackHalfFront"] + f.spec["tyreWidth"] / 2
                        h2, l2 = at(f.arch + 0.125)
                        x2 = f.flank(h2, l2)
                        x2 = x2 if x2 and x2 > x - 0.16 else x - 0.05
                        out = 0.055 * (0.55 + 0.45 * math.sin(math.pi * i / n))
                        rows.append([P(sg * (x - 0.05), *at(f.arch - 0.012)), P(sg * (x + out), *at(f.arch - 0.014)), P(sg * (x + out + 0.004), *at(f.arch + 0.012)),
                                     P(sg * (x + out * 0.85), *at(f.arch + 0.055)), P(sg * (x2 + 0.004), *at(f.arch + 0.125)), P(sg * (x2 - 0.03), *at(f.arch + 0.120))])
                    f.shell(p, rows, [TRIM, TRIM, BODY, BODY, BODY, BODY])
                    for i in range(2, n - 1, 4):
                        a = a0 + (math.pi - 2 * a0) * i / n
                        h, l = f.axle + (f.arch + 0.092) * math.sin(a), al + (f.arch + 0.092) * math.cos(a)
                        x = f.flank(h, l)
                        if x:
                            p.box((sg * (x + 0.026), h, l), (0.016, 0.018, 0.018), CHROME)
        f.add("Fenders1", one)

    def exhausts(f):
        pipes = f.spec["exhausts"]
        r = 0.055
        if min(l for _, _, l in pipes) > f.back + 0.6:
            # This one breathes out under its floor. Nobody pays for a pipe that cannot be seen, so a pair goes out at the back.
            low = min(f.under(0.5, f.back + d) for d in (0.12, 0.25, 0.40))
            pipes = [(x, low + 0.035, f.back - 0.05) for x in (-0.5, 0.5)]

        def tube(p, x, h, l, r, out, mat=CHROME, sides=16, slash=0.0):
            p.revolve((x, h, l), 'l', [(r * 0.92, 0.30), (r, 0.02), (r, -out), (r * 0.84, -out), (r * 0.80, -out + 0.10), (0, -out + 0.10)],
                      [mat, mat, CHROME, TRIM, TRIM], sides)

        def one(p):
            for x, h, l in pipes:
                tube(p, x, h, l, r * 1.25, 0.05)

        def two(p):
            for x, h, l in pipes:
                for d in (-1, 1):
                    tube(p, x + d * 0.062, h, l, r * 1.02, 0.055)

        def three(p):
            for x, h, l in pipes:
                tube(p, x, h + 0.01, l, r * 1.85, 0.09, CHROME, 20)

        def four(p):
            for x, h, l in pipes:
                for d in (-1, 1):
                    tube(p, x + d * 0.074, h + 0.012, l, r * 1.22, 0.10, TRIM, 18)
        for i, build in enumerate((one, two, three, four)):
            f.add(f"Exhaust{i + 1}", build)


def rod(part, a, b, r, mat, sides=6):
    t = (b - a).normalized()
    s = t.cross(Vector((1, 0, 0))).normalized()
    u = s.cross(t)
    tmp = Part()
    rows = [[q + (s * math.cos(2 * math.pi * j / sides) + u * math.sin(2 * math.pi * j / sides)) * r for j in range(sides)] for q in (a, b)]
    v, _ = tmp.grid(rows, mat, close=True)
    bmesh.ops.recalc_face_normals(tmp.bm, faces=tmp.bm.faces)
    part.take(tmp.bm, None)


args = sys.argv[sys.argv.index("--") + 1:]
preview = None
if "--preview" in args:
    i = args.index("--preview")
    preview = args[i + 1]
    del args[i:i + 2]
specs, models, names = args[0], args[1], args[2:]
for name in names or [q[:-5] for q in sorted(os.listdir(specs)) if q.endswith(".json")]:
    module = importlib.import_module(name.lower())
    spec = json.load(open(os.path.join(specs, name + ".json")))
    hc.reset()
    kit.WING = None
    body, wheel = module.build(spec), module.wheel(spec)
    f = Fitter(name, spec, body)
    for step in (f.fronts, f.skirts, f.rears, f.spoilers, f.bonnets, f.scoop, f.fenders, f.exhausts):
        step()
    made = list(f.parts.values())
    hc.export(made, os.path.join(models, name + "Parts.fbx"))
    print(f"[parts] {name}: {len(made)} parts, stand {f.stand()[2]}, cowl {f.cowl:.2f}, "
          + ", ".join(f"{o.name} {hc.triangles(o)}" for o in made))
    if preview:
        if kit.WING:
            kit.WING.hide_render = True
        sets = [("1", 1, 1, 1, 1, 1, 0, 0, 1), ("2", 2, 2, 2, 2, 2, 1, 0, 2), ("3", 3, 3, 3, 3, 3, 0, 1, 3), ("4", 3, 3, 3, 4, 3, 1, 1, 4)]
        kinds = ("Front", "Skirts", "Rear", "Spoiler", "Bonnet", "Scoop", "Fenders", "Exhaust")
        first = True
        for label, *chosen in sets:
            for o in made:
                o.hide_render = not any(n and o.name == f"{k}{n}" for k, n in zip(kinds, chosen))
            d = (spec["noseZ"] - spec["tailZ"]) * 1.45
            shots = {"front": (P(d * 0.60, 0.42, d * 0.72), 44), "rear": (P(-d * 0.58, 0.62, -d * 0.74), 44)}
            if first:
                hc.studio(preview, f"{name}_{label}", body, wheel, spec, shots, (800, 450))
                first = False
            else:
                s = bpy.context.scene
                for key, (loc, lens) in shots.items():
                    s.camera.location = loc
                    s.camera.data.lens = lens
                    s.camera.rotation_euler = (P(0, -0.12, 0) - loc).to_track_quat('-Z', 'Y').to_euler()
                    s.render.filepath = os.path.join(preview, f"{name}_{label}_{key}.png")
                    bpy.ops.render.render(write_still=True)
