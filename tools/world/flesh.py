"""Heads, eyes, hair, beards and hands of the crew, sculpted as distance fields."""
from figure import *

FACES = [
    # jaw, chin, nose length, nose width, brow, lips, cheek, neck, age
    dict(jaw=1., chin=1., nose=1., wide=1., brow=1., lips=1., cheek=1., neck=1., age=.35),
    dict(jaw=1.09, chin=1.12, nose=1.12, wide=1.14, brow=1.3, lips=.82, cheek=1.12, neck=1.08, age=1.),
    dict(jaw=.88, chin=.84, nose=.88, wide=.84, brow=.55, lips=1.25, cheek=.95, neck=.84, age=0.),
]


def skull(v):
    f = FACES[v]
    c = Clay((-10.5, -27, -13), (10.5, 13.5, 13), .00125, .01, (0, EYE * 100, 0))
    j, age = f["jaw"], f["age"]
    c.k = .012
    c.egg((0, 3.6, .6), (7.45, 7.7, 9.2), k=0)
    c.egg((0, 4.2, -4.3), (6.2, 5.3, 4.8), k=2.)
    c.egg((0, -2.6, -3.3), (5.9 * (.5 + .5 * j), 7.4, 5.5), k=2.)
    c.egg((0, -7.0, -4.8), (4.4 * j, 4.3, 4.5), k=2.)
    c.limb((5.35 * (.4 + .6 * j), -1.2, .7), (4.85 * j, -6.9, -.4), 1.2, 1.4, k=2.6, both=True)
    c.limb((4.85 * j, -6.9, -.4), (1.5 * j, -10.1 * (.6 + .4 * f["chin"]), -7.1), 1.35, 1.45, k=2.1, both=True)
    c.egg((0, -10.25 * (.7 + .3 * f["chin"]), -7.9), (2.1 * j, 1.55, 1.7), k=1.3)
    c.limb((4.1, -2.6, -6.9), (6.2, -1.7, -2.6), 1.1 * f["cheek"], .8, k=2.2, both=True)
    c.egg((3.3, -5.3, -6.2), (2.3, 2.8, 2.3), k=2., both=True)
    c.path([(.6, 1.7, -8.75), (3., 2.3, -8.45), (5.5, 1.7, -6.8)], [.62 + .22 * f["brow"], .62 + .28 * f["brow"], .72], k=1., both=True)
    c.egg((6.1, -5.6, -5.4), (1.2, 1.7, 2.1), k=2.6, cut=True, both=True)
    c.egg((7.9, 2.3, -6.4), (1.3, 2.4, 2.1), k=1.9, cut=True, both=True)
    # Eye sockets, then the lids as a shell around the eyeball with an almond opening.
    c.egg((3.2, -.1, -10.0), (2.15, 1.3, 1.95), k=1.1, cut=True, both=True)
    c.egg((3.2, 0, -6.95), 1.43, k=.4, both=True)
    c.path([(1.95, .62, -8.55), (3.1, 1.02, -8.72), (4.55, .5, -7.95)], [.05, .07, .05], k=.3, cut=True, both=True)
    # Nose.
    nl, nw = f["nose"], f["wide"]
    c.path([(0, 1.7, -8.6), (0, -1.1, -9.6 - .35 * nl), (0, -3.2, -10.2 - .75 * nl)], [.74, .66 * nw, .78 * nw], k=.9)
    c.egg((0, -3.55, -10.25 - .8 * nl), (.98 * nw, .86, .9), k=.45)
    c.egg((1.05 * nw, -4.05, -9.9), (.56 * nw, .62, .95), k=.55, both=True)
    c.limb((0, -4.3, -10.2 - .4 * nl), (0, -4.75, -9.6), .36, .5, k=.35)
    # Mouth.
    lp = f["lips"]
    c.egg((0, -6.7, -8.0), (2.6, 2.0, 1.75), k=.9)
    c.path([(0, -6.5, -9.72), (.6, -6.36, -9.74), (1.45, -6.68, -9.35), (2.4, -7.0, -8.6)], np.array([.34, .4, .31, .13]) * lp, k=.22, both=True)
    c.path([(0, -7.55, -9.6), (1.1, -7.46, -9.38), (2.2, -7.12, -8.65)], np.array([.5, .44, .17]) * lp, k=.24, both=True)
    c.path([(0, -7.0, -10.25), (1.2, -6.97, -9.95), (2.55, -7.02, -8.95)], [.16, .15, .13], k=.14, cut=True, both=True)
    c.limb((0, -5.2, -10.2), (0, -6.0, -10.2), .27, .3, k=.35, cut=True)
    c.limb((-1.1, -8.65, -10.0), (1.1, -8.65, -10.0), .3, k=.75, cut=True)
    c.egg((.68 * nw, -4.86, -10.1), (.36 * nw, .5, .6), rot=(.25, .2, 0), k=.14, cut=True, both=True)
    # Ears.
    c.egg((6.7, -1.3, 1.2), (1.0, 2.2, 1.3), k=.8, both=True)
    c.egg((7.3, -1.1, 1.85), (.62, 2.95, 1.75), rot=(-.18, -.42, -.08), k=.5, both=True)
    c.egg((7.95, -.8, 1.6), (.42, 1.6, .85), rot=(-.18, -.42, -.08), k=.35, cut=True, both=True)
    c.path([(7.75, 1.1, 1.5), (8.0, .7, 2.5), (7.9, -1.0, 2.9), (7.7, -2.6, 2.2)], .09, k=.3, cut=True, both=True)
    c.egg((6.95, -1.7, .35), (.45, .62, .42), k=.3, both=True)
    c.egg((7.05, -3.7, 1.1), (.5, .8, .7), k=.4, both=True)
    # Neck and collarbones.
    nk = f["neck"]
    c.limb((0, -7.5, 2.6), (0, -23, 3.6), 5. * nk, 5.7 * nk, k=2.4)
    c.limb((5.5, -4.6, 2.7), (1.3, -18.3, -1.9), 1.15 * nk, .95, k=1.7, both=True)
    if v != 2:
        c.egg((0, -14., -2.6 * nk), (.85, 1.3, .9 * nk), k=1.2)
    c.limb((2.5, -9, 5.4), (9.5, -21, 4.6), 2.4, 2.8, k=2.6, both=True)
    c.egg((0, -29., 1.5), (15.5, 10.5, 8.6), k=3.)
    c.limb((1.8, -21.6, -5.6), (9.5, -20.2, -3.2), .5, .5, k=2.2, both=True)
    if age > .1:
        for pts, r in (([(1.95, -4.2, -9.75), (2.75, -5.8, -9.15), (3.15, -7.4, -8.25)], .15), ([(1.6, -1.35, -8.9), (3.1, -1.75, -8.85), (4.4, -1.35, -8.)], .1),
                       ([(4.9, .1, -7.7), (6.1, .3, -6.6)], .07), ([(4.8, -.4, -7.7), (6., -.8, -6.5)], .07)):
            c.path(pts, r * (.5 + .5 * age), k=.45 * (.4 + .6 * age), cut=True, both=True)
        for y, w in ((4.0, 3.6), (5.2, 3.9), (6.4, 3.4)):
            c.path([(-w, y - .25, -8.1), (-w * .5, y + .1, -8.9), (0, y - .1, -9.25), (w * .5, y + .1, -8.9), (w, y - .25, -8.1)], .06, k=.5 * age, cut=True)
        c.limb((.55, 1.2, -9.7), (.75, 2.7, -9.6), .05, k=.35 * age, cut=True, both=True)

    # Almond opening, 1.3 cm deep, up to the eyeball.
    def almond(x, y, z):
        ax = (np.abs(x) - .032) * 100
        yy = (y - EYE) * 100 - .05 * ax
        t = np.clip(1 - (ax / 1.5) ** 2, 0, 1)
        up, lo = .43 * t ** .6, .4 * t ** .75
        d = np.maximum(yy - up, -lo - yy)
        d = np.maximum(d, np.abs(ax) - 1.5) * .7
        return np.maximum(d, (z * 100 + 6.6)) * .01
    c.field(almond, (-5, -1.2, -10), (5, 1.2, -6), k=.1, cut=True)
    # Pores and small asymmetries.
    c.swell(lambda x, y, z: np.float32(.00035) * np.sin(x * 61 + y * 23) * np.sin(y * 47 - z * 31) * np.sin(z * 53 + x * 17))
    return c


def lids(q):
    """Distance in cm to the nearest eye, for q in cm relative to the eye line."""
    return np.sqrt((np.abs(q[:, 0]) - 3.2) ** 2 + (q[:, 1]) ** 2 + (np.minimum(q[:, 2] + 8., 0)) ** 2)


def complexion(v):
    f = FACES[v]

    def fn(p, n):
        q = (p - (0, EYE, 0)) * 100
        x, y, z = np.abs(q[:, 0]), q[:, 1], q[:, 2]
        c = np.ones((len(p), 3)) * .94

        def mix(m, col):
            nonlocal c
            c = c * (1 - m[:, None]) + c * np.array(col) * m[:, None]
        front = ramp(-3, -7, z)
        # Blood under the skin: nose, cheeks, ears, knuckles of the brow.
        mix(front * np.exp(-((x - 4.2) ** 2 / 5. + (y + 3.4) ** 2 / 5.5)) * .55, (1.02, .8, .76))
        mix(front * np.exp(-(x ** 2 / 2.2 + (y + 3.7) ** 2 / 1.6)) * .6, (1.02, .78, .74))
        mix(ramp(6.6, 7.3, x) * ramp(-5.5, -4, y) * ramp(3, 1.5, y) * .7, (1.02, .78, .74))
        mix(np.exp(-((x - 3.2) ** 2 / 3.4 + (y + .5) ** 2 / 1.5)) * ramp(-6, -7.4, z) * .55, (.8, .72, .74))
        # Lips.
        yl = -7. - .035 * x ** 2 * 0
        up = 6.16 - .16 * np.exp(-(x - .6) ** 2 / .16) + .1 * x ** 2 * .9
        lo = -8.02 - .06 * (1 - f["lips"]) * 10 + .155 * x ** 2
        lip = ramp(2.65, 2.2, x) * ramp(-up - -.08, -up - .2, y) * ramp(lo - .1, lo + .14, y) * ramp(-7.5, -8.3, z)
        mix(lip * .85, (.92, .74, .71) if v != 2 else (.95, .64, .63))
        # Lashes: a dark rim along the upper lid.
        ex, ey = x - 3.2, y - .05 * (x - 3.2)
        rim = .43 * np.clip(1 - (ex / 1.5) ** 2, 0, 1) ** .6
        mix(np.exp(-((ey - rim - .03) / .07) ** 2) * (np.abs(ex) < 1.6) * (z < -7) * .85, (.28, .2, .18))
        mix(np.exp(-((ey + rim * .93 + .03) / .05) ** 2) * (np.abs(ex) < 1.5) * (z < -7) * .4, (.5, .38, .36))
        mix(ramp(.14, .02, np.abs(y - yl)) * ramp(2.7, 2.3, x) * ramp(-7.5, -8.3, z) * .7, (.45, .3, .3))
        # Shaved beard shadow.
        if v != 2:
            chin = ramp(-4.9, -6.2, y + .25 * np.maximum(x - 3, 0) * -1) * ramp(-13.5, -11, y) * ramp(3.4, .5, z) * (1 - lip)
            grain = .75 + .25 * value_noise(p * 260, 3)
            mix(chin * grain * (.34 if v == 0 else .55), (.72, .74, .78))
        # Sun-tanned nose bridge and freckles, uneven tone.
        spots = np.clip(value_noise(p * 330, 5) - .42, 0, 1) * 1.7 * front * np.exp(-((y + 2.6) ** 2 / 7.)) * ramp(6., 4., x)
        mix(spots * (.7 if v == 0 else .4), (.78, .62, .52))
        c = c * (1 + .045 * fbm(p * 38, 3, 7)[:, None])
        return c
    return fn


def head(v, lod):
    b = Body(10 + v)
    b.bones = joint(2, 1, 1.435, 1.52)
    c = skull(v)

    def keep(p):
        q = (p - (0, EYE, 0)) * 100
        x, y, z = np.abs(q[:, 0]), q[:, 1], q[:, 2]
        eye = np.exp(-(lids(q) / 2.) ** 2)
        mouth = np.exp(-((x / 3.) ** 2 + ((y + 7) / 1.3) ** 2)) * (z < -7)
        nose = np.exp(-((x / 2.1) ** 2 + ((y + 3.6) / 2.4) ** 2)) * (z < -7.5)
        ear = (np.abs(x - 7.4) < 1.6) * (np.abs(y + 1.2) < 3.4) * (np.abs(z - 1.6) < 2.6) * .7
        face = ramp(-1, -5, z) * ramp(-13, -9, y) * .45
        return np.maximum.reduce([eye, mouth, nose, ear, face])
    # Under the shirt and inside the lids nobody looks.
    c.into(b, [8200, 2300, 560][lod], tint("skin", SKIN, complexion(v)), keep, uv=lambda p, n: box_uv(p, n) * 2.4,
           inside=lambda p: (p[:, 1] < 1.34) | ((p[:, 1] < 1.468) & ((p[:, 2] > -.02) | (np.abs(p[:, 0]) > .066))) | ((p[:, 1] < 1.49) & (np.abs(p[:, 0]) > .09)))
    b.done("Head%d" % v + LEVELS[lod], ao=.045, strength=.7)


def eyeballs(lod):
    """Glossy eyes with iris, pupil and a dark lash line; Lids: closed eyelids that blink."""
    count = [16, 8, 6][lod]
    b = Body(3)
    b.bones = rigid(2)
    white, iris, rim, pupil = (.62, .585, .55), (.34, .24, .16), (.1, .07, .055), (.012, .01, .01)
    code = 32 * WET / 255
    for s in (-1, 1):
        o = vec(s * .032, EYE, -.0695)
        r = .0127
        th = np.array([0, .19, .205, .3, .42, .465, .5, .75, 1.05, 1.4])
        if lod:
            th = np.array([0, .2, .46, .48, 1.2])
        col = [pupil, tuple(.6 * i for i in iris), iris, white, white] if lod else [pupil, pupil, iris, tuple(1.25 * i for i in iris), iris, rim, white, white, tuple(.9 * i for i in white), tuple(.7 * i for i in white)]
        a = np.linspace(0, 2 * np.pi, count + 1)
        d = np.stack([np.sin(th)[:, None] * np.cos(a), np.sin(th)[:, None] * np.sin(a), -np.broadcast_to(np.cos(th)[:, None], (len(th), count + 1))], -1)
        # Both look a touch outwards, like relaxed eyes.
        d = d @ turn(0, -s * .035).T
        c = np.empty((*d.shape[:2], 4))
        c[..., :3] = np.array(col)[:, None]
        # The upper lid shades the eyeball.
        c[..., :3] *= (1 - .55 * ramp(.05, .42, d[..., 1]))[..., None]
        c[..., 3] = code
        b.grid(o + d * r, d[..., :2] * r, c, n=d)
    b.done("Eyes" + LEVELS[lod], ao=0)
    if lod:
        return
    b = Body(4)
    b.bones = rigid(11)
    for s in (-1, 1):
        o = vec(s * .032, EYE, -.0695)
        x = np.linspace(-1, 1, 11)
        y = np.linspace(-1, 1, 7)
        px, py = np.meshgrid(x * .0152, y * .0066)
        pz = -np.sqrt(np.maximum(.0136 ** 2 - np.minimum(px ** 2 + py ** 2, .0132 ** 2), 0))
        p = np.stack([px, py, pz], -1)
        t = np.ones((*px.shape, 4)) * .8
        t[np.abs(y + .33) < .2] = .3
        t[..., 3] = D("ffffff", "skin", SKIN)[3]
        b.grid(o + p, p[..., :2], t, n=unit(p))
    b.done("Lids", ao=0)


def flat_uv(p, k=2.6):
    return p * k


def strands(b, roots, normals, along, length, width, dye, bend=.35, lift=.25):
    """Single thick hairs as slim ribbons: brows, lashes, stubble."""
    for i in range(len(roots)):
        t = np.linspace(0, 1, 4)[:, None]
        L = length[i]
        mid = roots[i] + along[i] * L * t + normals[i] * L * (lift * t * (1 - bend * t * 2))
        side = unit(np.cross(normals[i], along[i])) * width[i] * .5
        w = np.array([.7, 1., .75, .05])[:, None]
        pts = np.stack([mid - side * w, mid + side * w], 1)
        uv = np.stack([np.broadcast_to([0., width[i]], (4, 2)), np.broadcast_to(t * L, (4, 2))], -1)
        b.grid(pts, uv, dye(i) if callable(dye) else dye, n=np.broadcast_to(normals[i], pts.shape))


def brows(v):
    f = FACES[v]
    b = Body(20 + v)
    c = skull(v)
    g = np.random.default_rng(v)
    n = 62
    key = np.array([(1.0, 1.65), (2.5, 2.3), (4.1, 2.5), (5.75, 1.6)])
    t = np.linspace(0, 1, n)
    line = np.stack([np.interp(t * 3, range(4), key[:, i]) for i in (0, 1)], 1)
    thick = np.interp(t, [0, .3, .7, 1], [.32, .4, .28, .06]) * (.7 + .3 * f["brow"])
    for s in (-1, 1):
        xy = line + np.stack([g.normal(0, .03, n), g.uniform(-1, 1, n) * thick], 1)
        p = np.stack([xy[:, 0] * s * .01, EYE + xy[:, 1] * .01, np.full(n, -.115)], 1)
        for _ in range(40):
            p[:, 2] += np.clip(c.sample(p), -.004, .004)
        nn = c.normal(p)
        d = np.stack([np.full(n, s * 1.), np.interp(t, [0, .25, .6, 1], [1.5, .6, 0, -.6]) - xy[:, 1] * 0, np.zeros(n)], 1)
        d = unit(d - nn * (d * nn).sum(1)[:, None])
        base = D("ffffff", "hair", HAIR_)
        strands(b, p - nn * .0004, nn, d, g.uniform(.007, .0115, n), g.uniform(.0011, .0017, n), lambda i: shade(base, .62 + .25 * g.random()))
    b.done("Brows%d" % v, ao=0)


# ------------------------------------------------------------------ hair
def hairline(p):
    """Height above the hairline in cm, for points on the scalp relative to the eye line."""
    a = np.arctan2(np.abs(p[:, 0]), -(p[:, 2] - .5))
    return p[:, 1] - np.interp(a, [0, .35, .62, .95, 1.3, 1.62, 1.95, 2.2, 2.6, 3.15], [6.3, 6.5, 5.4, 3.3, -1.8, 1.9, 1.9, -3.2, -6.6, -7.6])


def scalp(c, count, seed, margin=0.):
    """Evenly scattered roots with outward normals."""
    g = np.random.default_rng(seed)
    i = np.arange(count * 2) + .5
    y = 1 - 2 * i / (count * 2)
    a = i * 2.39996 + g.normal(0, .12, len(i))
    d = np.stack([np.sqrt(1 - y * y) * np.cos(a), y, np.sqrt(1 - y * y) * np.sin(a)], 1)
    p = vec(0, EYE + .02, .008) + d * .14
    for _ in range(60):
        p -= d * np.clip(c.sample(p), -.004, .004)[:, None] * .9
    q = (p - (0, EYE, 0)) * 100
    ok = hairline(q) > margin
    return p[ok], c.normal(p[ok])


def comb(c, root, flow, steps, length, offset, sink=.35, seed=0):
    """Paths of all locks at once. flow(p, t) gives the wish direction, offset(t) the distance from the body."""
    want, steps = steps, max(14, steps)
    g = np.random.default_rng(seed)
    p = root - c.normal(root) * .001
    out = [p]
    h = length / steps
    wild = g.normal(0, .12, p.shape)
    for s in range(1, steps + 1):
        t = s / steps
        n = c.normal(p, .003)
        near = np.clip(1 - np.abs(c.sample(p)) / .03, 0, 1)[:, None]
        d = unit(flow(p, t) + wild)
        d = unit(d - n * np.minimum((d * n).sum(1), 0)[:, None] * near - n * (d * n).sum(1)[:, None] * near * sink)
        p = p + d * h[:, None]
        for _ in range(3):
            gap = c.sample(p) - offset(t)
            p = p - c.normal(p, .003) * np.minimum(gap, 0)[:, None]
        out.append(p)
    out = np.stack(out, 1)
    for _ in range(4):
        out[:, 1:-1] = out[:, 1:-1] * .4 + (out[:, :-2] + out[:, 2:]) * .3
    # Finely combed, then thinned to the wanted number of joints.
    at = np.linspace(0, steps, want + 1)
    i = np.minimum(at.astype(int), steps - 1)
    f = (at - i)[None, :, None]
    return out[:, i] * (1 - f) + out[:, i + 1] * f


def locks(b, c, paths, width, thick, dyes, sides=4, tip=.12, belly=.35):
    """Flattened, tapering bundles of hair along the paths."""
    for i, path in enumerate(paths):
        m = len(path)
        t = np.linspace(0, 1, m)
        tan = unit(np.gradient(path, axis=0))
        n = c.normal(path, .004)
        n = unit(n - tan * (n * tan).sum(1)[:, None])
        s = np.cross(n, tan)
        w = np.interp(t, [0, belly, .75, 1], [.6, 1, .72, tip]) * width[i] * .5
        h = np.interp(t, [0, belly, .75, 1], [.55, 1, .8, tip]) * thick[i] * .5
        a = np.linspace(0, 2 * np.pi, sides + 1) + np.pi / 4 * (sides == 4)
        ring = path[:, None] + s[:, None] * (np.cos(a)[None, :, None] * w[:, None, None]) + n[:, None] * (np.sin(a)[None, :, None] * h[:, None, None])
        nn = unit(s[:, None] * (np.cos(a)[None, :, None] * .75) + n[:, None] * np.sin(a)[None, :, None])
        run = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))])
        uv = np.stack([np.broadcast_to(a * width[i] * 1.6 + i * .37, (m, sides + 1)), np.broadcast_to(run[:, None] + i * .21, (m, sides + 1))], -1)
        d = np.empty((m, sides + 1, 4))
        d[:] = dyes[i]
        # Roots lie in shadow, tips are bleached by the sun.
        d[..., :3] *= np.interp(t, [0, .3, 1], [.55, .92, 1.08])[:, None, None]
        b.grid(ring, uv, np.clip(d, 0, 1), n=nn)


def cap(b, c, count, lo, dye):
    """Short undergrowth that hides the skin between the locks."""
    base = c.copy()
    grid = np.stack(np.meshgrid(*[c.lo[i] + c.cell * np.arange(c.n[i]) for i in range(3)], indexing="ij"), -1).reshape(-1, 3)
    line = hairline((grid - (0, EYE, 0)) * 100).reshape(tuple(c.n)).astype(np.float32) * .01
    base.f = np.maximum(c.f - .0045, -(line - lo * .01) * .6)
    base.f = np.maximum(base.f, -(c.f + .003))
    base.into(b, count, dye, uv=lambda p, n: np.stack([np.arctan2(p[:, 0], p[:, 2]) * .26, p[:, 1]], 1))


def mane(style, lod=0):
    """0 short and swept back, 1 tied at the neck, 2 loose and long."""
    c = skull(0)
    tone = np.random.default_rng(style + 40)
    base = D("ffffff", "hair", HAIR_)
    back = vec(0, EYE - .022, .112)

    def flow(p, t):
        q = p - (0, EYE + .03, .01)
        side = np.abs(q[:, 0]) / .08
        if style == 1:
            return unit(back - p) + vec(0, .1, 0)
        if style == 2:
            d = np.stack([np.sign(q[:, 0]) * (.25 + .5 * (1 - t)), -.45 - 1.3 * t - side * .6, .55 - .5 * t + 0 * side], 1)
            d[:, 0] += np.sin(p[:, 1] * 60 + p[:, 2] * 40) * .22
            return d
        return np.stack([np.sign(q[:, 0]) * .12, -.12 - .75 * side ** 2 - .6 * t * (q[:, 2] > .03), np.full(len(p), 1.)], 1)

    for top in (False, True):
        b = Body(60 + style)
        root, _ = scalp(c, [270, 105, 44][lod], 7 + style)
        high = (root[:, 1] - EYE) * 100 > 5.3
        root = root[high == top]
        g = np.random.default_rng(9 + style + top)
        m = len(root)
        L = {0: g.uniform(.05, .075, m), 1: np.linalg.norm(back - root, axis=1) * (1.12 + .3 * ramp(.03, .1, root[:, 1] - EYE)), 2: g.uniform(.2, .29, m) * (1.12 if top else 1.)}[style]
        lift = {0: .0065, 1: .0035, 2: .011}[style]
        paths = comb(c, root, flow, [5, 3, 2][lod] + [0, 2, 3 - lod][style], L, lambda t: lift * (.5 + .7 * t) + (.004 if top else 0), seed=style)
        w = g.uniform(.018, .027, m) * [1.1, 1.75, 2.7][lod]
        h = g.uniform(.006, .01, m) * [1., 1.3, 1.6][lod]
        dyes = [shade(base, k) for k in g.uniform(.72, 1., m)]
        locks(b, c, paths, w, h, dyes, sides=3 if lod else 4, tip=.5 if style == 1 else .12)
        if not top:
            cap(b, c, [1000, 420, 180][lod], .2, tint("hair", HAIR_, lambda p, n: np.full((len(p), 3), .55)))
            if style == 1:
                m = [13, 7, 4][lod]
                a = g.uniform(0, 6.28, m)
                r = np.sqrt(g.random(m)) * .013
                root = back + np.stack([np.cos(a) * r, np.sin(a) * r, np.full(m, -.004)], 1)
                tail = comb(c, root, lambda p, t: np.stack([np.sin(p[:, 1] * 50 + p[:, 0] * 90) * .25, np.full(len(p), -1.1 * min(1, .25 + t * 1.6)), np.full(len(p), .75 - 1.1 * t)], 1), [7, 4, 3][lod], g.uniform(.17, .24, m), lambda t: .012, seed=3)
                locks(b, c, tail, g.uniform(.02, .028, m) * (1 + .4 * lod), g.uniform(.013, .018, m) * (1 + .3 * lod), [shade(base, k) for k in g.uniform(.75, 1., m)], sides=3 if lod else 4, tip=.1, belly=.45)
                rib = D("ffffff", "linen", ACCENT)
                b.ring(back + vec(0, -.002, .006), vec(0, -.35, 1), .0165, .0055, rib, [16, 8, 6][lod], [5, 4, 3][lod])
                if not lod:
                    for s in (-1, 1):
                        x = np.linspace(0, 1, 7)
                        path = back + np.stack([s * (.006 + .02 * x), -.004 - .085 * x, .02 + .006 * np.sin(x * 5)], 1)
                        b.sweep(path, .007 * (1 - .15 * x), rib, 5, flat=.22)
        b.done("Hair%d%s%s" % (style, "Top" if top else "", LEVELS[lod]), ao=.05, rays=14, strength=.65)


def beard(style, lod=0):
    """1 trimmed, 2 long and braided."""
    c = skull(1)
    b = Body(80 + style)
    g = np.random.default_rng(style)
    n = [900, 400, 200][lod]
    a = g.uniform(-1.75, 1.75, n)
    y = g.uniform(-13.2, -3.8, n)
    d = np.stack([np.sin(a), np.zeros(n), -np.cos(a)], 1)
    p = np.stack([np.zeros(n), EYE + y * .01, np.full(n, -.02)], 1) + d * .13
    for _ in range(60):
        p -= d * np.clip(c.sample(p), -.004, .004)[:, None] * .9
    q = (p - (0, EYE, 0)) * 100
    x = np.abs(q[:, 0])
    # Cheek line from the ear to the corner of the mouth, neck line below the jaw, lips stay free.
    top = np.interp(x, [0, 1.2, 2.6, 3.6, 5.2, 6.4, 7.2], [-8.75, -8.55, -7.2, -6.6, -5.2, -3.4, -2.])
    low = np.interp(q[:, 2], [-10, -6, -1, 2], [-13.4, -12.4, -9.6, -7.])
    ok = (q[:, 1] < top) & (q[:, 1] > low) & (q[:, 2] < 1.6)
    p = p[ok]
    keep = np.ones(len(p), bool)
    for i in range(len(p)):
        if keep[i]:
            keep[i + 1:] &= np.linalg.norm(p[i + 1:] - p[i], axis=1) > [.0082, .0135, .024][lod]
    p = p[keep]
    q = (p - (0, EYE, 0)) * 100
    m = len(p)
    chin = np.exp(-(q[:, 0] / 3.) ** 2) * ramp(-7.5, -9, q[:, 1])
    L = (g.uniform(.016, .024, m) + chin * .012) if style == 1 else (g.uniform(.02, .032, m) + chin * g.uniform(.07, .12, m))

    def flow(p, t):
        r = p - (0, EYE - .06, -.02)
        return np.stack([r[:, 0] * (4 if style == 1 else -2 * t), np.full(len(p), -1.), -.45 + 0 * r[:, 2] + (.35 * t if style == 2 else 0)], 1)
    base = D("ffffff", "hair", HAIR_)
    paths = comb(c, p, flow, [3, 2, 2][lod] if style == 1 else [5, 3, 2][lod], L, lambda t: .003 + .004 * t, seed=4)
    locks(b, c, paths, g.uniform(.009, .014, m) * [1.05, 1.75, 2.9][lod], g.uniform(.005, .008, m) * [1., 1.4, 2.][lod], [shade(base, k) for k in g.uniform(.65, .95, m)], sides=3 if lod else 4, tip=.15)
    # Moustache: strokes from the groove below the nose out to the corners of the mouth.
    k = [15, 7, 3][lod]
    t = (np.arange(k) + .5) / k
    for s in (-1, 1):
        r = np.stack([s * (.0025 + .021 * t), EYE - .0535 - .010 * t + g.uniform(-.0015, .0015, k), np.full(k, -.13)], 1)
        for _ in range(50):
            r[:, 2] += np.clip(c.sample(r), -.004, .004)
        curl = .35 if style == 1 else .6
        paths = comb(c, r, lambda p, u: np.stack([np.full(len(p), s * 1.), np.full(len(p), -.75 + curl * u * 1.3), np.full(len(p), -.15 + u * .5)], 1), [4, 2, 2][lod], g.uniform(.02, .028, k) * (1 if style == 1 else 1.45), lambda u: .0035 + .002 * u, seed=5)
        locks(b, c, paths, g.uniform(.0075, .0105, k) * [1.05, 1.8, 3.][lod], g.uniform(.0055, .0075, k) * [1., 1.2, 1.7][lod], [shade(base, w) for w in g.uniform(.65, .9, k)], sides=3 if lod else 4, tip=.1)
    if style == 2 and not lod:
        for s in (-1, 0, 1):
            x = np.linspace(0, 1, 9)
            path = vec(s * .021, EYE - .118, -.088) + np.stack([s * .008 * x, -.11 * x, -.022 + .03 * x - .02 * np.sin(x * 3)], 1)
            for ph in (0, 2.09, 4.19):
                w = np.stack([np.cos(x * 16 + ph) * .0042, np.zeros(9), np.sin(x * 16 + ph) * .0035], 1)
                b.sweep(path + w * (1 - .4 * x[:, None]), .0052 * (1 - .45 * x), shade(base, .85), 5)
            b.tube(path[-2] + vec(0, .006, 0), path[-2] - vec(0, .006, 0), .0062, .0062, D("c79a45", "brass"), 8)
    b.done("Beard%d%s" % (style, LEVELS[lod]), ao=.04, rays=12, strength=.6)


# ------------------------------------------------------------------ arms
def fingers(c, curl, spread=0.):
    """Four fingers and a thumb from the wrist down, palm towards +x, thumb towards -z. Centimetres."""
    c.block((0, -4.7, .1), (2.5, 8.6, 7.6), soft=1.15, k=1.2)
    c.egg((.75, -3.6, -2.4), (1.5, 3.4, 1.9), rot=(.35, 0, 0), k=1.)
    c.egg((.8, -4.3, 2.4), (1.2, 3.6, 1.6), k=1.)
    nails = []
    for z, y, bones, r in ((-3.0, -8.8, (4.2, 2.5, 2.0), .96), (-1.02, -9.2, (4.6, 2.8, 2.1), .99), (.95, -9.0, (4.3, 2.7, 2.1), .95), (2.8, -8.3, (3.4, 2.1, 1.9), .84)):
        p = vec(-.1, y, z)
        c.egg(p + vec(-.35, .1, 0), (1.05, 1.15, 1.0), k=.6)
        a = 0.
        for i, L in enumerate(bones):
            a += curl[i]
            q = p + vec(math.sin(a), -math.cos(a), spread * z * .035) * L
            c.limb(p, q, r * (1 - .06 * i), r * (.92 - .08 * i), k=.22 if i else .5)
            c.egg(q, r * (.98 - .08 * i), k=.12)
            p = q
        nails.append((p + vec(-math.cos(a), -math.sin(a), 0) * r * .62, r))
    return nails


def hand(pose):
    c = Clay((-4.5, -21, -7.5), (8.5, 5, 6.5), .0011, .01, (-ARM_X * 100, WRIST * 100, 0))
    fist = pose == "Fist"
    nails = fingers(c, (1.38, 1.62, .95) if fist else (.32, .5, .3), 0. if fist else 1.)
    if fist:
        c.path([(.5, -2.2, -3.0), (2.0, -5.0, -4.7), (3.9, -7.6, -4.0), (4.6, -9.2, -2.2)], [1.25, 1.12, .95, .72], k=.5)
        nails.append((vec(5.0, -8.9, -2.6), .85))
    else:
        c.path([(.3, -1.8, -2.9), (1.5, -4.6, -5.0), (2.0, -7.6, -5.9), (2.2, -10.2, -6.1)], [1.3, 1.12, .95, .72], k=.6)
        nails.append((vec(1.8, -9.7, -6.7), .85))
    # Wrist, tendons and the ball of the thumb.
    c.limb((0, 6, 0), (0, -1.5, 0), 2.75, 2.5, k=1.2, flat=(0, 1.32))
    for z in (-2.6, -.9, .8, 2.4):
        c.limb((-1.1, -2., z * .45), (-1.25, -8., z), .24, .3, k=.5)
    return c, nails


def palm(nails):
    o = vec(-ARM_X, WRIST, 0)

    def fn(p, n):
        q = (p - o) * 100
        c = np.ones((len(p), 3)) * .92
        inner = ramp(-.1, .7, n[:, 0])[:, None]
        c = c * (1 - inner * .5) + np.array([1.03, .9, .86]) * inner * .5
        for z, y in ((-3.05, -8.9), (-1.05, -9.3), (.95, -9.1), (2.85, -8.4)):
            m = np.exp(-((q - (-1.1, y, z)) ** 2).sum(1) / .9)[:, None] * .5
            c = c * (1 - m) + np.array([1.0, .78, .73]) * m
        for at, r in nails:
            m = (np.exp(-(((q - at) ** 2).sum(1) / (r * .78) ** 2) ** 2) * .75)[:, None]
            c = c * (1 - m) + np.array([1.05, .92, .88]) * m
        return c * (1 + .05 * fbm(p * 60, 2, 4)[:, None])
    return fn


def hands(pose, lod):
    c, nails = hand(pose)
    b = Body(100)
    b.bones = rigid(OPEN_R if pose == "Open" else FIST_R)
    c.into(b, [1900, 620, 150][lod], tint("skin", SKIN, palm(nails)), lambda p: ramp(WRIST - .07, WRIST - .1, p[:, 1]) * .5, uv=lambda p, n: box_uv(p, n) * 2.4,
           inside=lambda p: p[:, 1] > WRIST + .045)
    b.done(pose + LEVELS[lod], ao=.03, strength=.7)


def forearm(lod):
    """Bare arm below a rolled sleeve, both bones."""
    c = Clay((-7, -8, -7), (7, 40, 7), .002, .01, (-ARM_X * 100, WRIST * 100, 0))
    c.path([(0, -4, 0), (0, 2.5, 0), (0, 10, .2), (.1, 17, .3), (0, 23, .6), (0, 27, .5)], [2.55, 2.7, 3.45, 4.25, 4.35, 4.2], k=1.6, flat=(0, 1.14))
    c.egg((-.9, 18, -1.6), (2.8, 6.5, 2.7), k=1.8)
    c.egg((0, 24.8, 3.1), (2., 1.9, 1.7), k=1.4)
    c.limb((0, 26, 0), (0, 38, 0), 4.3, 4.7, k=1.6)
    c.egg((.6, 32, -1.8), (3.4, 6.5, 3.2), k=1.6)
    b = Body(101)
    b.bones = joint(3, 4, ELBOW - .045, ELBOW + .045)
    c.into(b, [900, 300, 90][lod], tint("skin", SKIN, lambda p, n: np.full((len(p), 3), .93) * (1 + .06 * fbm(p * 45, 3, 5)[:, None])), uv=lambda p, n: box_uv(p, n) * 2.4,
           inside=lambda p: (p[:, 1] > ELBOW + .1) | (p[:, 1] < WRIST - .01))
    b.done("Forearm" + LEVELS[lod], ao=0)
