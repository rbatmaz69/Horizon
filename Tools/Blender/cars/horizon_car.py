"""Shared building blocks for the Horizon car models.

Runs inside Blender's Python. Every length is in metres and every point is written in the game's own
frame — x to the right, h up, l forward — because that is the frame CarProfile's numbers are in. P()
is the one place that turns it into Blender's axes.
"""
import bpy, bmesh, json, math, os
from mathutils import Vector
from mathutils.bvhtree import BVHTree

# The order is CarMeshBuilder's submesh order. Unity rebuilds the submeshes from these names, so the
# two-digit prefix is the contract and the rest is for a person reading the outliner.
BODY, GLASS, HEAD, TAIL, CHROME, REVERSE, PLATE, INTERIOR, TRIM = range(9)
SLOTS = [
    ("00_Body", (0.45, 0.03, 0.02), 0.0, 0.25), ("01_Glass", (0.02, 0.03, 0.04), 0.0, 0.05),
    ("02_Headlight", (0.9, 0.9, 0.82), 0.0, 0.1), ("03_Taillight", (0.5, 0.01, 0.01), 0.0, 0.2),
    ("04_Chrome", (0.75, 0.76, 0.78), 1.0, 0.18), ("05_Reverse", (0.75, 0.75, 0.75), 0.0, 0.2),
    ("06_Plate", (0.85, 0.85, 0.8), 0.0, 0.5), ("07_Interior", (0.05, 0.035, 0.028), 0.0, 0.8),
    ("08_Trim", (0.012, 0.012, 0.014), 0.0, 0.55),
]
WHEEL_SLOTS = [("00_Tyre", (0.015, 0.015, 0.016), 0.0, 0.85), ("01_Rim", (0.62, 0.63, 0.65), 1.0, 0.28)]


def P(x, h, l):
    return Vector((x, l, h))


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def materials(slots):
    out = []
    for name, colour, metal, rough in slots:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        # The game draws front faces only. A preview that draws both hides every part wound inside out.
        m.use_backface_culling = True
        b = m.node_tree.nodes["Principled BSDF"]
        b.inputs["Base Color"].default_value = (*colour, 1)
        b.inputs["Metallic"].default_value = metal
        b.inputs["Roughness"].default_value = rough
        if name == "00_Body":
            b.inputs["Coat Weight"].default_value = 0.8
        if name == "01_Glass":
            b.inputs["Alpha"].default_value = 0.62
            m.surface_render_method = "BLENDED"
        out.append(m)
    return out


def curve(keys):
    """Monotone cubic through (l, value) pairs: smooth along the car, and never past its own keys."""
    keys = sorted(keys)
    x = [k[0] for k in keys]
    y = [k[1] for k in keys]
    n = len(x)
    d = [(y[i + 1] - y[i]) / (x[i + 1] - x[i]) for i in range(n - 1)]
    m = [d[0]] + [0 if d[i - 1] * d[i] <= 0 else 2 * d[i - 1] * d[i] / (d[i - 1] + d[i])
                  for i in range(1, n - 1)] + [d[-1]]

    def f(v):
        if v <= x[0]:
            return y[0]
        if v >= x[-1]:
            return y[-1]
        i = next(k for k in range(n - 1) if v <= x[k + 1])
        w = x[i + 1] - x[i]
        t = (v - x[i]) / w
        t2, t3 = t * t, t * t * t
        return ((2 * t3 - 3 * t2 + 1) * y[i] + (t3 - 2 * t2 + t) * w * m[i]
                + (-2 * t3 + 3 * t2) * y[i + 1] + (t3 - t2) * w * m[i + 1])
    return f


def bump(l, centre, reach):
    d = abs(l - centre) / reach
    if d >= 1:
        return 0.0
    t = 1 - d
    return t * t * (3 - 2 * t)


class Part:
    """A mesh under construction. Everything is appended to one bmesh and joined at the end."""

    def __init__(self):
        self.bm = bmesh.new()

    def quad(self, pts, mat):
        vs = [self.bm.verts.new(p) for p in pts]
        f = self.bm.faces.new(vs)
        f.material_index = mat
        return f

    def grid(self, rows, mat, close=False, flip=False):
        """rows of points -> shared-vertex quads. mat is a slot or a function (row, col) -> slot."""
        v = [[self.bm.verts.new(p) for p in r] for r in rows]
        faces = {}
        cols = len(rows[0])
        for i in range(len(rows) - 1):
            for j in range(cols if close else cols - 1):
                k = (j + 1) % cols
                loop = [v[i][j], v[i][k], v[i + 1][k], v[i + 1][j]]
                if flip:
                    loop.reverse()
                f = self.bm.faces.new(loop)
                f.material_index = mat(i, j) if callable(mat) else mat
                faces[i, j] = f
        return v, faces

    def cap(self, ring, mat, flip=False):
        f = self.bm.faces.new(ring[::-1] if flip else ring)
        f.material_index = mat
        return f

    def box(self, c, s, mat, bevel=0.0, taper=(1, 1), rot=0.0, segments=1):
        """c centre and s full size, both (x, h, l). taper narrows the top in x and l. rot pitches it."""
        tmp = bmesh.new()
        co = []
        for h in (-1, 1):
            tx, tl = taper if h > 0 else (1, 1)
            for x, l in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                hh, ll = h * s[1] / 2, l * tl * s[2] / 2
                co.append((x * tx * s[0] / 2, hh * math.cos(rot) + ll * math.sin(rot),
                           ll * math.cos(rot) - hh * math.sin(rot)))
        vs = [tmp.verts.new(P(c[0] + a, c[1] + b, c[2] + d)) for a, b, d in co]
        for q in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            tmp.faces.new([vs[i] for i in q])
        if bevel:
            bmesh.ops.bevel(tmp, geom=list(tmp.edges), offset=bevel, segments=segments, profile=0.6,
                            affect='EDGES', clamp_overlap=True)
        self.take(tmp, mat)

    def revolve(self, c, axis, profile, mats, sides=24, phase=0.0, squash=1.0):
        """profile: (radius, offset along axis). axis is 'x' or 'l'.

        The side a face shows depends on which way the profile runs: seen from outside, it must run
        towards minus on the outer surface, whichever the axis."""
        tmp = bmesh.new()
        rows = []
        for r, o in profile:
            row = []
            for i in range(sides):
                a = 2 * math.pi * (i + phase) / sides
                u, v = r * math.cos(a), r * math.sin(a) * squash
                row.append(tmp.verts.new(P(c[0] + o, c[1] + v, c[2] + u) if axis == 'x'
                                         else P(c[0] + u, c[1] + v, c[2] + o)))
            rows.append(row)
        for i in range(len(rows) - 1):
            m = mats[i] if isinstance(mats, (list, tuple)) else mats
            for j in range(sides):
                k = (j + 1) % sides
                a, b, cc, d = rows[i][j], rows[i][k], rows[i + 1][k], rows[i + 1][j]
                if axis == 'x':
                    a, b, cc, d = d, cc, b, a
                tmp.faces.new([a, b, cc, d]).material_index = m
        bmesh.ops.remove_doubles(tmp, verts=tmp.verts, dist=1e-5)
        self.take(tmp, None)

    def take(self, tmp, mat):
        me = bpy.data.meshes.new("tmp")
        if mat is not None:
            for f in tmp.faces:
                f.material_index = mat
        tmp.to_mesh(me)
        tmp.free()
        self.bm.from_mesh(me)
        bpy.data.meshes.remove(me)

    def add_object(self, obj):
        self.bm.from_mesh(obj.data)

    def to_object(self, name, slots, sharp=32):
        me = bpy.data.meshes.new(name)
        self.bm.normal_update()
        self.bm.to_mesh(me)
        self.bm.free()
        for m in materials(slots):
            me.materials.append(m)
        o = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(o)
        shade(o, sharp)
        return o


def shade(o, degrees):
    o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
    o.data.set_sharp_from_angle(angle=math.radians(degrees))


def boolean(target, cutter, op="DIFFERENCE"):
    m = target.modifiers.new("cut", "BOOLEAN")
    m.object = cutter
    m.operation = op
    m.solver = "EXACT"
    m.material_mode = "TRANSFER"
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(target.evaluated_get(dg))
    target.modifiers.clear()
    old = target.data
    target.data = me
    bpy.data.meshes.remove(old)
    bpy.data.objects.remove(cutter)


class Skin:
    """Ray lookups against the finished shell, for laying lines and lips on it."""

    def __init__(self, obj):
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        self.tree = BVHTree.FromBMesh(bm)
        bm.free()

    def hit(self, origin, direction):
        p, n, _, _ = self.tree.ray_cast(origin, direction)
        return p, n

    def side(self, sign, h, l):
        return self.hit(P(sign * 4, h, l), Vector((-sign, 0, 0)))

    def top(self, x, l):
        return self.hit(P(x, 4, l), Vector((0, 0, -1)))


def ribbon(part, hits, width, lift, mat):
    """A thin strip lying on the skin along a list of (point, normal). This is a shut line."""
    hits = [h for h in hits if h[0] is not None]
    left, right = [], []
    for i, (p, n) in enumerate(hits):
        a = hits[max(i - 1, 0)][0]
        b = hits[min(i + 1, len(hits) - 1)][0]
        t = (b - a)
        if t.length < 1e-6:
            continue
        s = t.normalized().cross(n).normalized() * width / 2
        left.append(p + n * lift + s)
        right.append(p + n * lift - s)
    if len(left) > 1:
        part.grid([left, right], mat)


def path(points, step=0.09):
    """Resample a polyline so a line laid on a curved panel follows it."""
    out = []
    for a, b in zip(points, points[1:]):
        n = max(1, int(math.ceil(math.dist(a, b) / step)))
        out += [tuple(p + (q - p) * i / n for p, q in zip(a, b)) for i in range(n)]
    return out + [points[-1]]


def triangles(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


def export(objects, filename):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
    os.makedirs(os.path.dirname(filename), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=filename, use_selection=True, object_types={'MESH'},
                             apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             mesh_smooth_type='OFF', use_tspace=False, add_leaf_bones=False,
                             bake_anim=False, colors_type='SRGB', path_mode='STRIP')


def studio(folder, name, body, wheel, spec, shots=None, size=(1280, 720), aim=-0.12):
    """Preview renders. Wheels are placed where the game puts them, so the stance can be judged."""
    s = bpy.context.scene
    s.render.engine = 'BLENDER_EEVEE'
    s.render.resolution_x, s.render.resolution_y = size
    s.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new("w")
    s.world = w
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.62, 0.72, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.45
    ground = -spec["rideHeight"]
    bpy.ops.mesh.primitive_plane_add(size=80, location=(0, 0, ground))
    g = bpy.context.object
    gm = bpy.data.materials.new("ground")
    gm.use_nodes = True
    gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.30, 0.28, 0.26, 1)
    g.data.materials.append(gm)
    for front in (True, False):
        for side in (-1, 1):
            o = bpy.data.objects.new("w", wheel.data)
            t = spec["trackHalfFront"] if front else spec["trackHalfRear"]
            o.location = (side * t, spec["wheelBaseHalf"] * (1 if front else -1),
                          -spec["suspensionRestLength"])
            s.collection.objects.link(o)
    wheel.hide_render = True
    for rot, e, a in (((50, 0, 35), 2.6, 3), ((60, 0, 200), 0.5, 20)):
        l = bpy.data.lights.new("s", 'SUN')
        l.energy, l.angle = e, math.radians(a)
        lo = bpy.data.objects.new("s", l)
        lo.rotation_euler = [math.radians(v) for v in rot]
        s.collection.objects.link(lo)
    cam = bpy.data.cameras.new("c")
    co = bpy.data.objects.new("c", cam)
    s.collection.objects.link(co)
    s.camera = co
    length = spec["noseZ"] - spec["tailZ"]
    d = length * 1.55
    shots = shots or {
        "front34": (P(d * 0.62, 0.55, d * 0.80), 42), "rear34": (P(-d * 0.60, 0.9, -d * 0.82), 42),
        "side": (P(d * 1.35, 0.15, 0), 50), "chase": (P(0, 1.7, -d * 0.95), 35),
        "front": (P(0, 0.1, d * 1.25), 55),
    }
    for key, (loc, lens) in shots.items():
        co.location = loc
        cam.lens = lens
        co.rotation_euler = (P(0, aim, 0) - loc).to_track_quat('-Z', 'Y').to_euler()
        s.render.filepath = os.path.join(folder, f"{name}_{key}.png")
        bpy.ops.render.render(write_still=True)
