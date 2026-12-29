"""Blender 5.3 • the taproom of the inns: open roof, gallery over the bar, stairs, hearth, stage, tables and all the small things.

blender -b --factory-startup --python-exit-code 1 -P tools/world/tavern.py [-- part names]
Floor plan: tables, seats, blocks and heights are read from SimTaproom.cs, so the model always fits the rules of the server.
TavernHall is everything that stands still, TavernGlow flames and lantern glass, TavernPane the window panes, TavernWheel and
TavernWheelGlow a chandelier, TavernGull the golden gull of Sonnenkai. Front (the street door) faces +z. Dye 1 is the plaster, dye 3 the cloth.
"""
import math
import re
import sys
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *
from town import BRASS, CREAM, IRON, OAK, OLD, PINE, ROPE, STEP, STONE, barrel, basket, crate, sack
from village import DARK, banner, fish, hull, net, put

PLAN = (ROOT / "Unity/Tides/Assets/Game/Code/SimTaproom.cs").read_text(encoding="utf-8")


def number(name):
    return float(re.search(r"\b%s=(-?[\d.]+)" % name, PLAN)[1])


def entries(name, kind):
    text = re.search(r"\b%s=(.*?);" % name, PLAN)[1]
    return [tuple(float(v) for v in q.split(",")) for q in re.findall(kind + r"\((-?[\d.]+(?:,-?[\d.]+)*)\)", text)]


HX, HZ = entries("HALF", "Vec2")[0]
WALL_H, RIDGE, LOFT = number("CEILING"), number("RIDGE"), number("LOFT")
BLOCKS, TABLES = entries("BLOCKS", "Box2"), entries("TABLES", "Vec2")
SEAT_R = number("SEAT_R")
STOOLS = [tuple(float(v) for v in q.split(",")) for q in re.findall(r"A\(([\d.,]+)\)", re.search(r"\bSTOOLS=A\((.*?)\);", PLAN)[1])]
CASK, CASK_SEAT, CASK_R = entries("CASK", "Vec2")[0], number("CASK_SEAT"), number("CASK_R")
DANCE, CHAIR, DRUMS = entries("DANCE", "Vec2")[0], entries("ARMCHAIR", "Vec2")[0], entries("DRUMS", "Vec2")[0]
PODIUM, PODIUM_H = entries("PODIUM", "Box2")[0], number("PODIUM_H")
GALLERY = entries("GALLERY", "Box2")[0]
EDGE = GALLERY[1] + GALLERY[3]

BEAM = D("4a3425", "beam")
BLACK = D("33241a", "beam")
BOARDS = D("8a6642", "beam")
PANEL = D("6b4a30", "beam")
RICH = D("7c4a2a", "beam")
PLASTER = D("ffffff", "plaster", 1)
CLOTH = D("ffffff", "wool", 3)
VELVET = D("7d1f22", "wool")
FELT = D("2c5a40", "wool")
GOLD = D("e0a93c", "brass")
HIDE = D("6a3a22", "leather")
WAX = D("ece0bd")
STEEL = D("a9aeb2", "iron")
SOOT = D("1d1714", "brick")
PAPER = D("d6bf90", "linen")
CLAYPOT = D("9a5a3c", "plaster")
FLAME = [(1., .60, .24, 0.), (1., .89, .63, 0.)]
LIGHT = (1., .76, .39, 0.)
WINDOWS = [(-5.2, HZ, 0.), (4.4, HZ, 0.), (HX, 1.35, math.pi / 2)]
TRUSSES = (-5.4, -.2, 5.0)


class Room:
    """hall: solid things. glow: everything that shines. pane: window glass."""

    def __init__(self, seed):
        self.hall, self.glow, self.pane = Part(seed, .01), Part(seed + 1, 0), Part(seed + 2, 0)

    def push(self, *a):
        for p in (self.hall, self.glow, self.pane):
            p.push(*a)

    def pop(self):
        for p in (self.hall, self.glow, self.pane):
            p.pop()


def bx(m, x0, x1, y0, y1, z0, z1, dye, bevel=None):
    m.box(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), (abs(x1 - x0), abs(y1 - y0), abs(z1 - z0)), dye, bevel=bevel)


def tone(m, dye, a=.84, b=1.1):
    return shade(dye, m.rng.uniform(a, b))


# ------------------------------------------------------------------ small things
def flame(g, at, s=1.):
    at = vec(*at)
    g.lathe([(0, 0), (.013 * s, .012 * s), (.019 * s, .034 * s)], FLAME[0], 7, at)
    g.lathe([(.019 * s, .034 * s), (.012 * s, .072 * s), (0, .12 * s)], FLAME[1], 7, at)


def candle(r, at, tall=.16, dish=True):
    m = r.hall
    x, y, z = at
    if dish:
        m.lathe([(0, .0), (.07, 0), (.082, .014), (.03, .02), (0, .02)], BRASS, 12, at)
    m.lathe([(.024, .012), (.026, .03), (.021, tall * .9), (.018, tall), (0, tall - .004)], WAX, 9, at)
    m.ball((x + .021, y + tall * .7, z + .006), (.006, .02, .006), WAX, 5, 4)
    flame(r.glow, (x, y + tall, z))


def lamp(r, at, s=1., hook=.3):
    """Ship's lantern hanging from a hook. at is the middle of the glass."""
    m, g = r.hall, r.glow
    x, y, z = at
    m.push(at, (0, .3, 0), s)
    g.push(at, (0, .3, 0), s)
    m.lathe([(0, -.2), (.115, -.2), (.125, -.17), (.09, -.14), (0, -.14)], BRASS, 14)
    g.lathe([(.07, -.14), (.092, -.02), (.084, .1), (.06, .13)], LIGHT, 12)
    for k in range(6):
        a = k * math.tau / 6
        c, q = math.cos(a), math.sin(a)
        m.sweep([(c * .085, -.15, q * .085), (c * .112, -.02, q * .112), (c * .075, .14, q * .075)], .0075, IRON, 5)
    m.ring((0, -.02, 0), UP, .112, .006, IRON, 18, 5)
    m.lathe([(.1, .13), (.115, .145), (.07, .2), (.035, .23), (.035, .26), (0, .27)], BRASS, 14)
    m.pop()
    g.pop()
    if hook > 0:
        m.tube((x, y + .26 * s, z), (x, y + .26 * s + hook, z), .007, .007, IRON, 5)


def mug(m, at, turn=0., foam=True, dye=None):
    dye = dye or D("8a6240", "beam")
    m.push(at, (0, turn, 0))
    m.lathe([(0, 0), (.062, 0), (.06, .07), (.055, .145), (.047, .145), (.045, .12), (0, .12)], tone(m, dye), 14)
    for y in (.026, .112):
        m.lathe([(.06, y - .009), (.0655, y - .007), (.0645, y + .007), (.058, y + .009)], IRON, 14)
    m.sweep([(.055, .12, 0), (.09, .118, 0), (.104, .08, 0), (.092, .04, 0), (.058, .034, 0)], .0095, dye, 6)
    if foam:
        for k in range(5):
            a = k * 2.4
            m.ball((math.cos(a) * .024 * (k > 0), .143, math.sin(a) * .024 * (k > 0)), (.026, .017, .026), D("f1e8cf"), 7, 5)
    m.pop()


def bottle(m, at, tall=.24, r=.045, dye=D("234a2e", "paint")):
    m.lathe([(0, 0), (r * .92, 0), (r, .012), (r, tall * .55), (r * .82, tall * .68), (r * .33, tall * .8), (r * .3, tall * .97), (r * .4, tall * .975), (r * .4, tall), (0, tall)], dye, 10, at)
    m.lathe([(r * .28, tall), (r * .3, tall + .018), (0, tall + .02)], D("b08a58"), 7, at)
    if m.rng.random() < .6:
        m.lathe([(r * 1.012, tall * .16), (r * 1.012, tall * .44)], PAPER, 10, at)


def plate(m, at, r=.13, dye=D("a8a49a", "iron")):
    m.lathe([(0, .006), (r * .6, .006), (r * .7, .012), (r, .024), (r * 1.01, .018), (r * .6, 0), (0, 0)], dye, 18, at)


def loaf(m, at, turn=0., s=1.):
    m.push(at, (0, turn, 0), s)
    m.ball((0, .045, 0), (.135, .055, .07), D("b87a3c"), 14, 8)
    for k in range(4):
        m.box((-.075 + k * .05, .096, 0), (.012, .008, .07), D("e6c58c"), (0, .5, 0), bevel=.002)
    m.pop()


def cheese(m, at, r=.15):
    y, a = .11, np.linspace(.5, math.tau - .35, 20)
    x, z = np.cos(a) * r, np.sin(a) * r
    m.push(at)
    for k in range(19):
        m.tri((0, y, 0), (x[k], y, z[k]), (x[k + 1], y, z[k + 1]), D("e8bd58"), UP)
        m.quad((x[k], 0, z[k]), (x[k + 1], 0, z[k + 1]), (x[k + 1], y, z[k + 1]), (x[k], y, z[k]), D("c4532f", "leather"), (x[k], 0, z[k]))
    for k in (0, 19):
        m.quad((0, 0, 0), (x[k], 0, z[k]), (x[k], y, z[k]), (0, y, 0), D("f0cd74"), (0, 0, -1) if k == 0 else (0, 0, 1))
    m.pop()


def ham(m, at, s=1.):
    m.push(at, (0, m.rng.random() * 6, 0), s)
    m.tube((0, 0, 0), (0, .16, 0), .006, .006, ROPE, 5)
    m.lathe([(0, -.36), (.07, -.34), (.105, -.25), (.095, -.13), (.045, -.03), (.02, 0), (0, .01)], D("8a3d2a", "leather"), 12)
    m.pop()


def garlic(m, at, n=7):
    x, y, z = at
    m.tube((x, y, z), (x, y - n * .06, z), .008, .006, ROPE, 5)
    for k in range(n * 2):
        a = k * 2.2
        m.ball((x + math.cos(a) * .045, y - .05 - k * .03, z + math.sin(a) * .045), (.034, .032, .034), tone(m, D("e2d6c0"), .9, 1.05), 7, 5)


def cask(m, at, r=.36, long=.62, tap=True):
    """Cask lying on its side, front towards +z."""
    x, y, z = at
    ts = np.linspace(0, 1, 7)
    path = [(x, y, z + long * t) for t in ts]
    m.sweep(path, r * (.86 + .14 * np.sin(ts * math.pi)), tone(m, D("7f5d3f", "beam"), .9, 1.1), 20, False)
    for t in (.08, .3, .7, .92):
        rr = r * (.86 + .14 * math.sin(t * math.pi))
        m.tube((x, y, z + long * t - .018), (x, y, z + long * t + .018), rr + .008, rr + .008, IRON, 20)
    for k in range(5):
        w = r * .32
        h = math.sqrt(max((r * .82) ** 2 - ((abs(k - 2) - .3) * w) ** 2, .003))
        m.box((x + (k - 2) * w, y, z + long - .035), (w - .005, h * 2, .02), tone(m, D("8f6b48", "beam")), bevel=0)
    if tap:
        m.tube((x, y - r * .5, z + long - .04), (x, y - r * .5, z + long + .14), .02, .016, BRASS, 9)
        m.tube((x, y - r * .5 + .01, z + long + .1), (x, y - r * .5 - .05, z + long + .12), .014, .012, BRASS, 8)
        m.box((x, y - r * .5 + .045, z + long + .08), (.075, .02, .018), BRASS, bevel=.005)


def chair(m, x, z, turn):
    """Low-backed tavern chair, its front along -z before turning."""
    m.push((x, 0, z), (0, turn, 0))
    wood = tone(m, D("6d4529", "beam"), .85, 1.15)
    m.lathe([(0, .395), (.2, .395), (.222, .41), (.222, .435), (.2, .447), (.1, .438), (0, .436)], wood, 18)
    for sx in (-1, 1):
        for sz in (-1, 1):
            a, b = vec(sx * .12, .4, sz * .12), vec(sx * .19, 0, sz * .19)
            m.sweep([a, a * .6 + b * .4, a * .35 + b * .65, b], [.017, .025, .017, .02], wood, 7)
        m.tube((sx * .165, .16, -.165), (sx * .165, .16, .165), .011, .011, wood, 6)
    t = np.linspace(-1.05, 1.05, 11)
    m.sweep(np.stack([np.sin(t) * .245, .76 + .03 * np.cos(t * 1.4), np.cos(t) * .245], 1), .024, wood, 8, flat=1.3)
    for k in range(5):
        q = -.8 + k * .4
        m.tube((math.sin(q) * .19, .43, math.cos(q) * .19), (math.sin(q) * .243, .765, math.cos(q) * .243), .011, .010, wood, 6)
    m.pop()


def stool(m, x, z, h=.44):
    m.push((x, 0, z), (0, m.rng.random() * 3, 0))
    m.lathe([(0, h - .05), (.18, h - .05), (.2, h - .035), (.2, h - .008), (.18, h), (0, h - .006)], tone(m, D("7a5233", "beam")), 18)
    for k in range(3):
        a = k * math.tau / 3
        m.sweep([(math.cos(a) * .1, h - .04, math.sin(a) * .1), (math.cos(a) * .2, 0, math.sin(a) * .2)], .021, OAK, 7)
    m.pop()


def swag(m, a, b, drop, dye, w=.05):
    t = np.linspace(0, 1, 13)[:, None]
    a, b = vec(*a), vec(*b)
    p = a * (1 - t) + b * t - UP * (4 * t * (1 - t) * drop)
    m.sweep(p, w * (.6 + .8 * np.sin(t[:, 0] * math.pi)), dye, 8, flat=.7)


def drape(m, x0, x1, top, bottom, z, folds, dye, deep=.05, gather=0., n=6):
    """Hanging cloth in folds, seen from both sides. gather pulls the lower part to x0 (-1) or x1 (1)."""
    def at(u, v):
        pull = np.clip((v - .15) / .5, 0, 1) ** 1.5 * abs(gather) * (1 - .35 * np.clip((v - .65) / .35, 0, 1))
        q = u * (1 - pull) + (0 if gather < 0 else 1) * pull
        return x0 + (x1 - x0) * q, top + (bottom - top) * v, z + deep * np.sin(u * math.tau * folds) * (.5 + .5 * v)

    def colour(u, v):
        d = np.broadcast_to(np.array(dye), u.shape + (4,)).copy()
        d[..., :3] *= (.8 + .2 * np.sin(u * math.tau * folds + 1.))[..., None]
        return d
    for flip in (False, True):
        m.sheet(at, folds * 8, n, (abs(x1 - x0) * 1.5, top - bottom), colour, flip=flip)


# ------------------------------------------------------------------ the house itself
def floor(r):
    m = r.hall
    x, row = -HX, 0
    while x < HX - .01:
        w = min(HX - x, (.3, .36, .27, .33)[row % 4])
        z, step = -HZ, 1.5 + (row * 1.37) % 2.4
        while z < HZ - .01:
            end = min(HZ, z + step)
            if HZ - end < .5:
                end = HZ
            cx, cz = x + w / 2, (z + end) / 2
            worn = max(0., 1 - abs(cx - .7) / 2.6) * (1 if cz > -3 else 0)
            dye = blend(BOARDS, D("ab8a62", "beam"), .55 * worn)
            m.box((cx, -.05 + m.rng.uniform(0, .004), cz), (w - .008, .1, end - z - .008), tone(m, dye, .78, 1.06), bevel=.004)
            z, step = end, 2.3 + (row * .83 + end) % 1.7
        x += w
        row += 1
    m.quad((-HX, -.07, -HZ), (HX, -.07, -HZ), (HX, -.07, HZ), (-HX, -.07, HZ), BLACK, UP)
    # Compass rose laid into the dance floor.
    cx, cz = DANCE
    m.lathe([(1.42, .007), (1.34, .007)], D("4b2d1c", "plain"), 48, (cx, 0, cz))
    m.lathe([(1.34, .005), (0, .005)], D("a87c4f", "plain"), 48, (cx, 0, cz))
    m.lathe([(.5, .008), (0, .008)], D("5d3a22", "plain"), 32, (cx, 0, cz))
    for k in range(16):
        a = k * math.tau / 16
        long, wide = ((1.3, .15) if k % 4 == 0 else (1.02, .12) if k % 2 == 0 else (.74, .055))
        tip = vec(cx + math.sin(a) * long, .011 + .001 * (k % 2 == 0), cz + math.cos(a) * long)
        mid = vec(cx, tip[1], cz)
        for s in (-1, 1):
            b = a + s * math.tau / (8 if k % 2 == 0 else 32) * .9
            side = vec(cx + math.sin(b) * wide * 1.7, tip[1], cz + math.cos(b) * wide * 1.7)
            light = s > 0
            m.tri(mid, side, tip, D("e2c48c") if light else D("3f2516"), UP)
    m.lathe([(.1, .013), (0, .013)], GOLD, 20, (cx, 0, cz))


def walls(r):
    from town import wall
    m = r.hall
    sides = [((-HX, 0, HZ), RT, 2 * HX, -BK, [(HX + x, 1.42, 1.44, 1.5) for x, z, t in WINDOWS if t == 0.]),
             ((HX, 0, -HZ), -RT, 2 * HX, BK, []),
             ((HX, 0, HZ), -BK, 2 * HZ, -RT, [(HZ - WINDOWS[2][1], 1.42, 1.44, 1.5)]),
             ((-HX, 0, -HZ), BK, 2 * HZ, RT, [])]
    for i, (o, along, wide, face, holes) in enumerate(sides):
        o = vec(*o)
        # Plaster, darkened by smoke towards the roof.
        wall(m, o, along, wide, 1.0, WALL_H, holes, PLASTER, face, .5, .24, 11 + i, .012)
        basis = np.stack([along, UP, np.cross(along, UP)], 1)
        n = round(wide / .3)
        for k in range(n):
            c = o + along * wide * (k + .5) / n + face * .02
            m.box(c + UP * (.55 + m.rng.uniform(-.003, .003)), (wide / n - .008, 1.1, .05), tone(m, PANEL, .8, 1.08), bevel=.006, basis=basis)
        mid = o + along * wide / 2
        m.box(mid + UP * .08 + face * .045, (wide, .16, .06), BLACK, bevel=.012, basis=basis)
        m.box(mid + UP * 1.13 + face * .06, (wide, .08, .13), RICH, bevel=.018, basis=basis)
        m.box(mid + UP * 1.06 + face * .045, (wide, .07, .07), BEAM, bevel=.012, basis=basis)
        m.box(mid + UP * (WALL_H - .12) + face * .08, (wide, .26, .2), BEAM, bevel=.02, basis=basis)
        # Timber frame.
        posts = round(wide / 2.25)
        for k in range(posts + 1):
            at = min(max(wide * k / posts, .1), wide - .1)
            if any(abs(at - c) < w / 2 + .14 for c, _, w, _ in holes):
                near = min(holes, key=lambda q: abs(at - q[0]))
                at = near[0] + (near[2] / 2 + .16) * (1 if at > near[0] else -1)
            c = o + along * at + face * .05
            m.box(c + UP * WALL_H / 2, (.2, WALL_H, .14), tone(m, BEAM, .9, 1.1), bevel=.018, basis=basis)
            for s in (-1, 1):
                q = at + s * .75
                if .3 < q < wide - .3:
                    m.beam(o + along * q + face * .05 + UP * (WALL_H - .25), c + UP * (WALL_H - 1.05), .13, BEAM, d=.1, bevel=.012)
        if i != 1:
            m.box(mid + UP * 3.3 + face * .045, (wide, .16, .11), BEAM, bevel=.014, basis=basis)
    # Gables with a round window in the east one.
    for s in (-1, 1):
        rows = 9
        for k in range(rows):
            a, b = k / rows, (k + 1) / rows
            ya, yb = WALL_H + (RIDGE - WALL_H) * a, WALL_H + (RIDGE - WALL_H) * b
            m.quad((s * HX, ya, -HZ * (1 - a)), (s * HX, ya, HZ * (1 - a)), (s * HX, yb, HZ * (1 - b)), (s * HX, yb, -HZ * (1 - b)), shade(PLASTER, .92 - .2 * a), -RT * s)
        m.beam((s * (HX - .06), WALL_H, 0), (s * (HX - .06), RIDGE, 0), .18, BEAM, d=.12, bevel=.012)
        for z in (-1, 1):
            m.beam((s * (HX - .06), WALL_H, z * 3.2), (s * (HX - .06), WALL_H + 1.24, z * 3.2), .16, BEAM, d=.12, bevel=.012)
            m.beam((s * (HX - .06), WALL_H, z * 3.1), (s * (HX - .06), WALL_H + 1.5, z * .2), .14, BEAM, d=.1, bevel=.012)
    c = vec(HX - .1, 6.35, 0)
    r.pane.push((HX - .13, 6.35, 0), (0, 0, math.pi / 2))
    r.pane.lathe([(.62, 0), (0, 0)], (1, 1, 1, 0), 28)
    r.pane.pop()
    m.ring(c - RT * .02, RT, .66, .075, RICH, 30, 8)
    for k in range(4):
        a = k * math.pi / 4
        d = BK * math.cos(a) + UP * math.sin(a)
        m.beam(c - RT * .05 - d * .62, c - RT * .05 + d * .62, .035, BLACK, bevel=0)


def windows(r):
    for x, z, turn in WINDOWS:
        r.push((x, 0, z), (0, turn, 0))
        m = r.hall
        w = .72
        r.pane.quad((-w, 1.42, .17), (w, 1.42, .17), (w, 2.92, .17), (-w, 2.92, .17), (1, 1, 1, 0), -BK, [(0, 0), (1, 0), (1, 1), (0, 1)])
        for s in (-1, 1):
            m.box((s * (w - .03), 2.17, .14), (.07, 1.5, .07), RICH, bevel=.008)
            m.box((0, 2.17 + s * .72, .14), (w * 2, .07, .07), RICH, bevel=.008)
            m.box((s * (w + .07), 2.17, -.03), (.16, 1.72, .1), BEAM, bevel=.014)
        m.box((0, 2.17, .14), (.07, 1.5, .07), RICH, bevel=.008)
        # Leaded diamonds.
        for s in (-1, 1):
            for k in range(-4, 9):
                a, b = vec(-w, 1.42 + k * .25, .15), vec(w, 1.42 + k * .25 + s * 1.44, .15)
                t0, t1 = 0., 1.
                for lo in (1.42, 2.92):
                    f = (lo - a[1]) / (b[1] - a[1])
                    if (lo == 1.42) == (s > 0):
                        t0 = max(t0, f)
                    else:
                        t1 = min(t1, f)
                if t1 - t0 > .02:
                    m.beam(a + (b - a) * t0, a + (b - a) * t1, .012, IRON, bevel=0)
        m.box((0, 1.37, -.06), (1.9, .09, .34), RICH, bevel=.018)
        m.box((0, 3.02, -.04), (1.86, .17, .14), BEAM, bevel=.018)
        # Things on the sill.
        bottle(m, (-.45, 1.415, -.1), .2, .05, D("2b6b5a", "paint"))
        m.lathe([(0, 0), (.07, 0), (.095, .13), (.105, .14), (.09, .14), (0, .12)], CLAYPOT, 14, (.38, 1.415, -.1))
        for k in range(14):
            a = k * 2.4
            q = .05 + .05 * (k % 3)
            m.ball((.38 + math.cos(a) * q, 1.62 + .035 * (k % 4), -.1 + math.sin(a) * q), (.05, .035, .05), tone(m, D("5b7a3c", "wool"), .75, 1.15), 7, 5)
            if k % 3 == 0:
                m.ball((.38 + math.cos(a) * q * 1.2, 1.69 + .03 * (k % 4), -.1 + math.sin(a) * q * 1.2), .024, D("c8452f", "wool"), 7, 5)
        m.tube((-1.2, 3.16, -.2), (1.2, 3.16, -.2), .022, .022, BRASS, 9)
        for s in (-1, 1):
            m.ball((s * 1.22, 3.16, -.2), .045, BRASS, 10, 7)
            drape(m, s * 1.14, s * .1, 3.14, 1.0, -.2, 5, CLOTH, .045, -.62, 10)
            m.ring((s * .98, 1.86, -.2), UP, .13, .02, GOLD, 16, 6, 1.6)
        r.pop()


def roof(r):
    m = r.hall
    slope = math.hypot(HZ, RIDGE - WALL_H)
    for s in (-1, 1):
        run = unit(vec(0, WALL_H - RIDGE, s * HZ))
        n = unit(vec(0, -HZ, -s * (RIDGE - WALL_H)))
        basis = np.stack([RT, n, np.cross(RT, n)], 1)
        rows = 26
        for k in range(rows):
            for a, b in ((-HX, -2.9), (-2.9, 3.1), (3.1, HX)):
                c = vec((a + b) / 2, RIDGE, 0) + run * slope * (k + .5) / rows - n * .02
                m.box(c, (b - a - .006, .03, slope / rows - .008), tone(m, D("5c4231", "beam"), .72, 1.02), bevel=0, basis=basis)
        for x in np.arange(-HX + .45, HX, .95):
            m.beam(vec(x, RIDGE - .06, 0) + n * .07, vec(x, RIDGE - .06, 0) + run * slope + n * .07, .11, tone(m, BEAM, .85, 1.05), d=.15, bevel=0)
    m.beam((-HX, RIDGE - .16, 0), (HX, RIDGE - .16, 0), .2, BEAM, d=.26, bevel=.02)
    tie = WALL_H + .5
    reach = HZ * (1 - .5 / (RIDGE - WALL_H))
    for x in TRUSSES:
        for s in (-1, 1):
            m.beam((x, RIDGE - .3, 0), (x, WALL_H - .15, s * (HZ - .06)), .24, BLACK, d=.28, bevel=.02)
            # Curved brace from the wall post up to the tie beam.
            t = np.linspace(0, 1, 9)
            z = HZ - .12 - 2.4 * np.sin(t * math.pi / 2) ** 1.0
            y = 3.35 + (tie - .1 - 3.35) * (1 - np.cos(t * math.pi / 2))
            for k in range(8):
                m.beam((x, y[k], s * z[k]), (x, y[k + 1], s * z[k + 1]), .19, BEAM, d=.17, bevel=.01)
            m.box((x, 4.2, s * (HZ - .1)), (.24, 1.9, .2), BEAM, bevel=.02)
            m.beam((x, tie, s * 2.3), (x, RIDGE - 1.0, s * .75), .14, BEAM, bevel=.012)
        m.beam((x, tie, -reach), (x, tie, reach), .26, BLACK, d=.3, bevel=.025)
        m.beam((x, tie, 0), (x, RIDGE - .2, 0), .2, BEAM, bevel=.016)
        for s in (-1, 1):
            m.box((x, tie, s * .32), (.29, .32, .05), IRON, bevel=.006)


def street_door(r):
    m = r.hall
    z = HZ
    for s in (-1, 1):
        bx(m, s * 1.0 - .15, s * 1.0 + .15, 0, 2.62, z - .3, z, BLACK, .025)
    # Arched head of the door frame.
    t = np.linspace(0, math.pi, 13)
    for k in range(12):
        m.beam((math.cos(t[k]) * 1.0, 2.55 + math.sin(t[k]) * .42, z - .15), (math.cos(t[k + 1]) * 1.0, 2.55 + math.sin(t[k + 1]) * .42, z - .15), .3, BLACK, d=.28, bevel=.02)
    for k in range(6):
        x = -.72 + k * .288
        top = 2.55 + .3 * math.sqrt(max(0., 1 - (x / 1.0) ** 2))
        bx(m, x - .14, x + .14, .03, top, z - .14, z - .06, tone(m, RICH, .8, 1.05), .012)
    for y in (.5, 1.35, 2.2):
        bx(m, -.86, .5, y - .045, y + .045, z - .165, z - .13, IRON, .006)
        m.ball((.52, y, z - .15), (.07, .07, .02), IRON, 10, 6)
        for k in range(5):
            m.ball((-.72 + k * .28, y, z - .17), .02, STEEL, 7, 5)
    m.ring((.62, 1.2, z - .19), BK, .075, .014, BRASS, 16, 6)
    m.box((.62, 1.28, z - .165), (.09, .16, .03), BRASS, bevel=.008)
    bx(m, -.9, .9, 0, .025, z - 1.4, z - .35, D("8d7348", "wicker"), .008)
    for s in (-1, 1):
        lamp(r, (s * 1.55, 2.3, z - .36), 1.1, 0)
        m.sweep([(s * 1.55, 2.62, z - .36), (s * 1.55, 2.74, z - .34), (s * 1.55, 2.78, z - .2), (s * 1.55, 2.7, z - .02)], .016, IRON, 6)
    # Coats and hats on hooks to the left, wanted posters to the right.
    m.box((-2.55, 2.02, z - .1), (1.5, .14, .07), RICH, bevel=.012)
    for k, c in enumerate((D("2f3f52", "wool"), D("5a2a22", "wool"), D("4c4a38", "linen"))):
        x = -3.05 + k * .5
        m.sweep([(x, 2.02, z - .14), (x, 1.99, z - .23), (x, 2.05, z - .25)], .012, BRASS, 6)
        v = np.linspace(0, 1, 7)
        m.sweep(np.stack([x + 0 * v, 2.02 - 1.05 * v, z - .2 + 0 * v], 1), np.interp(v, [0, .12, .3, 1], [.03, .15, .16, .22]), c, 12, flat=.5)
        if k != 1:
            m.lathe([(0, .15), (.09, .14), (.1, .02), (.19, .0), (.2, .015), (.1, .03)], D("2a211c", "leather"), 16, (x, 2.04, z - .2))
    for k, (x, y, q) in enumerate(((2.05, 1.95, .05), (2.5, 2.06, -.06), (2.92, 1.9, .02))):
        m.push((x, y, z - .055), (0, math.pi, q))
        m.box((0, 0, 0), (.36, .5, .012), tone(m, PAPER), bevel=0)
        m.box((0, .19, .008), (.27, .05, .006), BLACK, bevel=0)
        m.ball((0, .03, .006), (.07, .09, .006), D("4d3a2b"), 12, 7)
        m.box((0, .11, .012), (.19, .03, .006), D("2d211a"), bevel=0)
        for j in range(3):
            m.box((0, -.12 - .045 * j, .008), (.24 - .05 * j, .014, .006), D("5b4735"), bevel=0)
        m.pop()
    # Anchor above the door.
    m.push((-2.55, 4.0, z - .2), (0, math.pi, 0), 1.2)
    m.tube((0, .5, 0), (0, -.45, 0), .034, .045, IRON, 10)
    m.beam((-.32, .3, 0), (.32, .3, 0), .06, OAK)
    m.ring((0, .58, 0), BK, .085, .02, IRON, 16, 7)
    for s in (-1, 1):
        m.sweep([(0, -.45, 0), (s * .17, -.42, 0), (s * .31, -.3, 0), (s * .4, -.08, 0)], [.045, .042, .036, .016], IRON, 8)
        m.tri((s * .4, .02, .01), (s * .24, -.14, .01), (s * .44, -.2, .01), IRON, BK)
    swag(m, (-.4, .3, .05), (.35, -.3, .05), .1, ROPE, .02)
    m.pop()


# ------------------------------------------------------------------ gallery, stairs, bar
def baluster(m, x, y, z, h, dye):
    m.lathe([(0, 0), (.032, 0), (.032, .05), (.018, .08), (.036, h * .34), (.016, h * .55), (.026, h * .8), (.018, h - .06), (.03, h - .03), (.03, h), (0, h)], dye, 8, (x, y, z))


def gallery(r):
    m = r.hall
    x0, z0, w, d = GALLERY
    x1, z1 = x0 + w, z0 + d
    n = 30
    for k in range(n):
        a = x0 + w * k / n
        bx(m, a + .004, a + w / n - .004, LOFT - .05, LOFT, z0, z1, tone(m, BOARDS, .78, 1.05), .004)
        bx(m, a + .004, a + w / n - .004, LOFT - .09, LOFT - .055, z0, z1, tone(m, PANEL, .7, .95), 0)
    for x in np.linspace(x0 + .12, x1 - .12, 7):
        bx(m, x - .09, x + .09, LOFT - .31, LOFT - .09, z0, z1 - .08, tone(m, BEAM, .85, 1.), .016)
    bx(m, x0 - .06, x1 + .06, LOFT - .4, LOFT - .02, z1 - .16, z1 + .04, BEAM, .025)
    bx(m, x0 - .08, x1 + .08, LOFT - .05, LOFT + .03, z1 - .2, z1 + .09, RICH, .02)
    for x in np.arange(x0 + .1, x1, .42):
        m.box((x, LOFT - .41, z1 - .06), (.13, .06, .14), RICH, bevel=.014)
    # Railing in front and beside the head of the stairs.
    rail = LOFT + .98
    for k in range(int(w / .19)):
        x = x0 + .1 + k * .19
        baluster(m, x, LOFT + .02, z1 - .1, .92, tone(m, D("6f4629", "beam"), .9, 1.1))
    bx(m, x0 - .03, x1 + .03, rail - .05, rail + .04, z1 - .17, z1 - .03, RICH, .025)
    stair_z = BLOCKS[4][1] + BLOCKS[4][3]
    for z in np.arange(stair_z + .12, z1 - .15, .19):
        baluster(m, x0 + .03, LOFT + .02, z, .92, D("6f4629", "beam"))
    bx(m, x0 - .04, x0 + .1, rail - .05, rail + .04, stair_z, z1 - .05, RICH, .025)
    for z in np.arange(z0 + .15, z1 - .15, .19):
        baluster(m, x1 - .06, LOFT + .02, z, .92, D("6f4629", "beam"))
    bx(m, x1 - .13, x1 + .01, rail - .05, rail + .04, z0, z1 - .05, RICH, .025)
    for x in (x0, -1.75, 1.75, x1 - .03):
        bx(m, x - .07, x + .07, LOFT, rail + .1, z1 - .17, z1 - .03, BEAM, .016)
        m.ball((x, rail + .16, z1 - .1), .07, BRASS, 12, 8)
    # Posts that carry it, with braces.
    for x, foot in ((-3.62, 1.1), (3.62, 1.1), (5.13, 0.)):
        bx(m, x - .12, x + .12, foot, LOFT - .38, z1 - .22, z1 + .02, BEAM, .025)
        for s in (-1, 1):
            if x0 < x + s * .75 < x1:
                m.beam((x, LOFT - 1.15, z1 - .1), (x + s * .66, LOFT - .42, z1 - .1), .12, BEAM, bevel=.012)
    # Doors of the guest rooms, wall lamps between them, a runner on the floor.
    for k, x in enumerate((-2.5, .55, 3.6)):
        for s in (-1, 1):
            bx(m, x + s * .47 - .07, x + s * .47 + .07, LOFT, LOFT + 1.93, z0, z0 + .16, BEAM, .016)
        bx(m, x - .56, x + .56, LOFT + 1.86, LOFT + 2.03, z0, z0 + .19, BEAM, .016)
        for j in range(4):
            a = x - .4 + j * .2
            bx(m, a + .003, a + .197, LOFT + .02, LOFT + 1.86, z0 + .04, z0 + .1, tone(m, D("4f6b63", "paint"), .75, 1.), .006)
        for y in (.4, 1.45):
            bx(m, x - .37, x + .37, LOFT + y - .035, LOFT + y + .035, z0 + .1, z0 + .125, IRON, .004)
        m.ball((x + .3, LOFT + .95, z0 + .14), .035, BRASS, 9, 6)
        m.box((x, LOFT + 1.63, z0 + .115), (.16, .12, .015), BRASS, bevel=.004)
        for j in range(k + 1):
            m.box((x - .03 * k + .06 * j, LOFT + 1.63, z0 + .126), (.014, .07, .008), BLACK, bevel=0)
    for x in (-1., 2.05):
        lamp(r, (x, LOFT + 1.45, z0 + .24), .85, 0)
        m.sweep([(x, LOFT + 1.68, z0 + .24), (x, LOFT + 1.76, z0 + .2), (x, LOFT + 1.76, z0 + .02)], .013, IRON, 6)
    bx(m, x0 + .5, x1 - .4, LOFT, LOFT + .012, z0 + .75, z0 + 1.75, D("ffffff", "wool", 3), 0)
    # Cloth over the rail, a net with floats, washing of the lodgers.
    drape(m, -3.55, -2.75, rail + .05, LOFT + .3, z1 + .01, 3, D("b98a3e", "wool"), .02)
    net(m, (3.7, rail, z1 + .03), (5.1, rail, z1 + .03), .75, .15)
    put(m, crate, (4.55, LOFT, z0 + .55), .3, .62)
    put(m, sack, (4.0, LOFT, z0 + .45), 0., .8)


def stairs(r):
    m = r.hall
    x, z, w, d = BLOCKS[4]
    front = z + d
    n = 15
    rise, going = LOFT / n, w / n
    for k in range(n):
        a, y = x + k * going, rise * (k + 1)
        bx(m, a - .03, a + going + .01, y - .05, y, z, front - .06, tone(m, BOARDS, .85, 1.08), .012)
        bx(m, a, a + .025, y - rise, y - .05, z, front - .1, tone(m, PANEL, .7, .85), 0)
        if k < n - 1:
            baluster(m, a + going / 2, y, front - .08, .86, D("6f4629", "beam"))
    foot, head = vec(x - .02, .05, front - .04), vec(x + w, LOFT - .05, front - .04)
    m.beam(foot, head, .07, RICH, d=.3, bevel=.014, twist=math.pi / 2)
    m.beam(foot + UP * 1.08 + RT * .05, head + UP * 1.03, .1, RICH, d=.09, bevel=.02)
    bx(m, x - .1, x + .06, 0, 1.3, front - .16, front, BEAM, .02)
    m.ball((x - .02, 1.38, front - .08), .085, BRASS, 14, 9)
    # Boarded side with a little door for brooms.
    for k in range(13):
        a = x + w * k / 13
        top = LOFT * (k + .55) / 13 - .06
        if top > .12:
            bx(m, a + .004, a + w / 13 - .004, 0, top, front - .12, front - .07, tone(m, PANEL, .8, 1.05), .005)
    q = x + w * .72
    bx(m, q - .4, q + .4, .1, 1.5, front - .075, front - .045, tone(m, RICH), .01)
    for y in (.4, 1.2):
        bx(m, q - .38, q + .2, y - .03, y + .03, front - .05, front - .03, IRON, .004)
    m.ring((q + .28, .85, front - .035), BK, .04, .008, BRASS, 12, 5)
    for k in range(4):
        # Pictures climb the wall along the stairs.
        cx = x + .55 + k * .85
        cy = 1.55 + LOFT * (cx - x) / w * .8
        if cy < 4.6:
            m.push((cx, cy, z + .06))
            m.box((0, 0, 0), (.56, .44, .05), GOLD if k % 2 else RICH, bevel=.014)
            m.box((0, .06, .028), (.46, .2, .006), D("8fb3b8"), bevel=0)
            m.box((0, -.09, .028), (.46, .15, .006), D("2f5a6b"), bevel=0)
            m.tri((-.12, -.02, .034), (.06, -.02, .034), (.0, .14, .034), CREAM, BK)
            m.box((-.02, -.04, .034), (.22, .03, .006), BLACK, bevel=0)
            m.pop()


def bar(r):
    m, g = r.hall, r.glow
    # Counter with raised panels, thick top, brass edge, foot rail.
    bx(m, -3.9, 3.9, 0, 1.02, -4.05, -3.36, BEAM, .015)
    for k in range(9):
        a = -3.84 + k * .857
        bx(m, a, a + .81, .16, .92, -3.38, -3.325, RICH, .014)
        bx(m, a + .1, a + .71, .26, .82, -3.345, -3.3, shade(RICH, 1.25), .022)
        m.lathe([(.04, .16), (.05, .2), (.03, .3), (.045, .55), (.03, .8), (.05, .88), (.04, .92)], BEAM, 9, (a - .022, 0, -3.33))
    bx(m, -4.0, 4.0, 1.02, 1.12, -4.18, -3.12, D("6a3b22", "beam"), .025)
    bx(m, -4.0, 4.0, .97, 1.02, -4.1, -3.2, BEAM, .015)
    m.tube((-3.9, 1.075, -3.112), (3.9, 1.075, -3.112), .018, .018, BRASS, 8)
    m.tube((-3.85, .2, -3.08), (3.85, .2, -3.08), .028, .028, BRASS, 12)
    for k in range(6):
        x = -3.7 + k * 1.48
        m.sweep([(x, .2, -3.08), (x, .14, -3.16), (x, .1, -3.32)], .02, BRASS, 7)
    for s in (-1, 1):
        bx(m, *sorted((s * 3.36, s * 3.9)), 0, 1.02, -6.6, -4.05, BEAM, .015)
        bx(m, *sorted((s * 3.28, s * 4.0)), 1.02, 1.12, -6.6, -4.1, D("6a3b22", "beam"), .025)
        for k in range(3):
            bx(m, *sorted((s * 3.89, s * 3.93)), .16, .92, -6.45 + k * .8, -5.75 + k * .8, RICH, .012)
    # Back cabinet: drawers, shelves full of bottles, mirror, three casks in the middle.
    bx(m, -3.28, 3.28, 0, .92, -6.6, -6.08, PANEL, .012)
    bx(m, -3.32, 3.32, .92, .98, -6.6, -6.02, RICH, .016)
    for k in range(8):
        a = -3.2 + k * .8
        for y in (.1, .5):
            bx(m, a + .03, a + .77, y, y + .36, -6.09, -6.05, RICH, .012)
            m.ball((a + .4, y + .18, -6.04), .026, BRASS, 8, 6)
    glasses = [D("234a2e", "paint"), D("5f2c12", "paint"), D("541018", "paint"), D("8a5a1c", "paint"), D("2a4152", "paint"), D("9a977e", "paint")]
    for s in (-1, 1):
        for x in (1.36, 2.3, 3.24):
            bx(m, *sorted((s * x - .035, s * x + .035)), .98, 2.72, -6.58, -6.2, BEAM, .01)
        bx(m, *sorted((s * 1.3, s * 3.3)), 2.7, 2.79, -6.6, -6.16, RICH, .016)
        for y in (1.5, 1.92, 2.34):
            bx(m, *sorted((s * 1.36, s * 3.24)), y - .035, y, -6.58, -6.22, RICH, .008)
        bx(m, *sorted((s * 1.36, s * 3.24)), .98, 2.7, -6.6, -6.57, shade(PANEL, .7), 0)
        for y in (.98, 1.5, 1.92, 2.34):
            x = 1.45
            while x < 3.16:
                if abs(x - 2.3) < .09:
                    x = 2.4
                z = -6.4 + m.rng.uniform(-.05, .05)
                kind = m.rng.random()
                if kind < .15:
                    mug(m, (s * x, y, z), m.rng.random() * 6, False, D("8d8576", "plaster"))
                elif kind < .24:
                    m.lathe([(0, 0), (.075, 0), (.095, .09), (.07, .17), (.045, .2), (.055, .22), (0, .22)], tone(m, CLAYPOT), 12, (s * x, y, z))
                    x += .05
                else:
                    bottle(m, (s * x, y, z), m.rng.uniform(.2, .3), m.rng.uniform(.036, .055), glasses[m.rng.randrange(6)])
                x += m.rng.uniform(.11, .15)
    for x, y in ((-.68, 1.42), (.68, 1.42), (0, 2.06)):
        cask(m, (x, y, -6.56), .39, .66)
    for x in (-1.14, -.0, 1.14):
        m.box((x, 1.08, -6.25), (.2, .2, .5), BEAM, bevel=.015)
    # On the counter.
    m.lathe([(.07, 0), (.075, .02), (.045, .05), (.04, .4), (.05, .44), (0, .46)], BRASS, 14, (-.35, 1.12, -3.75))
    m.tube((-.76, 1.55, -3.75), (.06, 1.55, -3.75), .055, .055, BRASS, 14)
    for k in range(3):
        x = -.68 + k * .33
        m.sweep([(x, 1.55, -3.75), (x, 1.54, -3.62), (x, 1.44, -3.58)], .02, BRASS, 8)
        m.lathe([(.013, 0), (.018, .06), (.03, .17), (.02, .2), (0, .205)], (VELVET, FELT, BLACK)[k], 10, (x, 1.6, -3.75))
    for k in range(6):
        mug(m, (-3.2 + k * .19, 1.12, -3.86 + .07 * (k % 2)), k * 1.3, False)
    for x, z in ((1.05, -3.4), (2.28, -3.38), (-1.2, -3.36)):
        mug(m, (x, 1.12, z), x * 2)
    m.lathe([(0, 0), (.09, 0), (.09, .018), (.02, .02), (.075, .03), (.07, .07), (.03, .1), (0, .105)], BRASS, 16, (3.35, 1.12, -3.42))
    m.push((1.72, 1.12, -3.76))
    basket(m, .2, .1)
    for k in range(3):
        loaf(m, (-.07 + k * .07, .07 + .02 * (k % 2), .02 - .05 * (k % 2)), .7 + k * .5, .8)
    m.pop()
    cheese(m, (2.72, 1.12, -3.8), .16)
    m.box((2.78, 1.24, -3.62), (.24, .012, .03), STEEL, (0, .4, 0), bevel=.003)
    candle(r, (.55, 1.12, -3.8), .18)
    candle(r, (-2.0, 1.12, -3.36), .13)
    # Under the gallery: mugs on hooks, hams, garlic, lanterns.
    m.tube((-3.4, LOFT - .52, EDGE - .3), (3.4, LOFT - .52, EDGE - .3), .018, .018, IRON, 7)
    for k in range(16):
        x = -3.1 + k * .413
        if min(abs(x - q) for q in (-2.3, 0., 2.3)) > .25:
            m.push((x, LOFT - .58, EDGE - .3), (0, k * .7, math.pi / 2 + .25))
            mug(m, (-.05, -.08, 0), 0., False, D("9c9a92", "iron") if k % 3 else None)
            m.pop()
    for k, x in enumerate((-2.95, -2.7, 2.72, 2.98)):
        ham(m, (x, LOFT - .45, -5.35), 1.05)
    garlic(m, (-1.55, LOFT - .32, -5.35))
    garlic(m, (1.55, LOFT - .32, -5.35), 6)
    for x in (-2.3, 0., 2.3):
        lamp(r, (x, 2.28, EDGE - .3), 1.15, .18)
    # Name board on the front of the gallery.
    y = LOFT + .3
    m.box((0, y, EDGE + .1), (3.3, .62, .07), D("3b2a20", "paint"), bevel=.02)
    for s in (-1, 1):
        m.box((0, y + s * .29, EDGE + .14), (3.36, .055, .05), GOLD, bevel=.014)
        m.box((s * 1.65, y, EDGE + .14), (.055, .62, .05), GOLD, bevel=.014)
        t = np.linspace(0, 1, 14)
        m.sweep(np.stack([s * (1.72 + .22 * np.sin(t * 5.2) * (1 - .4 * t)), y - .2 + .5 * t, EDGE + .13 + 0 * t], 1), .035 * (1 - .7 * t), GOLD, 7)


# ------------------------------------------------------------------ hearth and its corner
def hearth(r):
    m = r.hall
    x, z, w, d = BLOCKS[3]
    x1, z1, mid = x + w, z + d, z + d / 2

    def stones(a, b, y0, y1, face, step=.27):
        """Rough courses of field stones between z = a and b on the plane x = face."""
        y = y0
        j = 0
        while y < y1 - .05:
            h = min(y1 - y, step * m.rng.uniform(.8, 1.2))
            if y1 - y - h < .1:
                h = y1 - y
            q = a - (.18 if j % 2 else 0)
            while q < b:
                l = m.rng.uniform(.3, .55)
                lo, hi = max(q, a), min(q + l, b)
                if hi - lo > .05:
                    out = m.rng.uniform(0, .045)
                    bx(m, x, face + out, y + .008, y + h - .008, lo + .008, hi - .008, tone(m, STONE, .72, 1.12), .035)
                q += l
            y += h
            j += 1
    stones(z, z + .62, .12, 1.62, x1)
    stones(z1 - .62, z1, .12, 1.62, x1)
    bx(m, x, x1 + .3, 0, .13, z - .06, z1 + .06, tone(m, STEP, .8, .9), .03)
    bx(m, x, x + .1, 0, 1.9, z + .5, z1 - .5, SOOT, 0)
    for s, q in ((1, z + .6), (-1, z1 - .6)):
        m.quad((x, 0, q), (x1 - .05, 0, q), (x1 - .05, 1.8, q), (x, 1.8, q), SOOT, BK * s)
    # Low arch over the fire, mantel, chimney breast up into the roof.
    n = 9
    for k in range(n):
        t = (k + .5) / n
        c = z + .52 + (d - 1.04) * t
        y = 1.42 + .3 * math.sin(t * math.pi)
        m.box((x1 - .32, y + .2, c), (.68, .46, (d - 1.04) / n - .012), tone(m, STEP, .72, .98), ((t - .5) * .9, 0, 0), bevel=.03)
    stones(z + .02, z1 - .02, 1.95, 2.12, x1 - .02, .2)
    bx(m, x, x1 + .24, 2.1, 2.3, z - .24, z1 + .24, BLACK, .035)
    for q in (z + .2, z1 - .2):
        m.sweep([(x1 - .05, 1.72, q), (x1 + .1, 1.82, q), (x1 + .16, 2.1, q)], [.09, .1, .11], BEAM, 8)
    y = 2.3
    while y < 7.0:
        t = min(1., (y - 2.3) / 2.2)
        half, deep = d / 2 - .12 - .62 * t, w - .1 - .42 * t
        q = -half
        while q < half - .02:
            l = min(m.rng.uniform(.34, .6), half - q)
            if half - q - l < .14:
                l = half - q
            bx(m, x, x + deep + m.rng.uniform(0, .04), y + .008, min(y + .3, 7.05) - .006, mid + q + .008, mid + q + l - .008, tone(m, STONE, .7, 1.08), .035)
            q += l
        y += .3
    # Fire basket, logs, pot on a crane, tools.
    for q in (mid - .5, mid + .5):
        m.beam((x + .35, .2, q), (x1 - .2, .2, q), .04, IRON)
        m.sweep([(x1 - .2, .12, q), (x1 - .2, .5, q), (x1 - .16, .58, q)], .022, IRON, 7)
        m.ball((x1 - .15, .62, q), .045, BRASS, 10, 7)
    bark = D("4a3322", "bark")
    for k in range(6):
        a, b = (x + .42 + .14 * (k % 3), .28 + .15 * (k // 3), mid - .62 + .06 * k), (x + .55 + .13 * ((k + 1) % 3), .3 + .15 * (k // 3), mid + .58 - .05 * k)
        m.tube(a, b, .085, .075, tone(m, bark, .8, 1.2), 9, top=D("a5774a", "beam"))
    for k in range(16):
        r.glow.ball((x + .45 + .3 * m.rng.random(), .16 + .04 * m.rng.random(), mid - .5 + m.rng.random()), (.06, .035, .06), (1., .42, .12, 0.) if k % 2 else (.75, .2, .06, 0.), 7, 5)
    m.beam((x + .15, 1.5, z1 - .72), (x + .78, 1.5, mid + .1), .035, IRON)
    m.tube((x + .78, 1.5, mid + .1), (x + .78, 1.18, mid + .1), .01, .01, IRON, 5)
    m.lathe([(0, .74), (.14, .76), (.215, .86), (.2, 1.0), (.17, 1.06), (.2, 1.08), (.17, 1.09), (.15, 1.04), (0, 1.03)], IRON, 18, (x + .78, 0, mid + .1))
    m.ring((x + .78, 1.08, mid + .1), RT, .16, .01, IRON, 18, 5)
    for k in range(3):
        q = z - .16
        m.tube((x1 - .1 + .09 * k, .1, q), (x1 - .16 + .09 * k, 1.1, q + .06), .011, .011, IRON, 6)
    m.lathe([(.0, 0), (.13, 0), (.14, .02), (.02, .03)], IRON, 14, (x1 - .03, 0, z - .16))
    # Stack of firewood beside it.
    for j in range(4):
        for k in range(4 - j // 2):
            c = vec(x + .25, .1 + .17 * j, z1 + .32 + .19 * k + .09 * (j % 2))
            m.tube(c, c + RT * .55, .09, .085, tone(m, bark, .8, 1.25), 9, top=D("b08455", "beam"))
    # On the mantel.
    for q in (z + .1, z1 - .1):
        candle(r, (x1 + .05, 2.3, q), .2)
    m.push((x1 + .02, 2.3, mid - .62), (0, math.pi / 2, 0))
    m.box((0, .19, 0), (.24, .38, .17), RICH, bevel=.02)
    m.tube((0, .24, .084), (0, .24, .092), .08, .08, D("efe5c8"), 18)
    m.beam((0, .24, .096), (0, .295, .096), .008, BLACK, bevel=0)
    m.beam((0, .24, .096), (.04, .225, .096), .008, BLACK, bevel=0)
    m.pop()
    # Ship in a bottle.
    m.push((x1 + .02, 2.33, mid + .52), (0, math.pi / 2, 0))
    for s in (-1, 1):
        m.box((s * .12, .02, 0), (.03, .1, .14), RICH, bevel=.006)
    m.sweep([(-.2, .12, 0), (-.18, .12, 0), (.1, .12, 0), (.17, .12, 0), (.2, .12, 0), (.3, .12, 0)], [.05, .095, .095, .07, .03, .028], D("9cc2b8", "paint"), 14)
    m.tube((.3, .12, 0), (.34, .12, 0), .026, .024, D("b08a58"), 9)
    m.pop()
    # Round shield with crossed cutlasses on the chimney.
    m.push((x + w - .28, 3.35, mid), (0, math.pi / 2, 0))
    m.push((0, 0, 0), (math.pi / 2 - .1, 0, 0))
    m.lathe([(0, .1), (.12, .09), (.14, .06), (.38, .045), (.42, .05), (.44, .02), (.42, 0), (0, 0)], RICH, 28)
    m.lathe([(.385, .052), (.425, .062), (.45, .025)], BRASS, 28)
    m.lathe([(0, .13), (.07, .115), (.12, .09)], BRASS, 18)
    m.pop()
    for s in (-1, 1):
        m.push((0, 0, .1), (0, 0, s * .82))
        t = np.linspace(0, 1, 9)
        m.sweep(np.stack([-.1 * np.sin(t * math.pi) * s, -.28 + 1.0 * t, 0 * t], 1), .032 * (1 - .85 * t ** 3), STEEL, 6, flat=.25)
        m.tube((0, -.46, 0), (0, -.28, 0), .02, .02, D("2c1d14", "leather"), 8)
        m.ring((s * .05, -.36, 0), BK, .085, .011, BRASS, 14, 5)
        m.ball((0, -.48, 0), .03, BRASS, 8, 6)
        m.pop()
    m.pop()
    # Hearth rug.
    for k, (rad, dye) in enumerate(((1.2, shade(CLOTH, .62)), (1.06, D("c9a666", "wool")), (.98, shade(CLOTH, .9)), (.5, D("c9a666", "wool")), (.42, shade(CLOTH, .62)))):
        m.lathe([(rad, 0), (rad, .012 + .002 * k), (0, .012 + .002 * k)], dye, 36, (-6.35, 0, -.55))
    for k in range(40):
        a = k * math.tau / 40
        m.box((-6.35 + math.cos(a) * 1.24, .008, -.55 + math.sin(a) * 1.24), (.09, .01, .02), CREAM, (0, -a, 0), bevel=0)


def armchair(r):
    """Corvin's wing chair, the globe and his books."""
    m = r.hall
    dx, dz = -7. - CHAIR[0], -.8 - CHAIR[1]
    m.push((CHAIR[0], 0, CHAIR[1]), (0, math.atan2(-dx, -dz), 0))
    for sx in (-1, 1):
        for z in (-.3, .36):
            m.sweep([(sx * .36, .2, z), (sx * .39, .1, z), (sx * .37, 0, z + .02)], [.035, .026, .034], BLACK, 8)
        # Arms with rolled fronts, wings.
        m.box((sx * .43, .4, .02), (.16, .42, .76), HIDE, bevel=.05)
        m.sweep([(sx * .43, .64, -.38), (sx * .43, .65, 0), (sx * .43, .68, .34)], .095, shade(HIDE, 1.1), 12)
        m.ball((sx * .43, .64, -.38), (.1, .1, .03), BRASS, 12, 8)
        m.box((sx * .41, .98, .3), (.1, .56, .3), HIDE, (.1, sx * .15, 0), bevel=.045)
    m.box((0, .28, .0), (.76, .2, .74), HIDE, bevel=.03)
    m.box((0, .41, -.04), (.68, .13, .66), shade(HIDE, 1.18), bevel=.055)
    m.box((0, .86, .42), (.78, 1.02, .17), HIDE, (.14, 0, 0), bevel=.07)
    for j in range(3):
        for k in range(3 + j % 2):
            m.ball((-.24 + .16 * k + (.08 if j % 2 == 0 else 0), .74 + .2 * j, .345 + .028 * j), .017, BRASS, 7, 5)
    m.pop()
    m.push((-8.38, 0, 2.62))
    m.lathe([(0, 0), (.26, 0), (.27, .03), (.06, .08), (.04, .3), (.065, .42), (.04, .55), (.1, .64), (.43, .655), (.44, .69), (0, .7)], RICH, 24)
    m.lathe([(0, .7), (.12, .7), (.13, .72), (.03, .74), (.025, .8)], BRASS, 16, (-.08, 0, -.05))
    ball = vec(-.08, 1.0, -.05)
    m.ball(ball, .2, D("3f7684", "paint"), 22, 14)
    for k in range(9):
        a, b = k * 2.1, math.sin(k * 2.7) * .75
        d = vec(math.cos(a) * math.cos(b), math.sin(b), math.sin(a) * math.cos(b))
        m.ball(ball + d * .172, (.07, .06, .07), D("a5925a", "paint"), 9, 6)
    m.ring(ball, unit(vec(1, .35, 0)), .225, .011, BRASS, 28, 6)
    m.box((.22, .72, .16), (.24, .045, .17), D("5a2323", "leather"), (0, .4, 0), bevel=.008)
    m.box((.23, .765, .15), (.22, .04, .16), D("2f4a42", "leather"), (0, .1, 0), bevel=.008)
    m.pop()
    candle(r, (-8.12, .7, 2.42), .1)
    # Bookcase and chart between hearth and window side.
    m.push((-HX + .02, 0, 3.55), (0, math.pi / 2, 0))
    for s in (-1, 1):
        m.box((s * .52, 1.05, .17), (.05, 2.1, .32), RICH, bevel=.008)
    m.box((0, 1.05, .02), (1.0, 2.1, .03), shade(PANEL, .7), bevel=0)
    for y in (.06, .52, .98, 1.44, 1.9, 2.1):
        m.box((0, y, .17), (1.04 if y < 2 else 1.16, .04, .32 if y < 2 else .38), RICH, bevel=.008)
    covers = [D("5a2323", "leather"), D("2f4a42", "leather"), D("6b5130", "leather"), D("2e3a55", "leather"), D("8a6a3a", "leather")]
    for y in (.08, .54, 1.0, 1.46):
        x = -.47
        while x < .42:
            t, h = m.rng.uniform(.035, .075), m.rng.uniform(.24, .36)
            if m.rng.random() < .1:
                x += .12
                continue
            m.box((x + t / 2, y + h / 2, .16), (t - .004, h, .2), tone(m, covers[m.rng.randrange(5)], .8, 1.2), (0, 0, m.rng.uniform(-.03, .03)), bevel=.004)
            x += t
    m.box((-.2, 2.2, .18), (.3, .16, .2), RICH, bevel=.012)
    m.pop()


def stage(r):
    m = r.hall
    x, z, w, d = PODIUM
    x1, z1, top = x + w, z + d, PODIUM_H
    for k in range(12):
        a = x + w * k / 12
        bx(m, a + .003, a + w / 12 - .003, top - .05, top, z, z1 + .03, tone(m, D("a5794c", "beam"), .82, 1.05), .006)
    for a, b, c, e in ((x, x1, z1 - .04, z1), (x, x + .04, z, z1)):
        bx(m, a, b, 0, top - .05, c, e, RICH, .008)
    for k in range(9):
        q = x + .2 + k * .42
        bx(m, q - .14, q + .14, .06, top - .08, z1 - .005, z1 + .018, D("8e2a26", "paint") if k % 2 else GOLD, .008)
    # Painted backdrop: moon over the sea.
    y0, y1, q = top, 3.7, z + .1
    n = 14
    for k in range(n):
        a, b = k / n, (k + 1) / n
        sea = b <= .36
        c = blend(D("20485c"), D("356f7c"), a / .36) if sea else blend(D("d98a55"), D("233457"), min(1, (a - .36) / .5))
        m.quad((x + .1, y0 + (y1 - y0) * a, q), (x1 - .05, y0 + (y1 - y0) * a, q), (x1 - .05, y0 + (y1 - y0) * b, q), (x + .1, y0 + (y1 - y0) * b, q), D("%02x%02x%02x" % tuple(int(v * 255) for v in c[:3]), "canvas"), BK)
    m.push((7.95, 2.65, q + .012), (math.pi / 2, 0, 0))
    m.lathe([(.36, 0), (0, 0)], D("f6e6b4", "canvas"), 28)
    m.pop()
    for k in range(9):
        m.box((7.95 + .12 * math.sin(k * 2.1), 1.42 - k * .1, q + .012), (.62 - .03 * k + .16 * (k % 2), .025, .006), D("f0d9a0", "canvas"), bevel=0)
    for dx, s in ((6.35, 1.), (7.1, .6)):
        m.push((dx, 1.45, q + .015), (0, 0, 0), s)
        m.quad((-.42, .05, 0), (.42, .08, 0), (.3, -.14, 0), (-.3, -.14, 0), D("241c1c", "canvas"), BK)
        for t, h in ((-.2, .75), (.1, .9)):
            m.quad((t - .14, .1, .003), (t + .2, .1, .003), (t + .13, h, .003), (t - .1, h, .003), D("e8d9b8", "canvas"), BK)
        m.pop()
    # Curtains, pelmet, rod.
    m.tube((x - .12, 4.12, z + .42), (HX, 4.12, z + .42), .035, .035, BRASS, 10)
    m.ball((x - .16, 4.12, z + .42), .08, BRASS, 12, 8)
    drape(m, x - .05, x + 1.5, 4.1, top + .02, z + .4, 7, VELVET, .07, -.5, 12)
    drape(m, x1 - .02, x1 - 1.3, 4.1, top + .02, z + .4, 6, VELVET, .07, -.5, 12)
    m.ring((x + .3, 1.95, z + .4), UP, .3, .03, GOLD, 18, 6, 2.)
    m.ring((x1 - .27, 1.95, z + .4), UP, .27, .03, GOLD, 18, 6, 2.)
    for k in range(6):
        a, b = x + w * k / 6, x + w * (k + 1) / 6

        def pel(u, v, a=a, b=b):
            return a + (b - a) * u, 4.16 - v * (.34 + .24 * np.sin(u * math.pi)), z + .52 + .03 * np.sin(u * 12 + v * 2)
        for flip in (False, True):
            m.sheet(pel, 10, 4, (.7, .5), shade(VELVET, 1.12), flip=flip)
        t = np.linspace(0, 1, 11)
        m.sweep(np.stack([a + (b - a) * t, 4.16 - (.34 + .24 * np.sin(t * math.pi)), z + .53 + .03 * np.sin(t * 12 + 2)], 1), .022, GOLD, 6)
        m.ball((a, 3.8, z + .54), (.04, .07, .04), GOLD, 8, 6)
    # Footlights behind little shells, instruments, drums.
    for k in range(5):
        q = x + .45 + k * .72
        m.push((q, top, z1 - .1), (-.2, 0, 0))
        m.sweep([(math.cos(a) * .09, .015 + math.sin(a) * .1, .035) for a in np.linspace(0, math.pi, 9)], .012, BRASS, 6)
        m.push((0, 0, .04), (math.pi / 2, 0, 0))
        m.lathe([(.09, 0), (0, .0)], BRASS, 16)
        m.pop()
        m.pop()
        candle(r, (q, top, z1 - .16), .06, False)
    put(m, barrel, (8.45, top, z + .95), 0., .7)
    bx(m, DRUMS[0] - .2, DRUMS[0] + .2, top, top + .4, DRUMS[1] - .2, DRUMS[1] + .2, tone(m, PINE), .012)
    # The drum stands in front of the drummer, tilted a little.
    fx, fz = -.75 / math.hypot(.75, .66), .66 / math.hypot(.75, .66)
    for off, side, rad, high, dye in ((.52, 0., .24, .5, D("8e2a26", "paint")), (.42, .5, .15, .6, D("2f5a6b", "paint"))):
        c = (DRUMS[0] + fx * off - fz * side, top, DRUMS[1] + fz * off + fx * side)
        m.lathe([(rad * .8, 0), (rad * .85, .02), (rad, high * .7), (rad * .94, high - .02)], dye, 20, c)
        m.lathe([(rad * .97, high - .06), (rad * 1.05, high - .05), (rad * 1.05, high - .01), (rad * .96, high)], BRASS, 20, c)
        m.lathe([(rad * .97, high - .004), (0, high)], D("e6d6b0", "hide"), 20, c)
        for k in range(8):
            a, b = k * math.tau / 8, (k + .5) * math.tau / 8
            m.beam((c[0] + math.cos(a) * rad * 1.03, top + high - .05, c[2] + math.sin(a) * rad * 1.03), (c[0] + math.cos(b) * rad * .92, top + .1, c[2] + math.sin(b) * rad * .92), .012, ROPE, bevel=0)
    # Fiddle and tambourine on the wall side.
    m.push((8.82, 1.5, z1 - .55), (0, -math.pi / 2, .2))
    m.lathe([(0, 0), (.1, 0), (.11, .02), (.11, .05), (0, .06)], D("9a5526", "paint"), 18, (0, 0, 0))
    m.ball((0, -.1, 0), (.13, .15, .035), D("9a5526", "paint"), 16, 8)
    m.ball((0, .12, 0), (.1, .11, .035), D("9a5526", "paint"), 16, 8)
    m.box((0, .36, .02), (.03, .32, .02), BLACK, bevel=.004)
    m.pop()


# ------------------------------------------------------------------ furniture
def tables(r):
    m = r.hall
    for t, (x, z) in enumerate(TABLES):
        m.push((x, 0, z), (0, .4 + t * .7, 0))
        # Plank top in an iron ring on a turned foot.
        n, rad = 7, .75
        for k in range(n):
            q = (k + .5) / n * 2 - 1
            half = math.sqrt(max(.03, 1 - (abs(q) + 1 / n) ** 2)) * rad
            m.box((q * rad, .705, 0), (rad * 2 / n - .005, .06, half * 2), tone(m, D("7d5535", "beam"), .82, 1.12), bevel=.006)
        m.lathe([(rad - .01, .728), (0, .728)], shade(D("7d5535", "beam"), .85), 36)
        m.lathe([(rad - .02, .66), (rad + .015, .665), (rad + .018, .735), (rad - .01, .742)], IRON, 36)
        m.lathe([(0, .675), (.45, .675), (.45, .63), (.1, .6), (.07, .5), (.12, .38), (.07, .25), (.11, .14), (.09, .06), (0, .06)], RICH, 18)
        for k in range(4):
            a = k * math.pi / 2
            c, s = math.cos(a), math.sin(a)
            m.sweep([(c * .06, .2, s * .06), (c * .25, .16, s * .25), (c * .42, .05, s * .42), (c * .5, .03, s * .5)], [.045, .042, .036, .042], RICH, 8)
        if t == 0:
            m.lathe([(.69, .738), (.68, .744), (0, .744)], FELT, 36)
            m.ring((0, .744, 0), UP, .7, .014, BRASS, 36, 6)
            for k in range(11):
                a, q = k * 2.4, .42 + .1 * (k % 2)
                for j in range(1 + k % 5):
                    m.lathe([(0, 0), (.03, 0), (.03, .01), (0, .011)], GOLD if k % 3 else STEEL, 12, (math.cos(a) * q + .003 * j, .745 + j * .0105, math.sin(a) * q))
            m.lathe([(0, 0), (.055, 0), (.064, .13), (.055, .13), (.048, .02), (0, .02)], D("4a2a18", "leather"), 16, (.32, .745, -.36))
        m.pop()
        if t:
            candle(r, (x, .738, z), .14 + .03 * t)
        m.push((x, .738, z))
        if t == 1:
            # The big meal: roast fowl, loaf, bowls.
            m.lathe([(0, .004), (.16, .004), (.24, .026), (.245, .02), (.16, 0), (0, 0)], D("a8a49a", "iron"), 24, (.18, 0, .28))
            m.push((.18, .02, .28), (0, .5, 0))
            m.ball((0, .075, 0), (.15, .08, .1), D("a8612c", "leather"), 16, 10)
            for s in (-1, 1):
                m.ball((.08, .08, s * .08), (.075, .045, .04), D("93501f", "leather"), 12, 7)
                m.tube((.13, .09, s * .08), (.2, .12, s * .06), .013, .011, CREAM, 7)
                m.ball((.205, .123, s * .06), .02, CREAM, 7, 5)
            m.pop()
            loaf(m, (-.32, 0, -.22), .8, .95)
            for a in (.2, 1.8, 3.3, 4.9):
                plate(m, (math.cos(a) * .5, 0, math.sin(a) * .5), .1)
        elif t == 2:
            # Smuggler's table: chart, coins, a knife.
            m.box((-.12, .004, .22), (.5, .005, .34), PAPER, (0, .3, 0), bevel=0)
            for k in range(7):
                m.ball((-.12 + .19 * math.sin(k * 2.), .008, .22 + .11 * math.cos(k * 3.1)), (.035, .003, .025), D("7c7a48"), 8, 4)
            for k in range(9):
                m.lathe([(0, 0), (.022, 0), (.022, .006), (0, .007)], GOLD, 10, (.2 + .05 * math.cos(k * 2.4) * (k ** .5) * .5, .002 + .003 * (k % 3), -.22 + .05 * math.sin(k * 2.4) * (k ** .5) * .5))
            m.push((.17, .07, .3), (0, .9, math.pi / 2 + .1))
            m.tube((0, -.1, 0), (0, 0, 0), .015, .014, BLACK, 8)
            m.pop()
            bottle(m, (-.3, 0, -.18), .27, .05, D("5f2c12", "paint"))
        elif t == 3:
            m.lathe([(0, .02), (.1, .02), (.16, .09), (.17, .1), (.15, .1), (.1, .035)], CLAYPOT, 20, (.26, 0, .2))
            for k in range(7):
                a = k * 2.4
                m.ball((.26 + math.cos(a) * .07 * (k > 0), .1 + .03 * (k == 0), .2 + math.sin(a) * .07 * (k > 0)), .043, (D("b8442a"), D("d08a2c"), D("7f9a3c"))[k % 3], 11, 8)
            cheese(m, (-.28, 0, .12), .12)
        for k, a in enumerate(STOOLS[t]):
            if t != 0 or k < 2:
                mug(m, (math.cos(a) * .56 - math.sin(a) * .14, .006 if t == 0 else 0, math.sin(a) * .56 + math.cos(a) * .14), a * 3, k % 3 != 2)
        m.pop()
        for a in STOOLS[t]:
            # The front of the chair looks at the table.
            px, pz = x + math.cos(a) * SEAT_R, z + math.sin(a) * SEAT_R
            chair(m, px, pz, math.atan2(math.cos(a), math.sin(a)))
    # Cask for arm wrestling with a pad and two stools.
    x, z = CASK
    put(m, barrel, (x, 0, z), .3, .665)
    m.lathe([(0, .775), (CASK_R - .02, .775), (CASK_R, .765), (CASK_R, .735), (CASK_R - .03, .73), (.3, .73)], tone(m, D("8a5d39", "beam")), 28, (x, 0, z))
    m.lathe([(CASK_R + .003, .738), (CASK_R + .006, .762)], IRON, 28, (x, 0, z))
    for s in (-1, 1):
        m.box((x + s * .02, .783, z + s * .14), (.2, .016, .16), VELVET, bevel=.006)
        stool(m, x + s * CASK_SEAT, z)
        mug(m, (x + s * .1, .775, z - s * .3), s * 2., True)
    for k in range(5):
        m.lathe([(0, 0), (.022, 0), (.022, .006), (0, .007)], GOLD, 10, (x + .3 + .02 * math.sin(k * 2), .775 + .006 * k, z + .2))


def corners(r):
    m = r.hall
    x, z, w, d = BLOCKS[5]
    put(m, barrel, (8.42, 0, 6.02), .4, .95)
    put(m, barrel, (7.62, 0, 6.12), 1.1, .9)
    put(m, barrel, (8.48, 0, 5.2), 2.2, .86)
    put(m, crate, (8.1, 1.04, 6.1), .2, .62)
    m.push((7.6, 0, 5.3))
    for k in range(3):
        put(m, sack, (.14 * k - .05, 0, .02 - .1 * k), k * 1.3, .95 - .1 * k)
    m.pop()
    cask(m, (4.6, .42, -6.5), .4, .74)
    cask(m, (4.6, 1.14, -6.5), .33, .66)
    m.box((4.6, .06, -6.2), (.9, .12, .6), BEAM, bevel=.015)
    put(m, crate, (4.25, 0, -5.68), .1, .42)
    # Broom and bucket below the gallery stairs, plant tub beside the door.
    m.push((-8.45, 0, 6.05))
    m.lathe([(0, 0), (.22, 0), (.29, .38), (.31, .4), (.27, .4), (.25, .34), (0, .34)], tone(m, PINE), 18)
    for y in (.09, .3):
        m.ring((0, y, 0), UP, .235 + .2 * y, .012, IRON, 20, 5)
    for k in range(13):
        a = k * 2.4
        t = np.linspace(0, 1, 8)
        lean = .25 + .4 * (k % 4) / 4
        path = np.stack([np.cos(a) * lean * t ** 1.5, .34 + 1.1 * t - .75 * t ** 3 * lean, np.sin(a) * lean * t ** 1.5], 1)
        m.sweep(path, .05 * np.sin(np.clip(t * .94 + .05, 0, 1) * math.pi) + .004, tone(m, D("52733c", "wool"), .75, 1.2), 6, flat=.18)
    m.pop()


def walls_deco(r):
    m = r.hall
    # Great chart over the dice table.
    m.push((-HX + .13, 2.75, 5.15), (0, math.pi / 2, 0))
    m.box((0, 0, 0), (2.3, 1.5, .05), RICH, bevel=.014)
    m.box((0, 0, .02), (2.14, 1.34, .03), PAPER, bevel=0)
    for k in range(15):
        a = k * 2.4
        q = .2 + .055 * k
        c = (math.cos(a) * q, math.sin(a) * q * .55)
        m.ball((c[0], c[1], .036), (m.rng.uniform(.05, .15), m.rng.uniform(.04, .1), .005), D("6f7a46") if k % 4 else D("a5814b"), 12, 5)
    for k in range(9):
        m.beam((-.85 + .19 * k, -.3 + .12 * math.sin(k * .9), .04), (-.75 + .19 * k, -.3 + .12 * math.sin(k * .9 + .5), .04), .016, D("a3301f"), d=.004, bevel=0)
    for k in range(8):
        a = k * math.pi / 4
        m.tri((.82, .42, .042), (.82 + math.cos(a + .35) * .05, .42 + math.sin(a + .35) * .05, .042), (.82 + math.cos(a) * (.19 if k % 2 == 0 else .11), .42 + math.sin(a) * (.19 if k % 2 == 0 else .11), .042), D("a3301f") if k % 2 == 0 else BLACK, BK)
    m.pop()
    # East wall: net with glass floats, crossed oars, swordfish, life ring.
    m.push((HX - .12, 0, -1.7), (0, -math.pi / 2, 0))
    net(m, (-1.3, 3.9, .02), (1.3, 3.9, .02), 1.7, .17)
    for k in range(7):
        c = (-1. + k * .33, 2.95 - .3 * (k % 3), .12)
        m.ball(c, .1, (D("2f8074", "paint"), D("a25a24", "paint"), D("3c5f8c", "paint"))[k % 3], 14, 9)
        m.ring(c, RT, .102, .007, ROPE, 14, 4)
    for s in (-1, 1):
        m.tube((s * 1.2, 1.3, .16), (-s * .85, 3.55, .16), .028, .028, tone(m, PINE), 9)
        m.beam((s * 1.62, .86, .16), (s * 1.16, 1.35, .16), .17, tone(m, PINE), d=.03, bevel=.012)
    m.pop()
    m.push((HX - .16, 3.75, 1.35), (0, -math.pi / 2, .04))
    m.box((0, 0, -.03), (2.2, .42, .05), RICH, bevel=.014)
    v = np.linspace(0, 1, 15)
    girth = np.interp(v, [0, .05, .25, .5, .8, .93, 1], [.02, .06, .17, .2, .09, .045, .03])
    m.sweep(np.stack([.72 - 1.55 * v, .02 * np.sin(v * 3), .14 + 0 * v], 1), girth, np.array([blend(D("3f6880", "paint"), D("5d8799", "paint"), t) for t in v]), 14, flat=.6)
    m.tube((.7, 0, .14), (1.5, .03, .14), .035, .004, D("48667a", "paint"), 9)
    for face in (BK, -BK):
        m.tri((.35, .16, .14), (-.25, .13, .14), (.0, .5, .14), D("2c4c63", "paint"), face)
        for s in (-1, 1):
            m.tri((-.76, 0, .14), (-1.12, s * .4, .14), (-.92, 0, .14), D("2c4c63", "paint"), face)
    m.ball((.52, .05, .245), .026, BLACK, 9, 6)
    m.pop()
    m.push((HX - .13, 2.2, 3.7), (0, -math.pi / 2, 0))
    for k in range(8):
        t = np.linspace(k * math.tau / 8, (k + 1) * math.tau / 8, 5)
        m.sweep(np.stack([np.cos(t) * .36, np.sin(t) * .36, 0 * t], 1), .085, D("a3301f", "canvas") if k % 2 else CREAM, 10, False)
    m.pop()
    # Slate with the dish of the day beside the bar.
    m.push((5.0, 0, -2.95), (-.14, .35, 0))
    m.box((0, .86, 0), (.92, 1.24, .05), RICH, bevel=.014)
    m.box((0, .86, .022), (.78, 1.1, .02), D("20292a"), bevel=0)
    for s in (-1, 1):
        m.beam((s * .4, .3, 0), (s * .42, 0, 0), .06, RICH)
    m.pop()
    m.beam((5.0, 1.2, -3.1), (5.12, 0, -3.5), .05, RICH)
    # Steering wheel high on the west side of the door, two crossed flags on the east side.
    m.push((-7.35, 4.05, HZ - .12), (0, math.pi, 0))
    m.ring((0, 0, .04), BK, .5, .045, RICH, 32, 8)
    m.ring((0, 0, .04), BK, .15, .05, BRASS, 20, 8)
    for k in range(8):
        a = k * math.pi / 4
        d = vec(math.cos(a), math.sin(a), 0)
        m.sweep([vec(0, 0, .04) + d * q for q in (.12, .3, .5, .56, .64, .72)], [.02, .032, .022, .02, .034, .022], RICH, 8)
    m.pop()
    for s in (-1, 1):
        m.push((2.9 + s * .0, 3.62, HZ - .16), (0, math.pi, s * .5))
        m.tube((0, -.5, 0), (0, 1.05, 0), .02, .016, RICH, 8)
        m.ball((0, 1.07, 0), .035, BRASS, 8, 6)

        def cloth(u, v, s=s):
            return s * (.02 + u * .75), 1.0 - v * .5 - u * .22, .04 * np.sin(u * 8 + v) + .03
        for flip in (False, True):
            m.sheet(cloth, 14, 5, (.75, .5), CLOTH if s > 0 else D("e4d6b4", "canvas"), flip=flip)
        m.pop()
    # Bunting under the trusses, well above every head.
    dyes = [D("b5402f", "canvas"), D("d9a13c", "canvas"), D("2f6f73", "canvas"), D("e4d6b4", "canvas")]
    for a, b in (((-8.7, 5.0, 5.9), (-.2, 5.45, 1.2)), ((-.2, 5.45, 1.2), (8.7, 5.0, 5.9)), ((-.2, 5.45, 1.2), (8.7, 5.0, -3.0)), ((-8.7, 5.0, -2.9), (-.2, 5.45, 1.2))):
        a, b = vec(*a), vec(*b)
        n = 18
        p = [a + (b - a) * k / n - UP * .38 * 4 * (k / n) * (1 - k / n) for k in range(n + 1)]
        m.sweep(p, .009, ROPE, 5)
        for k in range(n):
            q, d = (p[k] + p[k + 1]) / 2, (p[k + 1] - p[k]) * .36
            for face in (BK, -BK):
                m.tri(q - d, q + d, q - UP * .27, dyes[k % 4], face)


def hall(r):
    for make in (floor, walls, windows, roof, street_door, gallery, stairs, bar, hearth, armchair, stage, tables, corners, walls_deco):
        make(r)


# ------------------------------------------------------------------ moving parts
def wheel(r):
    """Chandelier made of a cart wheel, hanging point on top."""
    m, rad = r.hall, .92
    m.ring((0, 0, 0), UP, rad, .055, RICH, 40, 8)
    m.lathe([(rad + .05, -.035), (rad + .064, -.03), (rad + .064, .03), (rad + .05, .035)], IRON, 40)
    m.lathe([(0, -.14), (.07, -.13), (.13, -.06), (.14, .05), (.1, .1), (0, .12)], BEAM, 16)
    for k in range(8):
        a = k * math.tau / 8
        c, s = math.cos(a), math.sin(a)
        m.sweep([(c * q, 0, s * q) for q in (.1, .3, .5, .7, rad)], [.03, .022, .03, .022, .03], RICH, 7)
    for k in range(10):
        a = (k + .5) * math.tau / 10
        x, z = math.cos(a) * rad, math.sin(a) * rad
        m.lathe([(0, .05), (.03, .055), (.06, .085), (.066, .085), (.03, .045), (0, .045)], IRON, 12, (x, 0, z))
        m.push((x, .055, z))
        r.glow.push((x, .055, z))
        candle(r, (0, 0, 0), .12 + .03 * (k % 3), False)
        r.glow.pop()
        m.pop()
    for k in range(4):
        a = (k + .5) * math.tau / 4
        p = vec(math.cos(a) * rad * .96, .05, math.sin(a) * rad * .96)
        for j in range(11):
            q0, q1 = p + (vec(0, .95, 0) - p) * j / 11, p + (vec(0, .95, 0) - p) * (j + 1) / 11
            m.beam(q0, q1, .022 if j % 2 else .013, IRON, d=.008 if j % 2 else .02, bevel=0)
    m.ring((0, 1., 0), RT, .055, .012, IRON, 14, 6)
    m.tube((0, 1.05, 0), (0, 1.45, 0), .011, .011, IRON, 6)


def gull(r):
    """The golden gull with spread wings."""
    m = r.hall
    v = np.linspace(0, 1, 12)
    m.sweep(np.stack([0 * v, .1 + .16 * v ** 2 * 1.6, -.42 + .82 * v], 1), np.interp(v, [0, .2, .5, .75, .88, .95, 1], [.03, .1, .135, .095, .075, .07, .03]), GOLD, 14)
    m.sweep([(0, .355, .4), (0, .345, .47), (0, .315, .52)], [.03, .02, .006], shade(GOLD, .75), 8)
    for s in (-1, 1):
        m.ball((s * .055, .38, .37), .013, BLACK, 7, 5)
        for layer, (n, long) in enumerate(((9, .5), (8, .32))):
            for k in range(n):
                t = k / (n - 1)
                root = vec(s * (.08 + .85 * t), .22 + .34 * math.sin(t * 1.9), .1 - .1 * t)
                tip = root + vec(s * .28 * t, -.1 - .05 * t + .03 * layer, -long * (1 - .25 * t))
                m.sweep([root, root * .45 + tip * .55 + UP * .02, tip], [.05, .06, .014], shade(GOLD, .88 + .16 * ((k + layer) % 2)), 7, flat=.22)
        m.sweep([(s * .05, .22, .1), (s * .4, .47, .1), (s * .75, .56, .05), (s * 1.0, .55, -.02)], [.07, .06, .045, .02], GOLD, 9)
    for k in range(5):
        m.sweep([(0, .12, -.35), ((k - 2) * .07, .1, -.68)], [.04, .03], shade(GOLD, .9 + .05 * (k % 2)), 6, flat=.3)
    m.lathe([(0, 0), (.16, 0), (.17, .03), (.06, .06), (.04, .1)], shade(GOLD, .8), 16)


def main():
    fresh()
    names = wanted()

    def done(part, name, *ao, **more):
        if part.pos and (not names or name in names):
            finish(part, name, *ao, **more)
    r = Room(1877)
    hall(r)
    done(r.hall, "TavernHall", .95, 16, strength=.6, fine=True)
    done(r.glow, "TavernGlow", 0)
    done(r.pane, "TavernPane", 0)
    r = Room(1901)
    wheel(r)
    done(r.hall, "TavernWheel", .4, 10)
    done(r.glow, "TavernWheelGlow", 0)
    r = Room(1911)
    gull(r)
    done(r.hall, "TavernGull", .4, 12)
    export("tavern" if not names else "trial", not names)


if __name__ == "__main__":
    main()
