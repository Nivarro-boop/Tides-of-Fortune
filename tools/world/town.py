"""Blender 5.3 • harbour towns: twelve houses in three levels of detail, market stalls, towers and street furniture.

blender -b --factory-startup --python-exit-code 1 -P tools/world/town.py [-- part names]
Footprints and heights match SimChart.cs (house_height) and the collision circles of the simulation.
"""
import math
import sys
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *

OAK = D("5d4535", "beam")
OLD = D("75604c", "beam")
PINE = D("a07c56", "beam")
FLOOR = D("94734f", "beam")
STONE = D("8d8475", "masonry")
STEP = D("a19885", "ashlar")
IRON = D("3c3d41", "iron")
BRASS = D("b98d45", "brass")
WALL = D("ffffff", "plaster", 1)
BOARD = D("f2f2f2", "paint", 1)
TRIM = D("ffffff", "paint", 3)
AWNING = D("ffffff", "canvas", 3)
CREAM = D("ddd0b2", "canvas")
CLAY = D("ffffff", "plain", 2)
TILE = D("ffffff", "tiles", 2)
SHAKE = D("ffffff", "shakes", 2)
BRICK = D("9a5e48", "brick")
ROPE = D("a88a62", "rope")
LIT = (1., .72, .36, 1.)


def height_of(i):
    return 3.08 + (2.39 if i % 3 == 0 else 0.) + .4 * (i % 2)


def glass(rng, k=None):
    k = (rng.uniform(.55, 1.) if rng.random() < .72 else .12) if k is None else k
    return (LIT[0] * k, LIT[1] * k, LIT[2] * k, 1.)


def wall(m, origin, along, width, y0, y1, holes, dye, out, step=.36, depth=.17, seed=0, rough=.014):
    """Plastered wall with real openings. holes: (centre along, y low, width, height)."""
    origin, along, out = vec(*origin), vec(*along), vec(*out)
    xs = {0., width}
    ys = {y0, y1}
    for c, y, w, h in holes:
        xs |= {c - w / 2, c + w / 2}
        ys |= {y, y + h}

    def fill(v, s):
        v = sorted(v)
        r = []
        for a, b in zip(v, v[1:]):
            n = max(1, int(round((b - a) / s)))
            r += [a + (b - a) * k / n for k in range(n)]
        return np.array(r + [v[-1]])
    xs, ys = fill(xs, step), fill(ys, step)
    gx, gy = np.meshgrid(xs, ys)
    base = origin + gx[..., None] * along + gy[..., None] * UP
    bump = fbm(base * .9, 3, seed) * rough
    p = base + out * bump[..., None]
    uv = np.stack([gx, -gy], -1)
    # Splash water and soot collect at the foot and under the eaves.
    dirt = 1 - .26 * np.clip(1 - (gy - y0) / .9, 0, 1) ** 1.5 * (.7 + .5 * fbm(base * 2.3, 2, seed + 5)) - .1 * np.clip((gy - y1 + .5) / .5, 0, 1)
    d = np.broadcast_to(np.array(dye), gx.shape + (4,)).copy()
    d[..., :3] *= np.clip(dirt, .4, 1)[..., None]
    n = unit(np.cross(np.gradient(p, axis=1), np.gradient(p, axis=0)))
    if (n * out).sum() < 0:
        n = -n
    for j in range(len(ys) - 1):
        for i in range(len(xs) - 1):
            cx, cy = (xs[i] + xs[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2
            if any(abs(cx - c) < w / 2 and y < cy < y + h for c, y, w, h in holes):
                continue
            q = [(j, i), (j, i + 1), (j + 1, i + 1), (j, i), (j + 1, i + 1), (j + 1, i)]
            r, c = [a for a, _ in q], [b for _, b in q]
            m.emit(p[r, c], n[r, c], uv[r, c], d[r, c])
    for c, y, w, h in holes:
        a = origin + along * (c - w / 2) + UP * y
        b = a + along * w
        inn = -out * depth
        for s, e, nn in ((a, b, UP), (b, b + UP * h, -along), (b + UP * h, a + UP * h, -UP), (a + UP * h, a, along)):
            m.quad(s, e, e + inn, s + inn, shade(dye, .8), nn)


def gable(m, w, d, h, side, dye, seed):
    """Triangular wall under the roof."""
    n = 9
    v, u = np.meshgrid(np.linspace(0, 1, n + 1), np.linspace(-1, 1, 11), indexing="ij")
    y = v * 1.88
    half = np.minimum(w, 1.19 * w * (1 - np.maximum(y - .04, 0) / 1.9))
    p = np.stack([u * half, h + y, np.full_like(y, d * side)], -1)
    p[..., 2] += side * fbm(p * .9, 3, seed) * .014
    dy = np.broadcast_to(np.array(dye), v.shape + (4,)).copy()
    dy[..., :3] *= np.clip(1 - .16 * np.clip((y - (1 - np.abs(u)) * 1.5), 0, 1), .5, 1)[..., None]
    m.grid(p, np.stack([p[..., 0] + 2, -p[..., 1]], -1), dy, n=np.broadcast_to(BK * side, p.shape))


def window(m, c, along, out, w, h, rng, level, shutters=True, bars=(1, 2), sill=True):
    """Casement in an opening whose lower middle is c."""
    c, along, out = vec(*c), vec(*along), vec(*out)
    pane = c - out * .115
    a, b = pane - along * w / 2, pane + along * w / 2
    m.quad(a, b, b + UP * h, a + UP * h, glass(rng), out, mat=GLASS)
    if level > 1:
        return
    f = .055
    basis = np.stack([along, UP, np.cross(along, UP)], 1)
    fr = TRIM if rng.random() < .35 else D("d8cfbd", "paint")
    bev = .006 if level == 0 else 0
    for s in (-1, 1):
        m.box(pane + along * s * (w / 2 - f / 2) + UP * h / 2 + out * .02, (f, h, .07), fr, bevel=bev, basis=basis)
        m.box(pane + UP * (h / 2 + s * (h / 2 - f / 2)) + out * .02, (w, f, .07), fr, bevel=bev, basis=basis)
    for k in range(1, bars[0] + 1):
        m.box(pane + along * (k / (bars[0] + 1) - .5) * w + UP * h / 2 + out * .025, (.036 if bars[0] % 2 == 0 else .05, h, .05), fr, bevel=bev, basis=basis)
    for k in range(1, bars[1] + 1):
        m.box(pane + UP * h * k / (bars[1] + 1) + out * .025, (w, .026, .035), fr, bevel=0, basis=basis)
    if sill:
        m.box(c - UP * .045 + out * .06, (w + .26, .09, .26), STEP if rng.random() < .5 else OLD, bevel=.012, basis=basis)
        m.box(c + UP * (h + .07) + out * .02, (w + .3, .15, .12), OLD, bevel=.012, basis=basis)
    if not shutters:
        return
    sw = w / 2 + .02
    for s in (-1, 1):
        hinge = c + along * s * (w / 2 + .03) + out * .035
        swing = rng.uniform(.04, .16) if rng.random() < .8 else rng.uniform(.5, 1.2)
        run = along * s * math.cos(swing) + out * math.sin(swing)
        face = unit(np.cross(run, UP)) * (1 if np.dot(np.cross(run, UP), out) > 0 else -1)
        sb = np.stack([run, UP, np.cross(run, UP)], 1)
        if level > 0:
            m.box(hinge + run * sw / 2 + UP * h / 2, (sw, h, .04), TRIM, bevel=0, basis=sb)
            continue
        for k in range(3):
            m.box(hinge + run * sw * (k + .5) / 3 + UP * (h / 2 + rng.uniform(-.006, .006)), (sw / 3 - .006, h, .026), shade(TRIM, rng.uniform(.84, 1.)), bevel=.004, basis=sb)
        for y in (.17, .83):
            m.box(hinge + run * sw / 2 + UP * h * y + face * .026, (sw - .03, .085, .024), shade(TRIM, .86), bevel=.004, basis=sb)
            m.box(hinge + run * sw * .36 + UP * h * y + face * .043, (sw * .7, .03, .008), IRON, bevel=0, basis=sb)


def door(m, z, w, h, level, x=0., y=.18, planks=5, dye=TRIM):
    rng = m.rng
    if level > 1:
        m.quad((x - w / 2, y, z + .02), (x + w / 2, y, z + .02), (x + w / 2, y + h, z + .02), (x - w / 2, y + h, z + .02), shade(dye, .7), BK)
        return
    back = z - .1
    for s in (-1, 1):
        m.box((x + s * (w / 2 + .06), y + h / 2, z + .01), (.15, h + .06, .2), OAK, bevel=.016)
    m.box((x, y + h + .09, z + .02), (w + .46, .19, .24), OAK, bevel=.02)
    m.box((x, y - .03, z + .05), (w + .2, .08, .36), STEP, bevel=.02)
    if level > 0:
        m.box((x, y + h / 2, back + .03), (w, h, .06), dye, bevel=0)
        return
    for k in range(planks):
        t = (k + .5) / planks - .5
        m.box((x + t * w, y + h / 2, back + .03), (w / planks - .007, h, .055), shade(dye, rng.uniform(.72, .95)), bevel=.007)
    for q in (.2, .52, .84):
        m.box((x, y + h * q, back + .067), (w - .05, .1, .03), shade(dye, .7), bevel=.006)
        m.box((x - w * .12, y + h * q, back + .087), (w * .66, .042, .01), IRON, bevel=.002)
        for k in range(4):
            m.ball((x - w * .4 + k * w * .18, y + h * q, back + .093), .014, IRON, 5, 3)
    m.ring((x + w * .34, y + h * .47, back + .1), BK, .055, .011, BRASS, 14, 6)
    m.box((x + w * .34, y + h * .47 + .06, back + .085), (.05, .09, .02), BRASS, bevel=.004)


def tiled(m, w, d, h, side, level, rng, over=.52):
    """One roof slope of clay barrel tiles or wooden shakes, slightly sagging with age."""
    run, rise = w * 1.19 + .04, 1.9
    slope = math.hypot(run, rise)
    down = vec(side * run, -rise, 0) / slope
    out = vec(side * rise, run, 0) / slope
    top = vec(0, h + 1.94, 0)
    z0, z1 = -d - over, d + over
    length = z1 - z0

    def sag(z, s):
        t = (z - z0) / length
        return -.055 * math.sin(math.pi * t) * (1 - .3 * s) + .018 * math.sin(z * 2.1 + side) * s

    def at(s, z, lift=0.):
        return top + down * s * slope + BK * z + out * lift + UP * sag(z, s)
    return slope, down, out, at, z0, z1


def roof(m, i, w, d, h, level, rng):
    shingled = i % 4 == 2
    for side in (-1, 1):
        slope, down, out, at, z0, z1 = tiled(m, w, d, h, side, level, rng)
        nz = 14 if level == 0 else (4 if level == 1 else 1)
        zs = np.linspace(z0, z1, nz + 1)
        # Boarding below, visible under the eaves.
        for a, b in zip(zs, zs[1:]):
            m.quad(at(0, a, -.07), at(0, b, -.07), at(1.0, b, -.07), at(1.0, a, -.07), D("7c6650", "plank"), -out)
        if level > 0:
            rows = 3 if level == 1 else 1
            for a, b in zip(zs, zs[1:]):
                for r in range(rows):
                    s0, s1 = r / rows, (r + 1) / rows
                    uv = [(a, s0 * slope), (b, s0 * slope), (b, s1 * slope), (a, s1 * slope)]
                    m.quad(at(s0, a, .05), at(s0, b, .05), at(s1, b, .05), at(s1, a, .05), SHAKE if shingled else TILE, out, uv)
            m.quad(at(1., z0, -.07), at(1., z1, -.07), at(1., z1, .05), at(1., z0, .05), shade(SHAKE if shingled else TILE, .6), down)
        elif shingled:
            rows = 15
            for r in range(rows):
                s0, s1 = r / rows, min(1.012, (r + 1.12) / rows)
                n = 26
                for k in range(n):
                    a, b = z0 + (z1 - z0) * k / n, z0 + (z1 - z0) * (k + 1) / n - .012
                    j = rng.uniform(-.014, .02)
                    k0, k1 = rng.uniform(.012, .022), rng.uniform(.04, .06)
                    dy = shade(D("ffffff", "beam", 2), rng.uniform(.68, 1.))
                    o = rng.random() * 5
                    e = s1 + j / slope
                    uv = [(a + o, s0 * slope), (b + o, s0 * slope), (b + o, e * slope), (a + o, e * slope)]
                    m.quad(at(s0, a, k0), at(s0, b, k0), at(e, b, k1), at(e, a, k1), dy, out, uv)
                    m.quad(at(e, a, k1), at(e, b, k1), at(e, b, k1 - .03), at(e, a, k1 - .03), shade(dy, .55), down)
        else:
            cols = int(round((z1 - z0) / .205))
            rows = 9
            pitch = (z1 - z0) / cols
            for a, b in zip(zs, zs[1:]):
                m.quad(at(0, a, .0), at(0, b, .0), at(1.0, b, .0), at(1.0, a, .0), shade(CLAY, .42), out)
            seg = 5
            ang = np.linspace(0, np.pi, seg + 1)
            for r in range(rows):
                for c in range(cols + 1):
                    z = z0 + pitch * c + rng.uniform(-.008, .008)
                    s0 = max(0., (r - .12) / rows)
                    s1 = (r + 1) / rows + rng.uniform(-.008, .008)
                    r0, r1 = .07, .083
                    skew = rng.uniform(-.008, .008)
                    a = at(s0, z, .012)
                    b = at(s1, z + skew, .036 + rng.uniform(0, .008))
                    ring = np.cos(ang)[:, None] * BK + np.sin(ang)[:, None] * out
                    p = np.stack([a + ring * r0, b + ring * r1])
                    age = value_noise(np.array([z * 1.3, r * .8, side * 3. + i]), 3)
                    tint = shade(CLAY, .74 + .17 * rng.random() + .1 * age)
                    if rng.random() < .1:
                        tint = blend(tint, D("8f8a78", "plain", 2), .4)
                    uv = np.stack([np.stack([ang * .08 + c, np.full(seg + 1, s0 * slope + c * .37)], 1), np.stack([ang * .08 + c, np.full(seg + 1, s1 * slope + c * .37)], 1)])
                    dy = np.empty((2, seg + 1, 4))
                    dy[0] = shade(tint, .6)
                    dy[1] = tint
                    m.grid(p, uv, dy, n=np.stack([ring, ring]))
                    # Dark mouth of the tile with its thickness.
                    lip = b + ring * (r1 - .016)
                    for k in range(seg):
                        m.quad(b + ring[k] * r1, b + ring[k + 1] * r1, lip[k + 1], lip[k], shade(tint, .8), down)
                    if r == rows - 1:
                        for k in range(1, seg):
                            m.tri(lip[0], lip[k], lip[k + 1], shade(D("8a7c68", "plaster"), .7), down)
        if level < 2:
            # Rafters under the eaves and barge boards along the gables.
            for z in np.linspace(z0 + .12, z1 - .12, 9 if level == 0 else 3):
                m.beam(at(.72, z, -.13), at(1.015, z, -.13), .085, OAK, bevel=0 if level else .008, d=.11)
            for z in (z0 - .015, z1 + .015):
                m.beam(at(-.01, z, -.02), at(1.015, z, -.02), .045, OAK, d=.2, bevel=0 if level else .008)
    # Ridge
    top = h + 1.94
    n = 14 if level == 0 else 1
    z0, z1 = -d - .55, d + .55
    for k in range(n):
        a, b = z0 + (z1 - z0) * k / n, z0 + (z1 - z0) * (k + 1.08) / n
        if level > 1:
            m.beam((0, top + .05, z0), (0, top + .05, z1), .16, shade(CLAY, .8), bevel=0)
            break
        sag = -.055 * math.sin(math.pi * (k + .5) / n) if n > 1 else 0
        ang = np.linspace(-.25, np.pi + .25, 8)
        ring = np.cos(ang)[:, None] * RT + np.sin(ang)[:, None] * UP
        p = np.stack([vec(0, top + sag + .0, a) + ring * .1, vec(0, top + sag + .02, b) + ring * .115])
        tint = shade(CLAY if not shingled else D("ffffff", "beam", 2), rng.uniform(.7, .95))
        m.grid(p, np.stack([np.stack([ang * .1, np.full(8, a)], 1), np.stack([ang * .1, np.full(8, b)], 1)]), tint, n=np.stack([ring, ring]))


def frame(m, i, w, d, h, level, rng, two):
    """Oak framing: posts, rails, braces."""
    b = .013 if level == 0 else 0
    out = .03
    t = .19

    def oak():
        return shade(OAK, rng.uniform(.82, 1.14))
    floors = [.5, 3.02, h] if two else [.5, h]
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.box((sx * (w - t / 2 + out), h / 2 + .24, sz * (d - t / 2 + out)), (t, h - .46, t), oak(), bevel=b)
    for y in floors:
        for s in (-1, 1):
            m.box((s * (w - .06 + out), y + .02, 0), (.15, .2, d * 2 - .1), oak(), bevel=b)
            m.box((0, y + .02, s * (d - .06 + out)), (w * 2 - .1, .2, .15), oak(), bevel=b)
    for y0, y1 in zip(floors, floors[1:]):
        for sx in (-1, 1):
            for sz in (-1, 1):
                m.beam((sx * (w - .035 + out), y0 + .1, sz * (d - .22)), (sx * (w - .035 + out), y1 - .12, sz * (d - .86)), .13, oak(), d=.09, bevel=b, twist=math.pi / 2 if level == 0 else 0)
            m.beam((sx * (w - .2), y1 - .85, -(d - .035 + out)), (sx * (w - .85), y1 - .1, -(d - .035 + out)), .13, oak(), d=.09, bevel=b)
    for s in (-1, 1):
        z = s * (d - .035 + out)
        m.beam((0, h + .1, z), (0, h + 1.78, z), .15, oak(), d=.09, bevel=b)
        for e in (-1, 1):
            m.beam((e * w * .82, h + .1, z), (e * .06, h + 1.05, z), .13, oak(), d=.085, bevel=b)


def balcony(m, w, d, level, rng):
    y = 3.05
    b = .01 if level == 0 else 0
    n = 7 if level == 0 else 1
    for k in range(n):
        m.box((0, y, d + .08 + (k + .5) * 1.08 / n), (w * 2.02, .055, 1.08 / n - .008), shade(FLOOR, rng.uniform(.8, 1.05)), bevel=b)
    for x in (-w * .92, 0, w * .92):
        m.box((x, y - .11, d + .58), (.13, .16, 1.16), OAK, bevel=b)
        m.beam((x, y - .95, d + .03), (x, y - .16, d + .85), .11, OAK, bevel=b)
    m.box((0, y + .98, d + 1.1), (w * 2.05, .07, .11), OAK, bevel=b)
    m.box((0, y + .13, d + 1.1), (w * 2.0, .06, .07), OAK, bevel=b)
    for s in (-1, 1):
        m.box((s * w * .985, y + .98, d + .58), (.09, .07, 1.05), OAK, bevel=b)
        m.box((s * w * .985, y + .5, d + 1.1), (.12, 1.02, .12), OAK, bevel=b)
        m.box((s * w * .985, y + .5, d + .06), (.1, 1.0, .1), OAK, bevel=b)
    if level > 1:
        return
    turned = [(.018, 0), (.03, .02), (.03, .06), (.018, .1), (.032, .26), (.036, .34), (.02, .52), (.016, .62), (.028, .66), (.028, .7), (.018, .74), (.02, .84)]
    count = 15 if level == 0 else 7
    for k in range(count):
        x = (k + .5) / count * 2 - 1
        if level == 0:
            m.lathe(turned, shade(OLD, rng.uniform(.85, 1.1)), 7, (x * w * .95, y + .14, d + 1.1))
        else:
            m.box((x * w * .95, y + .55, d + 1.1), (.04, .82, .04), OLD, bevel=0)
    if level == 0:
        for s in (-1, 1):
            for k in range(6):
                m.lathe(turned, shade(OLD, rng.uniform(.85, 1.1)), 7, (s * w * .985, y + .14, d + .2 + k * .155))


def awning(m, d, level, rng, width=4.15, y0=2.87, y1=2.5, z0=.07, z1=1.2):
    """Striped canvas on iron rods with a scalloped valance."""
    stripes = 11
    nu = stripes * (3 if level == 0 else 1)
    nv = 6 if level == 0 else 2

    def point(u, v):
        x = (u - .5) * width
        dip = .05 * np.sin(v * np.pi) + .022 * np.sin(u * np.pi * stripes) ** 2 * v
        return x, y0 + (y1 - y0) * v - dip, d + z0 + (z1 - z0) * v

    def tint(u, v):
        k = np.minimum((u * stripes - 1e-6).astype(int), stripes - 1) % 2
        c = np.where(k[..., None] == 0, np.array(AWNING), np.array(CREAM))
        c = c * np.array([1, 1, 1, 1.])
        c[..., :3] *= (.86 + .12 * fbm(np.stack([u * 5, v * 3, u * 0], -1), 2, 7))[..., None]
        return c
    for s in range(stripes):
        a, b = s / stripes, (s + 1) / stripes
        dye = AWNING if s % 2 == 0 else CREAM
        k = nu // stripes
        v, u = np.meshgrid(np.linspace(0, 1, nv + 1), np.linspace(a, b, k + 1), indexing="ij")
        p = np.stack(point(u, v), -1)
        dd = np.broadcast_to(np.array(dye), v.shape + (4,)).copy()
        dd[..., :3] *= np.clip(.88 + .14 * fbm(np.stack([u * 9, v * 3, u * 0], -1), 2, 7), .6, 1)[..., None]
        m.grid(p, np.stack([u * width, v * 1.15], -1), dd)
        if level < 2:
            t = np.linspace(a, b, k * 2 + 1)
            drop = .13 + .09 * np.sin((t - a) / (b - a) * np.pi)
            top = np.stack(point(t, np.ones_like(t)), -1)
            low = top - UP * drop[:, None] + BK * .012
            m.grid(np.stack([top, low]), np.stack([np.stack([t * width, np.zeros_like(t)], 1), np.stack([t * width, drop], 1)]), shade(dye, .93), n=np.broadcast_to(BK, (2, len(t), 3)))
    if level < 2:
        for s in (-1, 1):
            m.beam((s * width * .48, y0 - .82, d), (s * width * .48, y1 - .02, d + z1 - .03), .028, IRON, bevel=0)
        m.tube((-width * .5, y1 - .015, d + z1 - .02), (width * .5, y1 - .015, d + z1 - .02), .018, .018, IRON, 6)


def lantern(m, s=1., hang=False, level=0):
    """Four-sided ship's lantern standing on y = 0, 0.8 m tall at s = 1."""
    m.push((0, 0, 0), (0, 0, 0), s)
    sides = 6
    m.lathe([(0, 0), (.17, 0), (.17, .03), (.13, .07), (.13, .11), (0, .11)], IRON, sides if level else 12)
    m.lathe([(.105, .11), (.145, .53)], (1., .78, .42, 1.), sides, smooth=False, mat=GLASS)
    for k in range(sides):
        a = k * math.tau / sides
        c, q = math.cos(a), math.sin(a)
        m.beam((c * .112, .1, q * .112), (c * .154, .55, q * .154), .018, IRON, bevel=0)
    if level == 0:
        m.lathe([(.143, .32), (.143, .335)], IRON, sides, smooth=False)
        m.lathe([(.0, .12), (.022, .13), (.022, .27), (.006, .3)], D("e8dcc0", "plain"), 8)
    m.lathe([(.2, .53), (.2, .56), (.13, .63), (.05, .72), (.05, .76), (.02, .79), (0, .8)], IRON, sides if level else 12)
    if hang or level == 0:
        m.ring((0, .84, 0), BK, .045, .009, IRON, 12, 5)
    m.pop()


def chimney(m, h, level, rng):
    c = vec(.92, 0, -.89)
    y0, y1 = h + .1, h + 2.62
    b = .012 if level == 0 else 0
    m.box((c[0], (y0 + y1) / 2, c[2]), (.66, y1 - y0, .62), shade(BRICK, .96), bevel=b)
    if level > 1:
        return
    m.box((c[0], y1 - .3, c[2]), (.74, .09, .7), BRICK, bevel=b)
    m.box((c[0], y1 + .02, c[2]), (.8, .1, .76), shade(BRICK, .9), bevel=b)
    m.box((c[0], y1 + .11, c[2]), (.72, .08, .68), STEP, bevel=b)
    for s in (-1, 1):
        m.lathe([(.1, 0), (.1, .06), (.075, .1), (.075, .3), (.095, .33), (.095, .37), (.07, .37), (.07, .1)], shade(CLAY, .75), 12 if level == 0 else 6, (c[0] + s * .16, y1 + .14, c[2]))
    m.box((c[0], y0 + .35, c[2]), (.78, .06, .74), D("6b6a68", "iron"), bevel=0)


def dormer(m, h, level, rng, i):
    """Attic window in the slope facing +x."""
    x0, y0, z = .55, h + .62, .04
    x1, wide, high = 1.55, .98, .98
    dye = BOARD
    for s in (-1, 1):
        m.quad((x0, y0, z + s * wide / 2), (x1, y0, z + s * wide / 2), (x1, y0 + high, z + s * wide / 2), (x0, y0 + high, z + s * wide / 2), shade(dye, .86), BK * s)
    if level > 1:
        m.quad((x1, y0, z - .49), (x1, y0, z + .49), (x1, y0 + high, z + .49), (x1, y0 + high, z - .49), glass(rng, .5), RT, mat=GLASS)
    else:
        wall(m, (x1, 0, z + wide / 2), (0, 0, -1), wide, y0, y0 + high, [(wide / 2, y0 + .2, .62, .68)], dye, RT, .3, .1, i)
        window(m, (x1, y0 + .2, z), (0, 0, -1), RT, .62, .68, rng, max(level, 0), False, (1, 1), True)
        for s in (-1, 1):
            m.box((x1 + .01, y0 + high / 2, z + s * (wide / 2 - .03)), (.09, high, .1), OAK, bevel=.008 if level == 0 else 0)
    ridge = y0 + high + .5
    n = 6 if level == 0 else 1
    for s in (-1, 1):
        m.tri((x1, y0 + high, z + s * wide / 2), (x1, y0 + high, z), (x1, ridge - .04, z), dye, RT)
        e0, e1 = vec(x0 - .9, y0 + high - .1, z + s * .68), vec(x1 + .2, y0 + high - .1, z + s * .68)
        r0, r1 = vec(x0 - .9, ridge, z), vec(x1 + .2, ridge, z)
        nn = unit(np.cross(e1 - e0, r0 - e0))
        nn = nn if nn[1] > 0 else -nn
        for k in range(n):
            a, b = k / n, (k + 1.1) / n if n > 1 else 1
            lift = .03 if n > 1 else 0
            m.quad(r0 * (1 - a) + e0 * a, r1 * (1 - a) + e1 * a, r1 * (1 - b) + e1 * b + nn * lift, r0 * (1 - b) + e0 * b + nn * lift, shade(SHAKE if i % 4 == 2 else TILE, .9), nn)
        m.quad(r0 - UP * .06, r1 - UP * .06, e1 - UP * .06, e0 - UP * .06, D("6d5642", "plank"), -nn)
        if level < 2:
            m.beam(e1 + RT * .01 - UP * .02, r1 + RT * .01 - UP * .02, .04, OAK, d=.13, bevel=0)
    if level < 2:
        m.beam((x0 - .9, ridge + .02, z), (x1 + .22, ridge + .02, z), .11, shade(CLAY, .75), bevel=0)


def sign(m, d, i, rng):
    """Hanging trade sign on a scrolled iron bracket."""
    x, y = -1.78, 2.86
    m.beam((x, y, d - .02), (x, y, d + 1.72), .032, IRON, bevel=.004)
    t = np.linspace(0, 1, 14)
    m.sweep(np.stack([np.full(14, x), y - .62 + .6 * t ** .6, d + .02 + 1.15 * t ** 1.8], 1), .012, IRON, 6)
    m.box((x, y - .3, d + .012), (.09, .8, .025), IRON, bevel=.004)
    for z in (d + 1.32, d + 1.6):
        m.rope((x, y, z), (x, y - .2, z), .008, IRON, 0, 2, 5)
    c = vec(x, y - .55, d + 1.46)
    m.lathe([(0, -.03), (.35, -.03), (.36, -.02), (.36, .02), (.35, .03), (0, .03)], shade(TRIM, .8), 28, (0, 0, 0)) if False else None
    for s in (-1, 1):
        disc = np.linspace(0, math.tau, 29)
        rim = np.stack([np.zeros(29), np.cos(disc), np.sin(disc)], 1)
        for r0, r1, off, dye in ((0., .29, .032, shade(TRIM, .82)), (.29, .36, .04, BRASS)):
            a = c + RT * s * off + rim * r0
            b = c + RT * s * off + rim * r1
            m.grid(np.stack([a, b]), np.stack([rim[:, 1:] * r0, rim[:, 1:] * r1]), dye, n=np.broadcast_to(RT * s, (2, 29, 3)))
        points = 5 + i % 4
        for k in range(points * 2):
            r = [.23, .1]
            a0, a1 = k * math.pi / points, (k + 1) * math.pi / points
            p0 = c + RT * s * .038 + (UP * math.cos(a0) + BK * math.sin(a0)) * r[k % 2]
            p1 = c + RT * s * .038 + (UP * math.cos(a1) + BK * math.sin(a1)) * r[1 - k % 2]
            m.tri(c + RT * s * .038, p0, p1, D("e3d2a6", "paint"), RT * s)
    m.grid(np.stack([c - RT * .04 + rim * .36, c + RT * .04 + rim * .36]), np.stack([np.stack([disc * .36, np.zeros(29)], 1), np.stack([disc * .36, np.full(29, .08)], 1)]), BRASS, n=np.stack([rim, rim]))


def flowers(m, c, along, out, w, rng):
    """Planter with foliage tufts and blossoms."""
    c, along, out = vec(*c), vec(*along), vec(*out)
    basis = np.stack([along, UP, np.cross(along, UP)], 1)
    m.box(c + out * .14 - UP * .06, (w, .17, .2), shade(OLD, .9), bevel=.01, basis=basis)
    m.box(c + out * .14 + UP * .012, (w - .05, .03, .15), D("4a3c2c", "earth"), bevel=0, basis=basis)
    for k in range(26):
        p = c + along * rng.uniform(-w * .46, w * .46) + out * rng.uniform(.07, .24) + UP * rng.uniform(.03, .2)
        tip = unit(np.array([rng.uniform(-1, 1), rng.uniform(.1, 1.2), rng.uniform(-.5, 1)]))
        side = unit(np.cross(tip, UP + .01)) * rng.uniform(.02, .035)
        l = rng.uniform(.08, .15)
        g = D(["4c6b2f", "5d7d38", "3f5c2b"][k % 3], "moss")
        m.quad(p, p + tip * l * .5 + side, p + tip * l, p + tip * l * .5 - side, g)
    for k in range(10):
        p = c + along * rng.uniform(-w * .45, w * .45) + out * rng.uniform(.1, .28) + UP * rng.uniform(.12, .24)
        m.ball(p, rng.uniform(.022, .036), D(["b8402f", "c9782f", "d9c9b0", "a03a55"][k % 4], "linen"), 6, 4)


def house(i, level):
    m = Part(100 + i, .012)
    rng = m.rng
    w, d, h = 2. + .079 * (i % 4), 1.9 + .125 * (i % 4), height_of(i)
    two = i % 3 == 0
    style = ["frame", "plaster", "frame", "plaster", "stone", "frame", "frame", "plaster", "board", "stone", "plaster", "frame"][i]
    skin_dye = {"frame": WALL, "plaster": WALL, "stone": D("a09482", "masonry"), "board": BOARD}[style]
    # Plinth of field stones reaching into the slope.
    if level == 0:
        for out, half, deep in ((BK, w, d), (-BK, w, d), (RT, d, w), (-RT, d, w)):
            along = unit(np.cross(UP, out))
            u = np.linspace(-1, 1, 15)
            y = np.array([-1.66, -.9, -.45, 0., .3, .44, .48])
            gx, gy = np.meshgrid(u, y)
            grow = np.where(gy > .46, 1.02, 1.085)
            p = along * (gx * half * grow)[..., None] + UP * gy[..., None] + out * (deep * grow)[..., None]
            p = p + out * (fbm(p * 2.1, 3, i)[..., None] * .025 * (np.abs(gx) < .99)[..., None])
            m.grid(p, np.stack([gx * half + deep, -gy], -1), shade(STONE, .9), n=np.where((gy > .45)[..., None], unit(UP + out), out))
    else:
        m.box((0, -.59, 0), (w * 2.17, 2.14, d * 2.18), shade(STONE, .9), bevel=0)
    door_w, door_h = 1.02, 2.06
    front = [(w, .46, door_w + .16, door_h - .22 + .16)]
    fw = [(w - 1.3, 1.27, .78, 1.04), (w + 1.3, 1.27, .78, 1.04)]
    sides = [(d, h * .68 - .56, .96, 1.12)]
    if two:
        sides = [(d - .85, 1.35, .72, 1.0), (d + .85, 1.35, .72, 1.0), (d, h * .68 - .1, .96, 1.12)]
        up = [(w - .93, 3.72, .86, 1.28), (w + .93, 3.72, .86, 1.28)]
    if level < 2:
        cells = .36 if level == 0 else 2.
        rough = .014 if level == 0 else 0.
        holes = front + fw + (up if two else [])
        wall(m, (-w, 0, d), RT, 2 * w, .46, h, holes, skin_dye, BK, cells, seed=i, rough=rough)
        wall(m, (w, 0, -d), -RT, 2 * w, .46, h, [(w, h * .55, .7, .8)] if i % 2 == 0 else [], skin_dye, -BK, cells, seed=i + 20, rough=rough)
        for s in (-1, 1):
            wall(m, (s * w, 0, s * d), (0, 0, -s), 2 * d, .46, h, sides, skin_dye, RT * s, cells, seed=i + 40 + s, rough=rough)
        for s in (-1, 1):
            gable(m, w, d, h, s, WALL if style != "board" else BOARD, i + 60 + s)
        # Rooms behind the openings stay dark.
        m.box((0, h / 2 + .2, 0), (w * 2 - .5, h - .6, d * 2 - .5), D("1a1512", "plain"), bevel=0)
    else:
        m.box((0, h / 2, 0), (w * 2, h, d * 2), skin_dye, bevel=0)
        for s in (-1, 1):
            m.tri((-w * 1.15, h, s * d), (w * 1.15, h, s * d), (0, h + 1.88, s * d), WALL, BK * s)
    for k, (c, y, ww, hh) in enumerate(fw):
        window(m, (c - w, y, d + (.02 if level > 1 else 0)), RT, BK, ww, hh, rng, level, True)
        if i % 2 == 1 and level == 0:
            flowers(m, (c - w, y - .12, d), RT, BK, ww + .1, rng)
    for s in (-1, 1):
        for c, y, ww, hh in sides:
            window(m, (s * (w + (.02 if level > 1 else 0)), y, s * (d - c)), (0, 0, -s), RT * s, ww, hh, rng, level, True)
    if i % 2 == 0 and level < 2:
        window(m, (0, h * .55, -d), -RT, -BK, .7, .8, rng, level, True)
    if two:
        for c, y, ww, hh in up:
            window(m, (c - w, y, d + (.02 if level > 1 else 0)), RT, BK, ww, hh, rng, level, True, (1, 3))
        balcony(m, w, d, level, rng)
    if style in ("frame", "stone") and level < 2:
        frame(m, i, w, d, h, level, rng, two)
    elif level < 2:
        # Dressed quoins on plastered corners.
        for sx in (-1, 1):
            for sz in (-1, 1):
                for k in range(int((h - .5) / .3) if level == 0 else 0):
                    a = .42 if k % 2 else .26
                    m.box((sx * (w - a / 2 + .03), .63 + k * .3, sz * (d - (.68 - a) / 2 + .03)), (a, .285, .68 - a), shade(STEP, rng.uniform(.82, 1.05)), bevel=.012)
        m.box((0, h - .02, 0), (w * 2 + .12, .12, d * 2 + .12), STEP if style == "plaster" else OLD, bevel=.012 if level == 0 else 0)
    door(m, d, door_w, door_h, level)
    if level < 2:
        for j in range(3):
            m.box((0, .33 - j * .185, d + .3 + j * .31), (1.72 + j * .1, .2, .36), shade(STEP, 1 - j * .05), bevel=.02 if level == 0 else 0)
        m.tube((0, h + .72, d - .02), (0, h + .72, d + .055), .33, .33, STEP, 20 if level == 0 else 8)
        ring = np.linspace(0, math.tau, 21)
        disc = vec(0, h + .72, d + .06) + np.stack([np.cos(ring), np.sin(ring), 0 * ring], 1) * .23
        for a, b in zip(disc, disc[1:]):
            m.tri(vec(0, h + .72, d + .06), a, b, glass(rng, .8), BK, mat=GLASS)
        for q in ((.46, .03, .03), (.03, .46, .03)):
            m.box((0, h + .72, d + .07), q, OAK, bevel=0)
    roof(m, i, w, d, h, level, rng)
    if i % 2 == 1:
        chimney(m, h, level, rng)
    else:
        dormer(m, h, level, rng, i)
    if i % 3 != 0:
        awning(m, d, level, rng)
    if level == 0:
        sign(m, d, i, rng)
        # Lantern beside the door, water butt and firewood at the wall.
        m.beam((.86, 2.18, d), (.86, 2.18, d + .26), .022, IRON, bevel=0)
        m.push((.86, 1.72, d + .24))
        lantern(m, .5, True)
        m.pop()
        if i % 4 == 1:
            m.push((w + .42, .0, d - .55), (0, 0, 0), .82)
            barrel(m)
            m.pop()
        if i % 4 == 3:
            for r in range(4):
                for k in range(7 - r % 2):
                    z = -d + .35 + k * .2 + (r % 2) * .1
                    m.tube((w + .1, .12 + r * .17, z), (w + .62, .12 + r * .17, z + rng.uniform(-.02, .02)), .085, .08, shade(D("6d5642", "bark"), rng.uniform(.8, 1.1)), 8, top=D("a98d68", "beam"))
    return finish(m, "House%d%s" % (i, ["", "_mid", "_far"][level]), 1.3 if level < 2 else 0, 14 if level == 0 else 8, -.02)


def barrel(m, sides=26):
    """Oak cask, 1.1 m tall."""
    rng = m.rng
    ys = np.array([0., .14, .33, .55, .77, .96, 1.1])
    rs = np.array([.385, .425, .462, .475, .462, .425, .385])
    staves = 16
    for k in range(staves):
        a0, a1 = math.tau * k / staves + .012, math.tau * (k + 1) / staves - .012
        t = np.linspace(a0, a1, 3)
        dirs = np.stack([np.cos(t), 0 * t, np.sin(t)], 1)
        edge = np.array([.986, 1., .986])
        p = dirs[None] * (rs[:, None] * edge)[..., None] + UP * ys[:, None, None]
        slope = np.gradient(rs, ys)
        n = unit(dirs[None] - UP * slope[:, None, None])
        dye = shade(D("7f5d3f", "beam"), rng.uniform(.78, 1.12))
        o = rng.random() * 4
        m.grid(p, np.stack([np.broadcast_to(t * .45 + o, (7, 3)), np.broadcast_to((ys + o)[:, None], (7, 3))], -1), dye, n=n)
    for y, r in ((.05, .402), (.27, .456), (.83, .456), (1.05, .402)):
        m.lathe([(r - .01, y - .032), (r + .009, y - .028), (r + .011, y + .02), (r - .008, y + .026)], IRON, sides)
    for y, s in ((1.055, 1), (.03, -1)):
        for k in range(5):
            x = (k - 2) * .148
            half = math.sqrt(max(.36 ** 2 - (abs(x) - .03) ** 2, .01))
            m.box((x, y, 0), (.142, .03, half * 2 - .02), shade(D("866446", "beam"), rng.uniform(.85, 1.08)), bevel=.004)
    m.lathe([(.352, 1.07), (.352, 1.1), (.387, 1.1)], D("6a4d35", "beam"), sides)
    m.tube((.47, .55, 0), (.49, .55, 0), .035, .03, D("4f3a29", "beam"), 10)


def crate(m, s=.94):
    """Boarded chest for cargo, about one metre."""
    rng = m.rng
    h = s
    for axis, sign_ in ((0, 1), (0, -1), (2, 1), (2, -1)):
        for k in range(4):
            y = (k + .5) / 4 * (h - .04) + .02
            size = [.026, h / 4 - .012, s - .05] if axis == 0 else [s - .05, h / 4 - .012, .026]
            c = [0, y, 0]
            c[axis] = sign_ * (s / 2 - .035)
            m.box(c, size, shade(PINE, rng.uniform(.78, 1.08)), bevel=.004)
        # frame
        for e in (-1, 1):
            c = [0, h / 2, 0]
            c[axis] = sign_ * (s / 2 - .008)
            c[2 - axis] = e * (s / 2 - .05)
            size = [.03, h, .09] if axis == 0 else [.09, h, .03]
            m.box(c, size, shade(OLD, rng.uniform(.9, 1.15)), bevel=.005)
            c = [0, h / 2 + e * (h / 2 - .05), 0]
            c[axis] = sign_ * (s / 2 - .008)
            size = [.028, .09, s - .18] if axis == 0 else [s - .18, .09, .028]
            m.box(c, size, shade(OLD, rng.uniform(.9, 1.15)), bevel=.005)
        a, b = [0, .1, 0], [0, h - .1, 0]
        a[axis] = b[axis] = sign_ * (s / 2 - .012)
        a[2 - axis], b[2 - axis] = -(s / 2 - .1), s / 2 - .1
        m.beam(a, b, .085, OLD, d=.022, bevel=.004, twist=math.pi / 2 if axis == 0 else 0)
    for k in range(5):
        m.box(((k + .5) / 5 * s - s / 2, h + .005, 0), (s / 5 - .008, .03, s), shade(PINE, rng.uniform(.8, 1.08)), bevel=.005)
    for e in (-1, 1):
        m.box((0, h + .03, e * (s / 2 - .12)), (s - .06, .03, .09), shade(OLD, 1.05), bevel=.005)
    m.box((0, .015, 0), (s - .06, .03, s - .06), OLD, bevel=0)


def sack(m, r=.34, h=.62, seed=1, dye=D("a08b66", "linen")):
    v, u = np.meshgrid(np.linspace(0, 1, 15), np.linspace(0, math.tau, 25), indexing="ij")
    prof = np.interp(v, [0, .04, .18, .45, .72, .84, .88, .93, 1.], [.0, .8, 1.02, 1., .72, .3, .2, .3, .36]) * r
    y = np.interp(v, [0, .04, .72, .88, 1.], [0, .01, .78, .9, 1.02]) * h
    d = np.stack([np.cos(u), 0 * u, np.sin(u)], -1)
    fold = 1 + .1 * np.sin(u * 7 + seed) * np.clip(v - .55, 0, .4) * 2.5 + .05 * fbm(np.stack([d[..., 0] * 2, v * 3, d[..., 2] * 2], -1), 3, seed)
    p = d * (prof * fold)[..., None] + UP * y[..., None]
    p[:, -1] = p[:, 0]
    m.grid(p, np.stack([u * r, -v * h * 1.4], -1), dye, closed=True, flip=True)
    m.ring((0, h * .895, 0), UP, r * .2, .012, ROPE, 14, 5)


def basket(m, r=.33, h=.3):
    m.lathe([(.0, .02), (r * .78, .02), (r * .8, .0), (r * .86, .03), (r, h), (r * 1.05, h + .012), (r * 1.04, h + .035), (r * .96, h + .03), (r * .93, h), (r * .76, .05), (0, .05)], D("a98a58", "wicker"), 22)


def fruit(m, count, dyes, r, spread, y0, seed=3):
    rng = m.rng
    placed = []
    for k in range(count):
        for _ in range(30):
            a, q = rng.random() * math.tau, math.sqrt(rng.random()) * spread
            p = vec(math.cos(a) * q, y0 + rng.random() * .12, math.sin(a) * q)
            if all(np.linalg.norm(p - o) > r * 1.75 for o in placed):
                break
        placed.append(p)
        m.ball(p, r * rng.uniform(.88, 1.1), shade(dyes[k % len(dyes)], rng.uniform(.85, 1.1)), 12, 8)


def stall(i, level):
    m = Part(300 + i, .01)
    rng = m.rng
    b = .01 if level == 0 else 0
    # Counter: boarded front, plank top.
    for s in (-1, 1):
        n = 12 if level == 0 else 1
        for k in range(n):
            m.box(((k + .5) / n * 3.3 - 1.65, .56, s * .72), (3.3 / n - .01, 1.1, .035), shade(OLD, rng.uniform(.75, 1.05)), bevel=.005 if level == 0 else 0)
        for x in (-1.6, 0, 1.6):
            m.box((x, .55, s * .7), (.1, 1.14, .1), OAK, bevel=b)
        m.box((s * 1.63, .56, 0), (.035, 1.1, 1.42), shade(OLD, .9), bevel=0)
    n = 6 if level == 0 else 1
    for k in range(n):
        m.box((rng.uniform(-.02, .02), 1.17, (k + .5) / n * 1.86 - .93), (3.66, .06, 1.86 / n - .008), shade(PINE, rng.uniform(.82, 1.08)), bevel=.008 if level == 0 else 0)
    for x in (-1, 1):
        m.tube((x * 1.6, -.37, -.32), (x * 1.6, 3.72, -.32), .068, .058, OAK, 12 if level == 0 else 6)
        m.tube((x * 1.6, -.39, .58), (x * 1.6, 3.1, .58), .058, .05, OAK, 12 if level == 0 else 6)
        m.beam((x * 1.6, 3.6, -1.0), (x * 1.6, 2.92, 1.36), .065, OAK, bevel=b)
        m.beam((x * 1.6, 2.7, -.32), (x * 1.6, 3.1, .5), .05, OAK, bevel=b)
    m.beam((-1.95, 3.62, -.9), (1.95, 3.62, -.9), .07, OAK, bevel=b)
    m.beam((-1.95, 2.95, 1.3), (1.95, 2.95, 1.3), .055, OAK, bevel=b)
    dye = [D("a63c2b", "canvas"), D("2f7470", "canvas"), D("34588a", "canvas"), D("7d4a5c", "canvas")][i]
    stripes = 9
    nv = 9 if level == 0 else 3
    k = 5 if level == 0 else 1
    for s in range(stripes):
        col = dye if s % 2 == 0 else CREAM
        v, u = np.meshgrid(np.linspace(0, 1, nv + 1), np.linspace(s / stripes, (s + 1) / stripes, k + 1), indexing="ij")
        x = (u - .5) * 4.42
        dip = .06 * np.sin(np.clip((v - .33) / .67, 0, 1) * np.pi) + .045 * np.sin(np.clip(v / .33, 0, 1) * np.pi) + .03 * np.sin(u * math.pi * 6) ** 2 * np.sin(v * np.pi)
        y = np.interp(v, [0, .33, 1], [3.73, 3.4, 2.98]) - dip
        z = np.interp(v, [0, .33, 1], [-1.02, -.1, 1.42])
        dd = np.broadcast_to(np.array(col), v.shape + (4,)).copy()
        dd[..., :3] *= np.clip(.9 + .16 * fbm(np.stack([u * 8, v * 3, u * 0], -1), 3, i + 3), .6, 1.05)[..., None]
        m.grid(np.stack([x, y, z], -1), np.stack([x, v * 2.6], -1), np.clip(dd, 0, 1))
        t = np.linspace(s / stripes, (s + 1) / stripes, 9 if level == 0 else 3)
        for side, z0, y0 in ((1, 1.42, 2.98), (-1, -1.02, 3.73)):
            drop = .2 + .13 * np.sin((t * stripes - s) * np.pi)
            top = np.stack([(t - .5) * 4.42, np.full_like(t, y0), np.full_like(t, z0)], 1)
            low = top - UP * drop[:, None] + BK * side * .02 * np.sin(t * 40)[:, None]
            m.grid(np.stack([top, low]), np.stack([np.stack([top[:, 0], 0 * t], 1), np.stack([top[:, 0], drop], 1)]), shade(col, .92), n=np.broadcast_to(BK * side, (2, len(t), 3)))
    if level == 0:
        if i == 0:
            for k, (x, dyes, r) in enumerate([(-1.2, [D("c8762c", "plain"), D("d08a38", "plain")], .062), (-.4, [D("c9b04a", "plain"), D("b9a43e", "plain")], .055), (.4, [D("8f3427", "plain"), D("9d4630", "plain"), D("7f8a3a", "plain")], .056), (1.2, [D("5d4330", "bark")], .1)]):
                m.push((x, 1.2, .3), (.16, 0, 0))
                basket(m)
                fruit(m, 26 if r < .08 else 9, dyes, r, .27 if r < .08 else .22, .2)
                m.pop()
            m.push((-.8, 1.2, -.45))
            sack(m, .26, .5, 4)
            m.pop()
            m.push((.7, 1.2, -.45))
            sack(m, .24, .46, 9)
            m.pop()
            # A bunch of bananas on the post
            for k in range(9):
                a = k * .7
                t = np.linspace(0, 1, 7)
                m.sweep(np.stack([1.6 - .02 + math.cos(a) * (.05 + .07 * np.sin(t * 2.6)), 2.5 - .2 * t + .02 * (k % 3), .7 + math.sin(a) * (.05 + .07 * np.sin(t * 2.6))], 1), .018 * np.sin(np.clip(t * 1.1 + .15, 0, 1) * np.pi) + .006, D("b79a3a", "plain"), 6)
        elif i == 1:
            for k in range(5):
                x = -1.35 + k * .42
                m.beam((x, 1.215, -.4), (x + .05, 1.215, .55), .042, D("8f9196", "iron"), d=.012, bevel=.003)
                m.ring((x, 1.23, .56), (0, .4, 1), .055, .01, BRASS, 12, 5)
                m.beam((x + .053, 1.215, .56), (x + .06, 1.22, .72), .028, D("3c2a20", "leather"), bevel=.004)
            for lvl, n in ((0, 3), (1, 2), (2, 1)):
                for a in range(n):
                    for c in range(n):
                        m.ball((.95 + (a - (n - 1) / 2) * .17, 1.29 + lvl * .12, .25 + (c - (n - 1) / 2) * .17), .085, IRON, 14, 9)
            m.lathe([(0, 0), (.15, 0), (.15, .03), (.05, .07), (.05, .13), (.14, .16), (.17, .24), (.15, .26), (0, .26)], BRASS, 20, (1.35, 1.2, -.35))
            m.push((-.2, 1.2, -.55), (0, .3, 0), .5)
            crate(m)
            m.pop()
        elif i == 2:
            for k in range(8):
                x = -1.4 + k * .4
                col = [D("8d3a34", "wool"), D("c2ad84", "linen"), D("355a77", "wool"), D("5f7050", "wool"), D("a9743a", "linen"), D("6d4a63", "wool")][k % 6]
                for q in range(2 if k % 2 else 1):
                    m.tube((x, 1.3 + q * .17, -.55), (x + .02, 1.3 + q * .17, .62), .095, .095, shade(col, .95 - q * .1), 16)
                    for e, z in ((-1, -.56), (1, .63)):
                        m.ring((x + (.02 if e > 0 else 0), 1.3 + q * .17, z), BK, .05, .012, shade(col, .8), 14, 5)
            v, u = np.meshgrid(np.linspace(0, 1, 9), np.linspace(0, 1, 13), indexing="ij")
            p = np.stack([-.3 + (u - .5) * .9, 1.205 - np.clip(v - .2, 0, 1) * .75, .94 + .025 * np.sin(u * 19) * v + .012], -1)
            m.grid(p, np.stack([u * .9, v], -1), D("8d3a34", "wool"), n=None)
        else:
            m.push((-1.05, 1.2, .1), (0, .25, 0), .62)
            coffer(m)
            m.pop()
            for k in range(5):
                m.push((.0 + k * .13, 1.24, .1 + .1 * (k % 2)), (0, .2 * k, 0))
                m.tube((0, 0, -.35), (0, 0, .35), .035, .035, D("d8c69c", "linen"), 10)
                m.ring((0, 0, 0), BK, .038, .008, D("8d3a34", "linen"), 10, 4)
                m.pop()
            # Globe and spyglass
            m.lathe([(0, 0), (.13, 0), (.13, .02), (.03, .05), (.02, .12)], BRASS, 18, (1.05, 1.2, .0))
            m.ball((1.05, 1.49, 0), .16, D("9b8a5c", "leather"), 20, 14)
            m.ring((1.05, 1.49, 0), (.35, .2, 1), .185, .009, BRASS, 28, 6)
            for k, (r, a, c) in enumerate([(.036, 0, .2), (.03, .19, .36), (.024, .35, .5)]):
                m.tube((.7 + a, 1.24, .55), (.7 + c, 1.24, .55), r, r, BRASS if k % 2 else D("4b3326", "leather"), 14)
        m.push((-1.95, 0, .62), (0, .2, 0), .78)
        crate(m)
        m.pop()
        m.push((1.98, 0, .28), (0, .4, 0), .85)
        barrel(m)
        m.pop()
        m.push((1.95, 0, -.5), (0, 1, 0), 1.05)
        sack(m, .3, .62, 5)
        m.pop()
        m.push((1.6, 2.35, .86), (0, 0, 0), .62)
        lantern(m, 1, True)
        m.pop()
    return finish(m, "Stall%d%s" % (i, "_far" if level else ""), 1. if level == 0 else 0, 14, 0.)


def coffer(m, open_=False):
    """Iron-bound sea chest, 1.4 m wide."""
    rng = m.rng
    w, dd = 1.36, .76
    wood = D("6b4530", "beam")
    for s in (-1, 1):
        for k in range(3):
            m.box((0, .11 + k * .19, s * (dd / 2 - .02)), (w, .182, .04), shade(wood, rng.uniform(.85, 1.12)), bevel=.006)
            m.box((s * (w / 2 - .02), .11 + k * .19, 0), (.04, .182, dd - .08), shade(wood, rng.uniform(.85, 1.1)), bevel=.006)
        m.box((s * (w / 2 - .06), .3, 0), (.1, .62, dd + .03), IRON, bevel=.006)
        m.box((s * .28, .3, 0), (.075, .62, dd + .025), IRON, bevel=.006)
    m.box((0, .05, 0), (w - .04, .05, dd - .04), shade(wood, .7), bevel=0)
    n = 8
    t = np.linspace(0, math.pi, n + 1)
    for a, b in zip(t, t[1:]):
        p0 = vec(0, .6 + math.sin(a) * .3, math.cos(a) * (dd / 2))
        p1 = vec(0, .6 + math.sin(b) * .3, math.cos(b) * (dd / 2))
        c = (p0 + p1) / 2
        y = unit(p1 - p0)
        m.box(c, (w, np.linalg.norm(p1 - p0) - .006, .04), shade(wood, rng.uniform(.85, 1.12)), bevel=.006, basis=np.stack([RT, y, np.cross(RT, y)], 1))
    for x, ww in ((w / 2 - .06, .1), (-w / 2 + .06, .1), (.28, .075), (-.28, .075)):
        ring = np.stack([0 * t, .6 + np.sin(t) * .325, np.cos(t) * (dd / 2 + .022)], 1)
        nn = np.stack([0 * t, np.sin(t), np.cos(t)], 1)
        m.grid(np.stack([ring + RT * (x - ww / 2), ring + RT * (x + ww / 2)]), np.stack([np.stack([t, 0 * t], 1), np.stack([t, 0 * t + ww], 1)]), IRON, n=np.stack([nn, nn]))
        m.box((x, .6, dd / 2 + .012), (ww, .08, .02), IRON, bevel=.004)
    for s in (-1, 1):
        ring = np.concatenate([[vec(0, .6, dd / 2)], np.stack([0 * t, .6 + np.sin(t) * .28, np.cos(t) * (dd / 2 - .02)], 1)])
        for a, b in zip(ring[1:], ring[2:]):
            m.tri(vec(s * (w / 2 - .01), .6, 0), a + RT * s * (w / 2 - .01), b + RT * s * (w / 2 - .01), shade(wood, .9), RT * s)
        m.ring((s * (w / 2 + .03), .36, 0), RT, .08, .012, IRON, 16, 6)
    m.box((0, .56, dd / 2 + .03), (.2, .24, .04), BRASS, bevel=.01)
    m.box((0, .53, dd / 2 + .055), (.035, .06, .01), D("191512", "iron"), bevel=0)


def lamp_post():
    """Street light of the market lane, 5.5 m, arm along +x."""
    m = Part(500)
    m.lathe([(.0, -.3), (.2, -.3), (.2, .06), (.16, .1), (.16, .5), (.13, .56), (.15, .62), (.1, .7), (.085, .9), (.075, 1.), (.068, 3.1), (.09, 3.14), (.09, 3.2), (.06, 3.26), (.055, 5.1), (.085, 5.14), (.085, 5.2), (.03, 5.26), (.0, 5.27)], IRON, 14)
    m.ball((0, 5.33, 0), .085, BRASS, 14, 9)
    m.beam((0, 3.26, 0), (.8, 3.26, 0), .035, IRON, bevel=.004)
    t = np.linspace(0, 1, 14)
    m.sweep(np.stack([.05 + .62 * t ** .55, 2.78 + .46 * t ** 1.7, 0 * t], 1), .013, IRON, 6)
    m.push((.63, 2.42, 0), (0, 0, 0), .89)
    lantern(m, 1., True)
    m.pop()
    m.rope((.63, 3.25, 0), (.63, 3.18, 0), .012, IRON, 0, 2, 5)
    return finish(m, "LampPost", .5, 12, 0.)


def tower_top():
    """Gallery, bell and roof of the watchtower. y = 0 is the top of the shaft, radius 2.24."""
    m = Part(520)
    rng = m.rng
    m.lathe([(2.24, -.55), (2.5, -.3), (2.5, -.24), (2.82, .0), (2.9, .02), (2.9, .16), (0, .16)], shade(D("ab9d85", "ashlar"), .95), 40)
    for k in range(16):
        a = math.tau * k / 16
        m.push((0, 0, 0), (0, a, 0))
        m.box((0, -.32, 2.46), (.22, .42, .42), STEP, bevel=.02)
        m.pop()
    for k in range(30):
        a = math.tau * k / 30
        m.push((0, 0, 0), (0, a, 0))
        m.box((0, .185, 1.45), (.29, .05, 2.8), shade(FLOOR, rng.uniform(.8, 1.05)), bevel=0) if k % 2 == 0 else None
        m.pop()
    turned = [(.024, 0), (.04, .02), (.04, .08), (.024, .12), (.044, .3), (.05, .4), (.024, .6), (.036, .72), (.024, .78)]
    for k in range(8):
        a = math.tau * k / 8
        p = vec(math.sin(a), 0, math.cos(a)) * 2.6
        m.box(p + UP * 1.2, (.17, 2.1, .17), shade(OAK, rng.uniform(.9, 1.15)), rot=(0, a, 0), bevel=.014)
        q = vec(math.sin(a + math.tau / 8), 0, math.cos(a + math.tau / 8)) * 2.6
        for y, t in ((1.05, .1), (.3, .07), (2.2, .16)):
            m.beam(p + UP * y, q + UP * y, t, OAK, bevel=.01)
        for s, e in ((p, q), (q, p)):
            m.beam(s + UP * 1.75, s * .78 + e * .22 + UP * 2.16, .09, OAK, bevel=.008)
        for j in range(1, 8):
            m.lathe(turned, OLD, 6, p + (q - p) * j / 8 + UP * .28)
    # Eight-sided roof with real courses of tiles
    ridge, base, r0 = 5.1, 2.3, 3.45
    rows = 13
    for k in range(8):
        a0, a1 = math.tau * k / 8, math.tau * (k + 1) / 8
        d0, d1 = vec(math.sin(a0), 0, math.cos(a0)), vec(math.sin(a1), 0, math.cos(a1))
        n = unit(unit(d0 + d1) * (ridge - base) + UP * r0)
        down = unit(np.cross(np.cross(UP, n), n))
        down = down if down[1] < 0 else -down
        across_ = unit(d1 - d0)
        for r in range(rows):
            t0, t1 = r / rows, (r + 1.12) / rows
            wide = np.linalg.norm(d1 - d0) * r0 * t1
            cols = max(1, int(wide / .21))
            mid = lambda t: UP * (ridge - (ridge - base) * t) + unit(d0 + d1) * (r0 * t * math.cos(math.pi / 8))
            for c in range(cols):
                x = ((c + .5) / cols - .5) * wide
                x0 = x * t0 / max(t1, .01)
                ang = np.linspace(0, math.pi, 5)
                ring = np.cos(ang)[:, None] * across_ + np.sin(ang)[:, None] * n
                pw = wide / cols * .46
                pa, pb = mid(t0) + across_ * x0, mid(t1) + across_ * x + n * .03
                tint = shade(CLAY, rng.uniform(.7, .95))
                dy = np.empty((2, 5, 4))
                dy[0], dy[1] = shade(tint, .6), tint
                m.grid(np.stack([pa + ring * pw * .8, pb + ring * pw]), np.zeros((2, 5, 2)) + rng.random(), dy, n=np.stack([ring, ring]))
        m.tri(UP * ridge, UP * base + d0 * r0, UP * base + d1 * r0, shade(CLAY, .4), n)
        m.tri(UP * (ridge - .1), UP * (base - .06) + d0 * r0, UP * (base - .06) + d1 * r0, D("7c6650", "plank"), -n)
        m.beam(UP * (ridge + .03) + d0 * .1, UP * (base + .05) + d0 * (r0 + .02), .15, shade(CLAY, .8), bevel=.03)
        m.beam(d0 * 2.2 + UP * (base + 1.0), d0 * (r0 + .05) + UP * (base - .07), .09, OAK, bevel=0)
    m.lathe([(.32, ridge - .15), (.34, ridge + .02), (.2, ridge + .14), (.12, ridge + .3), (.16, ridge + .36), (.12, ridge + .43), (.05, ridge + .5), (.045, ridge + 3.1)], BRASS, 18)
    # Bell and lanterns
    m.beam((-2.4, 2.2, 0), (2.4, 2.2, 0), .16, OAK)
    m.lathe([(0, 2.06), (.12, 2.05), (.2, 1.95), (.23, 1.7), (.29, 1.5), (.4, 1.4), (.4, 1.36), (.34, 1.38), (.2, 1.62), (0, 1.8)], BRASS, 28)
    m.ball((0, 1.42, 0), .06, IRON, 10, 7)
    for a in (.8, 2.4, 3.9, 5.5):
        m.push((math.sin(a) * 2.3, 1.42, math.cos(a) * 2.3), (0, a, 0), .7)
        lantern(m, 1, True)
        m.pop()
    return finish(m, "TowerTop", 1.4, 14, None)


def lighthouse(level):
    """Whole light tower. y = 0 is the ground, lamp at 14.15 m."""
    m = Part(540)
    rng = m.rng
    sides = 48 if level == 0 else 14
    m.lathe([(3.16, -2.), (2.95, .6), (2.8, 1.45), (2.62, 1.55), (2.55, 1.56)], shade(STONE, .95), sides)
    y, r = 1.56, 2.53
    white, red = D("ddd3bf", "plaster"), D("a5402f", "plaster")
    for k in range(5):
        n = 5 if level == 0 else 1
        prof = [(r - .2 * j / n, y + 2.15 * j / n) for j in range(n + 1)]
        m.lathe(prof, white if k % 2 == 0 else red, sides)
        r -= .207
        y += 2.15
    if level < 2:
        for k in range(5):
            a = k * .79 + .8
            yy = 2.5 + k * 2.15
            rad = 2.53 - (yy - 1.56) / 2.15 * .207
            m.push((0, yy, 0), (0, a, 0))
            for q in ((.0, .62, .78, .14), (.0, -.6, .82, .12)):
                m.box((q[0], q[1], rad - .02), (q[2], q[3], .3), STEP, bevel=.02)
            for s in (-1, 1):
                m.box((s * .3, 0, rad - .02), (.12, 1.1, .26), STEP, bevel=.015)
            m.quad((-.25, -.55, rad + .02), (.25, -.55, rad + .02), (.25, .56, rad + .02), (-.25, .56, rad + .02), glass(rng, .8), BK, mat=GLASS)
            m.box((0, 0, rad + .04), (.04, 1.1, .03), OAK, bevel=0)
            m.box((0, .1, rad + .04), (.5, .035, .03), OAK, bevel=0)
            m.pop()
    m.lathe([(1.5, 12.2), (1.75, 12.35), (2.3, 12.66), (2.62, 12.7), (2.62, 12.88), (0, 12.88)], STEP, sides)
    m.lathe([(1.36, 12.88), (1.36, 13.12), (1.28, 13.14)], D("5a5e62", "iron"), 24 if level == 0 else 10)
    m.lathe([(1.2, 13.12), (1.2, 15.3)], (1., .84, .52, 1.), 12, smooth=False, mat=GLASS)
    for k in range(12):
        a = k * math.tau / 12
        c, s = math.cos(a), math.sin(a)
        m.beam((c * 1.22, 13.1, s * 1.22), (c * 1.22, 15.32, s * 1.22), .05, IRON, bevel=0)
        if level < 2:
            m.beam((c * 2.5, 12.88, s * 2.5), (c * 2.5, 13.86, s * 2.5), .04, IRON, bevel=0)
    if level == 0:
        for yy in (13.8, 14.55):
            m.ring((0, yy, 0), UP, 1.22, .022, IRON, 24, 6)
        # Bronze burner behind the glass
        m.lathe([(0, 13.1), (.5, 13.1), (.5, 13.2), (.1, 13.35), (.1, 13.8), (.42, 14.), (.46, 14.1), (.3, 14.08), (0, 14.0)], BRASS, 20)
    for yy in (13.86, 13.4):
        if level < 2:
            m.ring((0, yy, 0), UP, 2.5, .028, IRON, 36 if level == 0 else 12, 6)
    m.lathe([(1.98, 15.24), (2., 15.36), (1.72, 15.5), (1.2, 16.2), (.62, 17.05), (.2, 17.5), (.24, 17.56), (.12, 17.62), (.0, 17.63)], D("8f4a35", "paint"), 24 if level == 0 else 10)
    if level < 2:
        for k in range(12):
            a = k * math.tau / 12
            pts = np.array([(2.02, 15.36), (1.74, 15.52), (1.22, 16.22), (.64, 17.07), (.2, 17.54)])
            m.sweep(np.stack([pts[:, 0] * math.cos(a), pts[:, 1], pts[:, 0] * math.sin(a)], 1), .024, D("6e3827", "paint"), 5)
    m.ball((0, 17.76, 0), .17, BRASS, 16, 10)
    m.tube((0, 17.8, 0), (0, 19.6, 0), .035, .025, IRON, 8)
    door(m, 2.62, 1.1, 2.2, level, y=.75, dye=D("6b3a2c", "paint"))
    if level < 2:
        for j in range(5):
            m.box((0, .62 - j * .2, 2.95 + j * .3), (1.8, .22, .36), shade(STEP, 1 - .04 * j), bevel=.02)
    return finish(m, "Lighthouse" + ["", "_mid", "_far"][level], 1.4 if level < 2 else 0, 12, 0.)


def turret(level):
    """Round gun tower of the harbour defences, wall walk at 4.2 m."""
    m = Part(560)
    rng = m.rng
    sides = 40 if level == 0 else 12
    m.lathe([(2.8, -3.1), (2.62, -1.), (2.42, 2.2), (2.34, 3.9), (2.34, 3.98), (2.66, 4.3), (2.7, 4.32), (2.7, 4.5), (0, 4.5)], D("93897a", "masonry"), sides)
    for k in range(10):
        a = math.tau * k / 10
        m.push((0, 0, 0), (0, a, 0))
        m.box((0, 4.93, 2.36), (.92, .9, .52), shade(D("a69b86", "ashlar"), rng.uniform(.88, 1.05)), bevel=.03 if level == 0 else 0)
        m.box((0, 5.41, 2.36), (1.0, .1, .62), STEP, bevel=.02 if level == 0 else 0)
        if level == 0 and k % 2 == 0:
            m.box((0, 2.6, 2.39), (.24, 1.05, .12), D("161310", "plain"), bevel=0)
            for s in (-1, 1):
                m.box((s * .2, 2.6, 2.42), (.16, 1.25, .16), STEP, bevel=.02)
        m.pop()
    # Old bronze gun
    m.push((0, 5.02, .2), (-.07, 0, 0))
    m.sweep([(0, .2, -.75), (0, .2, -.6), (0, .2, .5), (0, .2, 1.9), (0, .2, 2.4), (0, .2, 2.52)], [.2, .33, .29, .22, .21, .25], D("4a4c50", "iron"), 20 if level == 0 else 8)
    m.ball((0, .2, -.9), .12, D("4a4c50", "iron"), 10, 7)
    if level == 0:
        for z in (-.55, .1, .8, 1.5):
            m.ring((0, .2, z), BK, .31 - .035 * z, .02, D("4a4c50", "iron"), 20, 6)
    for s in (-1, 1):
        m.box((s * .38, -.05, -.05), (.14, .42, 1.6), OAK, bevel=.02)
        for z in (-.6, .5):
            m.tube((s * .46, -.3, z), (s * .58, -.3, z), .24, .24, OLD, 16 if level == 0 else 8)
    m.pop()
    return finish(m, "Turret" + ("_far" if level else ""), 1.3 if level == 0 else 0, 12, 0.)


def crane():
    """Harbour crane with tread wheel, jib towards +z and +x."""
    m = Part(580)
    rng = m.rng
    m.lathe([(1.45, -1.5), (1.4, .3), (1.32, .5), (1.32, .62), (0, .62)], STONE, 24)
    m.lathe([(1.2, .62), (1.2, .74), (0, .74)], shade(FLOOR, .9), 24)
    mast = vec(0, 5.73, 0)
    m.tube((0, .6, 0), mast + UP * 1.1, .24, .17, OAK, 14)
    tip = mast + vec(2.62, .388, 3.8)
    fore = unit(vec(2.62, 0, 3.8))
    side = np.cross(UP, fore)
    for s in (-1, 1):
        m.beam(mast - UP * 1.36 + side * s * .2 - fore * .3, tip + side * s * .1, .17, OLD, d=.2)
        m.beam(UP * 2.1 + side * s * .2, mast - UP * 1.1 + fore * 2.9 + side * s * .15, .14, OAK)
    for k in range(5):
        t = .15 + k * .18
        m.beam(mast - UP * 1.36 * (1 - t) + (tip - mast) * t + side * .2, mast - UP * 1.36 * (1 - t) + (tip - mast) * t - side * .2, .09, OAK)
    for s in (-1, 1):
        m.rope(mast + UP * 1.05 + side * s * .05, tip + side * s * .06, .018, ROPE, .06, 6)
    m.beam(mast - UP * .9, mast + vec(-1.27, -.67, -1.71), .2, OLD)
    m.push(mast + vec(-1.35, -1.05, -1.8), (0, .6, 0))
    m.box((0, 0, 0), (.9, .8, .7), D("8d8475", "ashlar"), bevel=.03)
    m.pop()
    m.push(tip, (0, math.atan2(2.62, 3.8), 0))
    m.lathe([(0, 0)], IRON) if False else None
    m.tube((-.07, 0, 0), (.07, 0, 0), .24, .24, OAK, 20)
    m.ring((0, 0, 0), RT, .24, .03, IRON, 22, 6)
    m.pop()
    hook = tip - UP * 2.37 + fore * .24
    m.rope(tip + fore * .24, hook, .022, ROPE, 0, 3)
    m.box(hook - UP * .1, (.12, .22, .09), IRON, bevel=.02)
    t = np.linspace(-.4, 4.2, 14)
    m.sweep(np.stack([hook[0] + .1 * np.sin(t), hook[1] - .32 + .1 * np.cos(t), np.full(14, hook[2])], 1), .025, IRON, 7)
    for a in (-1, 1):
        for b in (-1, 1):
            m.rope(hook - UP * .4, hook + vec(a * .5, -.95, b * .5), .014, ROPE, 0, 2, 5)
    m.push(hook - UP * 2.05, (0, .3, 0), 1.12)
    crate(m)
    m.pop()
    # Winch with hand spokes
    m.tube((-.75, 1.82, 0), (.85, 1.82, 0), .1, .1, IRON, 10)
    m.tube((-.36, 1.82, 0), (.36, 1.82, 0), .26, .26, OLD, 18)
    for k in range(9):
        m.ring((-.3 + k * .075, 1.82, 0), RT, .285, .034, ROPE, 18, 6)
    for s in (-.78, .88):
        m.ring((s, 1.82, 0), RT, .5, .035, OAK, 24, 6)
        for k in range(8):
            a = k * math.tau / 8
            m.beam((s, 1.82, 0), (s, 1.82 + math.cos(a) * .7, math.sin(a) * .7), .045, OAK, bevel=.006)
        m.beam((s * .8, .74, -.35), (s * .8, 1.95, 0), .1, OAK)
        m.beam((s * .8, .74, .35), (s * .8, 1.95, 0), .1, OAK)
    for y in (1.12, 2.62, 3.97, 5.5):
        m.lathe([(.25 - y * .008, y), (.27 - y * .008, y + .01), (.27 - y * .008, y + .1), (.25 - y * .008, y + .11)], IRON, 16)
    return finish(m, "Crane", 1., 12, 0.)


def goods():
    m = Part(600)
    barrel(m)
    finish(m, "Barrel", .7, 20, 0.)
    m = Part(601)
    crate(m)
    finish(m, "Crate", .6, 20, 0.)
    m = Part(602)
    coffer(m)
    finish(m, "Coffer", .6, 20, 0.)
    m = Part(603)
    sack(m)
    m.push((.52, 0, .2), (0, 1, 0), .92)
    sack(m, .33, .6, 8, D("93805f", "linen"))
    m.pop()
    m.push((.24, .5, .1), (1.35, .4, 0), .9)
    sack(m, .31, .6, 12, D("a99470", "linen"))
    m.pop()
    finish(m, "Sacks", .7, 20, 0.)
    m = Part(604)
    for k in range(5):
        m.ring((0, .03 + k * .052, 0), UP, .34 - (k % 2) * .025, .03, shade(ROPE, 1 - .05 * k), 30, 7)
    for k in range(3):
        m.ring((0, .03, 0), UP, .1 + k * .07, .03, ROPE, 24, 7)
    finish(m, "Coil", .4, 20, 0.)
    m = Part(605)
    lantern(m)
    finish(m, "Lantern", .3, 12, None)
    m = Part(606, .008)
    rng = m.rng
    # Firewood bundle that can be collected
    for k, (y, z) in enumerate([(.11, -.24), (.11, -.02), (.11, .2), (.29, -.13), (.29, .09), (.46, -.02)]):
        a = vec(-.72 + rng.uniform(-.05, .05), y + rng.uniform(-.01, .01), z)
        b = vec(.7 + rng.uniform(-.06, .06), y + rng.uniform(-.01, .02), z + rng.uniform(-.04, .04))
        t = np.linspace(0, 1, 6)[:, None]
        path = a * (1 - t) + b * t + UP * .012 * np.sin(t * 5 + k) + BK * .012 * np.cos(t * 6 + k)
        r = rng.uniform(.095, .115)
        m.sweep(path, r * (1 + .05 * np.sin(np.arange(6) * 2.1 + k)), D("6a5442", "bark"), 11, False)
        for p, s in ((path[0], -1), (path[-1], 1)):
            q = np.linspace(0, math.tau, 12)
            rim = np.stack([0 * q, np.cos(q), np.sin(q)], 1)
            m.grid(np.stack([p + rim * .001, p + rim * r * 1.0]), np.stack([rim[:, 1:] * 0, rim[:, 1:] * r]), D("b2946a", "beam"), n=np.broadcast_to(RT * s, (2, 12, 3)))
    for x in (-.34, .34):
        t = np.linspace(0, math.tau, 25)
        m.sweep(np.stack([np.full(25, x), .27 + .3 * np.cos(t) * (1 - .1 * np.cos(t)), -.02 + .37 * np.sin(t) * (1 - .22 * np.cos(t))], 1), .02, ROPE, 6, False)
    finish(m, "Firewood", .5, 20, 0.)
    m = Part(607)
    # Rowing boat pulled up on the beach
    t = np.linspace(-1, 1, 23)
    for s in (-1, 1):
        rows = []
        for q in np.linspace(0, 1, 8):
            half = .74 * (1 - np.abs(t) ** 2.6) ** .75 * (np.sin(q * math.pi / 2) ** .7)
            y = .05 + .1 * np.abs(t) ** 3 + q ** 1.6 * (.52 + .24 * t ** 2)
            rows.append(np.stack([s * half, y, t * 2.05 * (1 + .04 * q)], 1))
        g = np.array(rows)
        uv = np.stack([np.broadcast_to(np.linspace(0, 1, 8)[:, None] * 1.1, (8, 23)), np.broadcast_to(t * 2.05, (8, 23))], -1)
        m.grid(g, uv, D("8b7455", "paint"), flip=s > 0)
        m.grid(g - RT * s * .035 + UP * .02, uv, D("9b7f5b", "plank"), flip=s < 0)
        m.sweep(g[-1] + UP * .015, .035, OAK, 6)
    for z in (-1.0, .05, 1.05):
        half = .74 * (1 - (abs(z) / 2.05) ** 2.6) ** .75 * .93
        m.box((0, .44, z), (half * 2, .035, .26), shade(FLOOR, 1.05), bevel=.008)
    for s in (-1, 1):
        m.tube((s * .3, .5, -1.4), (s * .42, .52, 1.3), .024, .024, D("a98a60", "beam"), 8)
        m.box((s * .43, .52, 1.6), (.14, .02, .62), D("a98a60", "beam"), bevel=.006)
    finish(m, "Rowboat", .8, 16, 0.)
    m = Part(608)
    # Hand cart
    for k in range(5):
        m.box(((k - 2) * .2, .62, 0), (.19, .035, 1.7), shade(FLOOR, m.rng.uniform(.82, 1.08)), bevel=.006)
    for s in (-1, 1):
        m.box((s * .5, .8, 0), (.035, .34, 1.7), OLD, bevel=.008)
        m.beam((s * .42, .58, -.8), (s * .36, .74, 1.9), .06, OAK, bevel=.01)
        m.ring((s * .62, .46, -.15), RT, .43, .035, OAK, 30, 8)
        m.ring((s * .62, .46, -.15), RT, .465, .02, IRON, 30, 6)
        m.tube((s * .55, .46, -.15), (s * .7, .46, -.15), .08, .07, OAK, 14)
        for k in range(10):
            a = k * math.tau / 10
            m.beam((s * .62, .46, -.15), (s * .62, .46 + math.cos(a) * .42, -.15 + math.sin(a) * .42), .034, OLD, bevel=.005)
        m.beam((s * .3, 0, .82), (s * .34, .6, .74), .05, OAK, bevel=.008)
    m.tube((-.7, .46, -.15), (.7, .46, -.15), .03, .03, IRON, 10)
    m.box((0, .8, -.84), (1., .34, .035), OLD, bevel=.008)
    m.push((-.18, .65, -.35), (0, .5, 0), .9)
    sack(m, .3, .56, 3)
    m.pop()
    m.push((.24, .65, .2), (0, 1.4, 0), .5)
    crate(m)
    m.pop()
    finish(m, "Cart", .8, 16, 0.)
    m = Part(609)
    # Draw well with roof
    m.lathe([(.98, -.4), (.96, .72), (.99, .76), (.99, .86), (.72, .86), (.72, -.2), (0, -.2)], D("958b7b", "masonry"), 28)
    for s in (-1, 1):
        m.box((s * .84, 1.6, 0), (.13, 1.6, .13), OAK, bevel=.014)
        n = vec(0, .75, s * .66)
        for r in range(6):
            a, b = r / 6, (r + 1.12) / 6
            m.quad((-1.15, 2.95 - .72 * a, s * .82 * a), (1.15, 2.95 - .72 * a, s * .82 * a), (1.15, 2.98 - .72 * b, s * .84 * b), (-1.15, 2.98 - .72 * b, s * .84 * b), shade(D("7c6b58", "shakes"), 1 - .03 * r), n)
        m.quad((-1.15, 2.9, 0), (1.15, 2.9, 0), (1.15, 2.2, s * .82), (-1.15, 2.2, s * .82), D("6a5440", "plank"), -n)
        for x in (-.84, .84):
            m.beam((x, 2.86, 0), (x, 2.22, s * .74), .08, OAK, bevel=.008)
    m.beam((-.9, 2.86, 0), (.9, 2.86, 0), .1, OAK)
    m.tube((-.98, 1.75, 0), (.98, 1.75, 0), .085, .085, OLD, 14)
    for k in range(8):
        m.ring((-.2 + k * .055, 1.75, 0), RT, .1, .024, ROPE, 14, 6)
    m.sweep([(.98, 1.75, 0), (1.12, 1.75, 0), (1.14, 1.72, 0), (1.14, 1.45, 0), (1.17, 1.42, 0), (1.36, 1.42, 0)], .018, IRON, 7)
    m.rope((0, 1.66, .02), (0, 1.12, .02), .016, ROPE, 0, 2)
    m.lathe([(0, .84), (.13, .84), (.165, 1.1), (.15, 1.1), (.12, .87), (0, .87)], OLD, 16, (0, 0, .02))
    m.ring((0, 1.1, .02), BK, .155, .009, IRON, 20, 5)
    finish(m, "Well", 1., 16, 0.)
    m = Part(610)
    # Fence bay, 2.1 m along +z
    for z in (0,):
        m.box((0, .42, z), (.13, 1.26, .13), OAK, bevel=.016)
        m.lathe([(.09, 0), (.1, .03), (.0, .12)], OAK, 4, (0, 1.05, z), smooth=False, phase=math.pi / 4)
    for y, t in ((.72, .11), (.34, .09)):
        m.beam((0, y, 0), (.02, y + .02, 2.1), t, OLD, d=.05, bevel=.01)
    finish(m, "Fence", .5, 16, 0.)


def main():
    fresh()
    names = wanted()
    jobs = []
    for i in range(12):
        for level in range(3):
            jobs.append(("House%d%s" % (i, ["", "_mid", "_far"][level]), lambda i=i, level=level: house(i, level)))
    for i in range(4):
        for level in range(2):
            jobs.append(("Stall%d%s" % (i, "_far" if level else ""), lambda i=i, level=level: stall(i, level)))
    jobs += [("LampPost", lamp_post), ("TowerTop", tower_top), ("Crane", crane), ("Goods", goods)]
    jobs += [("Lighthouse%d" % k, lambda k=k: lighthouse(k)) for k in range(3)]
    jobs += [("Turret%d" % k, lambda k=k: turret(k)) for k in range(2)]
    for name, job in jobs:
        if not names or name in names:
            job()
    if not names:
        export("town")
    else:
        export("trial", False)


if __name__ == "__main__":
    main()
