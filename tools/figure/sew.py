"""Tailor's tools: surfaces laid around the body with rays, bands, tubes and strands. Runs inside Blender."""
import numpy as np
from mathutils.bvhtree import BVHTree
from mathutils import Vector
from base import INDEX, BONES

# Dye slots and surfaces (see ArtSailor.cs and Figure.shader).
FIXED, SKIN, HAIRY, COAT, ACCENT, SHIRT, TROUSERS, LEATHER, GOLD, STEEL, FELT, LINING, WOOD = range(13)
ATLAS, WOOL, HIDE, METAL, LINEN, STRAND, STRIPES, SILK, STRAW = range(9)


def bvh(*skins):
    v, t, n = [], [], 0
    for s in skins:
        v += [tuple(p) for p in s.at]; t += [tuple(int(i) + n for i in k) for k in s.tri]; n += len(s.at)
    return BVHTree.FromPolygons(v, t)


def unit(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)
def ahead(a): a = np.asarray(a, float); return np.stack([np.sin(a), 0 * a, -np.cos(a)], -1)
def mix(a, b, t): return a + (b - a) * t
def smooth(a, b, x): t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def blur(r, times=2, wrap=True, rows=True, keep=None):
    r = r.copy()
    for _ in range(times):
        if rows:
            p = np.pad(r, ((1, 1), (0, 0)), mode='edge'); r = (p[:-2] + 2 * p[1:-1] + p[2:]) / 4
        p = np.pad(r, ((0, 0), (1, 1)), mode='wrap' if wrap else 'edge'); r = (p[:, :-2] + 2 * p[:, 1:-1] + p[:, 2:]) / 4
        if keep is not None: r = np.maximum(r, keep)
    return r


class Part:
    """A piece of the figure while it is made."""
    def __init__(s): s.at, s.uv, s.tri, s.weight, s.slot, s.mat, s.normal, s.n = [], [], [], [], [], [], [], 0
    def add(s, at, uv, tri, weight, slot, mat, normal=None):
        at = np.asarray(at, float).reshape(-1, 3); k = len(at)
        s.at.append(at); s.uv.append(np.asarray(uv, float).reshape(-1, 2)); s.tri.append(np.asarray(tri, int).reshape(-1, 3) + s.n)
        if isinstance(weight, str): w = np.zeros((k, len(BONES))); w[:, INDEX[weight]] = 1; weight = w
        s.weight.append(np.asarray(weight, float).reshape(k, -1)); s.slot.append(np.broadcast_to(np.asarray(slot), (k,)).copy()); s.mat.append(np.broadcast_to(np.asarray(mat), (k,)).copy())
        s.normal.append(np.full((k, 3), np.nan) if normal is None else np.asarray(normal, float)); s.n += k
        return s
    def skin(s, k, slot, mat): return s.add(k.at, k.uv, k.tri, k.weight, slot, mat, k.normal)
    def join(s, o): 
        if o.n: a = o.done(); s.add(a.at, a.uv, a.tri, a.weight, a.slot, a.mat, a.normal)
        return s
    def mirror(s):
        """The other half: right becomes left."""
        a = s.done(); o = Part(); swap = np.array([INDEX[b[0].replace('Right', '#').replace('Left', 'Right').replace('#', 'Left')] if b[0].split()[0] in ('Right', 'Left') else i for i, b in enumerate(BONES)])
        w = np.zeros_like(a.weight); w[:, swap] = a.weight
        o.add(a.at * [-1, 1, 1], a.uv, a.tri[:, ::-1], w, a.slot, a.mat, a.normal * [-1, 1, 1]); return s.join(o)
    def done(s):
        o = Part(); 
        for k in ('at', 'uv', 'tri', 'weight', 'slot', 'mat', 'normal'): setattr(o, k, np.concatenate(getattr(s, k)) if getattr(s, k) else np.zeros((0, 3)))
        o.n = s.n
        n = np.zeros_like(o.at); q = o.at[o.tri]; f = np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0])
        # Corners at the same place on seams share their normal within one surface.
        key = np.round(o.at * 20000).astype(np.int64); _, same = np.unique(np.column_stack([key, o.slot]), axis=0, return_inverse=True); same = same.ravel()
        sums = np.zeros((same.max() + 1 if len(same) else 0, 3))
        for c in range(3): np.add.at(sums, same[o.tri[:, c]], f)
        n = unit(sums[same]) if len(same) else n
        o.normal = np.where(np.isnan(o.normal), n, o.normal)
        return o


def sheet(P, closed=False, flip=False):
    """Triangles of a grid of points [rows, columns]."""
    r, c = P.shape[:2]; i = np.arange(r * c).reshape(r, c)
    if closed: i = np.column_stack([i, i[:, 0]])
    a, b, d, e = i[:-1, :-1].ravel(), i[:-1, 1:].ravel(), i[1:, :-1].ravel(), i[1:, 1:].ravel()
    t = np.concatenate([np.column_stack([a, b, d]), np.column_stack([b, e, d])])
    return t[:, ::-1] if flip else t


def spread(P):
    """Lengths along both directions as picture coordinates in metres."""
    u = np.concatenate([np.zeros((len(P), 1)), np.cumsum(np.linalg.norm(np.diff(P, axis=1), axis=2), 1)], 1); u = u - u.mean(1, keepdims=True)
    v = np.concatenate([np.zeros((1, P.shape[1])), np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=2), 0)], 0)
    return np.stack([u, np.broadcast_to(v.mean(1, keepdims=True), u.shape)], -1)


def tube(points, radius, sides=6, flat=None, cap=True, up=(0, 1, 0)):
    """Returns points, uv and triangles of a tube. flat: (width, height) factors, height towards `up`."""
    p = np.asarray(points, float); n = len(p); r = np.broadcast_to(np.asarray(radius, float), (n,))
    d = unit(np.gradient(p, axis=0)); u = np.broadcast_to(np.asarray(up, float), p.shape); x = np.cross(d, u); bad = np.linalg.norm(x, axis=1) < 1e-3
    x[bad] = np.cross(d[bad], [0, 0, 1.]); bad = np.linalg.norm(x, axis=1) < 1e-3; x[bad] = [1, 0, 0]; x = unit(x)
    for k in range(1, n):
        if (x[k] * x[k - 1]).sum() < 0: x[k] = -x[k]
    y = unit(np.cross(x, d)); a = np.linspace(0, 2 * np.pi, sides, endpoint=False); fw, fh = flat or (1, 1)
    P = p[:, None] + r[:, None, None] * (np.cos(a)[None, :, None] * x[:, None] * fw + np.sin(a)[None, :, None] * y[:, None] * fh)
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))])
    uv = np.stack(np.broadcast_arrays(a[None] / (2 * np.pi), L[:, None]), -1)
    t = sheet(P, True)
    q = P.reshape(-1, 3); uv = uv.reshape(-1, 2)
    if cap:
        m = len(q); q = np.vstack([q, p[0], p[-1]]); uv = np.vstack([uv, [0, 0], [0, L[-1]]])
        i = np.arange(sides); j = (i + 1) % sides
        t = np.vstack([t, np.column_stack([np.full(sides, m), j, i]), np.column_stack([np.full(sides, m + 1), (n - 1) * sides + i, (n - 1) * sides + j])])
    return q, uv, t


def curve(points, n):
    """Smooth line through points."""
    p = np.asarray(points, float); k = len(p); t = np.linspace(0, k - 1, n); i = np.clip(t.astype(int), 0, k - 2); f = (t - i)[:, None]
    a, b, c, d = p[np.maximum(i - 1, 0)], p[i], p[i + 1], p[np.minimum(i + 2, k - 1)]
    return .5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f ** 2 + (3 * b - a - 3 * c + d) * f ** 3)


def lathe(profile, sides=24, at=(0, 0, 0), wide=1., deep=1., arc=None):
    """Turned shape from (radius, height) pairs, bottom to top."""
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False) if arc is None else np.linspace(arc[0], arc[1], sides)
    p = np.asarray(profile, float); d = ahead(a)
    P = np.stack([p[:, 0:1] * d[None, :, 0] * wide, np.broadcast_to(p[:, 1:2], (len(p), len(a))), p[:, 0:1] * d[None, :, 2] * deep], -1) + np.asarray(at)
    return P, arc is None


def box(size, at=(0, 0, 0)):
    s = np.asarray(size) / 2; q, uv, t = [], [], []
    for ax in range(3):
        for sg in (-1, 1):
            b, c = (ax + 1) % 3, (ax + 2) % 3; k = len(q)
            for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                p = np.zeros(3); p[ax] = sg; p[b] = u; p[c] = v; q.append(p * s + at); uv.append((u * s[b], v * s[c]))
            t += [(k, k + 1, k + 2), (k, k + 2, k + 3)] if sg > 0 else [(k, k + 2, k + 1), (k, k + 3, k + 2)]
    return np.array(q), np.array(uv), np.array(t)


class Cloth:
    """Knows the body: distance of its surface around the trunk and the arm, and which bone moves which place."""
    def __init__(s, body, more=()):
        s.body = body
        arm = sum(body.weight[:, INDEX[k]] for k in ('Right arm', 'Left arm', 'Right forearm', 'Left forearm', 'Right hand', 'Left hand'))
        s.trunk = bvh(body.cut(arm < .55), *more); s.all = bvh(body, *more)
        from mathutils.kdtree import KDTree
        s.tree = KDTree(len(body.at))
        for i, p in enumerate(body.at): s.tree.insert(p, i)
        s.tree.balance()
    def weights(s, at, near=10):
        out = np.zeros((len(at), len(BONES)))
        for k, p in enumerate(at):
            f = s.tree.find_n(p, near); d = np.array([x[2] for x in f]); w = 1 / (d + .004) ** 2; w /= w.sum()
            out[k] = (s.body.weight[[x[1] for x in f]] * w[:, None]).sum(0)
        return out
    def soft(s, P, times=2, **k):
        """Weights of a grid, evened out."""
        w = s.weights(P.reshape(-1, 3), **k).reshape(P.shape[0], P.shape[1], -1)
        for _ in range(times):
            p = np.pad(w, ((1, 1), (0, 0), (0, 0)), mode='edge'); w = (p[:-2] + 2 * p[1:-1] + p[2:]) / 4
            p = np.pad(w, ((0, 0), (1, 1), (0, 0)), mode='edge'); w = (p[:, :-2] + 2 * p[:, 1:-1] + p[:, 2:]) / 4
        return w / w.sum(-1, keepdims=True)
    def reach(s, origin, d, tree=None, far=.6):
        """Outermost surface along a ray from inside."""
        o, d = Vector(origin), Vector(d); hit = (tree or s.trunk).ray_cast(o + d * far, -d, far)
        return far - hit[3] if hit[0] is not None else np.nan
    def around(s, rows, angles, limit=.21, times=3, tree=None):
        """rows: (y, elevation) pairs. Returns origins, directions, radii of the trunk."""
        O, D, R = [], [], []
        for y, e in rows:
            o = np.array([0, y, s.axis(y)]); a = ahead(angles) * np.cos(e) + np.array([0, np.sin(e), 0])
            r = np.array([s.reach(o, k, tree) for k in a]); m = limit / np.maximum(np.abs(a[:, 0]), 1e-4); r = np.where(np.isnan(r), m, np.minimum(r, m))
            r = np.where(r > .5, .12, r); O.append(np.broadcast_to(o, a.shape)); D.append(a); R.append(r)
        R = np.array(R); wrap = abs((angles[-1] - angles[0]) - 2 * np.pi) < .3
        return np.array(O), np.array(D), np.maximum(blur(R, times, wrap), mix(blur(R, times, wrap), R, .6))
    def axis(s, y): return float(np.interp(y, [.8, 1., 1.2, 1.4, 1.6], [.045, .04, .02, .03, .035]))
    def sleeve(s, xs, sides=16, limit=.10, times=3):
        """Rings round the right arm. Returns centres, directions, radii."""
        a = np.linspace(0, 2 * np.pi, sides, endpoint=False); d = np.stack([0 * a, np.cos(a), np.sin(a)], -1); O, R = [], []
        for x in xs:
            o = np.array([x, np.interp(x, s.ax, s.ay), np.interp(x, s.ax, s.az)]); r = np.array([s.reach(o, k, s.all, .3) for k in d]); r = np.where(np.isnan(r), limit, np.minimum(r, limit)); O.append(np.broadcast_to(o, d.shape)); R.append(r)
        R = np.array(R); return np.array(O), np.broadcast_to(d, (len(xs),) + d.shape), np.maximum(blur(R, times), mix(blur(R, times), R, .5))
