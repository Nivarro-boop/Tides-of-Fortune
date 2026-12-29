"""Blender 5.3 • trees, undergrowth, rocks, corals and gatherable plants for every region.

blender -b --factory-startup --python-exit-code 1 -P tools/world/nature.py [-- names]
Leaves are cards of the atlas from foliage.py; the alpha of their dye says how far they flutter.
Rocks use the ground shader: UV = (moss, bare rock).
"""
import math
import sys
from pathlib import Path
import bpy
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *
from leafmap import patch

COLORS = ["6f7478", "c0b293", "a86c4c", "6b6e60", "81776a", "7b8172", "4b454a", "bfa27c", "6a6862"]
MOSSY = [0, 1, 3, 4, 5, 7, 8]
LEVELS = ["", "_mid", "_far"]


# ---------------------------------------------------------------- leaf cards
def strip(m, path, side, width, cell, bright=(.7, 1.), fold=.35, warm=0., flutter=(0., 1.), dome=None, columns=2):
    """Leaf lying along the u axis of its cell, bent over a path."""
    p = np.asarray(path, float)
    n = len(p)
    t = np.linspace(0, 1, n)
    tan = unit(np.gradient(p, axis=0))
    side = np.broadcast_to(np.asarray(side, float), p.shape)
    side = unit(side - tan * (side * tan).sum(1)[:, None])
    up = np.cross(side, tan)
    up = np.where((up @ UP)[:, None] < 0, -up, up)
    w = np.broadcast_to(np.asarray(width, float), n) * .5
    u0, v0, u1, v1 = patch(cell)
    s = np.linspace(-1, 1, columns + 1)
    q = p[:, None] + side[:, None] * (s[None] * w[:, None] * math.cos(fold))[..., None] - up[:, None] * (np.abs(s)[None] * w[:, None] * math.sin(fold))[..., None]
    uu = u0 + (u1 - u0) * t
    uv = np.stack([np.broadcast_to(uu[:, None], q.shape[:2]), np.broadcast_to((v0 + (v1 - v0) * (s + 1) / 2)[None], q.shape[:2])], -1)
    nn = up[:, None] * math.cos(fold) + side[:, None] * s[None, :, None] * math.sin(fold)
    if dome is not None:
        nn = unit(nn * .55 + unit(q - np.asarray(dome, float)) * .75)
    d = np.empty(q.shape[:2] + (4,))
    k = bright[0] + (bright[1] - bright[0]) * t
    for c, f in enumerate((1 + warm, 1., 1 - warm)):
        d[..., c] = np.clip(k * f, 0, 1)[:, None]
    d[..., 3] = (flutter[0] + (flutter[1] - flutter[0]) * t ** 1.5)[:, None]
    m.grid(q, uv, d, LEAF, np.broadcast_to(nn, q.shape))


def card(m, base, up, side, w, h, cell, bright=(.6, 1.), dome=None, warm=0., rows=1, curl=0., flutter=(.1, 1.), flip=False, face=None):
    """Upright sprite: base is its lower middle."""
    base, up, side = vec(*base), unit(vec(*up)), unit(vec(*side))
    side = unit(side - up * (side @ up))
    out = np.cross(side, up)
    u0, v0, u1, v1 = patch(cell)
    if flip:
        u0, u1 = u1, u0
    t = np.linspace(0, 1, rows + 1)
    mid = base + up * (t * h)[:, None] + out * (curl * h * t ** 2)[:, None]
    q = np.stack([mid - side * w / 2, mid + side * w / 2], 1)
    uv = np.stack([np.broadcast_to([u0, u1], (rows + 1, 2)), np.broadcast_to((v1 + (v0 - v1) * t)[:, None], (rows + 1, 2))], -1)
    if dome is None:
        nn = np.broadcast_to(unit(UP * .8 + (out if face is None else vec(*face)) * .35), q.shape)
    else:
        nn = unit(unit(q - np.asarray(dome, float)) + UP * .25)
    d = np.empty((rows + 1, 2, 4))
    k = bright[0] + (bright[1] - bright[0]) * t
    for c, f in enumerate((1 + warm, 1., 1 - warm)):
        d[..., c] = np.clip(k * f, 0, 1)[:, None]
    d[..., 3] = (flutter[0] + (flutter[1] - flutter[0]) * t)[:, None]
    m.grid(q, uv, d, LEAF, nn)


def spin(k, y=0., offset=0.):
    a = k * 2.39996 + offset
    return vec(math.cos(a), y, math.sin(a))


def arc(base, azimuth, pitch, droop, length, n, power=1.25):
    """Points of a shoot that starts at an angle above the horizon and bends down."""
    t = np.linspace(0, 1, n)
    a = pitch - droop * t ** power
    out = vec(math.cos(azimuth), 0, math.sin(azimuth))
    step = np.cos(a)[:, None] * out + np.sin(a)[:, None] * UP
    p = np.concatenate([[np.zeros(3)], np.cumsum((step[:-1] + step[1:]) / 2, 0)]) * length / (n - 1)
    return p + np.asarray(base, float), vec(-math.sin(azimuth), 0, math.cos(azimuth))


# ---------------------------------------------------------------- palms
def palm(name, tall, lean, length, seed, nuts=6, fallen=False):
    for level in range(3):
        m = Part(seed)
        rng = m.rng
        n = [46, 9, 3][level]
        t = np.linspace(0, 1, n)
        path = np.stack([lean * t ** 1.7 + .16 * np.sin(np.pi * t), -.5 + (tall + .5) * t, -.42 * t + .1 * np.sin(t * 5)], 1)
        r = .125 + .055 * (1 - t) + .13 * np.exp(-t * 11)
        if level == 0:
            r = r + .011 * (np.arange(n) % 2)
        dye = np.broadcast_to(np.array(D("8a7a66", "palm")), (n, 4)).copy()
        dye[:, :3] *= (.82 + .22 * t)[:, None]
        m.sweep(path, r, dye, [12, 7, 4][level], False, BARK)
        top = path[-1]
        if level == 0:
            for k in range(9):
                d = vec(math.cos(k * math.tau / 9), 0, math.sin(k * math.tau / 9))
                m.sweep([UP * .25 + d * .12, d * .3, d * .46 - UP * .3], [.07, .05, .02], D("7d6b57", "bark"), 5, False, BARK)
            for k in range(14):
                d = spin(k)
                m.sweep([top + d * .07 - UP * (.36 - k * .02), top + d * .2 - UP * (.1 - k * .02), top + d * .24 + UP * (.12 + k * .012)], [.06, .055, .02], shade(D("8f7750", "wicker"), .7 + .03 * (k % 5)), 5, False, BARK)
        crown = top + UP * .1
        count = [33, 17, 9][level]
        rows = [9, 4, 3][level]
        for k in range(count):
            age = (k + .5) / count
            pitch = 1.32 - 1.75 * age + rng.uniform(-.12, .12)
            droop = .75 + .75 * age + rng.uniform(-.1, .2)
            long = length * (.72 + .5 * math.sin(math.pi * min(1, age * .8 + .16))) * rng.uniform(.9, 1.06)
            line, side = arc(crown - UP * .12 * age, k * 2.39996 + rng.uniform(-.16, .16), pitch, droop, long, rows)
            line = line + side * (.22 * long * rng.uniform(-.5, .5) * np.linspace(0, 1, rows) ** 2)[:, None]
            roll = rng.uniform(-.35, .35)
            strip(m, line, side * math.cos(roll) + UP * math.sin(roll), long * [.31, .36, .44][level], "palm", (.52 + .12 * (1 - age), rng.uniform(.88, 1.) - .12 * age),
                  [.42, .4, .3][level] + .25 * age, .1 * age * rng.random(), (.0, .9), crown - UP * .9, 2 if level < 2 else 1)
        for k in range([7, 3, 0][level]):
            line, side = arc(crown - UP * .22, k * 2.39996 + 1.1, rng.uniform(-.75, -.5), rng.uniform(.65, .95), length * rng.uniform(.6, .8), [6, 3, 3][level])
            strip(m, line, side, length * .2, "dry", (.6, .95), .5, 0, (0, .6))
        if level < 2:
            for k in range(nuts if level == 0 else nuts // 2):
                m.ball(crown + spin(k, 0, .6) * .21 - UP * rng.uniform(.2, .42), (.115, .145, .115), D(["6b7f3a", "8a7440", "7c8a45"][k % 3], "plain"), [11, 6][level], [8, 4][level], BARK)
            if fallen:
                for k in range(3):
                    m.push((.5 + k * .27, .1, .3 + k * .17 - .2 * (k % 2)), (rng.random() * 3, rng.random() * 3, 0))
                    m.ball((0, 0, 0), (.13, .17, .13), D(["7a5b38", "6e5232", "85693f"][k], "bark"), 14, 9)
                    m.pop()
        finish(m, name + LEVELS[level], .5 if level == 0 else 0, 10, -.1)


# ---------------------------------------------------------------- broad crowns
def limb(m, a, d, length, r0, r1, bends, sides, dye, gravity=0., n=7):
    rng = m.rng
    p = [vec(*a)]
    d = unit(vec(*d))
    for k in range(n - 1):
        d = unit(d + np.array([rng.uniform(-1, 1), rng.uniform(-.5, .7), rng.uniform(-1, 1)]) * bends + UP * gravity)
        p.append(p[-1] + d * length / (n - 1))
    m.sweep(p, np.linspace(r0, r1, n), dye, sides, False, BARK)
    return p, d


def jitter(rng, lo=-1., hi=1.):
    return np.array([rng.uniform(-1, 1), rng.uniform(lo, hi), rng.uniform(-1, 1)])


def broad_tree(name, seed, cell, tall, spread, dye, roots=0, warm=0., aerial=0, dark=.42):
    for level in range(3):
        m = Part(seed)
        rng = m.rng
        sides = [11, 6, 4][level]
        fork = tall * .33
        trunk = [vec(0, -.5, 0), vec(.03, .3, .02), vec(.1, fork * .55, -.05), vec(.04, fork, .06)]
        m.sweep(trunk, [.62, .44, .37, .34], dye, sides, False, BARK)
        if level == 0:
            for k in range(roots):
                a = k * math.tau / roots + rng.uniform(-.2, .2)
                d = vec(math.cos(a), 0, math.sin(a))
                m.sweep([d * .2 + UP * .95, d * .42 + UP * .38, d * .85 + UP * .06, d * 1.5 - UP * .22], [.13, .17, .13, .05], dye, 7, False, BARK)
        tips = []
        for k in range(6):
            line, dd = limb(m, trunk[-1] - UP * rng.uniform(0, .5), spin(k, rng.uniform(.55, 1.), .4), spread * rng.uniform(.62, .8), .21, .09, .2, max(4, sides - 3), dye, .06, [7, 4, 3][level])
            for j in range(3):
                q = line[max(1, len(line) - 1 - j)]
                e = unit(dd + jitter(rng, -.1, .9) * .9)
                if level < 2 or j == 0:
                    twig, _ = limb(m, q, e, spread * rng.uniform(.34, .5), .085, .03, .25, max(3, sides - 5), dye, .05, [5, 3, 2][level])
                else:
                    twig = [q, q + e * .8]
                tips += [twig[-1], twig[len(twig) // 2]]
        centre = vec(0, tall * .6, 0)
        # Fill the crown shell so no sky shows through its middle.
        shell = [44, 16, 5][level]
        for k in range(shell):
            d = unit(spin(k, -.15 + 1.25 * (k / shell)))
            tips.append(centre + d * vec(spread * .93, tall * .36, spread * .93) * rng.uniform(.78, 1.))
        size = [1.18, 1.95, 3.1][level]
        for c in tips:
            out = unit(c - centre + UP * .2)
            height = float(np.clip((c[1] - centre[1]) / (tall * .4) * .5 + .5, 0, 1))
            for k in range([7, 3, 2][level]):
                d = unit(out * rng.uniform(.3, 1.) + jitter(rng, -.35, .8))
                z = size * rng.uniform(.8, 1.2)
                b = dark + (1 - dark) * (.35 + .65 * height)
                card(m, c - d * z * .42, d, jitter(rng, -.3, .3), z * 1.08, z, "small" if k % 2 else cell, (b * .72, b * rng.uniform(.9, 1.)), centre - UP * tall * .1, warm * rng.random(), 1, 0., (.2, 1.), rng.random() < .5)
        for k in range(aerial if level < 2 else 0):
            c = tips[rng.randrange(len(tips))]
            foot = vec(c[0] * .85, 0, c[2] * .85)
            if rng.random() < .55:
                m.sweep([c - UP * .3, (c + foot) / 2 + UP * .3, foot - UP * .3], [.035, .045, .06], dye, 5, False, BARK)
            else:
                line = np.stack([c - UP * h for h in np.linspace(.1, rng.uniform(1.4, 2.6), 5)])
                strip(m, line, spin(k), .34, "vine", (.55, .85), .1, 0, (.2, 1.), None, 1)
        finish(m, name + LEVELS[level], .9 if level == 0 else 0, 8, -.1)


def cedar():
    for level in range(3):
        m = Part(71)
        rng = m.rng
        t = np.linspace(0, 1, [14, 6, 3][level])
        path = np.stack([.12 * np.sin(t * 3), -.45 + 7.5 * t, .08 * np.sin(t * 4 + 1)], 1)
        m.sweep(path, .27 * (1 - t) ** .8 + .03 + .1 * np.exp(-t * 14), D("6b5444", "bark"), [10, 6, 4][level], False, BARK)
        whorls = [17, 9, 5][level]
        for k in range(whorls):
            q = k / (whorls - 1)
            h = 1.05 + 5.75 * q
            reach = (2.15 * (1 - q) ** .85 + .28) * (1 if k % 2 else .9)
            arms = [8, 6, 4][level] if q < .8 else 5
            for j in range(arms):
                a = j * math.tau / arms + k * .8 + rng.uniform(-.2, .2)
                line, side = arc(vec(.12 * math.sin(h / 2.5), h + rng.uniform(-.12, .12), 0), a, .42 * q - .05, .5 - .35 * q, reach * rng.uniform(.88, 1.12), [4, 3, 2][level], .8)
                n = len(line)
                if level == 0:
                    m.sweep(line, np.linspace(.035, .008, n), D("5f4a3a", "bark"), 4, False, BARK)
                for roll in ([-.42, .42] if level < 2 else [0.]):
                    s = side * math.cos(roll) + UP * math.sin(roll)
                    tt = np.linspace(0, 1, n)
                    u0, v0, u1, v1 = patch("cedar")
                    w = reach * .56 * (1.25 if level else 1.)
                    pts = np.stack([line - s * w / 2, line, line + s * w / 2], 1)
                    pts[:, [0, 2]] -= UP * (.12 * reach * tt)[:, None, None]
                    uv = np.stack([np.broadcast_to([u0, (u0 + u1) / 2, u1], (n, 3)), np.broadcast_to((v1 + (v0 - v1) * tt)[:, None], (n, 3))], -1)
                    nn = unit(unit(pts - vec(0, h - .8, 0)) + UP * .35)
                    b = (.38 + .6 * tt ** .8 * (.65 + .35 * q)) * rng.uniform(.88, 1.05)
                    d = np.empty((n, 3, 4))
                    d[..., :3] = np.clip(b, 0, 1)[:, None, None]
                    d[..., 3] = (.1 + .7 * tt)[:, None]
                    m.grid(pts, uv, d, LEAF, nn)
        for k in range(3):
            card(m, vec(.02, 6.35, 0), UP, spin(k), .8, 1.15, "cedar", (.7, 1.), vec(0, 5, 0))
        finish(m, "cedar" + LEVELS[level], .5 if level == 0 else 0, 8, -.1)


def yucca(bare=False):
    name = "charred" if bare else "yucca"
    dye = D("37302d", "bark") if bare else D("8d7a5e", "palm")
    for level in range(3):
        m = Part(81 + bare)
        rng = m.rng
        sides = [9, 5, 3][level]
        steps = [7, 4, 3][level]
        trunk = [vec(0, -.45, 0), vec(.04, .5, 0), vec(-.05, 1.2, .06), vec(.05, 1.75, 0)]
        m.sweep(trunk, [.36, .27, .24, .21], dye, sides, False, BARK)
        heads = []
        for k in range(5 if bare else 4):
            line, dd = limb(m, trunk[2] + UP * (.1 + k * .11), spin(k, rng.uniform(1.0, 1.9), .3), rng.uniform(1.5, 2.6), .17, .05 if bare else .1, .22, sides, dye, .12, steps)
            heads.append((line[-1], dd))
            if bare and level < 2:
                for j in range(4):
                    twig, td = limb(m, line[max(1, len(line) - 1 - j)], dd + jitter(rng, -.2, .8), rng.uniform(.5, 1.1), .05, .008, .35, 4, dye, .03, [6, 3, 3][level])
                    if level == 0:
                        limb(m, twig[3], td + jitter(rng, .2, .6), .5, .022, .004, .4, 3, dye, 0., 4)
        for c, dd in ([] if bare else heads):
            blades = [44, 16, 7][level]
            for k in range(blades):
                age = (k + .5) / blades
                line, side = arc(c + UP * .05, k * 2.39996, 1.4 - 2.1 * age, .25 + .35 * age, rng.uniform(.72, .95) * (1. if age < .85 else .8), [4, 3, 2][level])
                strip(m, line, side, [.085, .2, .42][level], "yucca", (.5, 1. - .25 * age), .3, .12 * age, (0, .35), c - UP * .3, 1)
                if level == 0:
                    # Each blade shows one of the five sprites of the cell.
                    uv = m.uvs[-1]
                    v0, v1 = patch("yucca")[1], patch("yucca")[3]
                    uv[:, 1] = v0 + (v1 - v0) * ((k % 5) / 5 + (uv[:, 1] - v0) / (v1 - v0) / 5)
        finish(m, name + LEVELS[level], .6 if level == 0 else 0, 8, -.1)


# ---------------------------------------------------------------- undergrowth
def undergrowth():
    m = Part(91)
    rng = m.rng
    for k in range(26):
        c = spin(k) * .5 * math.sqrt((k + .5) / 26) + UP * .02
        z = rng.uniform(.72, 1.02)
        card(m, c - UP * .08, spin(k, rng.uniform(.5, 1.7)), spin(k * 3 + 1), z * 1.05, z, "small" if k % 3 else "broad", (.42, rng.uniform(.85, 1.)), vec(0, -.1, 0), 0., 1, 0., (.1, .8), k % 2)
    finish(m, "bush", 0)
    m = Part(92)
    rng = m.rng
    for k in range(13):
        c = spin(k) * .3 * math.sqrt((k + .5) / 13)
        z = rng.uniform(.55, .82)
        card(m, c - UP * .06, spin(k, rng.uniform(.7, 1.9)), spin(k * 3 + 1), z, z, "hibiscus" if k % 3 != 1 else "broad", (.5, rng.uniform(.88, 1.)), vec(0, -.2, 0), 0., 1, 0., (.1, .9), k % 2)
    finish(m, "orchid", 0)
    m = Part(93)
    rng = m.rng
    m.sweep([UP * -.25, UP * .3, vec(.02, .62, .01)], [.11, .09, .055], D("7f8a50", "plain"), 9, False, BARK)
    for k in range(10):
        age = k / 9
        line, side = arc(UP * (.25 + .3 * (1 - age)), k * 2.39996, 1.42 - .85 * age, .75 + .55 * age, rng.uniform(1.25, 1.7), 8)
        strip(m, line, side, .42 * np.interp(np.linspace(0, 1, 8), [0, .12, 1], [.55, 1, 1]), "banana", (.5, rng.uniform(.88, 1.)), .3 + .2 * age, .06 * rng.random(), (0, .8), -UP * .3)
    finish(m, "broadleaf", 0)
    m = Part(94)
    rng = m.rng
    for k in range(17):
        age = k / 16
        line, side = arc(spin(k) * .05, k * 2.39996, 1.3 - .75 * age, .95 + .4 * age, rng.uniform(.95, 1.4), 7)
        strip(m, line, side, .4, "fern", (.45, rng.uniform(.85, 1.)), .22, .05 * rng.random(), (0, .8), -UP * .4)
    finish(m, "fern", 0)
    for name, cells, w, h in (("grass", ["grass", "grass", "grass"], .82, .56), ("straw", ["straw", "straw", "grass"], .8, .6), ("meadow", ["flowers", "grass", "flowers"], .85, .6), ("reed", ["reed", "reed", "grass"], .95, 1.35)):
        m = Part(95)
        rng = m.rng
        for k in range(5):
            a = k * math.pi / 5 * 1.13 + rng.uniform(-.2, .2)
            card(m, spin(k) * rng.uniform(.05, .26) - UP * .04, UP + spin(k) * rng.uniform(0, .22), vec(math.cos(a), 0, math.sin(a)), w * rng.uniform(.85, 1.15), h * rng.uniform(.8, 1.15), cells[k % 3],
                 (.55, rng.uniform(.9, 1.)), None, .05 * rng.random(), 2, rng.uniform(-.12, .12), (0, 1.), k % 2, UP)
        finish(m, name, 0)
    m = Part(99)
    rng = m.rng
    for k in range(30):
        age = (k + .5) / 30
        line, side = arc(spin(k) * .06, k * 2.39996, 1.38 - 1.05 * age, -.25 + .25 * age, rng.uniform(.75, 1.1) * (.75 + .5 * math.sin(math.pi * age)), 5)
        strip(m, line, side, .19, "agave", (.45, 1.), -.45, 0, (0, .08), -UP * .2)
    m.sweep([vec(0, .3, 0), vec(.02, 1.1, .01), vec(.0, 1.95, .03)], [.035, .028, .012], D("8b9a5c", "plain"), 7, False, BARK)
    for k in range(16):
        h = 1.15 + k * .052
        d = spin(k) * .12 * (1.4 - k / 16)
        m.sweep([vec(0, h, 0), d + UP * (h + .06)], [.008, .005], D("8b9a5c", "plain"), 4, False, BARK)
        m.ball(d * 1.08 + UP * (h + .08), (.035, .045, .035), D("c9a24a", "plain"), 7, 5, BARK)
    finish(m, "sisal", .4, 8, -.05)


# ---------------------------------------------------------------- stones
def boulder(m, seed, size, dye, tris, cuts=9, rough=.09, moss=0., at=(0, 0, 0), detail=5, strata=0., shape=None, angle=40):
    """Displaced and chipped sphere, reduced to the wanted number of triangles."""
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=detail, radius=1.)
    obj = bpy.context.object
    mesh = obj.data
    n = len(mesh.vertices)
    p = np.empty(n * 3, np.float32)
    mesh.vertices.foreach_get("co", p)
    p = p.reshape(-1, 3).astype(float)
    rng = np.random.default_rng(seed)
    if shape is not None:
        p = shape(p)
    p = p * (1 + .2 * fbm(p * 1.1 + seed, 2, seed)[:, None])
    for k in range(cuts):
        d = unit(rng.normal(size=3) * np.array([1, .6, 1]))
        over = np.maximum(p @ d - np.quantile(p @ d, rng.uniform(.62, .9)), 0)
        p -= d * (over * .94)[:, None]
    ridges = 1 - np.abs(fbm(p * 2.3, 4, seed + 3))
    p = p * (1 + rough * (fbm(p * 3.1, 4, seed + 9) + ridges * .7 - .4))[:, None]
    if strata:
        layer = np.sin(p[:, 1] * 11 + 2.2 * fbm(p * 1.2, 2, seed + 5))
        p[:, [0, 2]] *= (1 + strata * np.clip(layer * 1.6, -1, 1))[:, None]
    p = p * np.asarray(size, float)
    mesh.vertices.foreach_set("co", p.astype(np.float32).ravel())
    mesh.update()
    if tris < n * 2:
        mod = obj.modifiers.new("D", "DECIMATE")
        mod.ratio = tris / (n * 2)
        slim = bpy.data.meshes.new_from_object(obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        obj.modifiers.clear()
        obj.data = slim
    obj.data.set_sharp_from_angle(angle=math.radians(angle))
    top = max(p[:, 1].max(), .01)
    base = np.array(dye)

    def cover(q, nn):
        return np.clip((nn[:, 1] - .72 + .35 * fbm(q * 1.3, 3, seed + 8)) * 3.2, 0, 1) * moss * np.clip(q[:, 1] / top * 3, 0, 1)

    def colour(q, nn):
        k = .78 + .3 * np.clip(q[:, 1] / top, 0, 1) + .12 * fbm(q * 1.7, 3, seed + 2)
        c = np.broadcast_to(base, (len(q), 4)).copy()
        c[:, :3] *= k[:, None]
        if moss > 0:
            g = cover(q, nn)[:, None]
            c[:, :3] = c[:, :3] * (1 - g) + np.array(D("66753f", "plain"))[:3] * g
        return np.clip(c, 0, 1)

    def shares(q, nn):
        g = cover(q, nn) if moss > 0 else np.zeros(len(q))
        return np.stack([g, 1 - g], 1)
    m.push(at)
    m.absorb(obj, colour, 1., SHORE, shares)
    m.pop()
    bpy.data.objects.remove(obj)


def rocks():
    for name, seed, size, count in (("rock", 11, (1.05, .92, .95), 760), ("rock2", 23, (.95, .62, 1.12), 620)):
        for level, tris in ((0, count), (1, 130)):
            m = Part(seed)
            boulder(m, seed, size, D("8d8678", "rock"), tris, 11, .08, .75, (0, .12, 0))
            for k in range(3 if level == 0 else 0):
                boulder(m, seed + 5 + k, vec(.3, .22, .27) * (1 + .2 * k), D("857e70", "rock"), 90, 7, .07, .4, spin(k, 0, 1.3 * seed) * 1.02 - UP * .02, 3)
            finish(m, name + LEVELS[level], .7 if level == 0 else 0, 14, -.05)
    for level in (0, 1):
        m = Part(31)
        rng = m.rng
        for x, z in [(x + (z % 2) * .5, z * .866) for x in range(-3, 4) for z in range(-3, 4)]:
            r = math.hypot(x, z)
            if r > 2.5 or (level and r > 2.1):
                continue
            h = max(.12, (1.35 - r * .36) + rng.uniform(-.28, .3))
            mid = vec(x * .42, 0, z * .42)
            pts = [mid + vec(math.cos(q), 0, math.sin(q)) * .235 for q in (math.tau * k / 6 + rng.uniform(-.09, .09) for k in range(6))]
            lean = vec(x, 0, z) * .07
            tilt = [rng.uniform(-.05, .05) for _ in range(6)]
            col = shade(D("56545a", "rock"), rng.uniform(.8, 1.1))
            for k in range(6):
                q = (k + 1) % 6
                n = unit(pts[k] + pts[q] - 2 * mid)
                a, b = pts[k] + lean + UP * (h + tilt[k]), pts[q] + lean + UP * (h + tilt[q])
                low = shade(col, .72)
                m.quad(pts[k] - UP * .4, pts[q] - UP * .4, b, a, low, n, [(0, 1)] * 4, SHORE, col)
                m.tri(mid + lean + UP * (h + .015), a, b, shade(col, 1.15), UP, [(0, 1)] * 3, SHORE)
        finish(m, "basalt" + LEVELS[level], .6 if level == 0 else 0, 14, -.05)
    m = Part(41)
    rng = m.rng
    boulder(m, 41, (.82, .7, .78), D("6d655f", "rock"), 620, 12, .1, 0., (0, .12, 0))
    for k in range(17):
        d = unit(spin(k, rng.uniform(.15, 1.3), .5))
        p = d * vec(.74, .62, .7) + UP * .13
        for j in range(3):
            e = unit(d + jitter(rng) * .5)
            long, wide = rng.uniform(.12, .27), rng.uniform(.035, .062)
            b = unit(np.cross(e, UP + .01))
            c = np.cross(e, b)
            q = p + b * rng.uniform(-.07, .07) + c * rng.uniform(-.07, .07)
            ring = [q + (b * math.cos(a) + c * math.sin(a)) * wide for a in np.linspace(0, math.tau, 6)[:-1]]
            col = D(["9fa9ad", "b9bfc0", "8d9aa2"][k % 3], "iron")
            for i in range(5):
                o = (i + 1) % 5
                n = unit(ring[i] + ring[o] - 2 * q)
                m.quad(ring[i] - e * .12, ring[o] - e * .12, ring[o] + e * long * .7, ring[i] + e * long * .7, col, n)
                m.tri(ring[i] + e * long * .7, ring[o] + e * long * .7, q + e * long, shade(col, 1.15), unit(n + e))
    finish(m, "ore", .5, 14, -.05)


def spires():
    height = [1.29, .791, 1.491, .981, .715, 1.729, 1.685, .649, 1.55]
    for zone in range(9):
        tall = 2.79 * height[zone]
        flat = zone in (1, 2, 7)

        def shape(p):
            y = p[:, 1] * .5 + .5
            w = (1 - .36 * y) * (1. if flat else 1. - .1 * y) * (.55 + .45 * np.clip(np.sin(np.clip(y * 1.02, 0, 1) * np.pi) * (3.2 if flat else 1.9), 0, 1))
            a = np.arctan2(p[:, 2], p[:, 0])
            k = np.minimum(np.hypot(p[:, 0], p[:, 2]) * 1.5, 1) * w
            return np.stack([np.cos(a) * k, y * 1.12 - .12, np.sin(a) * k], 1)
        for level, tris in ((0, 2300), (1, 420), (2, 90)):
            m = Part(60 + zone)
            moss = .95 if zone in MOSSY else 0.
            boulder(m, 60 + zone, (1.06, tall, 1.06), D(COLORS[zone], "rock"), tris, 16, .11, moss, (0, 0, 0), 6 if level == 0 else 5, .05 if flat else .018, shape, 36)
            for k in range(4 if level < 2 else 0):
                boulder(m, 160 + zone * 7 + k, vec(.42, .36 + .12 * (k % 3), .4) * (1 - .12 * k), D(COLORS[zone], "rock"), 170 if level == 0 else 40, 8, .1, moss * .6, spin(k, 0, zone * 1.7) * (1.02 + .1 * k) - UP * .1, 4)
            finish(m, "spire%d%s" % (zone, LEVELS[level]), 1.1 if level < 2 else 0, 12, -.1)


# ---------------------------------------------------------------- reef and beach
def branch(m, p, d, length, r, dye, depth, n=5):
    rng = m.rng
    pts = [vec(*p)]
    d = unit(d)
    for k in range(n - 1):
        d = unit(d + jitter(rng, -.2, .9) * .2)
        pts.append(pts[-1] + d * length / (n - 1))
    m.sweep(pts, np.linspace(r, r * .72, n), dye, 5, False)
    m.ball(pts[-1], r * .74, shade(dye, 1.2), 5, 3)
    for k in range([0, 2, 2][depth]):
        branch(m, pts[min(n - 1, 2 + k)], d + jitter(rng, .1, .7) * vec(1.2, 1, 1.2), length * .66, r * .74, dye, depth - 1, 4)


def reef():
    m = Part(111)
    for k in range(5):
        branch(m, spin(k) * .13 - UP * .08, spin(k, 1.5), .5, .05, D(["b86a55", "c08a5a", "a65f6c"][k % 3], "coral"), 2)
    boulder(m, 7, (.34, .16, .3), D("8c8272", "rock"), 160, 6, .1, 0, (0, -.04, 0), 3)
    finish(m, "coral", .3, 12, -.1)
    m = Part(112)
    for k in range(6):
        branch(m, spin(k) * .2 - UP * .08, spin(k, 1.8), .72, .075, D(["b4604f", "c27c56"][k % 2], "coral"), 2)
    # Brain coral and a sea fan beside the antlers
    v, u = np.meshgrid(np.linspace(0, np.pi / 2, 13), np.linspace(0, math.tau, 29), indexing="ij")
    d = np.stack([np.cos(u) * np.cos(v), np.sin(v), np.sin(u) * np.cos(v)], -1)
    wave = 1 + .035 * np.sin(12 * fbm(d * 1.8, 2, 4))
    p = d * wave[..., None] * vec(.42, .33, .42) + vec(.75, -.05, .3)
    p[:, -1] = p[:, 0]
    m.grid(p, np.stack([u * .42, -v * .42], -1), D("b39a63", "coral"), n=d)
    for k in range(9):
        a = (k - 4) * .22
        line = [vec(-.7, -.05, .2)]
        for j in range(5):
            line.append(line[-1] + vec(math.sin(a * (1 + j * .12)) * .16, .17 * math.cos(a), .012 * math.sin(k + j)))
        m.sweep(line, np.linspace(.022, .008, 6), D("8d5a80", "coral"), 5, False)
        for j in range(1, 5):
            for s in (-1, 1):
                m.sweep([line[j], line[j] + vec(s * .06 + math.sin(a) * .05, .08, 0)], [.009, .004], D("8d5a80", "coral"), 4, False)
    finish(m, "coral_tree", .5, 12, -.1)
    m = Part(113)
    # Oyster with its pearl
    v, u = np.meshgrid(np.linspace(0, 1, 12), np.linspace(-1.2, 1.2, 27), indexing="ij")
    rr = v * (.55 + .035 * np.sin(u * 13)) * (1 - .1 * np.abs(u))
    x, z = np.sin(u) * rr, np.cos(u) * rr * 1.1
    for s, tilt in ((-1, 0.), (1, -1.)):
        m.push((0, .05, -.3), (tilt, 0, 0))
        dome = (.13 * (1 - v ** 2.2) + .012 * np.sin(v * 40 + u * 2)) * s
        for k, dye in ((1., D("7d6f66", "coral")), (.72, D("d9cbc4", "plain"))):
            m.grid(np.stack([x, dome * k, z], -1), np.stack([u * .4, v * .5], -1), dye, flip=(s > 0) != (k == 1.))
        m.pop()
    m.ball((0, .1, .06), .095, D("efe9dc", "plain"), 20, 14)
    m.ball((0, .0, .04), (.3, .07, .24), D("c39a94", "skin"), 18, 9)
    finish(m, "pearl", .3, 16, -.1)
    m = Part(114)
    for k in range(5):
        c = spin(k) * (.13 + .06 * k)
        h, r = .16 + .07 * (4 - k), .12 + .035 * (4 - k)
        m.sweep([c - UP * .05, c + UP * h * .6 + spin(k) * .02, c + UP * h + spin(k) * .03], [.045, .035, .03], D("cbb795", "plain"), 9, False)
        m.lathe([(.03, .02), (r * .9, -.01), (r, .0), (r * .92, .05), (r * .55, .11), (0, .13)], D(["9c4a34", "a8613c", "8a4030"][k % 3], "leather"), 18, c + UP * h + spin(k) * .03)
    finish(m, "mushroom", .2, 12, 0.)
    m = Part(115)
    log = [vec(-.95, .08, -.2), vec(-.4, .13, -.05), vec(.15, .1, .02), vec(.6, .16, .16), vec(1.02, .3, .22)]
    m.sweep(log, [.1, .125, .11, .075, .03], D("a39580", "bark"), 10, True)
    for a, b, c, r in ((log[1], vec(-.3, .32, -.34), vec(-.16, .5, -.52), .06), (log[2], vec(.3, .3, -.2), vec(.52, .42, -.42), .05), (log[3], vec(.72, .1, .42), vec(.85, .04, .6), .045)):
        m.sweep([a, b, c], [r, r * .7, .012], D("a89a84", "bark"), 7, True)
    finish(m, "drift", .35, 14, 0.)


def main():
    fresh()
    names = wanted()
    jobs = {
        "palm": lambda: palm("palm", 6.5, 1.35, 3.5, 1), "palm2": lambda: palm("palm2", 5.1, .75, 3.1, 2), "coconut": lambda: palm("coconut", 4.65, 1.1, 3.1, 3, 9, True),
        "fig": lambda: broad_tree("fig", 21, "small", 6.9, 2.75, D("7c6a57", "bark"), 7), "banyan": lambda: broad_tree("banyan", 22, "broad", 7.2, 3.05, D("83725e", "bark"), 9, .06, 16),
        "cedar": cedar, "yucca": yucca, "charred": lambda: yucca(True), "undergrowth": undergrowth, "rocks": rocks, "spires": spires, "reef": reef,
    }
    for key, job in jobs.items():
        if not names or key in names:
            job()
    export("nature" if not names else "trial_" + names[0], not names)


main()
