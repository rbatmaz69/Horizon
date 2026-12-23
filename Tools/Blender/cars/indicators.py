"""The indicators of a player's car: two slots after the others, one for each side.

A car has had its lamps drawn already, and an indicator is a part of one: the outer end of a wide cluster, the top
of a tall one, the small lens under the headlamp. So it is cut out of what is there, and only the two noses
without such a lens are given one.
"""
import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from horizon_car import HEAD, TAIL, SLOTS, materials

LEFT, RIGHT = len(SLOTS), len(SLOTS) + 1
NAMES = [("09_IndicatorLeft", (0.8, 0.25, 0.01), 0.0, 0.3), ("10_IndicatorRight", (0.8, 0.25, 0.01), 0.0, 0.3)]
ROUND = ("Coupe", "Liftback", "Roadster", "Rotary")
# Across, up, wide and tall, for a nose with nothing to cut one from.
LENS = {"Notchback": (0.66, -0.150, 0.17, 0.045), "Roadster": (0.62, -0.130, 0.09, 0.045)}


def islands(bm, slot, end, sg):
    """The separate lenses of one slot at one end and side, each a list of faces."""
    middle = [f for f in bm.faces if f.material_index == slot and f.calc_center_median().x * sg > 0.02
              and f.calc_center_median().y * end > 0]
    left, out = set(middle), []
    while left:
        stack, own = [left.pop()], []
        while stack:
            f = stack.pop()
            own.append(f)
            for v in f.verts:
                for g in v.link_faces:
                    if g in left:
                        left.remove(g)
                        stack.append(g)
        out.append(own)
    return out


def bounds(faces):
    vs = [v.co for f in faces for v in f.verts]
    return [min(v[i] for v in vs) for i in (0, 2)] + [max(v[i] for v in vs) for i in (0, 2)]


def carve(bm, faces, axis, at, above, slot):
    """What of these lies past a plane becomes the indicator."""
    no = Vector((1, 0, 0)) if axis == 0 else Vector((0, 0, 1))
    co = no * at
    mark = bm.faces.layers.int["mine"]
    for f in bm.faces:
        f[mark] = 0
    for f in faces:
        f[mark] = 1
    geom = list({e for f in faces for e in f.edges} | {v for f in faces for v in f.verts}) + list(faces)
    bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-5, plane_co=co, plane_no=no)
    n = 0
    for f in bm.faces:
        if f[mark] == 1 and ((f.calc_center_median() - co).dot(no) > 0) == above:
            f.material_index = slot
            n += 1
    return n


def lens(bm, tree, sg, spot, slot):
    """A small lens laid on the nose where a ray from in front finds it."""
    x, h, w, t = spot
    rows = []
    for v in (-1, 1):
        row = []
        for u in (-1, -0.33, 0.33, 1):
            hit, n, _, _ = tree.ray_cast(Vector((sg * x + u * w / 2, 6, h + v * t / 2)), Vector((0, -1, 0)))
            row.append((hit, n))
        rows.append(row)
    if any(h is None for r in rows for h, _ in r):
        return 0
    top = [[bm.verts.new(p + n * 0.014) for p, n in r] for r in rows]
    low = [[bm.verts.new(p - n * 0.01) for p, n in r] for r in rows]
    made = [bm.faces.new((top[0][i + 1], top[0][i], top[1][i], top[1][i + 1])) for i in range(3)]
    ring = lambda g: g[0] + g[1][::-1]
    a, b = ring(top), ring(low)
    made += [bm.faces.new((a[i], a[(i + 1) % 8], b[(i + 1) % 8], b[i])) for i in range(8)]
    for f in made:
        f.material_index = slot
    bm.normal_update()
    if made[0].normal.y < 0:
        bmesh.ops.reverse_faces(bm, faces=made[:3])
    for f in made[3:]:
        mid = sum((v.co for v in top[0] + top[1]), Vector()) / 8
        if f.normal.dot(f.calc_center_median() - mid) < 0:
            bmesh.ops.reverse_faces(bm, faces=[f])
    return len(made)


def add(name, body):
    """Gives the body its two slots and returns how many faces each end and side got."""
    me = body.data
    for m in materials(NAMES):
        me.materials.append(m)
    bm = bmesh.new()
    bm.from_mesh(me)
    # Before any face is held on to: a new layer moves them all.
    bm.faces.layers.int.new("mine")
    tree = BVHTree.FromBMesh(bm)
    count = {}
    for sg, slot in ((-1, LEFT), (1, RIGHT)):
        # The nose: the lowest lens under the headlamp, or the ones on top of the wings.
        lamps = islands(bm, HEAD, 1, sg)
        boxes = [(bounds(i), i) for i in lamps]
        high = max(b[3] for b, _ in boxes)
        big = max(boxes, key=lambda q: (q[0][2] - q[0][0]) * (q[0][3] - q[0][1]))[0]
        under = [i for b, i in boxes if b[3] < big[1] + 0.02]
        if name == "Offroader":
            under = [i for b, i in boxes if b[1] > big[3] - 0.02] or under
        if name in LENS:
            n = lens(bm, tree, sg, LENS[name], slot)
        elif under:
            n = 0
            for i in under:
                for f in i:
                    f.material_index = slot
                    n += 1
        else:
            every = [f for i in lamps for f in i]
            x0, _, x1, _ = bounds(every)
            edge = x1 - 0.07 if sg > 0 else x0 + 0.07
            n = carve(bm, every, 0, edge, sg > 0, slot)
        count["front", sg] = n

        lamps = islands(bm, TAIL, -1, sg)
        every = [f for i in lamps for f in i]
        x0, z0, x1, z1 = bounds(every)
        if name in ROUND:
            outer = max(lamps, key=lambda i: abs(sum(bounds(i)[0::2])))
            _, a, _, b = bounds(outer)
            n = carve(bm, outer, 2, b - (b - a) * 0.34, True, slot)
        elif z1 - z0 > 1.2 * (x1 - x0):
            n = carve(bm, every, 2, z1 - (z1 - z0) * 0.26, True, slot)
        else:
            w = (x1 - x0) * 0.26
            n = carve(bm, every, 0, x1 - w if sg > 0 else x0 + w, sg > 0, slot)
        count["back", sg] = n
    bm.faces.layers.int.remove(bm.faces.layers.int["mine"])
    bm.to_mesh(me)
    bm.free()
    return count
