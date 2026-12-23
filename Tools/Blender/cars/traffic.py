"""The cars that are only ever met on the road: all ten player cars again, a delivery van, a lorry and a bus.

A player car's own file is run a second time here with LowKit standing in for Kit. It reads the same
curves, lamps and grilles and lays each one down as cheaply as it can still be recognised from the car
behind, so a shape changed for the garage changes on the road too. The Fastback is written without the
kit and gets its few lines below; the three big vehicles exist nowhere else.

One model is one object, wheels included, standing on the road at height nought. The slots below are not
materials in the game: Unity folds them all into the vertex colours of a single one (CarModels.Traffic).

blender -b --factory-startup -P traffic.py -- <specs> <models> [name ...] [--preview dir]
"""
import bpy, bmesh, importlib, json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True
import horizon_car as hc
import cockpit
import kit
from horizon_car import *

cockpit.HOLLOW = False

LEFT, RIGHT, TYRE, RIM, CARGO = range(9, 14)
ALL = SLOTS + [("09_IndicatorLeft", (0.8, 0.25, 0.01), 0, 0.3), ("10_IndicatorRight", (0.8, 0.25, 0.01), 0, 0.3),
               ("11_Tyre", (0.015, 0.015, 0.016), 0, 0.85), ("12_Rim", (0.55, 0.56, 0.58), 0.6, 0.35),
               ("13_Cargo", (0.72, 0.71, 0.66), 0, 0.5)]
NAMES = ["Fastback", "Estate", "Van", "Pickup", "Hatchback", "Coupe", "Liftback", "Saloon", "Notchback", "Offroader",
         "Delivery", "Lorry", "Bus"]


class LowPart(Part):
    """Boxes without their bevels or their hidden backs, and round things with fewer sides."""

    def box(self, c, s, mat, bevel=0.0, taper=(1, 1), rot=0.0, segments=1):
        if mat == INTERIOR or sorted(s)[1] < 0.028:
            return
        super().box(c, s, mat, 0.0, taper, rot)

    def revolve(self, c, axis, profile, mats, sides=24, phase=0.0, squash=1.0):
        super().revolve(c, axis, profile, mats, min(sides, 10), phase, squash)

    def face(self, end, x, h, l, w, t, mat):
        """A rectangle looking out of the front (end 1) or the back (end -1)."""
        s = w / 2 * end
        self.quad([P(x + s, h - t / 2, l), P(x - s, h - t / 2, l), P(x - s, h + t / 2, l), P(x + s, h + t / 2, l)], mat)

    def side(self, sg, x, h0, h1, l0, l1, mat):
        """A rectangle looking out of one flank."""
        a, b = (l0, l1) if sg > 0 else (l1, l0)
        self.quad([P(sg * x, h0, a), P(sg * x, h0, b), P(sg * x, h1, b), P(sg * x, h1, a)], mat)


class LowKit(kit.Kit):
    RINGS = (0, 2, 4, 6, 8, 10, 12, 13, 16)

    def __init__(k, *a, **kw):
        super().__init__(*a, **kw)
        k.car = LowPart()
        k.lamps = {1: [], -1: []}

    def _lower(k):
        marks = sorted([k.back, k.back + 0.09, k.front - 0.09, k.front, k.cabin[0], k.cabin[1], k.wb, -k.wb]
                       + [s * k.wb + d for s in (1, -1) for d in (-0.62, 0.62)])
        ls = [marks[0]]
        for m in marks[1:]:
            if m - ls[-1] < 0.06:
                continue
            n = max(1, round((m - ls[-1]) / 0.75))
            ls += [ls[-1] + (m - ls[-1]) * i / n for i in range(1, n)] + [m]
        ls[-1] = k.front
        hull, rows = LowPart(), []
        for l in ls:
            sec = [k._section(l)[i] for i in k.RINGS]
            rows.append([P(x, h, l) for x, h in sec] + [P(-x, h, l) for x, h in sec[-2:0:-1]])
        v, _ = hull.grid(rows, lambda i, j: TRIM if j in (0, 15) else BODY, close=True)
        hull.cap(v[0], BODY)
        hull.cap(v[-1], BODY, flip=True)
        bmesh.ops.recalc_face_normals(hull.bm, faces=hull.bm.faces)
        k.shell = hull.to_object("shell", ALL)
        for al in (k.wb, -k.wb):
            for sg in (1, -1):
                x0, x1 = (0.80, 1.8) if sg > 0 else (-1.8, -0.80)
                p = Part()
                p.revolve((0, k.axle_h, al), 'x', [(0, x0), (k.arch_r, x0), (k.arch_r, x1), (0, x1)], TRIM, 14)
                bmesh.ops.recalc_face_normals(p.bm, faces=p.bm.faces)
                boolean(k.shell, p.to_object("cutter", ALL))
        return k.shell

    def cut(k, build):
        pass

    def recess(k, end, h, width, height, depth, x=0.0, mat=TRIM, bevel=0.03):
        for sg in ((1, -1) if x else (1,)):
            k.car.face(end, sg * x, h, k.at(end, 0.006), width, height, mat)

    def arches(k, lip=0.016, width=0.040, mat=BODY):
        """Only where they are a colour of their own."""
        if mat == BODY:
            return
        for al in (k.wb, -k.wb):
            for sg in (1, -1):
                strips, n = [[], []], 8
                a0 = math.asin(max(-1, min(1, (k.sill(al) + 0.03 - k.axle_h) / k.arch_r)))
                for i in range(n + 1):
                    a = a0 + (math.pi - 2 * a0) * i / n
                    for q, dr in enumerate((-0.004, width)):
                        r = k.arch_r + dr
                        p, _ = k.lay.side(sg, k.axle_h + (r + 0.02) * math.sin(a), al + (r + 0.02) * math.cos(a))
                        x = (abs(p.x) if p and abs(p.x) > k.half(al) - 0.25 else k.half(al)) + 0.012
                        strips[q].append(P(sg * x, k.axle_h + r * math.sin(a), al + r * math.cos(a)))
                k.car.grid(strips, mat, flip=sg > 0)

    def side_line(k, pts, width=0.013, mat=TRIM, on=None):
        """Door gaps are what makes a flank a door, so the upright ones stay, each a single strip."""
        for a, b in zip(pts, pts[1:]):
            if abs(a[0] - b[0]) < 0.25 or abs(a[1] - b[1]) > 0.2:
                continue
            for sg in (1, -1):
                ribbon(k.car, [(on or k.lay).side(sg, h, l) for h, l in path([a, b], 0.3)], max(width, 0.016), 0.006, mat)

    def top_line(k, *a, **kw):
        pass

    def end_line(k, end, pts, width=0.013, mat=TRIM):
        for a, b in zip(pts, pts[1:]):
            for sg in (1, -1):
                x, h = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
                k.car.face(end, sg * x, h, k.at(end, 0.006), max(width, abs(a[0] - b[0])), max(width, abs(a[1] - b[1])), mat)

    def house(k):
        marks = [k.cabin[0], k.cabin[1]]
        for s in k.sides:
            marks += s
        slopes = []
        for s in (k.screen, k.rear):
            if s:
                top, base, a, b = s
                g = (top + (base - top) * a, top + (base - top) * b)
                slopes.append(g)
                marks += [top, *g]
        marks, gl = sorted(marks), []
        for m in marks:
            if not gl or m - gl[-1] > 0.045:
                gl.append(m)
        gl[-1] = marks[-1]
        rows = []
        for l in gl:
            g = k._green(l)
            g = [g[0], g[2], g[3], g[5], g[6], g[8]]
            rows.append([P(x, h, l) for x, h in g] + [P(-x, h, l) for x, h in g[-2::-1]])

        def slot(i, j):
            m = (gl[i] + gl[i + 1]) / 2
            if j in (4, 5) and any(min(s) - 0.03 < m < max(s) + 0.03 for s in slopes):
                return GLASS
            if j in (1, 8):
                if any(a - 0.03 < m < b + 0.03 for a, b in k.sides):
                    return GLASS
                if any(a - 0.03 < m < b + 0.03 for a, b in k.pillars):
                    return TRIM
            return BODY
        house = Part()
        _, gf = house.grid(rows, slot)
        house.bm.normal_update()
        if sum(f.normal.z * f.calc_area() for f in house.bm.faces) < 0:
            bmesh.ops.reverse_faces(house.bm, faces=house.bm.faces)
        k.hobj = house.to_object("house", ALL)
        k.glasshouse = Skin(k.hobj)

    def at(k, end, out=0.0):
        # Nothing is cut into this face, so what the garage car carries in a recess stands on the surface.
        return super().at(end, max(out, 0.0) + 0.008)

    def round_lamp(k, end, x, h, r, mat=HEAD, out=0.0, ring=CHROME, core=None):
        turn = (lambda p: p[::-1]) if end > 0 else (lambda p: p)
        for sg in (1, -1):
            c = (sg * x, h, k.at(end, out))
            k.car.revolve(c, 'l', turn([(r + 0.018, 0.004 * end), (r, 0.010 * end)]), ring, 10)
            k.car.revolve(c, 'l', turn([(r, 0.010 * end), (0, 0.022 * end)]), mat, 10)
        if mat in (HEAD, TAIL):
            k.lamps[end].append((x, h, r * 2, r * 2, out + 0.02))

    def lens(k, end, x, h, w, t, mat, out=0.0, frame=TRIM, edge=0.018, bevel=0.012):
        for sg in ((1, -1) if x else (1,)):
            if frame is not None:
                k.car.face(end, sg * x, h, k.at(end, max(out, 0) + 0.004), w + edge * 2, t + edge * 2, frame)
            k.car.face(end, sg * x, h, k.at(end, max(out, 0) + 0.012), w, t, mat)
        if mat in (HEAD, TAIL) and x:
            k.lamps[end].append((x, h, w, t, out + 0.012))

    def bars(k, end, h, w, t, count, mat, out=-0.05, thick=0.014, upright=False, x=0.0):
        if mat == TRIM:
            return
        few = min(count, 5)
        thick = max(thick * count / few, 0.016)
        for sg in ((1, -1) if x else (1,)):
            for i in range(few):
                u = (i + 0.5) / few - 0.5
                if upright:
                    k.car.face(end, sg * x + u * w, h, k.at(end, 0.006), thick, t, mat)
                else:
                    k.car.face(end, sg * x, h + u * t, k.at(end, 0.006), w, thick, mat)

    def surround(k, end, h, w, t, mat=CHROME, out=0.0, thick=0.022, x=0.0):
        for sg in ((1, -1) if x else (1,)):
            for s in (1, -1):
                k.car.face(end, sg * x, h + s * t / 2, k.at(end, max(out, 0) + 0.007), w + thick, thick, mat)
                k.car.face(end, sg * x + s * w / 2, h, k.at(end, max(out, 0) + 0.007), thick, t, mat)

    def bumper(k, end, h, height, run=0.38, mat=CHROME, proud=0.070, strip=None, corner=0.10):
        face_l = k.front if end > 0 else k.back
        wide, face, inner = k.half(face_l) + 0.014, face_l + end * proud, face_l - end * run
        p, _ = k.lay.side(1, h, inner)
        x = (p.x if p and p.x > k.half(inner) - 0.25 else k.half(inner)) + 0.010
        spine = [(x, inner), (wide, face - end * 0.10), (wide - 0.10, face)]
        spine += [(-a, b) for a, b in spine[::-1]]
        rows = [[P(a, h + dh * height, l) for dh in (-0.5, 0.5)] for a, l in spine]
        k._facing(rows, mat, lambda n: n.y * end)
        for s in (1, -1):
            k._facing([[P(a, h + s * height / 2, l), P(a * 0.8, h + s * height / 2, face_l - end * 0.05)] for a, l in spine[1:5]],
                      mat, lambda n: n.z * s)
        if strip is not None:
            k.car.face(end, 0, h, face + end * 0.004, 2 * (wide - 0.10), height * 0.24, strip)

    def plate(k, end, h, out=0.0, w=0.50, t=0.12):
        k.car.face(end, 0, h, k.at(end, max(out, 0) + 0.022), w, t, PLATE)

    def exhausts(k, r=0.050, sides=14):
        for x, h, l in k.spec["exhausts"]:
            k.car.revolve((x, h, l), 'l', [(r, 0.20), (r, 0.0), (0, 0.004)], [CHROME, TRIM], 6)

    def handle(k, l, drop=0.12, mat=TRIM, size=(0.026, 0.026, 0.135)):
        h = k.belt(l) - drop
        for sg in (1, -1):
            p, _ = k.lay.side(sg, h, l)
            if p:
                k.car.side(sg, abs(p.x) + 0.012, h - 0.016, h + 0.016, l - 0.07, l + 0.07, mat)

    def mirror(k, l, mat=BODY, size=(0.155, 0.105, 0.075), up=0.075):
        h = k.belt(l) + up
        for sg in (1, -1):
            k.car.box((sg * (k.half(l) + size[0] / 2), h, l), (size[0] + 0.08, *size[1:]), mat)

    def cap(k, *a, **kw):
        pass

    wipers = cap

    def tube(k, pts, r=0.018, mat=TRIM, mirror=True, sides=8):
        super().tube([pts[0], *pts[1:-1][::max(1, (len(pts) - 2) // 3)], pts[-1]], r, mat, mirror, 3 if r < 0.03 else 4)

    def wing(k, l, h, half, chord=0.27, stalk=0.55, plate_h=0.11, thick=0.028, sweep=0.0, mat=BODY):
        k.car.box((0, h, l), (half * 2, 0.034, chord), mat)
        for sg in (1, -1):
            if plate_h:
                k.car.side(sg, half + 0.003, h - plate_h / 2, h + plate_h / 2, l - chord / 2, l + chord / 2, mat)
            p, _ = k.lay.top(sg * stalk, l)
            base = (p.z if p else k.deck(l)) - 0.02
            k.car.box((sg * stalk, (base + h) / 2, l), (0.034, h - base, 0.14), mat)

    def lip(k, l, h, width, height=0.05, depth=0.16, mat=BODY):
        k._facing([[P(s * width, h - 0.02, l - 0.01), P(s * width, h + height, l), P(s * width, h, l + depth)] for s in (-1, 1)],
                  mat, lambda n: n.z)

    def cladding(k, h0, h1, mat=TRIM, gap=0.015):
        a = k.wb - k.arch_r - gap
        for sg in (1, -1):
            rows = [[P(sg * ((abs(p.x) if p else k.half(l)) + 0.012), h, l)
                     for l in (-a, 0, a) for p in (k.lay.side(sg, h, l)[0],)] for h in (h0, h1)]
            k._facing(rows, mat, lambda n: n.x * sg)

    def indicators(k):
        """At the outer edge of each lamp cluster, and one on the flank for a car alongside."""
        for end, mats in ((1, HEAD), (-1, TAIL)):
            x, h, w, t, out = max(k.lamps[end], key=lambda q: (round(q[0] + q[2] / 2, 1), q[1]))
            for sg, mat in ((1, RIGHT), (-1, LEFT)):
                k.car.face(end, sg * (x + w / 2 - 0.045), h, k.at(end, max(out, 0) + 0.012), 0.105, max(t, 0.075), mat)
        l = k.wb - k.arch_r - 0.16
        h = k.belt(l) - 0.17
        for sg, mat in ((1, RIGHT), (-1, LEFT)):
            p, _ = k.lay.side(sg, h, l)
            k.car.side(sg, abs(p.x) + 0.014, h - 0.025, h + 0.025, l - 0.06, l + 0.06, mat)

    def finish(k):
        k.indicators()
        for o in (k.shell, k.hobj):
            k.car.add_object(o)
            bpy.data.objects.remove(o)
        bm = k.car.bm
        for end, (back_, lean), room in ((1, k.nose, k.front - k.wb - k.arch_r), (-1, k.tail, -k.back - k.wb - k.arch_r)):
            tip = k.front if end > 0 else -k.back
            reach = max(0.12, room - 0.05)
            low = tip - reach
            wide, mid = k.half(k.front if end > 0 else k.back), -0.15
            if back_:
                for x in (-0.62, 0, 0.62):
                    near = [f for f in bm.faces if max(v.co.y * end for v in f.verts) > low]
                    geom = list({e for f in near for e in f.edges} | {v for f in near for v in f.verts}) + near
                    bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-4, plane_co=(x * wide, 0, 0), plane_no=(1, 0, 0))
            for v in bm.verts:
                l = v.co.y * end
                if l > low:
                    u = min(1.15, abs(v.co.x) / wide)
                    v.co.y -= end * kit.smooth((l - low) / reach) * (back_ * u ** 2.4 + lean * (v.co.z - mid))
        return k.car


def fastback(spec):
    f, b = spec["stations"][-1]["z"], spec["stations"][0]["z"]
    k = LowKit(spec,
               deck=[(b, 0.27), (b + 0.10, 0.325), (-2.72, 0.315), (-1.0, 0.27), (0.9, 0.29), (1.12, 0.345), (2.3, 0.352),
                     (f, 0.31)],
               roof=[(-2.66, 0.345), (-2.30, 0.415), (-1.80, 0.545), (-1.30, 0.655), (-0.85, 0.725), (-0.45, 0.752), (0.0, 0.757),
                     (0.24, 0.748), (0.34, 0.725), (0.75, 0.555), (1.08, 0.360)],
               tuck=[(-2.66, 0.93), (-2.0, 0.90), (-1.3, 0.855), (-0.56, 0.815), (0.24, 0.805), (0.7, 0.865), (1.08, 0.95)],
               cabin=(-2.66, 1.08), screen=(0.30, 1.08, 0.08, 0.94), rear=(-0.56, -2.60, 0.02, 0.88),
               sides=[(-0.56, 0.80), (-1.36, -0.68)], pillars=[(-0.68, -0.56)], haunch=1.1, nose=(0.10, 0.04), tail=(0.05, 0.0))
    k.recess(1, 0.01, 2 * k.half(f) - 0.22, 0.285, 0.1)
    k.recess(1, -0.435, 1.10, 0.10, 0.1)
    k.recess(-1, 0.055, 2 * k.half(b) - 0.18, 0.25, 0.1)
    k.skin()
    k.house()
    k.round_lamp(1, k.half(f) - 0.265, 0.01, 0.118)
    k.surround(1, 0.01, 1.10, 0.235, CHROME, thick=0.016)
    k.bars(1, 0.01, 1.08, 0.21, 4, CHROME, thick=0.012)
    k.bumper(1, -0.235, 0.115, run=0.36)
    k.bumper(-1, -0.170, 0.115, run=0.42)
    for i in range(3):
        k.lens(-1, k.half(b) - 0.19 - i * 0.150, 0.055, 0.105, 0.168, TAIL, frame=CHROME, edge=0.012)
    k.plate(-1, -0.365)
    k.exhausts()
    k.lip(b, 0.29, k.half(b) - 0.12)
    k.door(0.92, -0.72)
    k.handle(-0.52)
    k.mirror(0.62)
    return k.finish()


def wheels(part, r, half_width, rim, axles):
    """Five-sided spokes painted rather than modelled: alternate wedges of the disc, dark and light."""
    n = 10
    for x, l in axles:
        for sg in (1, -1):
            c = (sg * x, r, l)
            out = sg * half_width
            ring = lambda rad, dx: [P(c[0] + dx, r + rad * math.sin(2 * math.pi * i / n), l + rad * math.cos(2 * math.pi * i / n))
                                    for i in range(n)]
            inner, tread, edge, hub = ring(r, -out), ring(r, out * 0.9), ring(rim, out), P(c[0] + out * 0.86, r, l)
            for i in range(n):
                j = (i + 1) % n
                for q, m in (([inner[i], inner[j], tread[j], tread[i]], TYRE), ([tread[i], tread[j], edge[j], edge[i]], TYRE),
                             ([edge[i], edge[j], hub], RIM if i % 2 else TYRE)):
                    part.quad(q if sg > 0 else q[::-1], m)
            # The side towards the car. Under a tall one the far wheels are seen from there, and were half a tyre.
            part.quad(inner[::-1] if sg > 0 else inner, TYRE)


def car(name, specs):
    spec = json.load(open(os.path.join(specs, name + ".json")))
    if name == "Fastback":
        part = fastback(spec)
    else:
        module = importlib.import_module(name.lower())
        module.Kit = LowKit
        part = module.build(spec)
    if name == "Pickup":
        # Its bed is cut out of the garage car. Here it is a dark floor laid on the deck.
        l0, l1 = module.BED
        part.quad([P(-1.10, 0.700, l0), P(1.10, 0.700, l0), P(1.10, 0.700, l1), P(-1.10, 0.700, l1)], TRIM)
    for v in part.bm.verts:
        v.co.z += spec["rideHeight"]
    axles = [(spec["trackHalfFront"], spec["wheelBaseHalf"]), (spec["trackHalfRear"], -spec["wheelBaseHalf"])]
    r = spec["wheelRadius"]
    wheels(part, r, spec["tyreWidth"] / 2, r * (spec["rimFraction"] + 0.09), axles)
    return part, r, axles


# --- The big ones. Boxes by trade, so they are built from slabs with their corners taken off.

def slab(part, x, h0, h1, l0, l1, mat, edge=0.06, front=0.0, top=None):
    """A box from l0 to l1 with chamfered long edges. front leans the +l end back by that much at the top."""
    rows = []
    for l, lean in ((l0, 0.0), (l1, front)):
        ring = [(x, h0), (x, h1 - edge), (x - edge, h1), (-x + edge, h1), (-x, h1 - edge), (-x, h0)]
        rows.append([P(a, h, l - lean * (h - h0) / (h1 - h0)) for a, h in ring])
    v, faces = part.grid(rows, lambda i, j: (top if top is not None and j == 2 else mat), close=True)
    a, b = part.cap(v[0], mat), part.cap(v[1], mat, flip=True)
    fs = list(faces.values()) + [a, b]
    bmesh.ops.recalc_face_normals(part.bm, faces=fs)


def lamp_row(part, end, l, lamps):
    """(x, h, w, t, slot) on both sides; the indicators sort themselves out."""
    for x, h, w, t, mat in lamps:
        for sg in (1, -1):
            m = (RIGHT if sg > 0 else LEFT) if mat == LEFT else mat
            part.face(end, sg * x, h, l + end * 0.012, w, t, m)


def arch(part, x, r, l, big):
    """A wheel's dark opening, painted on the flank of a body that keeps going behind it."""
    n = 7
    for sg in (1, -1):
        pts = [P(sg * (x + 0.006), max(0.30, r + big * math.sin(math.pi * i / n)), l + big * math.cos(math.pi * i / n)) for i in range(n + 1)]
        part.quad(pts if sg > 0 else pts[::-1], TRIM)


def mirrors(part, x, h, l, t=0.36):
    for sg in (1, -1):
        part.box((sg * (x + 0.14), h, l), (0.20, t, 0.12), TRIM)
        part.box((sg * (x + 0.02), h + t / 2 - 0.03, l), (0.16, 0.04, 0.04), TRIM)


def delivery():
    p, x, r = LowPart(), 1.24, 0.42
    axles = [(1.08, 2.15), (1.08, -2.05)]
    # The body from the bulkhead back, the bonnet, and a screen running from one to the other.
    slab(p, x, 0.42, 3.02, -3.50, 1.45, BODY, edge=0.14)
    prof = [(1.45, 3.00), (2.02, 2.74), (2.92, 1.62), (3.42, 1.32), (3.50, 0.95), (3.50, 0.42)]
    wide = [x - 0.10, x - 0.12, x - 0.02, x - 0.10, x - 0.06, x - 0.06]
    for (a, wa), (b, wb), m in zip(zip(prof, wide), list(zip(prof, wide))[1:], (BODY, GLASS, BODY, BODY, BODY)):
        p.quad([P(wa, a[1], a[0]), P(wb, b[1], b[0]), P(-wb, b[1], b[0]), P(-wa, a[1], a[0])], m)
    p.quad([P(-1.16, 0.42, 3.5), P(-1.16, 0.42, 1.45), P(1.16, 0.42, 1.45), P(1.16, 0.42, 3.5)], TRIM)
    for sg in (1, -1):
        def flank(pts, m):
            q = [P(sg * a, h, l) for a, h, l in pts]
            p.quad(q if sg > 0 else q[::-1], m)
        flank([(x, 0.42, 1.45), (x - 0.06, 0.42, 3.5), (x - 0.06, 0.95, 3.5), (x - 0.10, 1.32, 3.42), (x - 0.02, 1.62, 2.92), (x, 1.62, 1.45)], BODY)
        flank([(x, 1.62, 1.45), (x - 0.02, 1.62, 2.92), (x - 0.12, 2.74, 2.02), (x - 0.10, 3.00, 1.45)], BODY)
        flank([(x + 0.012, 1.68, 1.42), (x - 0.004, 1.68, 2.72), (x - 0.095, 2.58, 2.02), (x - 0.055, 2.58, 1.42)], GLASS)
        p.side(sg, x + 0.008, 0.72, 0.88, -3.42, 1.44, TRIM)
        for l in (1.38, 0.10, -1.35):
            p.side(sg, x + 0.008, 0.50, 2.86, l, l + 0.022, TRIM)
        p.side(sg, x + 0.010, 1.98, 2.02, -3.3, 0.10, TRIM)
        p.side(sg, x + 0.014, 1.50, 1.54, 1.50, 1.68, TRIM)
        p.side(sg, x + 0.014, 1.14, 1.20, 1.62, 1.76, RIGHT if sg > 0 else LEFT)
    p.box((0, 0.56, 3.53), (2.30, 0.30, 0.14), TRIM)
    p.face(1, 0, 1.08, 3.512, 1.30, 0.24, TRIM)
    p.face(1, 0, 0.60, 3.612, 0.52, 0.12, PLATE)
    lamp_row(p, 1, 3.50, [(0.92, 1.02, 0.40, 0.26, HEAD), (1.10, 1.02, 0.09, 0.26, LEFT)])
    lamp_row(p, -1, -3.50, [(1.14, 1.30, 0.13, 0.34, TAIL), (1.14, 1.60, 0.13, 0.20, LEFT)])
    for sg in (1, -1):
        p.face(-1, sg * 0.52, 2.22, -3.512, 0.80, 0.66, GLASS)
    p.face(-1, 0, 1.72, -3.510, 0.030, 2.34, TRIM)
    p.face(-1, 0.28, 0.98, -3.514, 0.50, 0.12, PLATE)
    p.box((0, 0.50, -3.54), (2.36, 0.20, 0.16), TRIM)
    mirrors(p, x - 0.02, 1.86, 2.42)
    for a, l in axles:
        arch(p, x, r, l, 0.56)
    wheels(p, r, 0.15, 0.27, [(x - 0.13, l) for _, l in axles])
    return p, r, axles


def lorry():
    p, x, r = LowPart(), 1.30, 0.54
    axles = [(1.12, 3.15), (1.12, -2.10)]
    # Chassis, then the cab in the traffic's own paint, then a pale box on the back.
    p.box((0, 0.86, -0.3), (0.95, 0.30, 7.6), TRIM)
    slab(p, x - 0.03, 0.62, 3.10, 2.30, 4.40, BODY, edge=0.12, front=0.26)
    slab(p, x, 1.18, 3.95, -4.40, 2.10, CARGO, edge=0.05)
    slab(p, x - 0.16, 3.08, 3.66, 2.45, 3.70, BODY, edge=0.12, front=0.75)
    lean = lambda h: 4.40 - 0.26 * (h - 0.62) / 2.48 + 0.012
    for (h0, h1, w, m) in ((1.92, 2.90, 2.26, GLASS), (0.98, 1.62, 1.70, TRIM)):
        p.quad([P(w / 2, h0, lean(h0)), P(-w / 2, h0, lean(h0)), P(-w / 2 + 0.03, h1, lean(h1)), P(w / 2 - 0.03, h1, lean(h1))], m)
    for i in range(3):
        h = 1.12 + i * 0.18
        p.face(1, 0, h, lean(h - 0.03) + 0.010, 1.60, 0.045, CHROME)
    p.box((0, 0.66, 4.40), (2.50, 0.40, 0.20), TRIM)
    p.face(1, 0, 0.62, 4.512, 0.52, 0.12, PLATE)
    lamp_row(p, 1, 4.50, [(0.98, 0.70, 0.36, 0.20, HEAD), (1.20, 0.70, 0.08, 0.20, LEFT)])
    for sg in (1, -1):
        p.side(sg, x - 0.018, 1.96, 2.78, 2.85, 3.98, GLASS)
        for l in (2.72, 4.05):
            p.side(sg, x - 0.020, 0.95, 2.86, l, l + 0.022, TRIM)
        p.side(sg, x - 0.014, 1.70, 1.75, 2.82, 3.02, TRIM)
        p.side(sg, x - 0.012, 1.36, 1.44, 4.02, 4.18, RIGHT if sg > 0 else LEFT)
        # Frame of the box, a coloured band along it, and the guard between the axles.
        for l in (-4.38, 2.0):
            p.side(sg, x + 0.006, 1.18, 3.90, l, l + 0.08, CHROME)
        p.side(sg, x + 0.006, 1.18, 1.27, -4.38, 2.08, CHROME)
        p.side(sg, x + 0.008, 1.62, 2.02, -4.28, 2.0, BODY)
        p.box((sg * (x - 0.06), 0.82, 0.55), (0.05, 0.34, 3.0), TRIM)
    p.box((0, 0.66, -4.32), (2.40, 0.16, 0.12), TRIM)
    p.box((0, 0.94, -4.30), (2.44, 0.26, 0.10), TRIM)
    lamp_row(p, -1, -4.35, [(0.92, 0.94, 0.34, 0.16, TAIL), (1.14, 0.94, 0.10, 0.16, LEFT)])
    p.face(-1, 0, 0.94, -4.362, 0.52, 0.12, PLATE)
    p.face(-1, 0, 2.55, -4.412, 0.030, 2.60, TRIM)
    for sg in (1, -1):
        p.face(-1, sg * 0.35, 2.55, -4.418, 0.035, 2.50, CHROME)
        p.face(-1, sg * 1.26, 2.55, -4.412, 0.06, 2.60, CHROME)
    p.face(-1, 0, 3.88, -4.412, 2.52, 0.08, CHROME)
    mirrors(p, x - 0.02, 2.34, 4.10, 0.52)
    arch(p, x - 0.03, r, 3.15, 0.70)
    wheels(p, r, 0.17, 0.31, [(x - 0.20, 3.15), (x - 0.18, -2.10)])
    return p, r, axles


def bus():
    p, x, r = LowPart(), 1.32, 0.52
    axles = [(1.14, 3.25), (1.14, -2.35)]
    slab(p, x, 0.38, 3.32, -5.20, 5.20, BODY, edge=0.16, front=0.16)
    p.box((0, 3.38, -1.6), (1.7, 0.20, 2.6), CARGO)
    p.box((0, 3.36, 2.4), (1.5, 0.14, 1.5), CARGO)
    lean = lambda h: 5.20 - 0.16 * (h - 0.38) / 2.94 + 0.012
    p.quad([P(1.20, 1.22, lean(1.22)), P(-1.20, 1.22, lean(1.22)), P(-1.16, 2.74, lean(2.74)), P(1.16, 2.74, lean(2.74))], GLASS)
    # The blind over the screen carries no words, only the lit strip a route number would be on.
    p.quad([P(1.10, 2.82, lean(2.82)), P(-1.10, 2.82, lean(2.82)), P(-1.08, 3.10, lean(3.10)), P(1.08, 3.10, lean(3.10))], TRIM)
    p.quad([P(0.60, 2.88, lean(2.88) + 0.006), P(-0.60, 2.88, lean(2.88) + 0.006), P(-0.60, 3.04, lean(3.04) + 0.006), P(0.60, 3.04, lean(3.04) + 0.006)], PLATE)
    p.box((0, 0.52, 5.20), (2.54, 0.28, 0.12), TRIM)
    p.face(1, 0, 0.54, 5.272, 0.52, 0.12, PLATE)
    lamp_row(p, 1, 5.19, [(0.96, 0.88, 0.34, 0.20, HEAD), (1.18, 0.88, 0.08, 0.20, LEFT)])
    for sg in (1, -1):
        # One dark band of glass with body-coloured posts standing across it, and a pale waistline.
        p.side(sg, x + 0.006, 1.42, 2.74, -4.95, 4.95, GLASS)
        for i in range(6):
            l = -3.55 + i * 1.42
            p.side(sg, x + 0.010, 1.42, 2.74, l, l + 0.07, TRIM)
        p.side(sg, x + 0.008, 1.22, 1.34, -5.1, 4.98, CARGO)
        p.side(sg, x + 0.012, 1.02, 1.10, 4.30, 4.46, RIGHT if sg > 0 else LEFT)
    # Doors on the kerb side: this world drives on the right.
    for l0 in (3.95, -0.55):
        p.side(1, x + 0.012, 0.44, 2.74, l0, l0 + 0.95, TRIM)
        for q in (0.04, 0.50):
            p.side(1, x + 0.016, 0.58, 2.66, l0 + q, l0 + q + 0.41, GLASS)
    p.face(-1, 0, 2.16, -5.212, 2.20, 0.96, GLASS)
    p.face(-1, 0, 0.98, -5.212, 1.50, 0.62, TRIM)
    for i in range(3):
        p.face(-1, 0, 0.82 + i * 0.16, -5.220, 1.36, 0.035, CARGO)
    lamp_row(p, -1, -5.20, [(1.16, 1.12, 0.16, 0.36, TAIL), (1.16, 1.42, 0.16, 0.18, LEFT)])
    p.box((0, 0.50, -5.21), (2.54, 0.24, 0.12), TRIM)
    p.face(-1, 0, 0.52, -5.282, 0.52, 0.12, PLATE)
    mirrors(p, x, 2.42, 5.16, 0.46)
    for _, l in axles:
        arch(p, x, r, l, 0.66)
    wheels(p, r, 0.16, 0.30, [(x - 0.14, l) for _, l in axles])
    return p, r, axles


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    preview = None
    if "--preview" in args:
        i = args.index("--preview")
        preview = args[i + 1]
        del args[i:i + 2]
    specs, models = args[:2]
    for name in args[2:] or NAMES:
        hc.reset()
        part, r, axles = {"Delivery": delivery, "Lorry": lorry, "Bus": bus}.get(name, lambda: car(name, specs))()
        # Where a wheel turns, for the shader that turns it: the height and the place along the car of its axle.
        uv = part.bm.loops.layers.uv.new("Axle")
        for f in part.bm.faces:
            if f.material_index in (TYRE, RIM):
                l = min((a for _, a in axles), key=lambda a: abs(a - f.calc_center_median().y))
                for loop in f.loops:
                    loop[uv].uv = (r, l)
        o = part.to_object("Traffic", ALL, 30)
        hc.export([o], os.path.join(models, f"Traffic{name}.fbx"))
        co = [v.co for v in o.data.vertices]
        lo, hi = ([f(c[i] for c in co) for i in range(3)] for f in (min, max))
        print(f"[car] {name}: {hc.triangles(o)} tris, x {lo[0]:.2f}..{hi[0]:.2f} l {lo[1]:.2f}..{hi[1]:.2f} h {lo[2]:.2f}..{hi[2]:.2f}")
        if preview:
            glass = bpy.data.materials["01_Glass"]
            glass.node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = 1
            empty = bpy.data.objects.new("none", bpy.data.meshes.new("none"))
            hc.studio(preview, "T_" + name, o, empty, {"rideHeight": 0, "trackHalfFront": 0, "trackHalfRear": 0, "wheelBaseHalf": 0,
                                                      "suspensionRestLength": 0, "noseZ": hi[1], "tailZ": lo[1]},
                      shots={k: (P(x * hi[1], h, l * hi[1]), 42) for k, x, h, l in (
                          ("front34", 2.2, 2.6, 2.7), ("rear34", -2.2, 2.8, -2.7), ("side", 3.8, 1.2, 0))}, size=(960, 540), aim=hi[2] * 0.42)


if __name__ == "__main__":
    main()
