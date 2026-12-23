"""The place behind the wheel: dashboard, instruments, seats, doors and lining, for every car its own.

Everything hangs off the eye, and the eye is placed so that the road can be seen: as high as the roof
allows and as far forward as the edge of the windscreen asks. The wheel, the instruments and the seat then
come to where the driver is. Built the other way round, off a wheel that stood where there was room, the low
cars showed a bonnet and no road.

One mesh and one material. The colour of a part, how it shines and how dark the corner is that it stands in
are all in its vertices. The steering wheel is an object of its own, round the middle of its hub, because it
turns; the hands of the instruments are the game's. What the game has to know to put them there is written
beside the model as <name>.cockpit.json.
"""
import json, math, random
import bmesh, bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from horizon_car import P, Part, curve, shade

# Whether a car is hollow. remote.py and traffic.py leave theirs shut: nobody sees into them.
HOLLOW = True

# How thick a roof is.
LINING = 0.012

# What a vertex's alpha says. Horizon/Cabin reads the same four.
MATT, SATIN, METAL, GLOW = 1.0, 0.75, 0.5, 0.0

ROLES = ["top", "lower", "strip", "seat", "insert", "carpet", "lining", "metal", "dark", "dial", "mark", "door",
         "belt", "red", "white", "cage", "screen", "leather"]
SHINE = {"strip": SATIN, "metal": METAL, "mark": GLOW, "screen": GLOW, "red": SATIN, "white": MATT, "cage": SATIN,
         "leather": SATIN}
BASE = dict(top=(0.10, 0.10, 0.11), lower=(0.15, 0.15, 0.16), strip=(0.36, 0.20, 0.10), seat=(0.16, 0.15, 0.15),
            insert=(0.26, 0.25, 0.24), carpet=(0.09, 0.085, 0.08), lining=(0.62, 0.58, 0.51), metal=(0.62, 0.63, 0.65),
            dark=(0.035, 0.035, 0.04), dial=(0.03, 0.03, 0.035), mark=(0.93, 0.90, 0.80), door=(0.16, 0.16, 0.17),
            belt=(0.07, 0.07, 0.075), red=(0.72, 0.10, 0.07), white=(0.86, 0.85, 0.80), cage=(0.80, 0.80, 0.78),
            screen=(0.42, 0.72, 0.60), leather=(0.10, 0.09, 0.09))
R = {n: i for i, n in enumerate(ROLES)}

# What a chosen colour goes on, and how much of it. Their alpha is 0.80 to 0.97 and says the shade instead, because
# the shader has to put that shade on a colour the vertex does not carry.
CLOTH = {"seat": 0.84, "insert": 1.0, "door": 0.88}

STYLES = {
    # A long low American dash: two deep pods, a plank of walnut, thin rim.
    "Fastback": dict(width=0.42, pods="tubes", strip=(0.37, 0.19, 0.08), seat=(0.42, 0.24, 0.13), insert=(0.50, 0.30, 0.17),
                     door=(0.36, 0.21, 0.12), lining=(0.60, 0.53, 0.43), console="low", shifter="ball", under=0.070, wheel=(3, 0.180, "strip")),
    # Three more gauges in the middle of the dash and shells to sit in.
    "Coupe": dict(width=0.42, pods="hood", strip=(0.20, 0.22, 0.25), seat=(0.10, 0.10, 0.12), insert=(0.12, 0.19, 0.38),
                  lining=(0.40, 0.41, 0.44), console="high", shifter="stick", extra=("triple", "stitch"), bucket=True, under=0.066, wheel=(3, 0.170, "leather")),
    "Estate": dict(width=0.40, pods="wide", top=(0.17, 0.13, 0.10), lower=(0.36, 0.29, 0.21), strip=(0.42, 0.24, 0.11), seat=(0.48, 0.39, 0.28),
                   insert=(0.56, 0.47, 0.35), door=(0.42, 0.34, 0.25), lining=(0.68, 0.62, 0.52), carpet=(0.22, 0.17, 0.12), console="high",
                   shifter="gate", extra=("tissues",), wheel=(4, 0.182, "leather")),
    # Red tartan and a golf ball.
    "Hatchback": dict(width=0.41, pods="hood", seat=(0.13, 0.13, 0.14), insert=(0.46, 0.10, 0.09), strip=(0.52, 0.09, 0.07), lining=(0.55, 0.54, 0.52),
                      console="low", shifter="golf", extra=("tartan",), wheel=(3, 0.172, "leather")),
    # The whole dash wrapped round the driver.
    "Liftback": dict(width=0.40, pods="tubes", wrap=0.13, top=(0.12, 0.10, 0.09), lower=(0.30, 0.22, 0.15), seat=(0.46, 0.32, 0.20), insert=(0.52, 0.38, 0.25),
                     door=(0.34, 0.24, 0.16), lining=(0.52, 0.47, 0.40), strip=(0.16, 0.16, 0.17), console="high", shifter="stick",
                     bucket=True, under=0.042, reach=0.0, room=0.74, wheel=(3, 0.168, "leather")),
    "Notchback": dict(width=0.39, pods="hood", wrap=0.07, strip=(0.23, 0.23, 0.25), seat=(0.12, 0.12, 0.13), insert=(0.20, 0.20, 0.21), lining=(0.60, 0.59, 0.56),
                      console="high", shifter="stick", extra=("stitch", "pine"), wheel=(3, 0.168, "leather")),
    # Upright and screwed together, with something to hold on to.
    "Offroader": dict(width=0.46, pods="flat", upright=True, top=(0.13, 0.14, 0.12), lower=(0.27, 0.30, 0.22), strip=(0.36, 0.40, 0.28), seat=(0.34, 0.28, 0.19),
                      insert=(0.42, 0.35, 0.24), door=(0.28, 0.31, 0.23), lining=(0.60, 0.59, 0.52), carpet=(0.10, 0.10, 0.09), console="low", shifter="two",
                      extra=("grab", "bolts", "compass"), wheel=(4, 0.192, "leather")),
    # Room for a lunch box between the seats, and the lever on the column.
    "Pickup": dict(width=0.48, pods="wide", upright=True, top=(0.14, 0.11, 0.09), lower=(0.30, 0.20, 0.13), strip=(0.46, 0.27, 0.13), seat=(0.38, 0.22, 0.13),
                   insert=(0.46, 0.29, 0.18), door=(0.32, 0.21, 0.14), lining=(0.64, 0.59, 0.50), console="wide", shifter="column",
                   extra=("cup", "hat"), wheel=(4, 0.190, "leather")),
    # Everything that weighed something has been taken out.
    "Rally": dict(width=0.41, pods="rally", seat=(0.09, 0.09, 0.10), insert=(0.58, 0.08, 0.06), door=(0.70, 0.70, 0.67), lining=(0.72, 0.72, 0.69),
                  carpet=(0.42, 0.43, 0.44), lower=(0.11, 0.11, 0.12), strip=(0.12, 0.12, 0.13), belt=(0.62, 0.08, 0.06), console="none", shifter="tall",
                  extra=("cage", "switches", "bottle", "notes"), bucket=True, wheel=(3, 0.170, "leather")),
    # A wooden board with chrome rings in it.
    "Roadster": dict(width=0.36, pods="board", strip=(0.44, 0.22, 0.09), top=(0.26, 0.08, 0.06), lower=(0.30, 0.10, 0.07), seat=(0.46, 0.14, 0.10),
                     insert=(0.54, 0.18, 0.13), door=(0.40, 0.12, 0.09), carpet=(0.16, 0.07, 0.06), console="low", shifter="ball", extra=("stitch",),
                     wheel=(3, 0.168, "strip"), open=True, under=0.048),
    "Saloon": dict(width=0.40, pods="wide", strip=(0.33, 0.17, 0.08), seat=(0.13, 0.17, 0.27), insert=(0.18, 0.23, 0.35), door=(0.14, 0.17, 0.25),
                   lining=(0.62, 0.62, 0.62), carpet=(0.07, 0.09, 0.14), console="high", shifter="gate", extra=("beads",), wheel=(4, 0.182, "leather")),
    # Red cloth, a small wheel and a lever that comes to meet the hand.
    "Compact": dict(width=0.39, pods="hood", seat=(0.11, 0.11, 0.12), insert=(0.48, 0.07, 0.07), door=(0.13, 0.13, 0.14), strip=(0.34, 0.35, 0.37),
                    lining=(0.46, 0.46, 0.47), carpet=(0.34, 0.05, 0.05), console="low", shifter="golf", extra=("stitch",), bucket=True, under=0.044,
                    reach=0.0, room=0.70, wheel=(3, 0.164, "leather")),
    # Everything black but the instruments, and three more of those than it needs.
    "Rotary": dict(width=0.39, pods="tubes", wrap=0.11, seat=(0.10, 0.10, 0.11), insert=(0.17, 0.16, 0.17), strip=(0.13, 0.13, 0.14), door=(0.12, 0.12, 0.13),
                   lining=(0.36, 0.36, 0.38), carpet=(0.07, 0.07, 0.08), console="high", shifter="stick", extra=("triple", "stitch"), bucket=True,
                   under=0.040, reach=0.0, room=0.72, wheel=(3, 0.166, "leather")),
    # Five dials in a row and tan leather.
    "Boxer": dict(width=0.40, pods="wide", top=(0.12, 0.10, 0.09), lower=(0.32, 0.20, 0.12), strip=(0.20, 0.16, 0.13), seat=(0.50, 0.30, 0.17),
                  insert=(0.42, 0.25, 0.14), door=(0.40, 0.24, 0.14), lining=(0.62, 0.57, 0.50), carpet=(0.18, 0.12, 0.08), console="low", shifter="stick",
                  extra=("stitch",), under=0.066, reach=0.0, room=0.70, wheel=(3, 0.170, "leather")),
    "Supersport": dict(width=0.42, pods="hood", wrap=0.09, top=(0.09, 0.09, 0.10), lower=(0.14, 0.14, 0.15), strip=(0.62, 0.30, 0.04), seat=(0.10, 0.10, 0.11),
                       insert=(0.62, 0.30, 0.04), door=(0.12, 0.12, 0.13), lining=(0.22, 0.22, 0.24), carpet=(0.06, 0.06, 0.07), console="high", shifter="gate",
                       extra=("stitch",), bucket=True, under=0.036, reach=0.0, room=0.80, wheel=(3, 0.160, "leather")),
    # Bare metal, a cage and a row of switches.
    "Prototype": dict(width=0.40, pods="rally", seat=(0.09, 0.09, 0.10), insert=(0.10, 0.22, 0.52), door=(0.13, 0.13, 0.14), lining=(0.16, 0.16, 0.18),
                      carpet=(0.12, 0.12, 0.13), lower=(0.10, 0.10, 0.11), strip=(0.12, 0.12, 0.13), belt=(0.10, 0.24, 0.60), console="none", shifter="tall",
                      extra=("switches",), bucket=True, under=0.036, reach=0.0, room=0.80, wheel=(3, 0.156, "leather")),
    # A workplace: paper on the dash, a cup, a wheel lying flat.
    "Van": dict(width=0.50, pods="flat", upright=True, top=(0.17, 0.18, 0.20), lower=(0.26, 0.28, 0.31), strip=(0.20, 0.22, 0.25), seat=(0.17, 0.21, 0.29),
                insert=(0.23, 0.29, 0.40), door=(0.27, 0.29, 0.32), lining=(0.62, 0.63, 0.63), console="none", shifter="dash", extra=("papers", "cup"),
                tilt=44, wheel=(2, 0.195, "leather"), rear=False),
    # Mint and cream, curtains, and a flower in a vase.
    "Camper": dict(width=0.50, pods="flat", upright=True, top=(0.72, 0.68, 0.57), lower=(0.36, 0.56, 0.50), strip=(0.80, 0.76, 0.65), seat=(0.36, 0.55, 0.49),
                   insert=(0.78, 0.73, 0.61), door=(0.38, 0.57, 0.51), lining=(0.76, 0.71, 0.60), carpet=(0.36, 0.25, 0.16), console="none", shifter="tall",
                   extra=("curtains", "flower", "cabinets", "camera"), tilt=44, wheel=(2, 0.195, "white"), rear=False),
}


class Cab:
    """What a cockpit has to know about the car it goes into."""

    latest = None

    def __init__(c, spec, half, belt, deck, roof, sill, base, cabin, screen, arch_r, lining=()):
        c.spec, c.half, c.belt, c.deck, c.roof, c.sill, c.base = spec, half, belt, deck, roof, sill, base
        c.cabin, c.header, c.cowl_l, c.arch_r, c.lining = cabin, screen[0], screen[1], arch_r, lining
        Cab.latest = c
        c.wb = spec["wheelBaseHalf"]
        c.arch_top = spec["archTop"]
        a, b = c.between()
        ls = [a + (b - a) * i / 12 for i in range(13)]
        c.W = min(half(l) for l in ls) - 0.165
        c.floor = max(sill(l) for l in ls) + 0.09
        c.over = c.arch_top + 0.07

    def between(c):
        """The stretch of floor with no wheel beside it."""
        return max(c.cabin[0] + 0.22, -c.wb + c.arch_r + 0.05), min(c.cowl_l - 0.04, c.wb - c.arch_r - 0.05)

    def hollow(c, cut):
        """Takes the solid middle out of the lower body: to the floor between the wheels, and down to the
        arches over them."""
        a, b = c.between()
        top = max(c.belt(l) for l in (a, 0, b)) + 0.30
        cut(lambda p: p.box((0, (c.floor - 0.02 + top) / 2, (a + b) / 2), (c.W * 2, top - c.floor + 0.02, b - a), INTERIOR_SLOT))
        for l0, l1 in ((c.cabin[0] + 0.22, a + 0.01), (b - 0.01, c.cowl_l - 0.04)):
            if l1 - l0 > 0.12 and min(c.belt(l0), c.belt(l1)) - c.over > 0.05:
                cut(lambda p: p.box((0, (c.over + top) / 2, (l0 + l1) / 2), (c.W * 2, top - c.over, l1 - l0), INTERIOR_SLOT))


INTERIOR_SLOT = 7


class Cockpit:
    def __init__(k, name, cab, style=None):
        k.name, k.cab = name, cab
        s = k.s = dict(style or STYLES[name])
        k.p = Part()
        k.has = lambda what: what in s.get("extra", ())
        k.W = cab.W - 0.012
        k.open = s.get("open", False)
        k.cowl = max(cab.deck(cab.cowl_l), cab.belt(cab.cowl_l)) + 0.004

        # The eye.
        l = min(cab.header - s.get("reach", 0.06), cab.cowl_l - s.get("room", 0.77))
        if k.open:
            l, h = cab.header - 0.07, cab.roof(cab.header) - s["under"]
        else:
            # The crown of the roof stands two centimetres over the line it is drawn by.
            h = min(cab.roof(l) + 0.020 - LINING - s.get("under", 0.080), k.cowl + 0.44)
        k.eye = (-s["width"], h, l)

        # How high something may stand before it is in the way of the bonnet: the line from the eye over the cowl.
        k.sight = lambda at: h - (at - l) * (h - k.cowl) / (cab.cowl_l - l)

        # The wheel in front of it, its rim just under that line.
        spokes, k.r, k.rim = s["wheel"]
        k.spokes, k.tilt = spokes, math.radians(s.get("tilt", 26))
        reach = k.r * math.cos(k.tilt)
        near = min(0.44, cab.cowl_l - l - 0.31)
        k.wheel = (k.eye[0], k.sight(l + near + 0.01) - 0.012 - reach, l + near)
        k.face = k.wheel[2] + 0.11 + k.r * math.sin(k.tilt) * 0.35
        k.dash_h = min(k.sight(k.face + 0.10) - 0.020, k.cowl + 0.09)

        # The floor under the driver. A van's seats stand over its front wheels.
        near = abs(k.eye[2] - cab.wb) < cab.arch_r + 0.35
        k.floor = cab.over + 0.012 if near else cab.floor + 0.012
        k.low = max(k.floor + 0.16, h - 0.64)
        k.dials = []

    # --- Small things to build with. Points are (x, h, l).

    def sheet(k, rows, role, toward=None):
        """A panel seen from one side: the one the driver is on."""
        at = P(*(toward or (0, k.eye[1] - 0.15, k.eye[2] - 0.05)))
        t = Part()
        t.grid([[P(*q) for q in r] for r in rows], R[role])
        t.bm.normal_update()
        bmesh.ops.reverse_faces(t.bm, faces=[f for f in t.bm.faces if f.normal.dot(at - f.calc_center_median()) < 0])
        k.p.take(t.bm, None)

    def box(k, c, s, role, bevel=0.008, rot=0.0, taper=(1, 1), segments=1, yaw=0.0):
        t = Part()
        t.box((0, 0, 0), s, R[role], bevel=min(bevel, min(s) * 0.45), taper=taper, rot=rot, segments=segments)
        if yaw:
            bmesh.ops.rotate(t.bm, verts=t.bm.verts, matrix=Matrix.Rotation(yaw, 3, 'Z'))
        bmesh.ops.translate(t.bm, verts=t.bm.verts, vec=P(*c))
        k.p.take(t.bm, None)

    def tube(k, pts, r, role, sides=7, caps=True):
        ps = [P(*q) for q in pts]
        rows = []
        for i, p in enumerate(ps):
            t = (ps[min(i + 1, len(ps) - 1)] - ps[max(i - 1, 0)]).normalized()
            a = t.cross(Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0))).normalized()
            b = a.cross(t)
            rows.append([p + (a * math.cos(q) + b * math.sin(q)) * (r if not callable(r) else r(i / (len(ps) - 1)))
                         for q in (2 * math.pi * j / sides for j in range(sides))])
        t = Part()
        v, _ = t.grid(rows, R[role], close=True)
        if caps:
            t.cap(v[0], R[role])
            t.cap(v[-1], R[role], flip=True)
        bmesh.ops.recalc_face_normals(t.bm, faces=t.bm.faces)
        k.p.take(t.bm, None)

    def ball(k, c, r, role, sides=10, squash=1.0):
        t = Part()
        rows = 6
        t.revolve((0, 0, 0), 'x', [(r * math.sin(math.pi * i / rows), r * math.cos(math.pi * i / rows)) for i in range(rows + 1)],
                  R[role], sides, squash=squash)
        bmesh.ops.recalc_face_normals(t.bm, faces=t.bm.faces)
        bmesh.ops.translate(t.bm, verts=t.bm.verts, vec=P(*c))
        k.p.take(t.bm, None)

    def plate(k, c, tilt, draw):
        """Something flat that looks at the driver: draw(add) with add(points, role, up) in metres across and up."""
        t = Part()

        def add(points, role, out=0.0):
            f = t.quad([P(u, v * math.cos(tilt) + out * math.sin(tilt), v * math.sin(tilt) - out * math.cos(tilt)) for u, v in points], R[role])
            f.normal_update()
            if f.normal.y > 0:
                f.normal_flip()
        draw(add)
        bmesh.ops.translate(t.bm, verts=t.bm.verts, vec=P(*c))
        k.p.take(t.bm, None)

    def ring(k, c, r0, r1, tilt, role, deep=0.012, sides=20):
        """A raised edge round an instrument."""
        t = Part()
        prof = [(r1, 0.0), (r1, -deep), (r0, -deep), (r0, 0.004)]
        rows = [[P(r * math.cos(a), r * math.sin(a) * math.cos(tilt) - o * math.sin(tilt),
                   r * math.sin(a) * math.sin(tilt) + o * math.cos(tilt)) for a in (2 * math.pi * i / sides for i in range(sides))]
                for r, o in prof]
        t.grid(rows, R[role], close=True)
        t.bm.normal_update()
        up = [f for f in t.bm.faces if abs(f.normal.y) > 0.7]
        if sum(f.normal.y for f in up) > 0:
            bmesh.ops.reverse_faces(t.bm, faces=t.bm.faces)
        bmesh.ops.translate(t.bm, verts=t.bm.verts, vec=P(*c))
        k.p.take(t.bm, None)

    def dial(k, kind, c, r, tilt, bezel="metal", ticks=9, red=0.0):
        """An instrument with its marks. Its hand is the game's, and starts at 225 degrees and runs 270."""
        def draw(add):
            n = 20
            add([(r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n)) for i in range(n)], "dial")
            for i in range(ticks):
                u = i / (ticks - 1)
                a = math.radians(225 - 270 * u)
                ca, sa = math.cos(a), math.sin(a)
                a0, w = r * (0.70 if i % 2 == 0 else 0.80), r * 0.028
                add([(a0 * ca + w * sa, a0 * sa - w * ca), (r * 0.92 * ca + w * sa, r * 0.92 * sa - w * ca),
                     (r * 0.92 * ca - w * sa, r * 0.92 * sa + w * ca), (a0 * ca - w * sa, a0 * sa + w * ca)],
                    "red" if red and u >= red else "mark", 0.002)
        k.plate(c, tilt, draw)
        k.ring(c, r, r * 1.10 + 0.002, tilt, bezel)
        k.dials.append(dict(kind=kind, at=[round(v, 5) for v in c], radius=r, tilt=math.degrees(tilt)))

    # --- The parts of it.

    def dash(k):
        c, s, W = k.cab, k.s, k.W
        wrap, upright = s.get("wrap", 0.0), s.get("upright", False)
        n = 18
        rows, strip = [], []
        for i in range(n + 1):
            x = -W + 2 * W * i / n
            u = x / W
            # Swept away at the ends, and towards the driver in the car that is built round them.
            l = k.face + 0.05 * abs(u) ** 3 - wrap * max(0.0, 1 - abs(x - 0.02) / 0.30) * (1 if x > k.eye[0] + 0.1 else 0)
            far = c.cowl_l - 0.02 - 0.10 * abs(u) ** 2.2
            far = max(far, l + 0.13)
            t, low = k.dash_h, k.wheel[1] - 0.17
            if upright:
                sec = [(far, k.cowl), (l + 0.10, t), (l + 0.01, t - 0.012), (l, t - 0.035), (l + 0.004, t - 0.09), (l + 0.004, t - 0.16),
                       (l + 0.03, t - 0.17), (l + 0.05, low), (l + 0.16, low - 0.03)]
            else:
                sec = [(far, k.cowl), (l + 0.12, t), (l + 0.015, t - 0.010), (l, t - 0.032), (l + 0.022, t - 0.075), (l + 0.034, t - 0.125),
                       (l + 0.055, t - 0.135), (l + 0.10, low), (l + 0.20, low - 0.02)]
            rows.append([(x, h, z) for z, h in sec])
        role = ["top", "top", "top", "strip" if upright else "top", "strip", "lower", "lower", "lower"]
        for j in range(len(role)):
            k.sheet([[r[j] for r in rows], [r[j + 1] for r in rows]], role[j],
                    toward=(k.eye[0] * 0.2, k.eye[1], k.eye[2] - 0.3) if j < 6 else (0, k.floor, k.eye[2]))
        # The way down to the pedals.
        end = min(c.cowl_l - 0.06, c.between()[1] - 0.02) if k.floor < c.over else c.cowl_l - 0.10
        end = max(end, k.face + 0.16)
        k.toe = end
        low = k.wheel[1] - 0.19
        k.sheet([[(-W, low + 0.05, end), (W, low + 0.05, end)], [(-W, k.floor, end), (W, k.floor, end)]], "carpet")
        k.vents()
        glove = 0.42
        k.box((0.42, k.dash_h - 0.215, k.face + 0.062), (glove, 0.11, 0.02), "lower", 0.012)
        k.box((0.42, k.dash_h - 0.180, k.face + 0.048), (0.07, 0.014, 0.012), "metal", 0.003)

    def vents(k):
        y = k.dash_h - (0.062 if k.s.get("upright") else 0.056)
        for x in (-k.W + 0.13, 0.62):
            k.box((x, y, k.face + 0.008), (0.15, 0.052, 0.03), "dark", 0.006)
            for q in (-0.014, 0.0, 0.014):
                k.box((x, y + q, k.face - 0.008), (0.135, 0.005, 0.012), "lower", 0.001)

    def cluster(k):
        """The instruments, in the hole of the wheel."""
        x, pods = k.wheel[0], k.s["pods"]
        tilt = math.radians(18)
        r = 0.058 if pods != "rally" else 0.066
        y = k.wheel[1] + k.r * math.cos(k.tilt) - r - 0.030
        z = k.face - 0.012
        gap = r + 0.013
        if pods in ("hood", "wide", "rally", "flat"):
            w = {"hood": 0.150, "wide": 0.195, "rally": 0.160, "flat": 0.175}[pods]
            hh = r * 1.35
            k.box((x, y - 0.004, z + 0.030), (w * 2, hh * 2, 0.045), "dark", 0.010, rot=-tilt)
            # The brow over them, which is what keeps the sun off and the eye on the road.
            rows = []
            for q in range(13):
                a = math.pi * q / 12
                flat = 4.0 if pods in ("wide", "flat") else 2.4
                ca, sa = math.cos(a), math.sin(a)
                px = x + (w + 0.012) * math.copysign(abs(ca) ** (2 / flat), ca)
                py = y - hh * 0.9 + (hh * 1.9 + 0.016) * abs(sa) ** (2 / flat)
                rows.append([(px, py, z - 0.030), (px, py + 0.010, z - 0.034), (px * 1.0 + (px - x) * 0.05, py + 0.012, z + 0.02),
                             (x + (px - x) * 1.08, min(py + 0.010, k.dash_h + 0.02), z + 0.14)])
            t = Part()
            t.grid([[P(*p) for p in row] for row in rows], R["top"])
            bmesh.ops.recalc_face_normals(t.bm, faces=t.bm.faces)
            if sum(f.normal.z for f in t.bm.faces) < 0:
                bmesh.ops.reverse_faces(t.bm, faces=t.bm.faces)
            k.p.take(t.bm, None)
            # Its underside.
            k.sheet([[row[0] for row in rows], [(p[0][0], p[0][1], z + 0.02) for p in rows]], "dark", toward=(x, y, z))
        elif pods == "tubes":
            for sg in (-1, 1):
                cx = x + sg * (gap + 0.004)
                t = Part()
                n = 20
                rows = [[P(cx + rr * math.cos(a), y + rr * math.sin(a) + dy, z + o) for a in (2 * math.pi * i / n for i in range(n))]
                        for rr, o, dy in ((r + 0.004, 0.02, 0), (r + 0.006, -0.045, 0.006), (r + 0.014, -0.045, 0.006), (r + 0.020, 0.05, 0))]
                t.grid(rows, R["top"], close=True)
                bmesh.ops.recalc_face_normals(t.bm, faces=t.bm.faces)
                k.p.take(t.bm, None)
        elif pods == "board":
            z = k.face - 0.004
            k.box((x + 0.06, y, z + 0.022), (0.50, r * 2.6, 0.03), "strip", 0.010, rot=-tilt)
        lift = z - (0.002 if pods != "tubes" else -0.002)
        chrome = "metal" if pods in ("board", "tubes", "wide") else "dark"
        k.dial("speed", (x - gap, y, lift), r, tilt, chrome, 11)
        k.dial("revs", (x + gap, y, lift), r, tilt, chrome, 9, red=0.86)
        small = 0.026
        if pods in ("wide", "flat", "rally", "hood"):
            k.dial("fuel", (x, y - r * 0.80, lift - 0.004), small, tilt, chrome, 5)
        else:
            k.dial("fuel", (x + gap * 2 + 0.028, y - 0.012, k.face - 0.010), 0.030, tilt, "metal", 5)

    def centre(k):
        """The middle of the dash, the tunnel and the lever on it."""
        s = k.s
        z = k.face - s.get("wrap", 0.0) * 0.85
        top, kind = k.dash_h - 0.145, s["console"]
        y = top - 0.03
        if kind != "none":
            k.box((0.0, y - 0.03, z + 0.045), (0.21, 0.20, 0.06), "lower", 0.012, rot=0.12)
            # A radio with its two knobs and a lit scale.
            k.box((0.0, y + 0.022, z + 0.008), (0.175, 0.052, 0.02), "dark", 0.005)
            k.plate((0.0, y + 0.028, z - 0.0035), 0.0, lambda add: add([(-0.045, -0.011), (0.045, -0.011), (0.045, 0.011), (-0.045, 0.011)], "screen"))
            for x in (-0.070, 0.070):
                k.ball((x, y + 0.022, z - 0.004), 0.013, "metal", 8)
            for i in range(3):
                k.ball((-0.055 + i * 0.055, y - 0.045, z + 0.006), 0.017, "dark", 8)
                k.box((-0.055 + i * 0.055, y - 0.045, z - 0.012), (0.004, 0.022, 0.006), "white", 0.001)
        wide = {"none": 0.0, "low": 0.17, "high": 0.22, "wide": 0.34}[kind]
        height = {"none": 0.05, "low": 0.17, "high": 0.29, "wide": 0.33}[kind]
        back = k.eye[2] - 0.42
        lever = (0.0, k.floor + height, k.eye[2] + 0.30)
        if wide:
            k.box((0, k.floor + height / 2, (z + 0.10 + back) / 2), (wide, height, z + 0.10 - back), "lower", 0.025, segments=2)
            if kind in ("high", "wide"):
                k.box((0, k.floor + height + 0.035, k.eye[2] - 0.16), (wide * 0.92, 0.085, 0.34), "seat", 0.022, segments=2)
            k.box((0, k.floor + height + 0.002, k.eye[2] + 0.13), (wide * 0.62, 0.012, 0.15), "dark", 0.004)
        x, h, l = lever
        kind = s["shifter"]
        if kind in ("ball", "stick", "golf", "tall", "two", "gate"):
            up = {"ball": 0.20, "stick": 0.15, "golf": 0.17, "tall": 0.36, "two": 0.27, "gate": 0.10}[kind]
            if kind == "tall":
                h = k.floor
                up = 0.44
            k.box((x, h + 0.006, l), (0.105, 0.016, 0.13), "metal" if kind == "gate" else "dark", 0.006)
            if kind != "gate":
                k.tube([(x, h, l), (x, h + 0.035, l - 0.006), (x, h + 0.075, l - 0.012)], lambda t: 0.040 * (1 - t) + 0.012, "leather", 8, False)
            k.tube([(x, h, l), (x, h + up * 0.6, l - 0.02), (x, h + up, l - 0.05)], 0.0065, "metal", 6)
            k.ball((x, h + up + 0.012, l - 0.053), 0.025, {"golf": "white", "ball": "strip"}.get(kind, "leather"), 10)
            if kind == "two":
                k.tube([(0.075, h, l - 0.05), (0.075, h + 0.17, l - 0.09)], 0.006, "metal", 6)
                k.ball((0.075, h + 0.18, l - 0.092), 0.020, "red", 8)
        elif kind == "column":
            w = k.wheel
            k.tube([(w[0] + 0.03, w[1] + 0.01, w[2] + 0.07), (w[0] + 0.15, w[1] + 0.045, w[2] + 0.055), (w[0] + 0.235, w[1] + 0.075, w[2] + 0.03)], 0.007, "metal", 6)
            k.ball((w[0] + 0.242, w[1] + 0.078, w[2] + 0.028), 0.018, "dark", 8)
        elif kind == "dash":
            k.box((-0.06, top - 0.07, z + 0.01), (0.12, 0.13, 0.08), "dark", 0.02)
            k.tube([(-0.06, top - 0.06, z), (-0.07, top - 0.01, z - 0.10)], 0.007, "metal", 6)
            k.ball((-0.071, top - 0.004, z - 0.112), 0.025, "leather", 10)
        # The handbrake.
        if wide and s["console"] != "wide":
            hx = wide * 0.30
            k.tube([(hx, k.floor + height, k.eye[2] + 0.02), (hx, k.floor + height + 0.055, k.eye[2] + 0.17)], 0.013, "leather", 7)

    def column(k):
        x, h, l = k.wheel
        t = k.tilt
        d = lambda a: (x, h - a * math.sin(t), l + a * math.cos(t))
        k.tube([d(0.035), d(0.06), d(0.17)], lambda u: 0.036 + 0.012 * u, "dark", 10)
        for sg in (-1, 1):
            a = d(0.065)
            k.tube([(a[0] + sg * 0.03, a[1], a[2]), (a[0] + sg * 0.115, a[1] + 0.012, a[2] - 0.006)], 0.0055, "dark", 6)
            k.box((a[0] + sg * 0.128, a[1] + 0.014, a[2] - 0.007), (0.034, 0.016, 0.014), "dark", 0.004)
        for i, px in enumerate((-0.105, 0.0, 0.105)):
            px += x
            y = k.floor + 0.12
            k.tube([(px, y + 0.10, k.toe - 0.02), (px, y, k.toe - 0.07)], 0.007, "metal", 5)
            k.box((px, y, k.toe - 0.078), (0.045 if i == 2 else 0.062, 0.10 if i == 2 else 0.055, 0.014), "dark", 0.004, rot=0.5)

    def seat(k, x, l, h, wide=0.50, bucket=False, rest=True, tall=0.60):
        """l is where the back is, h the top of the cushion."""
        base = max(0.06, h - k.floor - 0.10)
        k.box((x, h - 0.055, l + 0.29), (wide - 0.10, 0.11, 0.50), "insert", 0.035, rot=-0.07, segments=2)
        k.box((x, k.floor + base / 2, l + 0.25), (wide * 0.7, base, 0.40), "dark", 0.01)
        for sg in (-1, 1):
            up = 0.065 if bucket else 0.028
            k.box((x + sg * (wide / 2 - 0.045), h - 0.055 + up / 2, l + 0.28), (0.095, 0.125 + up, 0.50), "seat", 0.040, rot=-0.07, segments=2)
        lean = 0.20
        mid = h + tall / 2 - 0.02
        k.box((x, mid, l - 0.05), (wide - 0.13, tall, 0.12), "insert", 0.045, rot=lean, segments=2)
        for sg in (-1, 1):
            deep = 0.21 if bucket else 0.15
            k.box((x + sg * (wide / 2 - 0.05), mid - 0.02, l - 0.05 + (deep - 0.12) / 2), (0.105, tall - 0.06, deep), "seat", 0.045, rot=lean, segments=2)
        top = h + tall
        zt = l - 0.05 - math.tan(lean) * tall / 2
        if bucket and rest:
            k.box((x, top + 0.02, zt - 0.02), (0.27, 0.19, 0.10), "seat", 0.04, rot=lean, segments=2)
        elif rest:
            for sg in (-1, 1):
                k.tube([(x + sg * 0.06, top - 0.05, zt), (x + sg * 0.06, top + 0.05, zt - 0.02)], 0.006, "metal", 5)
            k.box((x, top + 0.085, zt - 0.025), (0.27, 0.145, 0.10), "seat", 0.04, rot=lean, segments=2)
        if k.has("tartan"):
            for q in (-0.10, 0.0, 0.10):
                k.box((x + q, mid, l + 0.0085), (0.014, tall - 0.12, 0.012), "seat", 0.002, rot=lean)
                k.box((x, mid + q * 1.5, l + 0.0085 - q * 1.5 * math.tan(lean)), (wide - 0.22, 0.014, 0.012), "seat", 0.002, rot=lean)
        if k.has("beads") and x < 0:
            for i in range(5):
                for j in range(7):
                    q = -0.21 + j * 0.07
                    k.ball((x - 0.12 + i * 0.06, mid + q, l + 0.018 - q * math.tan(lean)), 0.020, "strip", 5)

    def seats(k):
        s, c = k.s, k.cab
        back = k.eye[2] - 0.30
        wide = min(0.56, 2 * (k.W - abs(k.eye[0])) - 0.04, abs(k.eye[0]) * 2 - 0.10 if s["console"] != "none" else 0.56)
        tall = min(0.60, k.eye[1] - k.low - 0.06)
        for x in (k.eye[0], -k.eye[0]):
            k.seat(x, back, k.low, wide, s.get("bucket", False), rest=not k.open, tall=tall)
            # The belt, from the pillar to the buckle.
            if not k.open:
                sg = 1 if x > 0 else -1
                k.box((sg * (k.W - 0.012), c.belt(back) - 0.30, back - 0.10), (0.012, 0.56, 0.045), "belt", 0.002)
                k.box((x - sg * wide * 0.52, k.low + 0.02, back + 0.10), (0.022, 0.09, 0.05), "red", 0.006)
        if s.get("rear", True) and not k.open and not k.has("cage"):
            a = c.between()[0]
            l = max(a + 0.10, back - 1.02)
            if back - l > 0.42:
                h = min(k.low, c.belt(l) - 0.12)
                w = 2 * k.W - 0.10
                k.box((0, h - 0.06, l + 0.26), (w, 0.13, 0.46), "seat", 0.04, rot=-0.06, segments=2)
                top = min(h + 0.52, c.roof(l) - 0.14)
                k.box((0, (h + top) / 2 - 0.02, l - 0.01), (w, top - h + 0.04, 0.13), "seat", 0.045, rot=0.18, segments=2)
                for x in (-w * 0.27, w * 0.27):
                    k.box((x, (h + top) / 2, l + 0.045), (w * 0.40, top - h - 0.10, 0.06), "insert", 0.02, rot=0.18, segments=2)
                    k.box((x, h, l + 0.30), (w * 0.40, 0.03, 0.34), "insert", 0.012, rot=-0.06)

    def sides(k):
        """Doors, the shelf under the glass, floor and what closes the back."""
        c, W = k.cab, k.W
        front, rear = k.toe, max(c.cabin[0] + 0.24, c.between()[0] + 0.015 if k.floor < c.over else c.cabin[0] + 0.24)
        ls = [front + (rear - front) * i / 14 for i in range(15)]
        full = [c.cowl_l - 0.03 + (max(c.cabin[0] + 0.10, rear) - c.cowl_l + 0.03) * i / 16 for i in range(17)]
        for sg in (-1, 1):
            at = lambda h, l, o=0.0: (sg * (W - o), h, l)
            k.sheet([[at(k.floor, l) for l in ls], [at(k.floor + 0.14, l) for l in ls]], "carpet")
            k.sheet([[at(k.floor + 0.14, l) for l in ls], [at(c.belt(l) - 0.10, l) for l in ls]], "door")
            k.sheet([[at(c.belt(l) - 0.10, l) for l in full], [at(c.belt(l) - 0.006, l) for l in full],
                     [at(c.belt(l) + 0.018, l, -0.02) for l in full]], "lower")
            k.sheet([[at(c.belt(l) + 0.018, l, -0.02) for l in full], [(sg * (c.base(l) - 0.004), c.belt(l) + 0.020, l) for l in full]], "top")
            # Armrest, pull, winder, pocket, and a strip of whatever the dash is made of.
            l = k.eye[2] + 0.06
            y = c.belt(l) - 0.17
            k.box((sg * (W - 0.035), y - 0.05, l), (0.075, 0.055, 0.44), "seat", 0.020, segments=2)
            k.box((sg * (W - 0.008), y + 0.035, l + 0.05), (0.018, 0.032, 0.70), "strip", 0.004)
            k.box((sg * (W - 0.022), y + 0.035, l + 0.25), (0.022, 0.020, 0.10), "metal", 0.006)
            k.box((sg * (W - 0.022), k.floor + 0.24, l + 0.10), (0.045, 0.15, 0.52), "lower", 0.012)
            k.ring_side(sg, W, k.floor + 0.27, l + 0.36)
        k.sheet([[(-W, k.floor, l) for l in ls], [(0, k.floor, l) for l in ls], [(W, k.floor, l) for l in ls]], "carpet")
        for x in (k.eye[0], -k.eye[0]):
            k.box((x, k.floor + 0.008, k.toe - 0.24), (0.42, 0.012, 0.42), "dark", 0.004)
        top = c.belt(rear) + 0.012
        k.sheet([[(-W, k.floor, rear), (W, k.floor, rear)], [(-W, top, rear), (W, top, rear)]], "carpet")
        # The shelf behind it.
        end = c.cabin[0] + 0.05
        if rear - end > 0.08 and not k.open:
            rs = [rear + (end - rear) * i / 5 for i in range(6)]
            # No higher at the sides than the bodywork is there, or it comes out of the car past the glass.
            up = lambda l: max(c.belt(l), c.deck(l))
            side = lambda l: min(up(l) + 0.022, c.belt(l) + 0.050)
            k.sheet([[(x * c.base(l) * u - x * 0.02, side(l) if u == 1 else up(l) + (0.022 if x else 0.030), l) for l in rs]
                     for x, u in ((-1, 1), (-1, 0.74), (0, 0), (1, 0.74), (1, 1))], "carpet")

    def ring_side(k, sg, W, h, l):
        """A loudspeaker in the door."""
        t = Part()
        prof = [(0.075, 0.0), (0.075, 0.012), (0.062, 0.012), (0.058, 0.004), (0.0, 0.004)]
        t.revolve((0, 0, 0), 'x', [(r, -sg * o) for r, o in prof], R["dark"], 16)
        bmesh.ops.recalc_face_normals(t.bm, faces=t.bm.faces)
        if sum(f.normal.x * f.calc_area() for f in t.bm.faces) * sg > 0:
            bmesh.ops.reverse_faces(t.bm, faces=t.bm.faces)
        bmesh.ops.translate(t.bm, verts=t.bm.verts, vec=P(sg * (W - 0.045), h, l))
        k.p.take(t.bm, None)

    def above(k):
        """Pillars and roof, out of the greenhouse's own faces, and what hangs from them."""
        c = k.cab
        t = Part()
        for face in c.lining:
            vs = [t.bm.verts.new(p) for p in face]
            t.bm.faces.new(vs).material_index = R["lining"]
        k.p.take(t.bm, None)
        x, y, l = 0.0, c.roof(c.header) - 0.10, c.header + 0.10
        if k.open:
            y, l = k.cowl + 0.075, c.cowl_l - 0.10
            k.tube([(x, k.cowl, l + 0.01), (x, y, l)], 0.007, "metal", 6)
        else:
            k.tube([(x, y + 0.075, l - 0.05), (x, y, l)], 0.007, "dark", 6)
        k.box((x, y, l), (0.24, 0.066, 0.026), "dark", 0.012, yaw=0.18)
        k.box((x - 0.003, y, l - 0.014), (0.222, 0.050, 0.006), "metal", 0.002, yaw=0.18)
        k.mirror = [x, y, l]
        if not k.open:
            for sx in (k.eye[0], -k.eye[0]):
                z = c.header - 0.12
                k.box((sx, c.roof(z) - 0.004, z), (0.36, 0.010, 0.15), "lining", 0.005, rot=-0.05)
            for sg in (-1, 1):
                z = k.eye[2] - 0.05
                g = c.roof(z) - 0.10
                gx = sg * (min(c.base(z), c.half(z)) - 0.30)
                k.tube([(gx, g, z + 0.10), (gx - sg * 0.02, g - 0.025, z + 0.07), (gx - sg * 0.02, g - 0.025, z - 0.07), (gx, g, z - 0.10)], 0.008, "lining", 6)

    def extras(k):
        c, W, z = k.cab, k.W, k.face
        ex, ey, el = k.eye
        top = k.dash_h
        if k.has("triple"):
            for i in range(3):
                x = -0.115 + i * 0.105
                k.ball((x, top + 0.004, z + 0.075), 0.046, "top", 12)
                k.ring((x, top + 0.006, z + 0.030), 0.032, 0.037, 0.0, "dark", 0.010, 16)
                k.plate((x, top + 0.006, z + 0.028), 0.0, lambda add: (
                    add([(0.032 * math.cos(q * math.pi / 8), 0.032 * math.sin(q * math.pi / 8)) for q in range(16)], "dial"),
                    add([(-0.002, -0.004), (0.002, -0.004), (0.014, 0.022), (0.010, 0.024)], "red", 0.002),
                    [add([(0.022 * math.cos(a) - 0.002, 0.022 * math.sin(a) - 0.002), (0.022 * math.cos(a) + 0.002, 0.022 * math.sin(a) - 0.002),
                          (0.022 * math.cos(a) + 0.002, 0.022 * math.sin(a) + 0.002), (0.022 * math.cos(a) - 0.002, 0.022 * math.sin(a) + 0.002)], "mark", 0.001)
                     for a in (q * math.pi / 4 for q in range(-1, 6))]))
        if k.has("stitch"):
            for i in range(40):
                x = -W + 0.06 + (2 * W - 0.12) * i / 39
                u = x / W
                if abs(x - ex) > 0.18:
                    l = z + 0.05 * abs(u) ** 3 - k.s.get("wrap", 0) * max(0.0, 1 - abs(x - 0.02) / 0.30) * (1 if x > ex + 0.1 else 0)
                    k.box((x, top - 0.012, l + 0.010), (0.020, 0.003, 0.004), "red" if k.name != "Roadster" else "white", 0.0)
        if k.has("grab"):
            y = top + 0.035
            k.tube([(0.22, top - 0.02, z + 0.03), (0.22, y, z), (0.27, y + 0.012, z - 0.012), (0.60, y + 0.012, z - 0.012), (0.65, y, z), (0.65, top - 0.02, z + 0.03)], 0.013, "dark", 8)
        if k.has("bolts"):
            for i in range(16):
                x = -W + 0.05 + (2 * W - 0.10) * i / 15
                if abs(x - ex) > 0.2:
                    k.ball((x, top - 0.048, z - 0.001 + 0.05 * abs(x / W) ** 3), 0.007, "metal", 6)
        if k.has("compass"):
            k.box((0.02, top + 0.012, z + 0.08), (0.06, 0.02, 0.05), "dark", 0.006)
            k.ball((0.02, top + 0.043, z + 0.08), 0.030, "dark", 10)
            k.plate((0.02, top + 0.043, z + 0.049), 0.0, lambda add: add([(-0.016, -0.007), (0.016, -0.007), (0.016, 0.007), (-0.016, 0.007)], "mark"))
        if k.has("cup"):
            x, l, h = (0.13, el + 0.16, k.floor + 0.34) if k.s["console"] == "wide" else (0.02, z + 0.06, top + 0.004)
            k.tube([(x, h, l), (x, h + 0.10, l)], lambda t: 0.030 + 0.009 * t, "white", 12)
            k.tube([(x, h + 0.10, l), (x, h + 0.112, l)], 0.041, "dark", 12)
            k.tube([(x, h + 0.035, l), (x, h + 0.075, l)], lambda t: 0.0345 + 0.0035 * t, "strip", 12, False)
        if k.has("papers"):
            for i, (x, a) in enumerate(((0.40, 0.2), (0.43, -0.15), (0.38, 0.05))):
                k.box((x, top + 0.008 + i * 0.006, z + 0.17), (0.21, 0.005, 0.28), "white", 0.0, yaw=a)
            k.box((0.40, top + 0.032, z + 0.27), (0.09, 0.016, 0.03), "metal", 0.003, yaw=0.05)
        if k.has("tissues"):
            k.box((0.0, k.floor + 0.375, el - 0.16), (0.13, 0.05, 0.22), "strip", 0.008)
        if k.has("hat"):
            l = max(c.cabin[0] + 0.20, el - 1.05)
            k.tube([(0.50, k.dash_h + 0.006, z + 0.20), (0.50, k.dash_h + 0.012, z + 0.20)], 0.115, "insert", 18)
            k.tube([(0.50, k.dash_h + 0.010, z + 0.20), (0.50, k.dash_h + 0.075, z + 0.20), (0.50, k.dash_h + 0.085, z + 0.20)], lambda t: 0.070 - 0.018 * t, "insert", 14)
            k.tube([(0.50, k.dash_h + 0.012, z + 0.20), (0.50, k.dash_h + 0.026, z + 0.20)], 0.0715, "dark", 14)
        if k.has("pine"):
            mx, my, ml = k.mirror
            k.tube([(mx + 0.05, my - 0.03, ml - 0.02), (mx + 0.05, my - 0.075, ml - 0.02)], 0.0015, "white", 4)
            for i, w in enumerate((0.024, 0.032, 0.040)):
                k.box((mx + 0.05, my - 0.092 - i * 0.021, ml - 0.02), (w, 0.024, 0.004), "screen_" if False else "belt", 0.0, taper=(0.25, 1))
        if k.has("cage"):
            r = 0.021
            a, b = c.header - 0.03, el - 0.36
            hi = lambda l: c.roof(l) - 0.062
            wide = lambda l: min(c.base(l), c.half(l)) - 0.285
            for sg in (-1, 1):
                k.tube([(sg * (W - 0.03), k.floor, b), (sg * (W - 0.03), c.belt(b), b), (sg * wide(b), hi(b) - 0.03, b)], r, "cage", 8)
                k.tube([(sg * wide(b), hi(b) - 0.03, b), (sg * wide(a), hi(a) - 0.02, a)], r, "cage", 8)
                k.tube([(sg * wide(a), hi(a) - 0.02, a), (sg * (c.base(c.cowl_l - 0.12) - 0.05), k.cowl + 0.03, c.cowl_l - 0.12)], r * 0.8, "cage", 8)
                k.tube([(sg * (W - 0.03), k.floor + 0.12, b), (sg * (W - 0.03), c.belt(0) - 0.16, z - 0.02)], r, "cage", 8)
                k.tube([(sg * wide(b), hi(b) - 0.03, b), (sg * (W - 0.12), c.over + 0.06, c.between()[0] + 0.06)], r, "cage", 8)
            k.tube([(-wide(b), hi(b) - 0.03, b), (wide(b), hi(b) - 0.03, b)], r, "cage", 8)
            k.tube([(-wide(b), hi(b) - 0.04, b), (W - 0.05, k.floor + 0.05, b)], r, "cage", 8)
        if k.has("switches"):
            k.box((0.03, top - 0.10, z + 0.004), (0.24, 0.11, 0.03), "metal", 0.006)
            for i in range(5):
                x = -0.06 + i * 0.045
                k.tube([(x, top - 0.085, z - 0.01), (x, top - 0.070, z - 0.034)], 0.005, "red" if i == 0 else "white", 6)
                k.plate((x, top - 0.125, z - 0.013), 0.0, lambda add: add([(-0.006, -0.006), (0.006, -0.006), (0.006, 0.006), (-0.006, 0.006)], "mark" if i % 2 else "screen"))
        if k.has("bottle"):
            k.tube([(0.10, k.floor + 0.075, el - 0.10), (0.10, k.floor + 0.075, el + 0.16), (0.10, k.floor + 0.075, el + 0.20)], lambda t: 0.055 if t < 0.9 else 0.022, "red", 12)
        if k.has("notes"):
            k.box((0.40, k.low + 0.03, el - 0.02), (0.17, 0.02, 0.24), "white", 0.003, rot=0.2)
            k.tube([(0.63, c.belt(0) - 0.05, z - 0.02), (0.56, top - 0.02, z - 0.06)], 0.006, "metal", 5)
            k.ball((0.55, top - 0.015, z - 0.065), 0.022, "dark", 8)
        if k.has("flower"):
            x, l = 0.05, z + 0.10
            k.tube([(x, top, l), (x, top + 0.045, l), (x, top + 0.065, l)], lambda t: 0.018 - 0.009 * t, "white", 10)
            k.tube([(x, top + 0.05, l), (x + 0.012, top + 0.115, l - 0.01)], 0.0025, "lower", 5)
            for i in range(6):
                a = i * math.pi / 3
                k.ball((x + 0.012 + 0.017 * math.cos(a), top + 0.122 + 0.017 * math.sin(a), l - 0.012), 0.0105, "red", 6)
            k.ball((x + 0.012, top + 0.122, l - 0.020), 0.010, "strip", 6)
        if k.has("camera"):
            k.box((0.46, top + 0.036, z + 0.14), (0.12, 0.066, 0.045), "dark", 0.008, yaw=0.4)
            k.tube([(0.45, top + 0.035, z + 0.115), (0.435, top + 0.035, z + 0.080)], 0.024, "metal", 12)
        if k.has("curtains"):
            rnd = random.Random(5)
            for sg in (-1, 1):
                for l0 in (el - 0.36, el - 1.30, el - 2.20):
                    for i in range(7):
                        l = l0 - i * 0.026
                        if l > c.cabin[0] + 0.15:
                            b = c.belt(l) + 0.06
                            hi = c.roof(l) - 0.16
                            x = c.base(l) - 0.075
                            k.box((sg * (x - 0.055 + 0.012 * (i % 2)), (b + hi) / 2, l), (0.020, hi - b, 0.030), "insert" if i % 2 else "strip", 0.006, rot=0.0)
        if k.has("cabinets"):
            a, b = el - 0.62, c.cabin[0] + 0.35
            y1 = c.belt(-0.5) - 0.02
            k.box((0.62, (c.over + y1) / 2, (a + b) / 2), (0.52, y1 - c.over, a - b), "carpet", 0.012)
            k.box((0.60, y1 + 0.012, (a + b) / 2), (0.58, 0.03, a - b + 0.03), "strip", 0.008)
            n = 4
            for i in range(n):
                l = a - (a - b) * (i + 0.5) / n
                k.box((0.352, (c.over + y1) / 2, l), (0.02, y1 - c.over - 0.10, (a - b) / n - 0.05), "lower", 0.006)
                k.ball((0.338, y1 - 0.12, l + 0.12), 0.012, "metal", 6)
            k.box((-0.58, c.over + 0.20, (a + b) / 2), (0.62, 0.36, a - b), "seat", 0.05, segments=2)

    def steering(k):
        """Round its own middle, facing the driver, unturned: x across, h up, l away from them."""
        t = Part()
        rim, n, m = 0.0145, 32, 8
        rows = []
        for i in range(n):
            a = 2 * math.pi * i / n
            rows.append([P((k.r + rim * math.cos(b)) * math.sin(a), (k.r + rim * math.cos(b)) * math.cos(a), rim * math.sin(b))
                         for b in (2 * math.pi * j / m for j in range(m))])
        rows.append(rows[0])
        t.grid(rows, R[k.rim], close=True)
        spin = {2: (90, 270), 3: (90, 180, 270), 4: (80, 140, 220, 280)}[k.spokes]
        flat = "metal" if k.rim == "strip" else "dark"
        for d in spin:
            a = math.radians(d)
            o = Vector((math.sin(a), 0, math.cos(a)))
            side = Vector((math.cos(a), 0, -math.sin(a)))
            w0, w1 = (0.034, 0.026) if k.spokes == 2 else (0.019, 0.012)
            ring = []
            for u, w in ((0.03, w0), (k.r * 0.55, (w0 + w1) / 2), (k.r, w1)):
                deep = 0.030 * (1 - u / k.r)
                ring.append([o * u + side * w + Vector((0, deep, 0)), o * u + side * w * 0.8 + Vector((0, deep - 0.007, 0)),
                             o * u - side * w * 0.8 + Vector((0, deep - 0.007, 0)), o * u - side * w + Vector((0, deep, 0)),
                             o * u + Vector((0, deep + 0.006, 0))])
            t.grid(ring, R[flat], close=True)
        hub = 0.050 if k.spokes < 4 else 0.062
        t.revolve((0, 0, 0), 'l', [(hub * 0.9, 0.05), (hub, 0.028), (hub * 0.92, 0.012), (hub * 0.5, 0.006), (0, 0.005)], R["dark"], 18)
        t.revolve((0, 0, 0), 'l', [(0.020, 0.008), (0.018, 0.0025), (0, 0.002)], R["metal" if k.rim != "white" else "red"], 12)
        bmesh.ops.recalc_face_normals(t.bm, faces=t.bm.faces)
        return t

    # --- Colour and shade.

    def paint(k, part, name, place=None, against=None):
        """One material. The roles go into the vertices, with how much of the cabin's light gets there."""
        me = bpy.data.meshes.new(name)
        part.bm.normal_update()
        bmesh.ops.triangulate(part.bm, faces=[f for f in part.bm.faces if len(f.verts) > 4])
        part.bm.to_mesh(me)
        part.bm.free()
        o = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(o)
        shade(o, 34)
        palette = [tuple(k.s.get(n, BASE[n])) for n in ROLES]
        shine = [SHINE.get(n, MATT) for n in ROLES]
        cloth = [CLOTH.get(n) for n in ROLES]
        rnd = random.Random(7)
        rays = []
        while len(rays) < 22:
            v = Vector([rnd.gauss(0, 1) for _ in range(3)])
            if v.length > 0.1:
                rays.append(v.normalized())
        tree = against or BVHTree.FromPolygons([v.co for v in me.vertices], [p.vertices for p in me.polygons])
        layer = me.color_attributes.new("Col", 'BYTE_COLOR', 'CORNER')
        done = {}
        for poly in me.polygons:
            role = poly.material_index
            for li in poly.loop_indices:
                vi = me.loops[li].vertex_index
                key = (vi, tuple(round(c, 1) for c in poly.normal))
                if key not in done:
                    at, nn = me.vertices[vi].co, poly.normal
                    if place is not None:
                        at, nn = place @ at, (place.to_3x3() @ nn).normalized()
                    lit = 0.0
                    start = at + nn * 0.006 + (poly.center - me.vertices[vi].co).normalized() * 0.004
                    for r in rays:
                        r = r if r.dot(nn) > 0 else -r
                        hit = tree.ray_cast(start, r, 0.55)[3]
                        lit += (1.0 if hit is None else 0.35 + 0.65 * hit / 0.55) * r.dot(nn)
                    lit /= sum(abs(r.dot(nn)) for r in rays)
                    done[key] = 0.30 + 0.70 * lit ** 1.25
                s = 1.0 if shine[role] == GLOW else done[key]
                made = 0.80 + 0.17 * cloth[role] * s ** 0.7 if cloth[role] else shine[role]
                layer.data[li].color_srgb = (*[min(1.0, c * s ** 0.7) for c in palette[role]], made)
        for poly in me.polygons:
            poly.material_index = 0
        m = bpy.data.materials.get("00_Cabin") or bpy.data.materials.new("00_Cabin")
        m.use_nodes = True
        m.use_backface_culling = True
        nt = m.node_tree
        if "Col" not in nt.nodes:
            a = nt.nodes.new("ShaderNodeVertexColor")
            a.name, a.layer_name = "Col", "Col"
            nt.links.new(a.outputs["Color"], nt.nodes["Principled BSDF"].inputs["Base Color"])
            nt.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.6
        me.materials.append(m)
        return o

    def screen(k):
        """The windscreen from inside, a hair in front of the glass, for the rain. Its texture coordinates are
        metres across from the middle of the car and metres up the slope of the glass."""
        faces = k.cab.glass
        vs = [v for f in faces for v in f]
        near, far = min(v.y for v in vs), max(v.y for v in vs)
        foot = max((v for v in vs if v.y > far - 0.03), key=lambda v: v.z).z
        head = max((v for v in vs if v.y < near + 0.03), key=lambda v: v.z).z
        base = Vector((0, far, foot))
        up = (Vector((0, near, head)) - base)
        tall = up.length
        up.normalize()
        me = bpy.data.meshes.new("Screen")
        me.from_pydata([v for v in vs], [], [list(range(sum(len(g) for g in faces[:i]), sum(len(g) for g in faces[:i + 1])))
                                             for i in range(len(faces))])
        uv = me.uv_layers.new(name="UVMap")
        for loop in me.loops:
            at = me.vertices[loop.vertex_index].co
            uv.data[loop.index].uv = (at.x, (at - base).dot(up))
        m = bpy.data.materials.new("00_Screen")
        me.materials.append(m)
        o = bpy.data.objects.new("Screen", me)
        bpy.context.scene.collection.objects.link(o)

        # Two wipers, one before each seat, swinging the same way.
        long = min(0.56, tall * 0.74, k.cab.base(k.cab.cowl_l - 0.1) * 0.62)
        k.wipe = dict(foot=[0, foot, far], up=[0, up.z, up.y], length=long, at=[k.eye[0] - 0.02, k.eye[0] + long + 0.05], tall=tall)
        t = Part()
        t.box((long * 0.30, 0, 0.022), (long * 0.62, 0.012, 0.008), R["dark"], bevel=0.002)
        t.box((long * 0.57, 0.004, 0.014), (long * 0.84, 0.007, 0.012), R["dark"], bevel=0.002)
        t.revolve((0, 0, 0.012), 'l', [(0.014, 0.0), (0.014, 0.014), (0, 0.016)][::-1], R["dark"], 8)
        bmesh.ops.recalc_face_normals(t.bm, faces=t.bm.faces)
        return o, k.paint(t, "Wiper")

    def build(k):
        k.dash()
        k.cluster()
        k.centre()
        k.column()
        k.seats()
        k.sides()
        k.above()
        k.extras()
        cabin = k.paint(k.p, "Cockpit")
        me = cabin.data
        tree = BVHTree.FromPolygons([v.co for v in me.vertices], [p.vertices for p in me.polygons])
        turn = Matrix.Translation(P(*k.wheel)) @ Matrix.Rotation(-k.tilt, 4, 'X')
        wheel = k.paint(k.steering(), "Steering", place=turn, against=tree)
        k.turn = turn
        glass, wiper = k.screen()
        data = dict(eye=list(k.eye), wheel=list(k.wheel), wheelRadius=k.r, tilt=math.degrees(k.tilt), mirror=k.mirror, wipe=k.wipe,
                    header=[k.cab.header, k.cab.roof(k.cab.header)], cowl=[k.cab.cowl_l, k.cowl], halfWidth=k.cab.W,
                    open=k.open, dials=k.dials)
        return (cabin, wheel, glass, wiper), data


def view(k, body, fov=58.0, pitch=5.0):
    """What the driver sees straight ahead: (metres in front of the eye where the road begins, the share of
    the picture's height that is glass, bonnet and all). Only what faces the eye is there to be hit; the game draws no backs."""
    things = []
    for o, at in ((body, Matrix()), (bpy.data.objects["Cockpit"], Matrix()), (bpy.data.objects["Steering"], k.turn)):
        me = o.data
        keep = [p for p in me.polygons if o is not body or p.material_index != 1]
        verts = [at @ v.co for v in me.vertices]
        things.append(BVHTree.FromPolygons(verts, [p.vertices for p in keep]))
    eye = P(*k.eye)

    def clear(a, bonnet=False):
        d = Vector((0, math.cos(a), math.sin(a)))
        for t in things:
            at = eye + d * 0.08
            for _ in range(12):
                p, n, _, _ = t.ray_cast(at, d)
                if p is None:
                    break
                if bonnet and t is things[0] and p.y > k.cab.cowl_l - 0.02:
                    break
                if n.dot(d) < 0:
                    return False
                at = p + d * 0.002
        return True
    step = math.radians(0.25)
    down = 0
    while clear(-(down + 1) * step) and down < 200:
        down += 1
    up = 0
    while clear((up + 1) * step) and up < 200:
        up += 1
    ground = k.eye[1] + k.cab.spec["rideHeight"]
    half, p = math.tan(math.radians(fov / 2)), math.radians(pitch)
    rows = [math.atan(half * (1 - (i + 0.5) / 60)) - p for i in range(120)]
    free = sum(clear(a, True) for a in rows) / len(rows)
    # The rim of the wheel stays under the horizon, wherever the road is.
    rim = max((k.turn @ v.co).z for v in bpy.data.objects["Steering"].data.vertices)
    return ground / math.tan(max(down, 0.01) * step), free, math.degrees(up * step), math.degrees(down * step), k.eye[1] - rim


def picture(folder, name, k, body, fov=58.0, pitch=5.0, size=(1280, 720)):
    """The same view as a picture. No game, no minute of waiting."""
    s = bpy.context.scene
    bpy.data.objects["Screen"].hide_render = bpy.data.objects["Wiper"].hide_render = True
    s.render.engine = 'BLENDER_EEVEE'
    s.render.resolution_x, s.render.resolution_y = size
    s.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new("w")
    s.world = w
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.45, 0.62, 0.85, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.9
    ground = -k.cab.spec["rideHeight"]
    for wide, long, at, h, colour in ((400, 400, 0, -0.02, (0.16, 0.30, 0.10)), (13, 400, 0, 0, (0.10, 0.10, 0.11)),
                                      *((0.18, 3, 3 + 9 * i, 0.01, (0.8, 0.8, 0.8)) for i in range(20))):
        bpy.ops.mesh.primitive_plane_add(size=1, location=(3.2 if wide != 400 else 0, at, ground + h))
        g = bpy.context.object
        g.scale = (wide, long, 1)
        m = bpy.data.materials.new("g")
        m.use_nodes = True
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*colour, 1)
        g.data.materials.append(m)
    l = bpy.data.lights.new("s", 'SUN')
    l.energy = 2.6
    lo = bpy.data.objects.new("s", l)
    lo.rotation_euler = [math.radians(v) for v in (48, 0, 215)]
    s.collection.objects.link(lo)
    bpy.data.objects["Steering"].matrix_world = k.turn
    for m in bpy.data.materials:
        if m.name.startswith("01_Glass"):
            m.node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = 0.0
    cam = bpy.data.cameras.new("c")
    co = bpy.data.objects.new("c", cam)
    s.collection.objects.link(co)
    s.camera = co
    cam.sensor_fit = 'VERTICAL'
    cam.clip_start = 0.05
    cam.angle = math.radians(fov)
    co.location = P(*k.eye)
    co.rotation_euler = (math.radians(90 - pitch), 0, 0)
    import os
    s.render.filepath = os.path.join(folder, f"Cockpit_{name}.png")
    bpy.ops.render.render(write_still=True)
