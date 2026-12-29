"""Blender 5.3 • sculpting with distance fields for bodies, faces, hands and animals.

Clay is a dense voxel field in game coordinates (metres). Strokes blend smoothly, mesh() returns the
surface as a Blender object, thinned out where nobody looks closely, with normals taken from the field.
"""
import math
import bpy
import numpy as np
import openvdb
from kit import unit


def smin(a, b, k):
    if k <= 0:
        return np.minimum(a, b)
    h = np.clip(.5 + .5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


def smax(a, b, k):
    return -smin(-a, -b, k)


def ramp(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def turn(rx=0., ry=0., rz=0.):
    """Rotation matrix, y first, then x, then z, like the game."""
    cx, sx, cy, sy, cz, sz = math.cos(rx), math.sin(rx), math.cos(ry), math.sin(ry), math.cos(rz), math.sin(rz)
    x = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]])
    y = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]])
    z = np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])
    return y @ x @ z


class Clay:
    def __init__(self, lo, hi, cell, unit_=1., origin=(0, 0, 0)):
        """lo, hi, strokes and origin are given in unit_ metres; origin shifts all strokes."""
        self.s = unit_
        self.o = np.asarray(origin, float) * unit_
        self.lo = np.asarray(lo, float) * unit_ + self.o
        hi = np.asarray(hi, float) * unit_ + self.o
        self.cell = cell
        self.n = np.ceil((hi - self.lo) / cell).astype(int) + 1
        self.f = np.full(self.n, .5, np.float32)
        self.k = .004

    # ------------------------------------------------------------ windows
    def _win(self, lo, hi):
        a = np.clip(np.floor((lo - self.lo) / self.cell).astype(int), 0, self.n - 1)
        b = np.clip(np.ceil((hi - self.lo) / self.cell).astype(int) + 1, a + 1, self.n)
        ax = [(self.lo[i] + self.cell * np.arange(a[i], b[i])).astype(np.float32) for i in range(3)]
        return tuple(slice(i, j) for i, j in zip(a, b)), (ax[0][:, None, None], ax[1][None, :, None], ax[2][None, None, :])

    def _put(self, w, d, k, cut):
        a = self.f[w]
        self.f[w] = smax(a, -d, k) if cut else smin(a, d, k)

    def _pt(self, p):
        return np.asarray(p, float) * self.s + self.o

    def _both(self, fn, p, both, *more):
        fn(p, 1., *more)
        if both:
            fn(p, -1., *more)

    # ------------------------------------------------------------ strokes
    def egg(self, c, r, rot=None, k=None, cut=False, both=False):
        """Ellipsoid. rot: Euler angles. both: also mirrored at x = 0."""
        k = (self.k / self.s if k is None else k) * self.s
        r = np.broadcast_to(np.asarray(r, float), 3) * self.s
        m = np.eye(3) if rot is None else turn(*rot)
        for sx in ((1, -1) if both else (1,)):
            q = np.asarray(c, float) * self.s * (sx, 1, 1) + self.o
            mm = m if sx == 1 else m * np.array([[1, -1, -1], [-1, 1, 1], [-1, 1, 1]])
            ext = np.sqrt((mm ** 2 @ r ** 2)) + k + 3 * self.cell
            w, (x, y, z) = self._win(q - ext, q + ext)
            x, y, z = x - q[0], y - q[1], z - q[2]
            a = (x * mm[0, 0] + y * mm[1, 0] + z * mm[2, 0]) / r[0]
            b = (x * mm[0, 1] + y * mm[1, 1] + z * mm[2, 1]) / r[1]
            e = (x * mm[0, 2] + y * mm[1, 2] + z * mm[2, 2]) / r[2]
            k0 = np.sqrt(a * a + b * b + e * e)
            k1 = np.sqrt((a / r[0]) ** 2 + (b / r[1]) ** 2 + (e / r[2]) ** 2)
            self._put(w, k0 * (k0 - 1) / np.maximum(k1, 1e-6), k, cut)
        return self

    def limb(self, a, b, ra, rb=None, k=None, cut=False, both=False, flat=None):
        """Tapered capsule. flat = (axis, factor) squeezes the section along a world axis."""
        rb = ra if rb is None else rb
        k = (self.k / self.s if k is None else k) * self.s
        ra, rb = ra * self.s, rb * self.s
        for sx in ((1, -1) if both else (1,)):
            p = np.asarray(a, float) * self.s * (sx, 1, 1) + self.o
            q = np.asarray(b, float) * self.s * (sx, 1, 1) + self.o
            e = max(ra, rb) * (1 if flat is None else max(1, 1 / flat[1])) + k + 3 * self.cell
            w, (x, y, z) = self._win(np.minimum(p, q) - e, np.maximum(p, q) + e)
            d = q - p
            x, y, z = x - p[0], y - p[1], z - p[2]
            t = np.clip((x * d[0] + y * d[1] + z * d[2]) / max(d @ d, 1e-12), 0, 1)
            v = [x - d[0] * t, y - d[1] * t, z - d[2] * t]
            if flat is not None:
                v[flat[0]] = v[flat[0]] * flat[1]
            self._put(w, np.sqrt(v[0] ** 2 + v[1] ** 2 + v[2] ** 2) - (ra + (rb - ra) * t), k, cut)
        return self

    def path(self, pts, radii, k=None, cut=False, both=False, flat=None):
        radii = np.broadcast_to(np.asarray(radii, float), len(pts))
        for i in range(len(pts) - 1):
            self.limb(pts[i], pts[i + 1], radii[i], radii[i + 1], k, cut, both, flat)
        return self

    def block(self, c, size, rot=None, soft=.3, k=None, cut=False, both=False):
        """Box with rounded edges."""
        k = (self.k / self.s if k is None else k) * self.s
        h = np.asarray(size, float) * .5 * self.s
        soft = soft * self.s
        m = np.eye(3) if rot is None else turn(*rot)
        for sx in ((1, -1) if both else (1,)):
            q = np.asarray(c, float) * self.s * (sx, 1, 1) + self.o
            mm = m if sx == 1 else m * np.array([[1, -1, -1], [-1, 1, 1], [-1, 1, 1]])
            e = np.abs(mm) @ h + k + 3 * self.cell
            w, (x, y, z) = self._win(q - e, q + e)
            x, y, z = x - q[0], y - q[1], z - q[2]
            v = [np.abs(x * mm[0, i] + y * mm[1, i] + z * mm[2, i]) - h[i] + soft for i in range(3)]
            out = np.sqrt(sum(np.maximum(i, 0) ** 2 for i in v))
            self._put(w, out + np.minimum(np.maximum(np.maximum(v[0], v[1]), v[2]), 0) - soft, k, cut)
        return self

    def field(self, fn, lo, hi, k=None, cut=False):
        """fn(x, y, z) in metres returns a distance."""
        k = (self.k / self.s if k is None else k) * self.s
        w, g = self._win(self._pt(lo), self._pt(hi))
        self._put(w, fn(*g), k, cut)
        return self

    def swell(self, fn, lo=None, hi=None):
        """Raise the surface by fn(x, y, z) metres inside a region."""
        w, g = self._win(self.lo if lo is None else self._pt(lo), self.lo + self.n * self.cell if hi is None else self._pt(hi))
        self.f[w] = self.f[w] - fn(*g)
        return self

    def merge(self, other, k=0., offset=0., cut=False):
        self.f = (smax(self.f, -(other.f - offset), k * self.s) if cut else smin(self.f, other.f - offset, k * self.s))
        return self

    def copy(self):
        import copy
        c = copy.copy(self)
        c.f = self.f.copy()
        return c

    # ------------------------------------------------------------ reading
    def sample(self, p, grid=None):
        g = self.f if grid is None else grid
        q = (np.asarray(p, float) - self.lo) / self.cell
        i = np.clip(np.floor(q).astype(int), 0, self.n - 2)
        t = np.clip(q - i, 0, 1)
        out = 0.
        for dx in (0, 1):
            for dy in (0, 1):
                for dz in (0, 1):
                    w = (t[..., 0] if dx else 1 - t[..., 0]) * (t[..., 1] if dy else 1 - t[..., 1]) * (t[..., 2] if dz else 1 - t[..., 2])
                    out = out + g[i[..., 0] + dx, i[..., 1] + dy, i[..., 2] + dz] * w
        return out

    def normal(self, p, e=None):
        e = self.cell * 1.1 if e is None else e
        p = np.asarray(p, float)
        n = np.stack([self.sample(p + d) - self.sample(p - d) for d in np.eye(3) * e], -1)
        return unit(n)

    def gradient(self):
        """Prepares fast lookups for cloth: distance and slope at any point."""
        self.g = np.stack(np.gradient(self.f, self.cell), -1).astype(np.float32)
        return self

    def near(self, p):
        q = (p - self.lo) / self.cell
        i = np.clip(np.floor(q).astype(np.int32), 0, self.n - 2)
        t = np.clip(q - i, 0, 1)
        nx, ny, nz = (int(k) for k in self.n)
        a = (i[:, 0] * ny + i[:, 1]) * nz + i[:, 2]
        f = self.f.ravel()
        x, y, z = t[:, 0], t[:, 1], t[:, 2]
        sx, sy = ny * nz, nz
        lo = (f[a] * (1 - z) + f[a + 1] * z) * (1 - y) + (f[a + sy] * (1 - z) + f[a + sy + 1] * z) * y
        hi = (f[a + sx] * (1 - z) + f[a + sx + 1] * z) * (1 - y) + (f[a + sx + sy] * (1 - z) + f[a + sx + sy + 1] * z) * y
        return lo * (1 - x) + hi * x

    def slope(self, p):
        i = np.clip(np.round((p - self.lo) / self.cell).astype(np.int32), 0, self.n - 1)
        return unit(self.g[i[:, 0], i[:, 1], i[:, 2]])

    def surface(self):
        """Points and quads of the zero surface."""
        grid = openvdb.FloatGrid(.5)
        grid.copyFromArray(np.clip(self.f, -.02, .02).astype(np.float32))
        pts, tris, quads = grid.convertToPolygons(0., 0.)
        return pts * self.cell + self.lo, tris, quads

    def mesh(self, count, keep=None, name="Clay"):
        """Blender mesh object in game coordinates with about count triangles.
        keep(p) 0…1 marks places that stay dense."""
        pts, tris, quads = self.surface()
        me = bpy.data.meshes.new(name)
        faces = np.concatenate([quads.ravel(), tris.ravel()]).astype(np.int32)
        sizes = np.concatenate([np.full(len(quads), 4), np.full(len(tris), 3)]).astype(np.int32)
        me.vertices.add(len(pts))
        me.vertices.foreach_set("co", pts.astype(np.float32).ravel())
        me.loops.add(len(faces))
        me.loops.foreach_set("vertex_index", faces)
        me.polygons.add(len(sizes))
        me.polygons.foreach_set("loop_start", np.concatenate([[0], np.cumsum(sizes)[:-1]]).astype(np.int32))
        me.update(calc_edges=True)
        obj = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(obj)
        full = len(quads) * 2 + len(tris)
        if count and full > count:
            mod = obj.modifiers.new("Thin", "DECIMATE")
            mod.ratio = count / full
            if keep is not None:
                g = obj.vertex_groups.new(name="Keep")
                w = np.clip(keep(pts), 0, 1)
                step = np.round(w * 16).astype(int)
                for s in np.unique(step):
                    g.add(np.where(step == s)[0].tolist(), 1 - s / 16, "REPLACE")
                mod.vertex_group = "Keep"
                mod.vertex_group_factor = 1.
        return obj

    def into(self, part, count, dye, keep=None, uv=None, inside=None, mat=0):
        """Adds the surface to a kit part. inside(p) → bool array drops triangles that nobody sees."""
        obj = self.mesh(count, keep)
        deps = bpy.context.evaluated_depsgraph_get()
        me = obj.evaluated_get(deps).to_mesh()
        me.calc_loop_triangles()
        n = len(me.loop_triangles)
        idx = np.empty(n * 3, np.int32)
        me.loop_triangles.foreach_get("vertices", idx)
        co = np.empty(len(me.vertices) * 3, np.float32)
        me.vertices.foreach_get("co", co)
        co = co.reshape(-1, 3).astype(float)
        obj.evaluated_get(deps).to_mesh_clear()
        bpy.data.objects.remove(obj)
        nn = self.normal(co)
        p, q = co[idx], nn[idx]
        if inside is not None:
            drop = inside(p).reshape(-1, 3).all(1)
            p = p.reshape(-1, 3, 3)[~drop].reshape(-1, 3)
            q = q.reshape(-1, 3, 3)[~drop].reshape(-1, 3)
        from kit import box_uv
        part.emit(p, q, box_uv(p, q) if uv is None else uv(p, q), dye(p, q) if callable(dye) else dye, mat)
        return len(p) // 3
