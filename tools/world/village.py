"""Blender 5.3 • works of the home village: ten buildings that grow in three grades, plus the empty building lot.

blender -b --factory-startup --python-exit-code 1 -P tools/world/village.py [-- part names]
Works<i> is grade one. Works<i>b and Works<i>c only hold what grades two and three add, so the game stacks them.
Front faces +z. Works 0-2 stand on small lots (collision radius 1.6 m), the others on house lots (2.85 m).
"""
import math
import sys
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *
from town import (AWNING, BOARD, BRASS, BRICK, CLAY, CREAM, FLOOR, IRON, LIT, OAK, OLD, PINE, ROPE, SHAKE, STEP, STONE, TILE, TRIM, WALL,
                  balcony, barrel, basket, crate, door, flowers, fruit, gable, glass, lantern, roof, sack, wall, window)

TAGS = ["", "_mid", "_far"]
GUN = D("4a4c50", "iron")
DARK = D("1a1512", "plain")
FISH = [D("9fb0b8", "scales"), D("7f97a3", "scales"), D("c0a58a", "scales")]


def put(m, fn, at, turn=0., scale=1., *args, **kw):
    m.push(at, (0, turn, 0), scale)
    fn(m, *args, **kw)
    m.pop()


def plinth(m, w, d, level, seed, top=.48, dye=STONE):
    """Field stones reaching into the slope."""
    if level:
        m.box((0, (top - 1.66) / 2, 0), (w * 2.17, top + 1.66, d * 2.18), shade(dye, .9), bevel=0)
        return
    for out, half, deep in ((BK, w, d), (-BK, w, d), (RT, d, w), (-RT, d, w)):
        along = unit(np.cross(UP, out))
        u = np.linspace(-1, 1, 15)
        y = np.array([-1.66, -.9, -.45, 0., top - .18, top - .04, top])
        gx, gy = np.meshgrid(u, y)
        grow = np.where(gy > top - .02, 1.0, 1.085)
        p = along * (gx * half * grow)[..., None] + UP * gy[..., None] + out * (deep * grow)[..., None]
        p = p + out * (fbm(p * 2.1, 3, seed)[..., None] * .025 * (np.abs(gx) < .99)[..., None])
        m.grid(p, np.stack([gx * half + deep, -gy], -1), shade(dye, .9), n=np.where((gy > top - .03)[..., None], unit(UP + out), out))
    m.box((0, top - .04, 0), (w * 2, .06, d * 2), FLOOR, bevel=0)


def shell(m, w, d, y0, h, level, skins, front=(), sides=(), back=(), seed=0):
    """Four walls with openings and a dark room behind them. Openings: (centre along the wall, y low, width, height)."""
    if level > 1:
        m.box((0, (y0 + h) / 2, 0), (w * 2, h - y0, d * 2), skins, bevel=0)
        return
    cells = .2 if level == 0 else 2.
    rough = .014 if level == 0 else 0.
    wall(m, (-w, 0, d), RT, 2 * w, y0, h, list(front), skins, BK, cells, seed=seed, rough=rough)
    wall(m, (w, 0, -d), -RT, 2 * w, y0, h, list(back), skins, -BK, cells, seed=seed + 20, rough=rough)
    for s in (-1, 1):
        wall(m, (s * w, 0, s * d), (0, 0, -s), 2 * d, y0, h, list(sides), skins, RT * s, cells, seed=seed + 40 + s, rough=rough)
    m.box((0, (y0 + h) / 2, 0), (w * 2 - .5, h - y0 - .1, d * 2 - .5), DARK, bevel=0)


def panes(m, w, d, level, front=(), sides=(), shutters=True, bars=(1, 2)):
    lift = .02 if level > 1 else 0
    for c, y, ww, hh in front:
        window(m, (c - w, y, d + lift), RT, BK, ww, hh, m.rng, level, shutters, bars)
    for s in (-1, 1):
        for c, y, ww, hh in sides:
            window(m, (s * (w + lift), y, s * (d - c)), (0, 0, -s), RT * s, ww, hh, m.rng, level, shutters, bars)


def posts(m, w, d, y0, h, level, dye=OAK, t=.19):
    b = .013 if level == 0 else 0
    for x in (-1, 1):
        for z in (-1, 1):
            m.box((x * (w - t / 2 + .03), (y0 + h) / 2, z * (d - t / 2 + .03)), (t, h - y0, t), shade(dye, m.rng.uniform(.85, 1.1)), bevel=b)
    for y in (y0 + .08, h - .08):
        for s in (-1, 1):
            m.box((s * (w - .03), y, 0), (.15, .18, d * 2 - .1), dye, bevel=b)
            m.box((0, y, s * (d - .03)), (w * 2 - .1, .18, .15), dye, bevel=b)


def quoins(m, w, d, y0, h, level):
    if level:
        return
    for sx in (-1, 1):
        for sz in (-1, 1):
            for k in range(int((h - y0) / .3)):
                a = .42 if k % 2 else .26
                m.box((sx * (w - a / 2 + .03), y0 + .15 + k * .3, sz * (d - (.68 - a) / 2 + .03)), (a, .285, .68 - a), shade(STEP, m.rng.uniform(.82, 1.05)), bevel=.012)


def steps(m, d, level, y=.33, count=3, wide=1.72):
    if level > 1:
        return
    for j in range(count):
        m.box((0, y - j * .185, d + .3 + j * .31), (wide + j * .1, .2, .36), shade(STEP, 1 - j * .05), bevel=.02 if level == 0 else 0)


def low_roof(m, w, d, h, level, flat=.72, shingled=False):
    """The gable roof of the houses, pressed down for smaller buildings. The eaves stay at h."""
    m.push((0, h, 0), (0, 0, 0), (1, flat, 1))
    roof(m, 2 if shingled else 1, w, d, 0., level, m.rng)
    for s in (-1, 1):
        if level > 1:
            m.tri((-w * 1.15, 0, s * d), (w * 1.15, 0, s * d), (0, 1.88, s * d), WALL, BK * s)
        else:
            gable(m, w, d, 0., s, BOARD if shingled else WALL, 60 + s)
    m.pop()


def pyramid(m, w, h, rise, level, over=.38, dye=TILE):
    """Hipped roof in courses."""
    rows = 9 if level == 0 else 1
    r = w + over
    for k in range(4):
        m.push((0, 0, 0), (0, k * math.pi / 2, 0))
        slope = math.hypot(r, rise)
        n = unit(vec(0, r, rise))
        for j in range(rows):
            a, b = j / rows, min(1., (j + 1.1) / rows)
            ya, yb = h + rise * (1 - a), h + rise * (1 - b)
            lift = .035 if rows > 1 else 0
            p = [(-r * a, ya, r * a), (r * a, ya, r * a), (r * b, yb + lift, r * b + lift), (-r * b, yb + lift, r * b + lift)]
            m.quad(*p, shade(dye, m.rng.uniform(.86, 1.02) if rows > 1 else .94), n, [(-r * a, a * slope), (r * a, a * slope), (r * b, b * slope), (-r * b, b * slope)])
            if rows > 1:
                m.quad(p[3], p[2], vec(*p[2]) - UP * .05, vec(*p[3]) - UP * .05, shade(dye, .5), BK)
        m.quad((-r, h - .03, r), (r, h - .03, r), (0, h - .02, 0), (0, h - .02, 0), D("7c6650", "plank"), -UP)
        if level < 2:
            m.beam((r, h + .03, r), (0, h + rise + .05, 0), .1, shade(CLAY, .75), bevel=0)
            m.box((0, h - .02, r - .02), (r * 2, .12, .06), OAK, bevel=0)
        m.pop()


def cannon(m, length=1.5, sides=18):
    """Gun on a sea carriage, muzzle towards +z."""
    m.sweep([(0, .52, -.62), (0, .52, -.5), (0, .52, .2), (0, .52, length - .75), (0, .52, length - .4), (0, .52, length - .34)], [.12, .2, .175, .13, .125, .155], GUN, sides)
    m.ball((0, .52, -.7), .075, GUN, 9, 6)
    if sides > 10:
        for z in (-.4, 0., .4):
            m.ring((0, .52, z), BK, .19 - .05 * (z + .4), .014, GUN, 18, 5)
        m.tube((0, .52, length - .345), (0, .52, length - .33), .085, .085, DARK, 12)
    for s in (-1, 1):
        m.box((s * .19, .34, -.12), (.09, .3, 1.), shade(OAK, 1.05), bevel=.014 if sides > 10 else 0)
        for z in (-.46, .24):
            m.tube((s * .25, .15, z), (s * .34, .15, z), .15, .15, OLD, 14 if sides > 10 else 7)


def shot(m, n=3, r=.105):
    """Pyramid of cannon balls."""
    for layer in range(n):
        k = n - layer
        for a in range(k):
            for b in range(k):
                m.ball(((a - (k - 1) / 2) * r * 2, r + layer * r * 1.42, (b - (k - 1) / 2) * r * 2), r, shade(GUN, m.rng.uniform(.8, 1.1)), 10, 7)


def log(m, a, b, r):
    m.tube(a, b, r, r * .94, shade(D("6d5642", "bark"), m.rng.uniform(.8, 1.1)), 12, top=D("b08f66", "beam"))


def planks(m, at, long, count, layers, turn=0.):
    m.push(at, (0, turn, 0))
    for j in range(layers):
        for k in range(count):
            m.box(((k - (count - 1) / 2) * .27 + m.rng.uniform(-.015, .015), .05 + j * .085, m.rng.uniform(-.06, .06)), (.25, .062, long), shade(PINE, m.rng.uniform(.82, 1.14)), bevel=.006)
        for z in (-long * .34, long * .34):
            m.box((0, .008 + j * .085, z), (count * .27, .022, .07), OLD, bevel=0)
    m.pop()


def banner(m, at, h, wide, drop, dye=AWNING, sign=1):
    """Pole with a flying cloth."""
    x, y, z = at
    m.tube((x, y, z), (x, y + h, z), .045, .03, OAK, 9)
    m.ball((x, y + h + .05, z), .065, BRASS, 10, 7)

    def cloth(u, v):
        return x + sign * (.03 + u * wide), y + h - .08 - v * drop * (1 - .28 * u) - .1 * u, z + .09 * u * np.sin(u * 7. + v * 1.3)
    for s in (0, 1):
        m.sheet(cloth, 14, 5, (wide, drop), shade(dye, .96), flip=bool(s))


def hull(t, s, beam, deep, sheer):
    """Point of a small ship's hull: t -1…1 from stern to bow, s 0…1 from keel to rail."""
    full = np.clip(1 - np.abs(t) ** 2.6, 0, 1) ** .62
    full = np.where(t < 0, .42 + .58 * full, full)
    x = beam * full * np.sin(s * math.pi / 2) ** .72
    y = deep * (1 - np.cos(s * math.pi / 2)) ** 1.05 + sheer * t * t * (.35 + .65 * s)
    return x, y


# ------------------------------------------------------------------ small lots
def store(m, g, level):
    """Storehouse with loading door and hoist."""
    w, d, h = 1.45, 1.4, 2.75
    if g == 1:
        plinth(m, w, d, level, 1, .4)
        shell(m, w, d, .4, h, level, BOARD, [(w, .42, 1.42, 1.85)], [(d, 1.35, .62, .72)], seed=1)
        panes(m, w, d, level, (), [(d, 1.35, .62, .72)])
        if level < 2:
            posts(m, w, d, .4, h, level)
        for s in (-1, 1):
            door(m, d, .66, 1.72, level, x=s * .35, y=.42, planks=4)
        steps(m, d, level, .22, 2, 1.6)
        low_roof(m, w, d, h, level, .74, True)
        if level < 2:
            m.beam((0, h + 1.05, d - .2), (0, h + 1.05, d + 1.05), .15, OAK, d=.18)
            m.tube((-.06, h + .93, d + .92), (.06, h + .93, d + .92), .13, .13, OLD, 14)
            m.rope((0, h + .85, d + 1.03), (0, 2.75, d + 1.03), .014, ROPE, 0, 2)
            m.box((0, h + .55, d + .02), (.72, .8, .06), shade(TRIM, .8), bevel=.01)
            m.push((0, 2.05, d + 1.03), (0, .5, 0), .62)
            crate(m) if level == 0 else m.box((0, .47, 0), (.94, .94, .94), PINE, bevel=0)
            m.pop()
            for a in (-1, 1):
                m.rope((0, 2.86, d + 1.03), (a * .2, 2.64, d + 1.03 + a * .2), .01, ROPE, 0, 2, 5)
    if g == 2 and level < 2:
        put(m, crate, (-1.35, 0., 1.95), .3, .78)
        put(m, crate, (-1.32, .78, 1.93), -.2, .6)
        put(m, barrel, (1.42, 0., 1.92), 0., .84)
        put(m, sack, (1.3, 0., 2.42), .6)
    if g == 3 and level < 2:
        # Leaning side store with its own roof and the merchant's mark on the ridge.
        for z in (-1.1, .9):
            m.box((-2.15, .85, z), (.14, 2.1, .14), OAK)
        m.quad((-1.45, 2.3, -1.4), (-1.45, 2.3, 1.2), (-2.45, 1.82, 1.2), (-2.45, 1.82, -1.4), SHAKE, UP)
        m.quad((-1.45, 2.24, -1.4), (-1.45, 2.24, 1.2), (-2.45, 1.76, 1.2), (-2.45, 1.76, -1.4), D("6d5642", "plank"), -UP)
        for k, z in enumerate((-.8, -.05, .62)):
            put(m, barrel, (-1.85, 0., z), k, .8)
            if k < 2:
                put(m, barrel, (-1.85, .88, z + .35), k + 1., .68)
        m.tube((0, h + 1.35, 0), (0, h + 2.35, 0), .03, .02, IRON, 8)
        m.box((0, h + 2.1, .1), (.03, .03, .9), BRASS, bevel=.004)
        m.tri((0, h + 2.1, .82), (0, h + 2.26, .5), (0, h + 1.94, .5), BRASS, RT)
        m.tri((0, h + 2.1, .82), (0, h + 2.26, .5), (0, h + 1.94, .5), BRASS, -RT)
        m.ball((0, h + 2.38, 0), .06, BRASS, 10, 7)


def market(m, g, level):
    """Open hall on stone pillars with counters full of goods."""
    w, d, h = 1.5, 1.42, 2.55
    if g == 1:
        plinth(m, w, d, level, 2, .2, D("a09482", "masonry"))
        for x in (-1, 1):
            for z in (-1, 0, 1):
                m.lathe([(.2, .18), (.2, .34), (.15, .4), (.135, h - .3), (.2, h - .2), (.2, h - .06)], STEP, [14, 7, 5][level], (x * (w - .16), 0, z * (d - .16)))
        for s in (-1, 1):
            m.box((s * (w - .16), h + .02, 0), (.24, .2, d * 2), OAK, bevel=.014 if level == 0 else 0)
            m.box((0, h + .02, s * (d - .16)), (w * 2, .2, .24), OAK, bevel=.014 if level == 0 else 0)
        low_roof(m, w, d, h + .1, level, .66)
        if level < 2:
            for x in (-.72, .72):
                m.box((x, .55, .5), (.62, .72, 1.3), shade(PINE, .9), bevel=.012)
                m.box((x, .94, .5), (.72, .06, 1.4), OLD, bevel=.012)
            m.box((0, .6, -.95), (2.3, .82, .5), shade(PINE, .84), bevel=.012)
            m.box((0, 1.03, -.95), (2.4, .06, .6), OLD, bevel=.012)
        if level == 0:
            for x, z, dyes in ((-.72, .85, ["c9782f", "d08a3a"]), (-.72, .2, ["8f2f2a", "a03a30"]), (.72, .85, ["6f8a3a", "87a046"]), (.72, .2, ["d9b23c", "e0c050"])):
                m.push((x, .97, z))
                basket(m, .27, .2)
                fruit(m, 16, [D(q, "plain") for q in dyes], .062, .19, .17)
                m.pop()
            for k in range(5):
                m.lathe([(0, 0), (.07, 0), (.1, .1), (.08, .22), (.045, .28), (.05, .32), (0, .32)], shade(D("9a5e48", "plain"), .8 + .08 * k), 12, (-.9 + k * .42, 1.06, -.95))
    if g == 2 and level < 2:
        # Striped awnings on both sides.
        for s in (-1, 1):
            for k in range(7):
                z0, z1 = -d + k * d * 2 / 7, -d + (k + 1) * d * 2 / 7
                dye = AWNING if k % 2 else CREAM
                m.quad((s * w, h - .12, z0), (s * w, h - .12, z1), (s * (w + .86), h - .62, z1), (s * (w + .86), h - .62, z0), dye, UP)
                m.quad((s * w, h - .13, z0), (s * w, h - .13, z1), (s * (w + .86), h - .63, z1), (s * (w + .86), h - .63, z0), shade(dye, .7), -UP)
                m.tri((s * (w + .86), h - .62, z0), (s * (w + .86), h - .62, z1), (s * (w + .86), h - .8, (z0 + z1) / 2), dye, RT * s)
            for z in (-d + .06, d - .06):
                m.beam((s * (w + .82), 0, z), (s * (w + .82), h - .64, z), .06, OAK)
        put(m, crate, (-1.95, 0, .7), .2, .62)
        put(m, sack, (-1.95, 0, -.1), .2)
        put(m, sack, (1.95, 0, .75), 1.2, 1., .34, .62, 3)
        put(m, barrel, (1.95, 0, -.2), 0., .72)
    if g == 3:
        # Bell turret on the ridge.
        y = h + 1.2
        m.box((0, y + .1, 0), (.86, .5, .86), BOARD, bevel=.012 if level == 0 else 0)
        for x in (-1, 1):
            for z in (-1, 1):
                m.box((x * .34, y + .72, z * .34), (.1, .8, .1), OAK, bevel=.01 if level == 0 else 0)
        m.push((0, 0, 0))
        pyramid(m, .42, y + 1.1, .72, min(level, 1), .16, SHAKE)
        m.pop()
        if level < 2:
            m.lathe([(0, .34), (.07, .34), (.12, .27), (.15, .1), (.2, 0), (.185, 0), (.1, .24), (0, .28)], BRASS, 18, (0, y + .55, 0))
            m.tube((0, y + 1.8, 0), (0, y + 2.3, 0), .022, .015, IRON, 7)
            m.ball((0, y + 2.32, 0), .06, BRASS, 10, 7)


def foundry(m, g, level):
    """Brick foundry with open furnace mouth and tall stack."""
    w, d, h = 1.45, 1.4, 2.6
    if g == 1:
        plinth(m, w, d, level, 3, .35)
        shell(m, w, d, .35, h, level, BRICK, [(w, .38, 1.5, 1.5)], [(d, 1.4, .6, .7)], seed=3)
        panes(m, w, d, level, (), [(d, 1.4, .6, .7)], False)
        if level < 2:
            quoins(m, w, d, .35, h, level)
            # Furnace mouth glowing inside the arch.
            m.quad((-.62, .4, d - .2), (.62, .4, d - .2), (.62, 1.75, d - .2), (-.62, 1.75, d - .2), DARK, BK)
            for r, k in ((.52, .45), (.36, .8), (.2, 1.)):
                ring = np.linspace(0, math.pi, 13)
                c = vec(0, .62, d + .03 + (1 - r) * .03)
                pts = c + np.stack([np.cos(ring) * r, np.sin(ring) * r * 1.5, 0 * ring], 1)
                for a, b in zip(pts, pts[1:]):
                    m.tri(c, a, b, D(["6e2a14", "d2541c", "ffb347"][[.45, .8, 1.].index(k)], "plain"), BK)
            for k in range(9):
                a = math.pi * k / 8
                m.push((math.cos(a) * .82, 1.1 + math.sin(a) * .85, d + .02), (0, 0, a - math.pi / 2))
                m.box((0, 0, 0), (.3, .3, .2), shade(STEP, m.rng.uniform(.8, 1.05)), bevel=.018 if level == 0 else 0)
                m.pop()
            for s in (-1, 1):
                m.box((s * .84, .72, d + .02), (.3, .76, .2), STEP, bevel=.018 if level == 0 else 0)
            # Casting bed with a fresh barrel.
            m.box((0, .2, d + .62), (1.3, .3, .72), D("6b5138", "earth"), bevel=.03)
            m.tube((-.5, .38, d + .62), (.5, .38, d + .62), .13, .1, D("c85a28", "iron"), 12)
        else:
            m.quad((-.5, .45, d + .03), (.5, .45, d + .03), (.5, 1.4, d + .03), (-.5, 1.4, d + .03), D("d2541c", "plain"), BK)
        low_roof(m, w, d, h, level, .6)
        m.box((.72, h + 1.05, -.62), (.86, 3.2, .86), shade(BRICK, .92), bevel=.014 if level == 0 else 0)
        m.box((.72, h + 2.62, -.62), (1.02, .16, 1.02), STEP, bevel=.014 if level == 0 else 0)
        m.lathe([(.3, 0), (.26, .34), (.2, .34), (.2, .1), (0, .1)], shade(CLAY, .6), 12 if level == 0 else 6, (.72, h + 2.7, -.62))
        if level < 2:
            for y in (h + 1.6, h + 2.1):
                m.box((.72, y, -.62), (.9, .06, .9), IRON, bevel=0)
    if g == 2 and level < 2:
        put(m, shot, (-1.45, 0., 1.92), .2)
        put(m, cannon, (1.62, 0., 1.35), -.25, .92, 1.5, 18 if level == 0 else 8)
    if g == 3:
        m.box((-.78, h + .62, -.62), (.7, 2.4, .7), shade(BRICK, .86), bevel=.014 if level == 0 else 0)
        m.box((-.78, h + 1.84, -.62), (.84, .14, .84), STEP, bevel=.014 if level == 0 else 0)
        m.lathe([(.25, 0), (.21, .28), (.16, .28), (.16, .1), (0, .1)], shade(CLAY, .6), 12 if level == 0 else 6, (-.78, h + 1.9, -.62))
        if level < 2:
            put(m, cannon, (-1.7, 0., .55), .3, .92, 1.5, 18 if level == 0 else 8)
            put(m, shot, (1.4, 0., 2.35), .5, 1., 2)
            # Crane arm for the heavy moulds.
            m.beam((-1.3, .3, d + .1), (-1.3, 2.75, d + .1), .13, OAK)
            m.beam((-1.3, 2.68, d), (-1.3, 2.68, d + 1.15), .11, OAK)
            m.beam((-1.3, 1.9, d + .12), (-1.3, 2.6, d + .8), .08, OAK)
            m.rope((-1.3, 2.62, d + 1.05), (-1.3, 1.6, d + 1.05), .015, IRON, 0, 2)
            m.ring((-1.3, 1.52, d + 1.05), RT, .08, .018, IRON, 14, 5)


# ------------------------------------------------------------------ house lots
def slipway(m, g, level):
    """Shipyard hall: timber arches, vaulted roof and a hull on the stocks."""
    w, d, h = 2.25, 2.3, 2.35
    R, rise = w * 1.1, 1.75
    arc = np.linspace(0, math.pi, [15, 9, 6][level])

    def curve(r=1., drop=0.):
        return np.stack([-np.cos(arc) * R * r, h + np.sin(arc) * rise * r - drop], 1)
    if g == 1:
        plinth(m, w, d, level, 4, .2)
        b = .014 if level == 0 else 0
        frames = np.linspace(-d + .1, d - .1, 5 if level == 0 else (4 if level == 1 else 2))
        for z in frames:
            for s in (-1, 1):
                m.box((s * (w - .06), h / 2 + .1, z), (.2, h - .1, .2), shade(OAK, m.rng.uniform(.85, 1.1)), bevel=b)
            if level < 2:
                q = curve(.95, .02)
                for a, c in zip(q, q[1:]):
                    m.beam((a[0], a[1], z), (c[0], c[1], z), .15, OAK, d=.13, bevel=0)
                m.beam((-w + .06, h - .05, z), (w - .06, h - .05, z), .13, OAK, bevel=b)
        # Roof skin, outside in shingle courses.
        q = curve()
        z0, z1 = -d - .32, d + .42
        run = 0.
        for a, c in zip(q, q[1:]):
            n = unit(vec(a[1] - c[1], c[0] - a[0], 0))
            step = math.hypot(*(c - a))
            m.quad((a[0], a[1], z0), (a[0], a[1], z1), (c[0], c[1], z1), (c[0], c[1], z0), shade(SHAKE, m.rng.uniform(.86, 1.)), n, [(z0, run), (z1, run), (z1, run + step), (z0, run + step)])
            m.quad((a[0], a[1] - .07, z0), (a[0], a[1] - .07, z1), (c[0], c[1] - .07, z1), (c[0], c[1] - .07, z0), D("7c6650", "plank"), -n)
            for z, s in ((z0, -1), (z1, 1)):
                m.quad((a[0], a[1] - .1, z), (c[0], c[1] - .1, z), (c[0], c[1] + .03, z), (a[0], a[1] + .03, z), OAK, BK * s)
            run += step
        # Back wall and half-height sides.
        q = curve(.97)
        for a, c in zip(q, q[1:]):
            m.quad((a[0], .2, -d + .05), (c[0], .2, -d + .05), (c[0], c[1], -d + .05), (a[0], a[1], -d + .05), shade(BOARD, .9), BK)
            m.quad((a[0], .2, -d), (c[0], .2, -d), (c[0], c[1], -d), (a[0], a[1], -d), BOARD, -BK)
        for s in (-1, 1):
            m.box((s * (w - .02), .72, 0), (.08, 1.05, d * 2 - .1), BOARD, bevel=0)
        # The ship on the stocks: keel, ribs, first strakes.
        m.push((0, .62, .12))
        beam, deep, long = 1.05, 1.0, 1.95
        t = np.linspace(-1, 1, 13 if level == 0 else 7)
        s = np.linspace(0, 1, 8 if level == 0 else 5)
        if level < 2:
            for z in (-1.1, 0, 1.1):
                m.box((0, -.24, z), (.7, .36, .22), OLD, bevel=b)
            m.box((0, .02, 0), (.13, .2, long * 2), OAK, bevel=b)
            for k in t:
                if abs(k) > .97:
                    continue
                x, y = hull(np.array(k), s, beam, deep, .3)
                for e in (-1, 1):
                    m.sweep(np.stack([x * e, y + .1, np.full(len(s), k * long)], 1), .045, shade(PINE, m.rng.uniform(.85, 1.1)), 6)
        lower = .5
        for e in (-1, 1):
            for f in (False, True):
                m.sheet(lambda u, v, e=e: (hull(u * 2 - 1, v * lower, beam, deep, .3)[0] * e * 1.03, hull(u * 2 - 1, v * lower, beam, deep, .3)[1] + .1, (u * 2 - 1) * long), 16 if level == 0 else 8, 6 if level == 0 else 3, (long * 2, 1.), D("a07c56", "plank"), flip=f)
        m.beam((0, 0, long - .02), (0, 1.62, long + .16), .12, OAK, bevel=b)
        m.beam((0, 0, -long + .02), (0, 1.35, -long - .04), .12, OAK, bevel=b)
        m.pop()
    if g == 2 and level < 2:
        # Upper strakes, a deck and seasoned timber.
        m.push((0, .62, .12))
        for e in (-1, 1):
            for f in (False, True):
                m.sheet(lambda u, v, e=e: (hull(u * 2 - 1, .5 + v * .5, 1.05, 1., .3)[0] * e * 1.03, hull(u * 2 - 1, .5 + v * .5, 1.05, 1., .3)[1] + .1, (u * 2 - 1) * 1.95), 16, 5, (3.9, .8), D("8f6a47", "plank"), flip=f)
            z = np.linspace(-1, 1, 15)
            x, y = hull(z, np.ones(15), 1.05, 1., .3)
            m.sweep(np.stack([x * e * 1.05, y + .13, z * 1.95], 1), .05, shade(TRIM, .9), 6)
        m.pop()
        planks(m, (w + .5, 0, -.5), 2.6, 3, 5)
        put(m, barrel, (-w - .45, 0, 1.4), 0., .8)
    if g == 3:
        # Sheer legs with tackle and the yard's flag.
        top = vec(0, 5.6, d + .55)
        for s in (-1, 1):
            m.beam((s * 2.35, 0, d + .35), top + RT * s * .08, .16, OAK, bevel=.014 if level == 0 else 0)
        m.beam((-1.05, 3.1, d + .46), (1.05, 3.1, d + .46), .11, OAK, bevel=0)
        if level < 2:
            m.box(top - UP * .16, (.3, .3, .24), IRON, bevel=.02)
            m.rope(top - UP * .3, top - UP * 2.35, .02, ROPE, 0, 2)
            m.box(top - UP * 2.45, (.16, .26, .14), OLD, bevel=.03)
            m.ring(top - UP * 2.68, RT, .1, .022, IRON, 16, 6)
            banner(m, (0, h + rise - .1, -d + .4), 1.9, 1.25, .8)
            planks(m, (-w - .5, 0, -.8), 2.2, 3, 3)


def crewhouse(m, g, level):
    """Seamen's house: long gallery, hammocks and washing line."""
    w, d, h = 2.2, 2.05, 4.35
    fw = [(w - 1.35, 1.2, .8, 1.02), (w + 1.35, 1.2, .8, 1.02)]
    up = [(w - 1.45, 3.35, .72, .78), (w, 3.12, .82, 1.1), (w + 1.45, 3.35, .72, .78)]
    sides = [(d - .95, 1.25, .72, .95), (d + .95, 1.25, .72, .95), (d - .95, 3.2, .7, .82), (d + .95, 3.2, .7, .82)]
    if g == 1:
        plinth(m, w, d, level, 5)
        shell(m, w, d, .46, h, level, BOARD, [(w, .46, 1.18, 2.0)] + fw + up, sides, seed=5)
        panes(m, w, d, level, fw + up, sides)
        if level < 2:
            posts(m, w, d, .46, h, level)
            m.box((0, 2.62, 0), (w * 2 + .1, .2, d * 2 + .1), OAK, bevel=.012 if level == 0 else 0)
        door(m, d, 1.02, 2.06, level)
        steps(m, d, level)
        low_roof(m, w, d, h, level, .72, True)
        if level == 0:
            m.beam((-.86, 2.18, d), (-.86, 2.18, d + .26), .022, IRON, bevel=0)
            put(m, lantern, (-.86, 1.72, d + .24), 0., .5, 1., True)
    if g == 2:
        balcony(m, w, d, level, m.rng)
        if level < 2:
            # Washing line and hammock between two spars.
            for z in (-1.5, 1.35):
                m.beam((w + 1.0, 0, z), (w + 1.0, 2.25, z), .1, OAK)
            m.rope((w + 1.0, 2.15, -1.5), (w + 1.0, 2.15, 1.35), .01, ROPE, .1, 8, 5)
            for k, dye in enumerate((CREAM, D("a5402f", "linen"), D("4f6f86", "linen"), CREAM)):
                z0 = -1.2 + k * .62
                for f in (False, True):
                    m.sheet(lambda u, v: (w + 1.0 + .03 * np.sin(v * 3 + u * 5), 2.07 - v * .72, z0 + u * .46), 5, 6, (.46, .72), dye, flip=f)
            for s in (-1, 1):
                m.box((s * 1.5, .42, d + .72), (1.25, .07, .32), OLD, bevel=.012)
                for x in (-.48, .48):
                    m.box((s * 1.5 + x, .2, d + .72), (.08, .4, .26), OAK, bevel=.01)
    if g == 3:
        # Bell on a post, lookout on the ridge.
        y = h + 1.32
        m.box((0, y + .22, 0), (1.5, .1, 1.5), FLOOR, bevel=0)
        for x in (-1, 1):
            for z in (-1, 1):
                m.box((x * .68, y + .3, z * .68), (.1, 1.3, .1), OAK, bevel=.01 if level == 0 else 0)
        for s in (-1, 1):
            m.box((s * .68, y + .92, 0), (.07, .08, 1.4), OAK, bevel=0)
            m.box((0, y + .92, s * .68), (1.4, .08, .07), OAK, bevel=0)
        if level < 2:
            banner(m, (0, y + .2, 0), 2.2, 1.3, .85)
            m.box((-1.5, 1.05, d + 1.5), (.13, 2.1, .13), OAK, bevel=.014)
            m.beam((-1.5, 2.02, d + 1.5), (-1.0, 2.02, d + 1.5), .09, OAK)
            m.lathe([(0, .3), (.06, .3), (.11, .24), (.14, .09), (.19, 0), (.175, 0), (.09, .22), (0, .25)], BRASS, 18, (-1.06, 1.66, d + 1.5))
            put(m, barrel, (1.95, 0, d + .55), 0., .84)


def blade(m, at, r, level):
    """Circular saw standing in the x = 0 plane."""
    n = 26 if level == 0 else 12
    steel = D("a9aeb2", "iron")
    c = vec(*at)
    a = np.linspace(0, math.tau, n + 1)
    for s in (-1, 1):
        for k in range(n):
            p, q = (c + (BK * math.cos(t) + UP * math.sin(t)) * r * .93 + RT * .012 * s for t in (a[k], a[k + 1]))
            tip = c + (BK * math.cos(a[k + 1]) + UP * math.sin(a[k + 1])) * r * 1.05 + RT * .012 * s
            m.tri(c + RT * .012 * s, p, q, steel, RT * s)
            m.tri(p, tip, q, shade(steel, 1.15), RT * s)
    m.tube(c - RT * .16, c + RT * .16, .09, .09, IRON, 12)


def sawmill(m, g, level):
    """Open mill shed with saw, log carriage and timber, later driven by the wind."""
    w, d, h = 2.2, 2.05, 2.7
    if g == 1:
        plinth(m, w, d, level, 6, .2)
        b = .014 if level == 0 else 0
        for x in (-1, 1):
            for z in (-1, 0, 1):
                m.box((x * (w - .1), h / 2 + .1, z * (d - .1)), (.2, h - .2, .2), shade(OAK, m.rng.uniform(.85, 1.1)), bevel=b)
                if level < 2 and z:
                    m.beam((x * (w - .1), h - .85, z * (d - .1)), (x * (w - .1), h - .1, z * (d - .85)), .1, OAK, bevel=0)
        for s in (-1, 1):
            m.box((s * (w - .1), h, 0), (.2, .2, d * 2), OAK, bevel=b)
            m.box((0, h, s * (d - .1)), (w * 2, .2, .2), OAK, bevel=b)
        m.box((0, 1.2, -d + .06), (w * 2 - .2, 2., .08), BOARD, bevel=0)
        low_roof(m, w, d, h + .08, level, .74, True)
        if level < 2:
            # Saw bench, half cut log, sawdust.
            m.box((0, .78, .1), (1.0, .1, 3.2), OLD, bevel=b)
            for x in (-.42, .42):
                for z in (-1.3, .1, 1.45):
                    m.box((x, .48, z), (.12, .58, .12), OAK, bevel=b)
            blade(m, (.02, .86, -.25), .55, level)
            log(m, (0, 1.05, .1), (0, 1.05, 1.95), .22)
            m.box((-.13, .95, -1.1), (.2, .2, 1.3), PINE, bevel=.006)
            m.box((.15, .95, -1.1), (.2, .2, 1.3), PINE, bevel=.006)
            m.ball((.1, .2, -.4), (.75, .3, .6), D("cfa970", "sand"), 14, 8)
            m.ring((w - .55, 1.35, -.25), RT, .5, .05, OAK, 24, 6)
            m.tube((.1, .86, -.25), (w - .5, 1.35, -.25), .035, .035, IRON, 8)
            for k in range(6):
                a = k * math.pi / 3
                m.beam((w - .55, 1.35, -.25), (w - .55, 1.35 + math.sin(a) * .48, -.25 + math.cos(a) * .48), .05, OAK, bevel=0)
        for r in range(3 if level < 2 else 1):
            for k in range(3 - r):
                log(m, (-w - .32 - k * .44 - r * .22, .2 + r * .37, -1.2), (-w - .3 - k * .44 - r * .22, .2 + r * .37, 1.0), .21)
    if g == 2 and level < 2:
        planks(m, (w + .55, 0, -.55), 2.5, 3, 7)
        planks(m, (w + .5, 0, 1.75), 1.5, 3, 4, .12)
        planks(m, (-1.35, .2, .55), 1.9, 2, 5)
        m.push((1.3, .2, 1.25), (0, .4, 0))
        m.box((0, .3, 0), (.7, .12, .7), OLD, bevel=.012)
        m.tube((0, .0, 0), (0, .3, 0), .24, .22, D("6d5642", "bark"), 12)
        m.beam((.1, .4, 0), (.5, .95, .1), .035, OLD, bevel=0)
        m.box((.06, .42, 0), (.24, .1, .03), IRON, bevel=.006)
        m.pop()
    if g == 3:
        # Wind drive: boarded tower on the ridge with four sails.
        y = h + .9
        for k in range(4):
            m.push((0, 0, -.35), (0, k * math.pi / 2, 0))
            m.quad((-.85, y - .5, .85), (.85, y - .5, .85), (.6, y + 1.75, .6), (-.6, y + 1.75, .6), shade(BOARD, .95), BK)
            m.beam((.85, y - .5, .85), (.6, y + 1.75, .6), .1, OAK, bevel=0)
            m.pop()
        m.push((0, 0, -.35))
        pyramid(m, .6, y + 1.72, .8, min(level, 1), .16, SHAKE)
        m.pop()
        hub = vec(0, y + 1.25, .72)
        m.tube(hub - BK * .8, hub + BK * .14, .11, .09, OAK, 10)
        for k in range(4):
            a = math.pi / 4 + k * math.pi / 2
            r = vec(math.cos(a), math.sin(a), 0)
            q = vec(-math.sin(a), math.cos(a), 0)
            m.beam(hub, hub + r * 2.35, .085, OAK, bevel=0)
            c = hub + BK * .03
            m.quad(c + r * .5, c + r * 2.3, c + r * 2.3 + q * .52, c + r * .5 + q * .52, CREAM, BK)
            m.quad(c + r * .5, c + r * 2.3, c + r * 2.3 + q * .52, c + r * .5 + q * .52, shade(CREAM, .8), -BK)
            if level < 2:
                for t in np.linspace(.5, 2.3, 6):
                    m.beam(hub + BK * .05 + r * t, hub + BK * .05 + r * t + q * .54, .03, OLD, bevel=0)
                m.beam(hub + BK * .05 + r * .5 + q * .53, hub + BK * .05 + r * 2.3 + q * .53, .035, OLD, bevel=0)


def fish(m, at, s=1., dye=FISH[0], hang=True):
    """One fish, head down when hanging."""
    m.push(at, (0, m.rng.uniform(-.5, .5), 0), s)
    v = np.linspace(0, 1, 9)
    girth = np.interp(v, [0, .12, .35, .7, .86, 1.], [.012, .035, .06, .03, .016, .012])
    path = np.stack([0 * v, -v * .42, 0 * v], 1) if hang else np.stack([v * .42 - .21, 0 * v + .05, 0 * v], 1)
    m.sweep(path[::-1] if hang else path, girth, dye, 8, flat=.5)
    if hang:
        m.tri((0, -.02, 0), (.0, .1, .08), (.0, .1, -.08), shade(dye, .8), RT)
        m.tri((0, -.02, 0), (.0, .1, .08), (.0, .1, -.08), shade(dye, .8), -RT)
    m.pop()


def net(m, a, b, drop, cell=.16):
    """Fishing net hanging between two points."""
    a, b = vec(*a), vec(*b)
    n = max(3, int(np.linalg.norm(b - a) / cell))
    k = max(2, int(drop / cell))

    def at(i, j):
        t = i / n
        return a * (1 - t) + b * t - UP * (j / k * drop * (1 - .22 * math.sin(math.pi * t)) + .28 * math.sin(math.pi * t))
    for i in range(n + 1):
        for j in range(k):
            for e in (-1, 1):
                if 0 <= i + e <= n:
                    m.beam(at(i, j), at(i + e, j + 1), .011, D("8d7a58", "rope"), bevel=0)
    m.sweep(np.stack([at(i, 0) for i in range(n + 1)]), .018, ROPE, 5)
    for i in range(0, n + 1, 2):
        m.ball(at(i, 0), .05, D("b8552f", "paint"), 8, 6)


def fishery(m, g, level):
    """Fisherman's hut with drying racks, nets and an upturned dinghy."""
    w, d, h = 1.95, 1.8, 2.55
    fw = [(w - 1.15, 1.2, .66, .8), (w + 1.15, 1.2, .66, .8)]
    sides = [(d, 1.2, .8, .85)]
    if g == 1:
        plinth(m, w, d, level, 7, .4)
        shell(m, w, d, .4, h, level, BOARD, [(w, .42, 1.06, 1.85)] + fw, sides, seed=7)
        panes(m, w, d, level, fw, sides)
        if level < 2:
            posts(m, w, d, .4, h, level)
        door(m, d, .92, 1.9, level, y=.14)
        steps(m, d, level, .24, 2, 1.5)
        low_roof(m, w, d, h, level, .8, True)
        if level < 2:
            # Dinghy, keel up, against the side wall.
            m.push((-w - .72, .82, -.1), (0, 0, math.pi + .1), .72)
            for f in (False, True):
                for e in (-1, 1):
                    m.sheet(lambda u, v, e=e: (hull(u * 2 - 1, v, .72, .62, .16)[0] * e, hull(u * 2 - 1, v, .72, .62, .16)[1], (u * 2 - 1) * 1.7), 14 if level == 0 else 8, 6, (3.4, 1.1), D("4f7a80", "paint") if not f else D("8f7150", "plank"), flip=f)
            m.box((0, -.02, 0), (.07, .09, 3.3), OAK, bevel=.01)
            m.pop()
            for z in (-.9, .75):
                m.box((-w - .72, .16, z), (1.1, .16, .14), OLD, bevel=.01)
        if level == 0:
            net(m, (.62, 2.5, d + .1), (1.95, 2.4, d + .12), .95)
            put(m, basket, (1.55, 0, d + .62), 0., 1., .3, .3)
            for k in range(7):
                fish(m, (1.55 + m.rng.uniform(-.1, .1), .22 + k * .02, d + .62 + m.rng.uniform(-.14, .14)), .9, FISH[k % 3], False)
    if g == 2 and level < 2:
        # Rack with the catch drying in the wind.
        x = w + .85
        for z in (-1.4, 1.3):
            for s in (-1, 1):
                m.beam((x + s * .42, 0, z), (x, 2.05, z), .085, OAK)
        for y, off in ((1.95, 0.), (1.45, -.2), (1.45, .2)):
            m.beam((x + off, y, -1.5), (x + off, y, 1.4), .05, OLD)
            for k in range(9 if level == 0 else 5):
                fish(m, (x + off, y - .08, -1.2 + k * (2.4 / (8 if level == 0 else 4))), 1., FISH[k % 3])
        put(m, barrel, (-w - .1, 0, d + .45), 0., .74)
    if g == 3:
        # Smokehouse chimney, big net and floats.
        m.box((.95, h + 1.35, -.75), (.72, 2.5, .72), STONE, bevel=.02 if level == 0 else 0)
        m.box((.95, h + 2.62, -.75), (.9, .12, .9), STEP, bevel=.014 if level == 0 else 0)
        if level < 2:
            for s in (-1, 1):
                m.box((.95 + s * .3, h + 2.85, -.75), (.1, .36, .6), STONE, bevel=0)
            m.box((.95, h + 3.06, -.75), (.95, .08, .85), STEP, bevel=.01)
            for x in (-2.35, -.72):
                m.beam((x, 0, d + 1.0), (x, 2.3, d + 1.0), .09, OAK)
            net(m, (-2.35, 2.2, d + 1.0), (-.72, 2.2, d + 1.0), 1.35, .19 if level else .15)
            put(m, basket, (-1.2, 0, d + .5), 0., 1.1, .3, .3)
            m.sweep([(0, h + 1.5, d + .42), (0, h + 1.5, d + .5)], .3, BRASS, 6) if False else None


def customs(m, g, level):
    """Customs tower of dressed stone with hipped roof and clock."""
    w, d, h = 1.75, 1.75, 5.1
    ash = D("a69b86", "ashlar")
    fw = [(w - 1.02, 1.3, .55, .95), (w + 1.02, 1.3, .55, .95)]
    up = [(w - .72, 3.0, .66, 1.05), (w + .72, 3.0, .66, 1.05)]
    sides = [(d - .72, 1.3, .6, .95), (d + .72, 1.3, .6, .95), (d, 3.0, .8, 1.05)]
    if g == 1:
        plinth(m, w, d, level, 8)
        shell(m, w, d, .46, h, level, ash, [(w, .46, 1.14, 2.0)] + fw + up, sides, [(w, 3., .7, 1.)], seed=8)
        panes(m, w, d, level, fw + up, sides, False)
        door(m, d, 1.02, 2.06, level)
        steps(m, d, level)
        b = .014 if level == 0 else 0
        for y, t in ((2.55, .2), (h - .02, .26)):
            m.box((0, y, 0), (w * 2 + .2, t, d * 2 + .2), STEP, bevel=b)
        if level < 2:
            quoins(m, w, d, .46, h, level)
            # Arms above the door: scales in brass.
            m.box((0, 2.86, d + .05), (.62, .5, .08), shade(TRIM, .8), bevel=.02)
            m.box((0, 2.98, d + .11), (.4, .025, .02), BRASS, bevel=0)
            m.box((0, 2.86, d + .11), (.025, .3, .02), BRASS, bevel=0)
            for s in (-1, 1):
                m.tube((s * .18, 2.8, d + .1), (s * .18, 2.8, d + .125), .07, .07, BRASS, 12)
        pyramid(m, w, h + .1, 1.7, level)
        m.ball((0, h + 1.92, 0), .13, BRASS, 12, 8)
    if g == 2 and level < 2:
        # Awning with weighing table, strongboxes and sentry box.
        for k in range(8):
            x0, x1 = -w + k * w / 4, -w + (k + 1) * w / 4
            dye = AWNING if k % 2 else CREAM
            for s, n in ((0, UP), (.02, -UP)):
                m.quad((x0, 2.72 - s, d + .05), (x1, 2.72 - s, d + .05), (x1, 2.38 - s, d + 1.05), (x0, 2.38 - s, d + 1.05), shade(dye, 1. if s == 0 else .7), n)
            m.tri((x0, 2.38, d + 1.05), (x1, 2.38, d + 1.05), ((x0 + x1) / 2, 2.2, d + 1.05), dye, BK)
        for s in (-1, 1):
            m.beam((s * (w - .06), 0, d + 1.0), (s * (w - .06), 2.38, d + 1.0), .07, OAK)
        m.box((1.3, .78, d + .55), (.8, .06, .5), OLD, bevel=.01)
        for x in (.98, 1.62):
            m.box((x, .4, d + .55), (.07, .76, .4), OAK, bevel=.01)
        m.lathe([(.12, 0), (.12, .03), (.02, .05), (.015, .4), (0, .4)], BRASS, 12, (1.3, .81, d + .55))
        m.box((1.3, 1.2, d + .55), (.5, .02, .02), BRASS, bevel=0)
        for s in (-1, 1):
            m.rope((1.3 + s * .24, 1.2, d + .55), (1.3 + s * .24, .98, d + .55), .005, BRASS, 0, 2, 4)
            m.lathe([(0, 0), (.08, .01), (.1, .04), (.095, .04), (0, .02)], BRASS, 14, (1.3 + s * .24, .95, d + .55))
        put(m, crate, (-1.35, 0, d + .5), .2, .7)
        for k in range(9):
            m.tube((-1.5 + (k % 3) * .16, .73 + (k // 3) * .024, d + .45), (-1.5 + (k % 3) * .16, .752 + (k // 3) * .024, d + .45), .06, .06, BRASS, 12)
    if g == 3:
        # Lantern room with clock on top of the roof.
        y = h + 1.05
        m.box((0, y + .5, 0), (1.34, 1.3, 1.34), ash, bevel=.02 if level == 0 else 0)
        m.box((0, y + 1.18, 0), (1.56, .14, 1.56), STEP, bevel=.014 if level == 0 else 0)
        for k in range(4):
            m.push((0, y + .55, 0), (0, k * math.pi / 2, 0))
            m.tube((0, 0, .66), (0, 0, .7), .44, .44, D("ece2c8", "plaster"), 24 if level == 0 else 10)
            if level < 2:
                m.ring((0, 0, .7), BK, .45, .035, BRASS, 28 if level == 0 else 12, 6)
                m.beam((0, 0, .715), (.0, .3, .715), .03, IRON, bevel=0)
                m.beam((0, 0, .715), (.18, -.1, .715), .035, IRON, bevel=0)
                for q in range(12):
                    a = q * math.pi / 6
                    m.box((math.cos(a) * .37, math.sin(a) * .37, .705), (.03, .03, .01), IRON, bevel=0)
            m.pop()
        pyramid(m, .67, y + 1.24, .9, min(level, 1), .2)
        if level < 2:
            banner(m, (0, y + 2.0, 0), 1.4, 1.05, .66)


def bastion(m, g, level):
    """Round gun tower with a gate, later armed."""
    sides = [44, 16, 10][level]
    b = .025 if level == 0 else 0
    if g == 1:
        m.lathe([(2.75, -1.9), (2.62, 0.), (2.42, 1.6), (2.36, 3.2), (2.36, 3.3), (2.62, 3.6), (2.66, 3.62), (2.66, 3.8), (0, 3.8)], D("93897a", "masonry"), sides)
        for k in range(11):
            m.push((0, 0, 0), (0, math.tau * (k + .5) / 11, 0))
            m.box((0, 4.17, 2.36), (.84, .8, .46), shade(D("a69b86", "ashlar"), m.rng.uniform(.88, 1.05)), bevel=b)
            if level < 2:
                m.box((0, 4.6, 2.36), (.92, .09, .56), STEP, bevel=.015 if level == 0 else 0)
            m.pop()
        if level < 2:
            m.box((0, 1.12, 2.42), (1.5, 2.3, .42), STEP, bevel=b)
            for k in range(7):
                a = math.pi * k / 6
                m.push((math.cos(a) * .66, 2.12 + math.sin(a) * .5, 2.48), (0, 0, a - math.pi / 2))
                m.box((0, 0, 0), (.36, .32, .44), shade(STEP, m.rng.uniform(.85, 1.05)), bevel=b)
                m.pop()
            for k in range(3):
                m.push((0, 0, 0), (0, math.pi * (.5 + k * .5), 0))
                m.box((0, 2.0, 2.42), (.2, .95, .14), DARK, bevel=0)
                for s in (-1, 1):
                    m.box((s * .19, 2.0, 2.44), (.16, 1.15, .18), STEP, bevel=b)
                m.pop()
        door(m, 2.7, 1.02, 1.95, level, y=.06, dye=D("6b4630", "paint"))
        steps(m, 2.6, level, .02, 1, 1.5)
    if g == 2 and level < 2:
        put(m, cannon, (0, 3.8, 1.15), 0., 1.25, 1.75, 18 if level == 0 else 8)
        put(m, shot, (-1.05, 3.8, .7), .4, 1.1)
        put(m, shot, (1.35, 0., 3.05), .2, 1.1)
        for s in (-1, 1):
            m.beam((s * .95, 2.3, 2.6), (s * .95, 2.3, 2.95), .03, IRON, bevel=0)
            put(m, lantern, (s * .95, 1.82, 2.93), 0., .52, 1., True)
    if g == 2 and level == 2:
        m.beam((0, 4.45, .6), (0, 4.45, 3.1), .3, GUN, bevel=0)
    if g == 3:
        # Watch turret with cap and two more guns.
        m.lathe([(.95, 3.8), (.95, 5.6), (1.12, 5.8), (1.12, 5.95)], D("93897a", "masonry"), max(8, sides // 2), (0, 0, -1.05))
        m.lathe([(1.3, 5.9), (1.28, 5.98), (.7, 6.7), (.12, 7.3), (0, 7.32)], shade(TILE, .95), max(8, sides // 2), (0, 0, -1.05))
        if level < 2:
            m.box((0, 4.85, -.12), (.4, .95, .1), DARK, bevel=0)
            m.box((0, 5.4, -.1), (.62, .14, .16), STEP, bevel=.015)
            for s in (-1, 1):
                put(m, cannon, (s * 1.0, 3.8, .35), s * 1.15, 1.1, 1.7, 18 if level == 0 else 8)
            banner(m, (0, 7.25, -1.05), 1.8, 1.5, .95)


def manor(m, g, level):
    """Captain's house: pillared porch, balcony, hipped roof."""
    w, d, h = 2.25, 2.0, 5.15
    fw = [(w - 1.45, 1.2, .8, 1.25), (w + 1.45, 1.2, .8, 1.25)]
    up = [(w - 1.45, 3.4, .8, 1.2), (w + 1.45, 3.4, .8, 1.2)]
    sides = [(d - .9, 1.2, .76, 1.2), (d + .9, 1.2, .76, 1.2), (d - .9, 3.4, .76, 1.15), (d + .9, 3.4, .76, 1.15)]
    b = .014 if level == 0 else 0
    if g == 1:
        plinth(m, w, d, level, 9)
        shell(m, w, d, .46, h, level, WALL, [(w, .46, 1.2, 2.02), (w, 3.12, 1.0, 1.75)] + fw + up, sides, [(w, 3.3, .8, 1.1)], seed=9)
        panes(m, w, d, level, fw + up, sides, True, (1, 3))
        window(m, (0, 3.12, d + (.02 if level > 1 else 0)), RT, BK, 1.0, 1.75, m.rng, level, False, (1, 3), False)
        door(m, d, 1.04, 2.1, level)
        for y, t in ((2.86, .16), (h - .04, .28)):
            m.box((0, y, 0), (w * 2 + .16, t, d * 2 + .16), STEP, bevel=b)
        if level < 2:
            quoins(m, w, d, .46, h, level)
        # Porch: four columns carry the balcony.
        m.box((0, .1, d + .6), (2.9, .74, 1.2), STEP, bevel=b)
        for x in (-1.25, 1.25):
            for z in (d + .22, d + 1.05):
                m.lathe([(.17, .46), (.17, .54), (.12, .6), (.13, 1.3), (.105, 2.52), (.16, 2.62), (.17, 2.72)], D("e6dcc6", "plaster"), [16, 8, 5][level], (x, 0, z))
        m.box((0, 2.82, d + .62), (2.95, .2, 1.24), STEP, bevel=b)
        if level < 2:
            m.box((0, 3.72, d + 1.16), (2.85, .08, .1), STEP, bevel=.01)
            for s in (-1, 1):
                m.box((s * 1.38, 3.72, d + .64), (.1, .08, 1.0), STEP, bevel=.01)
                m.box((s * 1.38, 3.32, d + 1.16), (.16, .84, .16), STEP, bevel=.015)
            turned = [(.05, 0), (.05, .05), (.03, .09), (.06, .24), (.06, .32), (.028, .5), (.028, .58), (.05, .66), (.05, .74)]
            for k in range(11 if level == 0 else 6):
                x = -1.2 + 2.4 * k / (10 if level == 0 else 5)
                m.lathe(turned, D("e6dcc6", "plaster"), 9 if level == 0 else 5, (x, 2.93, d + 1.16))
            for s in (-1, 1):
                for k in range(4 if level == 0 else 2):
                    m.lathe(turned, D("e6dcc6", "plaster"), 9 if level == 0 else 5, (s * 1.38, 2.93, d + .24 + k * (.24 if level == 0 else .45)))
            for j in range(2):
                m.box((0, .16 - j * .18, d + 1.38 + j * .3), (2.2 + j * .1, .2, .34), shade(STEP, 1 - j * .05), bevel=.02 if level == 0 else 0)
        m.push((0, 0, 0), (0, 0, 0), (w / d, 1, 1))
        pyramid(m, d, h + .08, 1.75, level)
        m.pop()
        for s in (-1, 1):
            m.box((s * 1.35, h + 1.35, -.5), (.5, 1.75, .5), BRICK, bevel=b)
            m.box((s * 1.35, h + 2.24, -.5), (.62, .1, .62), STEP, bevel=b)
    if g == 2 and level < 2:
        # Front garden: hedges, planters, lanterns.
        for s in (-1, 1):
            m.push((s * 1.95, 0, d + .55))
            for k in range(16 if level == 0 else 6):
                m.ball((m.rng.uniform(-.34, .34), m.rng.uniform(.2, .55), m.rng.uniform(-.34, .5)), m.rng.uniform(.18, .27), shade(D("4c6b2f", "moss"), m.rng.uniform(.75, 1.15)), 9, 6)
            m.pop()
            if level == 0:
                flowers(m, (s * 1.45, 3.28, d), RT, BK, .9, m.rng)
                flowers(m, (s * .95, 3.02, d + 1.14), RT, BK, .7, m.rng)
            m.box((s * 1.3, .52, d + 1.72), (.26, 1.1, .26), STEP, bevel=.02)
            put(m, lantern, (s * 1.3, 1.07, d + 1.72), 0., .62)
    if g == 3:
        # Lookout room with glass on all sides and a golden ship as weather vane.
        y = h + 1.0
        m.box((0, y + .22, 0), (1.7, .6, 1.5), WALL, bevel=b)
        for k in range(4):
            deep, half = (.75, .85) if k % 2 == 0 else (.85, .75)
            m.push((0, y + .52, 0), (0, k * math.pi / 2, 0))
            m.quad((-half, 0, deep - .06), (half, 0, deep - .06), (half, .78, deep - .06), (-half, .78, deep - .06), glass(m.rng, .8), BK, mat=GLASS)
            for x in np.linspace(-half + .04, half - .04, 5 if level == 0 else 3):
                m.box((x, .39, deep - .03), (.07, .8, .08), TRIM, bevel=0)
            m.pop()
        m.box((0, y + 1.34, 0), (1.84, .1, 1.64), STEP, bevel=b)
        m.push((0, 0, 0), (0, 0, 0), (1.12, 1, 1))
        pyramid(m, .76, y + 1.38, .7, min(level, 1), .2)
        m.pop()
        if level < 2:
            c = vec(0, y + 2.75, 0)
            m.tube(c - UP * .75, c, .025, .02, IRON, 8)
            for f in (False, True):
                for e in (-1, 1):
                    m.sheet(lambda u, v, e=e: ((u * 2 - 1) * .5, c[1] + hull(u * 2 - 1, v, .12, .17, .06)[1], hull(u * 2 - 1, v, .12, .17, .06)[0] * e), 10, 4, (1., .3), BRASS, flip=f)
            m.tube(c + UP * .1, c + UP * .72, .015, .01, BRASS, 6)
            for x, t in ((-.02, .5), (.0, .5)):
                m.tri(c + vec(x, .2, 0), c + vec(x, .68, 0), c + vec(.36 if x == 0 else -.32, .22, 0), BRASS, BK)
                m.tri(c + vec(x, .2, 0), c + vec(x, .68, 0), c + vec(.36 if x == 0 else -.32, .22, 0), BRASS, -BK)


def plot(m, level):
    """Staked out building lot, 4 m wide."""
    w = 2.0
    if level < 2:
        m.sheet(lambda u, v: ((u * 2 - 1) * w, .03 + .05 * fbm(np.stack([u * 5, v * 5, 0 * u], -1), 3, 4) + 0 * u, (v * 2 - 1) * w), 14, 14, (4., 4.), D("6b5138", "earth"), flip=True)
    m.box((0, -.72, 0), (w * 2, 1.46, w * 2), D("6b5138", "earth"), bevel=0)
    for s in (-1, 1):
        for k in range(8 if level == 0 else 1):
            n = 8 if level == 0 else 1
            t = (k + .5) / n * 2 - 1
            long = w * 2 / n - (.02 if level == 0 else 0)
            m.box((s * w, .08, t * w), (.3, .34 + m.rng.uniform(-.04, .04), long), shade(STONE, m.rng.uniform(.82, 1.05)), bevel=.03 if level == 0 else 0)
            if s < 0 or abs(t) > .3:
                m.box((t * w, .08, s * w), (long, .34 + m.rng.uniform(-.04, .04), .3), shade(STONE, m.rng.uniform(.82, 1.05)), bevel=.03 if level == 0 else 0)
    if level > 1:
        return
    for x in (-1, 1):
        for z in (-1, 1):
            m.beam((x * (w - .1), 0, z * (w - .1)), (x * (w - .1), 1.0 + .55 * (z < 0), z * (w - .1)), .12, OAK, bevel=.012 if level == 0 else 0)
    for a, b in (((-1, -1), (1, -1)), ((-1, -1), (-1, 1)), ((1, -1), (1, 1))):
        m.rope((a[0] * (w - .1), .82, a[1] * (w - .1)), (b[0] * (w - .1), .82, b[1] * (w - .1)), .012, ROPE, .1, 6, 5)
    planks(m, (-.75, .06, -.5), 2.0, 3, 4, .1)
    for k in range(3):
        log(m, (.55 + k * .32, .2, -1.25), (.6 + k * .32, .2, .35), .15)
    put(m, sack, (1.2, .06, 1.0), .3)
    # Board with a hammer.
    m.beam((-1.15, 0, 1.35), (-1.15, 1.5, 1.35), .1, OAK)
    m.box((-1.15, 1.32, 1.42), (.95, .62, .06), shade(PINE, 1.05), bevel=.014)
    m.beam((-1.32, 1.14, 1.47), (-1.02, 1.42, 1.47), .05, OLD, bevel=.008, d=.03)
    m.push((-1.0, 1.44, 1.47), (0, 0, -.82))
    m.box((0, 0, 0), (.14, .26, .05), IRON, bevel=.012)
    m.pop()


WORKS = [store, market, foundry, slipway, crewhouse, sawmill, fishery, customs, bastion, manor]


def job(i, g, level):
    m = Part(700 + i * 10 + g, .012)
    WORKS[i](m, g, level)
    if not m.pos:
        return
    finish(m, "Works%d%s%s" % (i, ["", "b", "c"][g - 1], TAGS[level]), 1.3 if level < 2 else 0, 14 if level == 0 else 8, -.02)


def main():
    fresh()
    names = wanted()
    for i in range(len(WORKS)):
        for g in (1, 2, 3):
            for level in range(3):
                name = "Works%d%s%s" % (i, ["", "b", "c"][g - 1], TAGS[level])
                if not names or name in names or "Works%d" % i in names:
                    job(i, g, level)
    for level in range(3):
        if not names or "Plot" in names:
            m = Part(690, .012)
            plot(m, level)
            finish(m, "Plot" + TAGS[level], 1. if level < 2 else 0, 12, 0.)
    export("village" if not names else "trial", not names)


if __name__ == "__main__":
    main()
