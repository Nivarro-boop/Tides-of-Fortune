"""Blender 5.3 • modelling kit shared by all scripts in tools/world.

Coordinates follow the game: x right, y up, z towards the viewer, metres. Parts collect triangles with
normals, UVs in metres (v along the grain or downhill) and a dye: sRGB tint plus surface layer. finish()
turns them into Blender meshes, bakes contact shadows into the tint and names the material slots
Matter, Glass, Leaf or Cloth, which the game replaces with its own shaders.
"""
import math
import random
import sys
from pathlib import Path
import bpy
import numpy as np
from mathutils import Euler, Matrix, Vector
from mathutils.bvhtree import BVHTree

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "assets/world"
LAYERS = """plain plank beam iron rock leather wool plaster masonry tiles shakes thatch cobble bark palm brass
rope canvas linen skin hair paint hide brick wicker scales earth sand grass moss coral ashlar""".split()
MATTER, GLASS, LEAF, CLOTH, BARK, SHORE = range(6)
SLOTS = ["Matter", "Glass", "Leaf", "Cloth", "Bark", "Shore"]
UP = np.array([0., 1., 0.])
RT = np.array([1., 0., 0.])
BK = np.array([0., 0., 1.])


def vec(*p):
    return np.array(p, float)


def D(hexa, layer="plain", slot=0):
    """Dye: average sRGB colour of a surface. slot 1-3 multiplies with a colour chosen per building."""
    return (int(hexa[0:2], 16) / 255, int(hexa[2:4], 16) / 255, int(hexa[4:6], 16) / 255, (LAYERS.index(layer) + 32 * slot) / 255)


def shade(dye, k):
    return (min(1, dye[0] * k), min(1, dye[1] * k), min(1, dye[2] * k), dye[3])


def blend(a, b, t):
    return tuple(a[i] * (1 - t) + b[i] * t for i in range(3)) + (a[3],)


def unit(v):
    v = np.asarray(v, float)
    n = np.linalg.norm(v, axis=-1, keepdims=True)
    return v / np.maximum(n, 1e-9)


def across(n):
    """Horizontal direction inside a surface with normal n."""
    return RT if abs(n[1]) > .985 else unit(np.cross(UP, n))


def _template():
    """Chamfered unit box: sign, inset mask, normal, own face axis of every triangle corner."""
    rows = []

    def corner(sign, face):
        mask = [1, 1, 1]
        mask[face] = 0
        n = [0, 0, 0]
        n[face] = sign[face]
        return (*sign, *mask, *n)

    def quad(a, b, c, d, face):
        for k in (a, b, c, a, c, d):
            rows.append((*k, face))
    for i in range(3):
        j, k = (i + 1) % 3, (i + 2) % 3
        for s in (-1, 1):
            pts = []
            for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                sg = [0, 0, 0]
                sg[i], sg[j], sg[k] = s, u, v
                pts.append(corner(sg, i))
            quad(*pts, i)
    flat = len(rows)
    for i in range(3):
        j, k = (i + 1) % 3, (i + 2) % 3
        for s in (-1, 1):
            for t in (-1, 1):
                a, b = [0, 0, 0], [0, 0, 0]
                a[i] = b[i] = s
                a[j] = b[j] = t
                a[k], b[k] = -1, 1
                quad(corner(a, i), corner(b, i), corner(b, j), corner(a, j), i)
    for sx in (-1, 1):
        for sy in (-1, 1):
            for sz in (-1, 1):
                for f in range(3):
                    rows.append((*corner([sx, sy, sz], f), 0))
    return np.array(rows, float), flat


BOX, FLAT = _template()
GRAINED = {"plank", "beam", "bark", "palm", "rope", "hair", "paint", "brass"}


class Part:
    def __init__(self, seed=1, bevel=.012):
        self.rng = random.Random(seed)
        self.pos, self.nor, self.uvs, self.col, self.mat = [], [], [], [], []
        self.stack = []
        self.M = np.eye(4)
        self.bevel = bevel

    # ------------------------------------------------------------ transforms
    def push(self, p=(0, 0, 0), rot=(0, 0, 0), scale=1.):
        self.stack.append(self.M)
        m = np.array(Matrix.Translation(p) @ Euler(rot, "YXZ").to_matrix().to_4x4() @ Matrix.Diagonal((*np.broadcast_to(scale, 3), 1.)))
        self.M = self.M @ m
        return self

    def pop(self):
        self.M = self.stack.pop()

    def __enter__(self):
        return self

    def __exit__(self, *_):
        self.pop()

    def emit(self, p, n, uv, dye, mat=MATTER):
        """Triangle soup: arrays of shape (3k, 3), (3k, 3), (3k, 2) and one dye or one per corner."""
        p = np.asarray(p, float)
        if not len(p):
            return
        r = self.M[:3, :3]
        self.pos.append(p @ r.T + self.M[:3, 3])
        self.nor.append(unit(np.asarray(n, float) @ np.linalg.inv(r)))
        self.uvs.append(np.asarray(uv, float))
        self.col.append(np.broadcast_to(np.asarray(dye, float), (len(p), 4)).copy())
        self.mat.append(np.full(len(p) // 3, mat))

    # ------------------------------------------------------------ solids
    def box(self, c, size, dye, rot=None, bevel=None, mat=MATTER, basis=None):
        h = np.abs(np.asarray(size, float)) * .5
        cut = self.bevel if bevel is None else bevel
        cut = min(cut, h.min() * .45)
        t = BOX if cut > 0 else BOX[:FLAT]
        local = t[:, 0:3] * (h - cut * t[:, 3:6])
        long = int(np.argmax(h))
        grain = LAYERS[int(round(dye[3] * 255)) & 31] in GRAINED
        face = t[:, 9].astype(int)
        u = np.empty(len(t))
        v = np.empty(len(t))
        for f in range(3):
            w = face == f
            j, k = (f + 1) % 3, (f + 2) % 3
            if grain:
                if long == j:
                    j, k = k, j
            elif f != 1:
                j, k = (2 if f == 0 else 0), 1
            sign = 1. if grain else (-1. if k == 1 else 1.)
            u[w] = local[w, j]
            v[w] = local[w, k] * sign
        if basis is None:
            basis = np.eye(3) if rot is None else np.array(Euler(rot, "YXZ").to_matrix())
        if grain:
            u += self.rng.random() * 7
            v += self.rng.random() * 7
        else:
            # Neighbouring stones and walls share one pattern in place.
            o = basis @ np.zeros(3) + np.asarray(c, float)
            u += np.where(face == 0, o[2], o[0])
            v += np.where(face == 1, o[2], -o[1])
        self.emit(local @ basis.T + np.asarray(c, float), t[:, 6:9] @ basis.T, np.stack([u, v], 1), dye, mat)

    def beam(self, a, b, w, dye, d=None, bevel=None, twist=0., mat=MATTER):
        a, b = np.asarray(a, float), np.asarray(b, float)
        y = b - a
        length = np.linalg.norm(y)
        if length < 1e-5:
            return
        y = y / length
        ref = BK if abs(y[2]) < .9 else RT
        x = unit(np.cross(y, ref))
        z = np.cross(x, y)
        if twist:
            c, s = math.cos(twist), math.sin(twist)
            x, z = x * c + z * s, z * c - x * s
        self.box((a + b) * .5, (w, length, w if d is None else d), dye, bevel=bevel, mat=mat, basis=np.stack([x, y, z], 1))

    def quad(self, a, b, c, d, dye, n=None, uv=None, mat=MATTER, other=None):
        p = np.array([a, b, c, a, c, d], float)
        g = unit(np.cross(p[1] - p[0], p[2] - p[0]) + np.cross(p[4] - p[3], p[5] - p[3]))
        if n is not None and np.ndim(n) == 1 and np.dot(g, n) < 0:
            g = -g
        if uv is None:
            t = across(g)
            w = np.cross(t, g)
            uv = np.stack([p @ t, p @ w], 1)
        else:
            uv = np.array([uv[i] for i in (0, 1, 2, 0, 2, 3)], float)
        nn = np.broadcast_to(g, (6, 3)) if n is None or np.ndim(n) == 1 else np.array([n[i] for i in (0, 1, 2, 0, 2, 3)])
        self.emit(p, nn, uv, dye if other is None else np.array([dye, dye, other, dye, other, other]), mat)

    def tri(self, a, b, c, dye, n=None, uv=None, mat=MATTER):
        p = np.array([a, b, c], float)
        g = unit(np.cross(p[1] - p[0], p[2] - p[0]))
        if n is not None and np.ndim(n) == 1 and np.dot(g, n) < 0:
            g = -g
        if uv is None:
            t = across(g)
            uv = np.stack([p @ t, p @ np.cross(t, g)], 1)
        self.emit(p, np.broadcast_to(g, (3, 3)) if n is None or np.ndim(n) == 1 else n, uv, dye, mat)

    def grid(self, p, uv, dye, mat=MATTER, n=None, closed=False, flip=False):
        """Smooth surface from a lattice of points (rows, columns, 3)."""
        p = np.asarray(p, float)
        if n is None:
            if closed:
                du = np.roll(p[:, :-1], -1, 1) - np.roll(p[:, :-1], 1, 1)
                du = np.concatenate([du, du[:, :1]], 1)
            else:
                du = np.gradient(p, axis=1)
            dv = np.gradient(p, axis=0)
            n = unit(np.cross(du, dv))
            if flip:
                n = -n
        r, c = p.shape[:2]
        a = (np.arange(r - 1)[:, None] * c + np.arange(c - 1)[None]).ravel()
        idx = np.stack([a, a + 1, a + c + 1, a, a + c + 1, a + c], 1).ravel()
        dyes = np.asarray(dye, float)
        dyes = dyes.reshape(-1, 4)[idx] if dyes.ndim == 3 else dyes
        self.emit(p.reshape(-1, 3)[idx], n.reshape(-1, 3)[idx], np.asarray(uv, float).reshape(-1, 2)[idx], dyes, mat)

    def sheet(self, fn, nu, nv, size, dye, mat=MATTER, both=0., flip=False):
        """fn(u, v) with arrays 0…1 gives points; size is the extent in metres for the UVs."""
        v, u = np.meshgrid(np.linspace(0, 1, nv + 1), np.linspace(0, 1, nu + 1), indexing="ij")
        p = np.stack(np.broadcast_arrays(*fn(u, v)), -1).astype(float)
        uv = np.stack([u * size[0], v * size[1]], -1)
        d = dye(u, v) if callable(dye) else dye
        self.grid(p, uv, d, mat, flip=flip)
        return p

    def tube(self, a, b, ra, rb, dye, sides=10, caps=True, smooth=True, mat=MATTER, top=None):
        a, b = np.asarray(a, float), np.asarray(b, float)
        y = b - a
        length = np.linalg.norm(y)
        if length < 1e-6:
            return
        y = y / length
        x = unit(np.cross(y, BK if abs(y[2]) < .9 else RT))
        z = np.cross(x, y)
        t = np.linspace(0, 2 * np.pi, sides + 1)
        dirs = np.cos(t)[:, None] * x + np.sin(t)[:, None] * z
        nn = unit(dirs + y * ((ra - rb) / length))
        girth = t * max(ra, rb)
        o = self.rng.random() * 5
        dy = np.empty((2, sides + 1, 4))
        dy[0] = dye
        dy[1] = dye if top is None else top
        if smooth:
            self.grid(np.stack([a + dirs * ra, b + dirs * rb]), np.stack([np.stack([girth, np.full_like(t, o)], 1), np.stack([girth, np.full_like(t, o + length)], 1)]), dy, mat, np.stack([nn, nn]))
        else:
            for i in range(sides):
                self.quad(a + dirs[i] * ra, a + dirs[i + 1] * ra, b + dirs[i + 1] * rb, b + dirs[i] * rb, dye, dirs[i] + dirs[i + 1], [(girth[i], 0), (girth[i + 1], 0), (girth[i + 1], length), (girth[i], length)], mat)
        if caps:
            for c, r, n in ((a, ra, -y), (b, rb, y)):
                if r > .001:
                    ring = c + dirs * r
                    p = np.stack([np.repeat(c[None], sides, 0), ring[:-1], ring[1:]], 1).reshape(-1, 3)
                    self.emit(p, np.broadcast_to(n, p.shape), np.stack([(p - c) @ x, (p - c) @ z], 1), dye if n is not y or top is None else top, mat)

    def lathe(self, profile, dye, sides=16, at=(0, 0, 0), smooth=True, mat=MATTER, crease=.62, phase=0., arc=1.):
        """Turned body around Y. profile: (radius, height[, dye]). Sharp corners stay sharp."""
        pr = np.array([q[:2] for q in profile], float)
        dyes = [q[2] if len(q) > 2 else dye for q in profile]
        seg = pr[1:] - pr[:-1]
        length = np.sqrt((seg ** 2).sum(1))
        nn = np.stack([seg[:, 1], -seg[:, 0]], 1) / np.maximum(length[:, None], 1e-9)
        t = phase + np.linspace(0, 2 * np.pi * arc, sides + 1)
        cs = np.stack([np.cos(t), np.sin(t)], 1)
        run = 0.
        at = np.asarray(at, float)
        girth = t * max(pr[:, 0].max(), .001)
        for i in range(len(seg)):
            if length[i] < 1e-6:
                continue
            lo = nn[i] if i == 0 or length[i - 1] < 1e-6 or nn[i] @ nn[i - 1] < crease else unit(nn[i] + nn[i - 1])
            hi = nn[i] if i == len(seg) - 1 or length[i + 1] < 1e-6 or nn[i] @ nn[i + 1] < crease else unit(nn[i] + nn[i + 1])

            def ring(q):
                return at + np.stack([cs[:, 0] * q[0], np.full(len(t), q[1]), cs[:, 1] * q[0]], 1)

            def norm(q):
                return np.stack([cs[:, 0] * q[0], np.full(len(t), q[1]), cs[:, 1] * q[0]], 1)
            uv = np.stack([np.stack([girth, np.full_like(t, -run)], 1), np.stack([girth, np.full_like(t, -run - length[i])], 1)])
            if smooth:
                self.grid(np.stack([ring(pr[i]), ring(pr[i + 1])]), uv, dyes[i + 1], mat, np.stack([norm(lo), norm(hi)]))
            else:
                a, b = ring(pr[i]), ring(pr[i + 1])
                for k in range(sides):
                    m = unit(norm(nn[i])[k] + norm(nn[i])[k + 1])
                    self.quad(a[k], a[k + 1], b[k + 1], b[k], dyes[i + 1], m, [uv[0, k], uv[0, k + 1], uv[1, k + 1], uv[1, k]], mat)
            run += length[i]

    def ball(self, c, r, dye, sides=12, rings=8, mat=MATTER, rot=None):
        r = np.broadcast_to(np.asarray(r, float), 3)
        v, u = np.meshgrid(np.linspace(-np.pi / 2, np.pi / 2, rings + 1), np.linspace(0, 2 * np.pi, sides + 1), indexing="ij")
        d = np.stack([np.cos(u) * np.cos(v), np.sin(v), np.sin(u) * np.cos(v)], -1)
        m = np.eye(3) if rot is None else np.array(Euler(rot, "YXZ").to_matrix())
        self.grid((d * r) @ m.T + np.asarray(c, float), np.stack([u * r[0], -v * r[1]], -1), dye, mat, unit(d / r) @ m.T)

    def sweep(self, path, radius, dye, sides=8, caps=True, mat=MATTER, flat=1., phase=0., run=None):
        """Pipe along a path with smooth joints. radius: number or one per point. flat squeezes the section."""
        p = np.asarray(path, float)
        r = np.broadcast_to(np.asarray(radius, float), len(p))
        tan = unit(np.gradient(p, axis=0))
        x = unit(np.cross(tan[0], BK if abs(tan[0][2]) < .9 else RT))
        t = phase + np.linspace(0, 2 * np.pi, sides + 1)
        rings, norms = [], []
        for i in range(len(p)):
            x = unit(x - tan[i] * (x @ tan[i]))
            z = np.cross(x, tan[i])
            rings.append(p[i] + (np.cos(t)[:, None] * x + np.sin(t)[:, None] * z * flat) * r[i])
            norms.append(unit(np.cos(t)[:, None] * x * flat + np.sin(t)[:, None] * z))
        walk = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))])
        o = self.rng.random() * 5
        uv = np.stack([np.broadcast_to(t * r.max(), (len(p), sides + 1)), np.broadcast_to((walk + o)[:, None], (len(p), sides + 1))], -1)
        d = np.asarray(dye, float)
        if d.ndim == 2:
            d = np.repeat(d[:, None], sides + 1, 1)
        self.grid(np.stack(rings), uv, d, mat, np.stack(norms))
        if caps:
            for i, s in ((0, -1), (-1, 1)):
                if r[i] < .002:
                    continue
                q = np.stack([np.repeat(p[i][None], sides, 0), rings[i][:-1], rings[i][1:]], 1).reshape(-1, 3)
                self.emit(q, np.broadcast_to(tan[i] * s, q.shape), (q - p[i])[:, :2], dye if np.ndim(dye) == 1 else dye[i], mat)

    def rope(self, a, b, r, dye, sag=0., steps=8, sides=6):
        t = np.linspace(0, 1, steps + 1)[:, None]
        a, b = np.asarray(a, float), np.asarray(b, float)
        self.sweep(a * (1 - t) + b * t - UP * (4 * t * (1 - t) * sag), r, dye, sides, False)

    def ring(self, c, axis, r, thick, dye, sides=20, sect=6, flat=1.):
        y = unit(axis)
        x = unit(np.cross(y, BK if abs(y[2]) < .9 else RT))
        z = np.cross(x, y)
        u, v = np.meshgrid(np.linspace(0, 2 * np.pi, sides + 1), np.linspace(0, 2 * np.pi, sect + 1), indexing="ij")
        d = np.cos(u)[..., None] * x + np.sin(u)[..., None] * z
        n = d * np.cos(v)[..., None] + y * np.sin(v)[..., None]
        p = np.asarray(c, float) + d * r + (d * np.cos(v)[..., None] + y * np.sin(v)[..., None] * flat) * thick
        self.grid(p, np.stack([v * thick, u * r], -1), dye, MATTER, unit(n))

    def absorb(self, obj, dye, scale_uv=1., mat=MATTER, uv=None):
        """Take over a Blender object with all its modifiers. Its coordinates are the game's."""
        deps = bpy.context.evaluated_depsgraph_get()
        mesh = obj.evaluated_get(deps).to_mesh()
        mesh.calc_loop_triangles()
        n = len(mesh.loop_triangles)
        loops = np.empty(n * 3, np.int32)
        mesh.loop_triangles.foreach_get("loops", loops)
        verts = np.empty(n * 3, np.int32)
        mesh.loop_triangles.foreach_get("vertices", verts)
        co = np.empty(len(mesh.vertices) * 3, np.float32)
        mesh.vertices.foreach_get("co", co)
        nor = np.empty(len(mesh.loops) * 3, np.float32)
        mesh.corner_normals.foreach_get("vector", nor)
        m = np.array(obj.matrix_world)
        p = co.reshape(-1, 3)[verts] @ m[:3, :3].T + m[:3, 3]
        nn = unit(nor.reshape(-1, 3)[loops] @ np.linalg.inv(m[:3, :3]))
        self.emit(p, nn, box_uv(p, nn) * scale_uv if uv is None else uv(p, nn), dye(p, nn) if callable(dye) else dye, mat)
        obj.evaluated_get(deps).to_mesh_clear()

    def merge(self, other, at=(0, 0, 0), rot=(0, 0, 0), scale=1.):
        self.push(at, rot, scale)
        r = self.M[:3, :3]
        for p, n, u, c, m in zip(other.pos, other.nor, other.uvs, other.col, other.mat):
            self.pos.append(p @ r.T + self.M[:3, 3])
            self.nor.append(unit(n @ np.linalg.inv(r)))
            self.uvs.append(u)
            self.col.append(c.copy())
            self.mat.append(m)
        self.pop()

    # ------------------------------------------------------------ result
    def arrays(self):
        return (np.concatenate(self.pos), np.concatenate(self.nor), np.concatenate(self.uvs), np.concatenate(self.col), np.concatenate(self.mat))

    def count(self):
        return sum(len(m) for m in self.mat)


def box_uv(p, n):
    """Metres on the dominant plane of every triangle."""
    k = np.abs(n.reshape(-1, 3, 3).sum(1))
    axis = np.repeat(np.argmax(k, 1), 3)
    u = np.where(axis == 0, p[:, 2], p[:, 0])
    v = np.where(axis == 1, p[:, 2], -p[:, 1])
    return np.stack([u, v], 1)


def occlusion(p, n, tris, reach, rays, floor, seed=5, scene=None, buried=None):
    """Share of open sky within reach for every corner. scene: other corners and triangles that cast the shadow.
    buried: value for corners that sit inside another solid, where nobody sees them but their neighbours would inherit the dark."""
    key = np.round(np.concatenate([p * 400, n * 6], 1)).astype(np.int64)
    _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True)
    inv = inv.ravel()
    body, tris = (p, tris) if scene is None else scene
    verts = [Vector(q) for q in body]
    faces = [tuple(t) for t in tris]
    if floor is not None:
        s = max(20., np.abs(body).max() * 2)
        base = len(verts)
        verts += [Vector((-s, floor, -s)), Vector((s, floor, -s)), Vector((s, floor, s)), Vector((-s, floor, s))]
        faces += [(base, base + 1, base + 2), (base, base + 2, base + 3)]
    tree = BVHTree.FromPolygons(verts, faces)
    rng = np.random.default_rng(seed)
    a = rng.random((rays, 2))
    a[:, 0] = (np.arange(rays) + a[:, 0]) / rays
    r = np.sqrt(a[:, 0])
    dirs = np.stack([r * np.cos(a[:, 1] * 6.2832), r * np.sin(a[:, 1] * 6.2832), np.sqrt(1 - a[:, 0])], 1)
    out = np.ones(len(first))
    cast = tree.ray_cast
    for i, f in enumerate(first):
        nn = n[f]
        t = unit(np.cross(nn, RT if abs(nn[0]) < .8 else UP))
        b = np.cross(nn, t)
        world = dirs @ np.stack([t, b, nn])
        o = Vector(p[f] + nn * .012)
        dark = inside = 0.
        for d in world:
            hit = cast(o, Vector(d), reach)
            if hit[0] is not None:
                dark += 1 - hit[3] / reach * .7
                if buried is not None and hit[3] < .4 and hit[1].dot(Vector(d)) > 0:
                    inside += 1
        out[i] = buried if inside > rays * .45 else 1 - dark / rays
    return out[inv]


def material(name):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        nodes, links = m.node_tree.nodes, m.node_tree.links
        att = nodes.new("ShaderNodeVertexColor")
        att.layer_name = "Dye"
        links.new(att.outputs["Color"], nodes["Principled BSDF"].inputs["Base Color"])
        nodes["Principled BSDF"].inputs["Roughness"].default_value = .8 if name != "Glass" else .1
    return m


def refine(p, n, uv, col, ext, mat, reach, rays, floor, passes=4, least=.3, step=.1):
    """Splits long edges where the contact shadow bends, so big flat pieces get a soft edge instead of saw teeth.
    Returns the new corners and their share of open sky."""
    solid = np.arange(len(mat) * 3).reshape(-1, 3)[mat != LEAF]
    first = (p, solid)
    dark = occlusion(p, n, solid, reach, rays, floor, buried=.74)
    fresh_edge = np.ones(len(mat) * 3, bool)
    for _ in range(passes):
        k = len(mat)
        t = np.arange(k * 3).reshape(-1, 3)
        a, b = t.ravel(), t[:, [1, 2, 0]].ravel()
        plain = np.repeat((mat != LEAF) & (mat != GLASS), 3)
        length = np.linalg.norm(p[a] - p[b], axis=1)
        e = np.flatnonzero(plain & fresh_edge & (length > least))
        if not len(e):
            break
        got = occlusion((p[a[e]] + p[b[e]]) * .5, unit(n[a[e]] + n[b[e]]), None, reach, rays, floor, scene=first, buried=.74)
        mid, bend = np.full(k * 3, np.nan), np.zeros(k * 3)
        mid[e] = got
        bend[e] = np.where(np.abs(got - (dark[a[e]] + dark[b[e]]) * .5) > step, length[e], 0)
        # Neighbours split the same edge.
        key = np.round(np.concatenate([np.minimum(p[a], p[b]), np.maximum(p[a], p[b])], 1) * 2000).astype(np.int64)
        _, inv = np.unique(key, axis=0, return_inverse=True)
        inv = inv.ravel()
        top = np.zeros(inv.max() + 1)
        np.maximum.at(top, inv, bend)
        bend = np.where(plain, top[inv], 0).reshape(-1, 3)
        pick = np.flatnonzero(bend.max(1) > 0)
        if not len(pick):
            break
        i = bend[pick].argmax(1)
        c0, c1, c2 = t[pick, i], t[pick, (i + 1) % 3], t[pick, (i + 2) % 3]
        rest = np.ones(k, bool)
        rest[pick] = False
        keep = t[rest].ravel()

        def cut(x, half=None):
            half = (x[c0] + x[c1]) * .5 if half is None else half
            return np.concatenate([x[keep], np.stack([x[c0], half, x[c2]], 1).reshape(-1, *x.shape[1:]), np.stack([half, x[c1], x[c2]], 1).reshape(-1, *x.shape[1:])])
        value = np.where(np.isnan(mid[c0]), (dark[c0] + dark[c1]) * .5, mid[c0])
        # Edges with a known straight course are not measured again; edges still waiting for their cut are.
        wait = bend.ravel() > 0
        yes = np.ones(len(pick), bool)
        fresh_edge = np.concatenate([wait[keep], np.stack([yes, yes, wait[c2]], 1).ravel(), np.stack([yes, wait[c1], yes], 1).ravel()])
        dark, p, uv, col, ext, n = cut(dark, value), cut(p), cut(uv), cut(col), cut(ext), unit(cut(n))
        mat = np.concatenate([mat[rest], mat[pick], mat[pick]])
    return p, n, uv, col, ext, mat, dark


def finish(part, name, ao=1.2, rays=16, floor=None, strength=.8, collection=None, extra=None, fine=False):
    """Blender object from a part. ao: reach of the baked contact shadow in metres, 0 = none.
    extra: two numbers per corner, stored as a second UV map (bones of animated models)."""
    p, n, uv, col, mat = part.arrays()
    ext = np.zeros((len(p), 2)) if extra is None else np.asarray(extra, float)
    # Consistent winding with the shading normals.
    t = p.reshape(-1, 3, 3)
    g = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])
    size = np.linalg.norm(g, axis=1)
    flip = (g * n.reshape(-1, 3, 3).sum(1)).sum(1) < 0
    idx = np.arange(len(p)).reshape(-1, 3)
    idx[flip] = idx[flip][:, [0, 2, 1]]
    keep = size > 1e-9
    idx = idx[keep]
    mat = mat[keep]
    order = idx.ravel()
    p, n, uv, col, ext = p[order], n[order], uv[order], col[order], ext[order]
    if ao > 0 and fine:
        p, n, uv, col, ext, mat, dark = refine(p, n, uv, col, ext, mat, ao, rays, floor)
    elif ao > 0:
        dark = occlusion(p, n, np.arange(len(p)).reshape(-1, 3)[mat != LEAF], ao, rays, floor)
    if ao > 0:
        k = np.where(np.repeat((mat == GLASS) | (mat == LEAF), 3), 1., 1 - strength * (1 - dark))
        col[:, :3] *= np.clip(k, .12, 1)[:, None]
    q = np.round(p, 5)
    points, inv = np.unique(q, axis=0, return_inverse=True)
    inv = inv.ravel()
    # Welding can collapse slivers. Doubled faces share all three corners.
    tri = np.sort(inv.reshape(-1, 3), 1)
    _, once = np.unique(tri, axis=0, return_index=True)
    good = np.zeros(len(tri), bool)
    good[once] = True
    good &= (tri[:, 0] != tri[:, 1]) & (tri[:, 1] != tri[:, 2])
    n, uv, col = (a.reshape(len(tri), 3, -1)[good].reshape(good.sum() * 3, -1) for a in (n, uv, col))
    ext = ext.reshape(len(tri), 3, 2)[good].reshape(-1, 2)
    inv = inv.reshape(-1, 3)[good].ravel()
    mat = mat[good]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([], [], [])
    mesh.vertices.add(len(points))
    mesh.vertices.foreach_set("co", np.stack([points[:, 0], -points[:, 2], points[:, 1]], 1).astype(np.float32).ravel())
    count = len(mat)
    mesh.loops.add(count * 3)
    mesh.loops.foreach_set("vertex_index", inv.astype(np.int32))
    mesh.polygons.add(count)
    mesh.polygons.foreach_set("loop_start", np.arange(0, count * 3, 3, dtype=np.int32))
    used = sorted(set(mat.tolist()))
    for u in used:
        mesh.materials.append(material(SLOTS[u]))
    mesh.polygons.foreach_set("material_index", np.array([used.index(m) for m in mat], np.int32))
    mesh.polygons.foreach_set("use_smooth", np.ones(count, bool))
    layer = mesh.uv_layers.new(name="UVMap")
    # glTF measures V from the top of the image, Blender from the bottom.
    layer.uv.foreach_set("vector", np.stack([uv[:, 0], 1 - uv[:, 1]], 1).astype(np.float32).ravel())
    if extra is not None:
        more = mesh.uv_layers.new(name="Bones")
        more.uv.foreach_set("vector", np.stack([ext[:, 0], 1 - ext[:, 1]], 1).astype(np.float32).ravel())
    att = mesh.color_attributes.new("Dye", "FLOAT_COLOR", "CORNER")
    att.data.foreach_set("color", col.astype(np.float32).ravel())
    mesh.color_attributes.active_color = att
    mesh.update(calc_edges=True)
    mesh.normals_split_custom_set(np.stack([n[:, 0], -n[:, 2], n[:, 1]], 1).tolist())
    obj = bpy.data.objects.new(name, mesh)
    (collection or bpy.context.scene.collection).objects.link(obj)
    print("PART %-18s %6d tris" % (name, count), flush=True)
    return obj


def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0


def export(name, spread=True):
    """All objects of the scene as assets/world/<name>.glb, plus an editable, compressed .blend file."""
    path = (OUT if spread else ROOT / ".work") / (name + ".glb")
    bpy.ops.export_scene.gltf(filepath=str(path), export_format="GLB", export_yup=True, export_normals=True, export_tangents=False,
                              export_materials="EXPORT", export_vertex_color="ACTIVE", export_all_vertex_colors=False,
                              export_active_vertex_color_when_no_material=True, export_extras=False, export_animations=False, export_apply=False)
    if spread:
        x = 0.
        for o in sorted(bpy.context.scene.objects, key=lambda q: q.name):
            if o.parent is None:
                w = max(o.dimensions.x, 1.)
                o.location.x += x + w * .5
                x += w + 1.
        bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "tools/world" / (name + ".blend")), compress=True)
    print("EXPORTED", path.name, path.stat().st_size // 1024, "KB", flush=True)


def wanted():
    return sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def value_noise(p, seed=0):
    """Smooth noise -1…1 for arrays of points."""
    p = np.asarray(p, float) + seed * 17.31
    i = np.floor(p).astype(np.int64)
    f = p - i
    f = f * f * (3 - 2 * f)
    out = 0.
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                a, b, c = i[..., 0] + dx, i[..., 1] + dy, i[..., 2] + dz
                h = (a * 374761393 + b * 668265263 + c * 2147483647 + seed * 1274126177) & 0xffffffff
                h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff
                h = ((h ^ (h >> 16)) & 0xffff) / 65535.
                w = (f[..., 0] if dx else 1 - f[..., 0]) * (f[..., 1] if dy else 1 - f[..., 1]) * (f[..., 2] if dz else 1 - f[..., 2])
                out = out + h * w
    return out * 2 - 1


def fbm(p, octaves=4, seed=0, gain=.5):
    s, a, out = 1., 1., 0.
    for k in range(octaves):
        out = out + a * value_noise(np.asarray(p) * s, seed + k)
        s *= 2.03
        a *= gain
    return out
