"""Blender 5.3 • the shipyard harbour at the root of the yard pier: hall, crane, slip, gate, work places and goods.

blender -b --factory-startup --python-exit-code 1 -P tools/world/shipyard.py [-- part names]
Yard1, Yard2 and Yard3 belong to the three grades, YardLot1-3 is the ground before that. Front faces +z. The slip runs down to the water along +z.
Work0-4 are the places of the trades (wood, ore, rope, sails, powder), Work5 the bench of the shipwrights, Goods0-4 one unit of their goods in the depot.
"""
import math
import sys
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *
from town import AWNING, BOARD, BRASS, CREAM, FLOOR, IRON, OAK, OLD, PINE, ROPE, SHAKE, STEP, STONE, TRIM, barrel, basket, crate, lantern, sack
from village import DARK, GUN, TAGS, banner, hull, log, planks, plinth, put

ORE = [D("7a5a4a", "masonry"), D("5f5552", "masonry"), D("8c6547", "masonry")]
CLOTH = D("ddd0b2", "canvas")
CHIPS = D("b08f66", "beam")


def courses(m, w, d, h, rise, level, over=.45, thick=.09):
    """Gable roof with the ridge along x, laid in shingle courses. Eaves at height h, half depth d."""
    r = d + over
    drop = rise * over / d
    slope = math.hypot(r, rise + drop)
    rows = [11, 4, 1][level]
    x = w + over
    for s in (-1, 1):
        n = unit(vec(0, r, s * (rise + drop)))
        for j in range(rows):
            a, b = j / rows, min(1., (j + (1.12 if rows > 1 else 1)) / rows)
            ya, yb = h + rise - (rise + drop) * a, h + rise - (rise + drop) * b
            lift = .045 if rows > 1 else 0
            p = [(-x, ya, s * r * a), (x, ya, s * r * a), (x, yb + lift, s * r * b), (-x, yb + lift, s * r * b)]
            m.quad(*p, shade(SHAKE, m.rng.uniform(.84, 1.03) if rows > 1 else .94), n, [(-x, a * slope), (x, a * slope), (x, b * slope), (-x, b * slope)])
            if rows > 1:
                m.quad(p[3], p[2], vec(*p[2]) - UP * .06, vec(*p[3]) - UP * .06, shade(SHAKE, .5), BK * s)
        low = [(-x, h + rise - thick, 0), (x, h + rise - thick, 0), (x, h - drop - thick, s * r), (-x, h - drop - thick, s * r)]
        m.quad(*low, D("7c6650", "plank"), -n)
        for e in (-1, 1):
            m.quad((e * x, h + rise - thick, 0), (e * x, h + rise + .02, 0), (e * x, h - drop + .05, s * r), (e * x, h - drop - thick, s * r), OAK, RT * e)
        if level < 2:
            m.beam((-x, h - drop - .03, s * r), (x, h - drop - .03, s * r), .1, OAK, bevel=0)
    if level < 2:
        m.beam((-x - .03, h + rise + .05, 0), (x + .03, h + rise + .05, 0), .17, shade(OAK, .9), bevel=.02 if level == 0 else 0)


def trestle(m, at, wide=.9, h=.72, turn=0.):
    m.push(at, (0, turn, 0))
    m.box((0, h, 0), (wide, .11, .13), OAK, bevel=.012)
    for x in (-1, 1):
        for z in (-1, 1):
            m.beam((x * (wide / 2 - .1), h - .02, 0), (x * (wide / 2 + .02), 0, z * .26), .07, OLD, bevel=0)
    m.pop()


def coil(m, at, r=.3, turns=4, thick=.05):
    for k in range(turns):
        m.ring((at[0], at[1] + thick + k * thick * 1.8, at[2]), UP, r + .015 * math.sin(k * 2.), thick, shade(ROPE, m.rng.uniform(.85, 1.1)), 20, 7)


def bolt(m, a, b, r, dye=CLOTH):
    """Rolled sail cloth."""
    m.tube(a, b, r, r, shade(dye, m.rng.uniform(.92, 1.05)), 14)
    mid = [vec(*a) * (1 - t) + vec(*b) * t for t in (.25, .75)]
    for p in mid:
        m.ring(p, unit(vec(*b) - vec(*a)), r + .008, .014, ROPE, 14, 5)


def ladder(m, a, b, wide=.42, steps=7):
    a, b = vec(*a), vec(*b)
    side = unit(np.cross(b - a, vec(b[2] - a[2], 0, a[0] - b[0]) + BK * 1e-3)) if abs(a[0] - b[0]) + abs(a[2] - b[2]) > .01 else RT
    side = unit(vec(side[0], 0, side[2])) if abs(side[1]) < .9 else RT
    for s in (-1, 1):
        m.beam(a + side * s * wide / 2, b + side * s * wide / 2, .07, OAK, bevel=0)
    for k in range(steps):
        p = a + (b - a) * (k + .6) / steps
        m.tube(p - side * wide / 2, p + side * wide / 2, .025, .025, OLD, 7)


# ------------------------------------------------------------------ the three grades
def hall(m, level):
    """Open carpenter's hall, 9 x 6 m."""
    w, d, h, rise = 4.4, 2.9, 3.15, 2.0
    b = .014 if level == 0 else 0
    plinth(m, w + .1, d + .1, level, 31, .22)
    if level > 1:
        m.box((0, 1.6, -d + .06), (w * 2, 2.9, .12), BOARD, bevel=0)
        for s in (-1, 1):
            m.box((s * (w - .06), 1.6, 0), (.12, 2.9, d * 2), BOARD, bevel=0)
            m.quad((s * w, h, -d), (s * w, h, d), (s * w, h + rise, 0), (s * w, h + rise, 0), BOARD, RT * s)
        courses(m, w, d, h, rise, level)
        return
    xs = np.linspace(-w + .1, w - .1, 4)
    for x in xs:
        for z in (-d + .1, d - .1):
            m.box((x, (h + .2) / 2, z), (.24, h - .2, .24), shade(OAK, m.rng.uniform(.85, 1.1)), bevel=b)
        m.beam((x, h, -d + .1), (x, h, d - .1), .2, OAK, bevel=b)
        m.beam((x, h, 0), (x, h + rise - .1, 0), .15, OAK, bevel=0)
        for s in (-1, 1):
            m.beam((x, h, s * (d - .1)), (x, h + rise - .08, 0), .15, OAK, bevel=0)
            if level == 0:
                m.beam((x, h - .8, s * (d - .1)), (x, h, s * (d - .9)), .11, OLD, bevel=0)
    for z in (-d + .1, d - .1):
        m.beam((-w - .1, h + .02, z), (w + .1, h + .02, z), .22, OAK, bevel=b)
    # Boarded back, half-height sides, louvred gables.
    n = 30 if level == 0 else 1
    for k in range(n):
        x = -w + (k + .5) * 2 * w / n
        m.box((x, 1.65, -d + .03), (2 * w / n - (.012 if n > 1 else 0), 2.86, .07), shade(BOARD, m.rng.uniform(.8, 1.02)), bevel=0)
    for s in (-1, 1):
        for k in range(4 if level == 0 else 1):
            hh = 1.2 / (4 if level == 0 else 1)
            m.box((s * (w - .02), .22 + hh * (k + .5), -.25), (.07, hh - .015, d * 2 - .7), shade(BOARD, m.rng.uniform(.8, 1.)), bevel=0)
        for k in range(7 if level == 0 else 1):
            if level == 0:
                y = h + .1 + k * .26
                half = (d + .1) * (1 - (y - h + .13) / rise)
                if half > .1:
                    m.box((s * (w - .02), y + .12, 0), (.05, .24, half * 2), shade(BOARD, .8 + .04 * k), bevel=0)
            else:
                m.quad((s * w, h, -d), (s * w, h, d), (s * w, h + rise, 0), (s * w, h + rise, 0), BOARD, RT * s)
                m.quad((s * w, h, -d), (s * w, h, d), (s * w, h + rise, 0), (s * w, h + rise, 0), DARK, -RT * s)
    courses(m, w, d, h, rise, level)
    # Work bench along the back, planks in the rafters, ribs leaning on the wall.
    m.box((-1.7, 1.02, -d + .62), (4.6, .1, .8), PINE, bevel=b)
    for x in (-3.8, -1.7, .4):
        m.box((x, .6, -d + .62), (.14, .78, .6), OAK, bevel=0)
    m.box((-1.7, .5, -d + .62), (4.4, .05, .6), OLD, bevel=0)
    if level == 0:
        for k, x in enumerate(np.linspace(-3.6, .1, 9)):
            m.beam((x, 1.62, -d + .1), (x + .02, 2.1 + .1 * (k % 3), -d + .1), .035, PINE, bevel=0)
            m.box((x + .01, 2.12 + .1 * (k % 3), -d + .13), (.17, .07, .05) if k % 2 else (.06, .2, .025), IRON, bevel=.006)
        m.box((-1.75, 1.6, -d + .1), (4.4, .06, .06), OAK, bevel=0)
        m.box((-3.2, 1.2, -d + .6), (.3, .24, .22), IRON, bevel=.02)
        put(m, basket, (-.4, 1.08, -d + .62), 0., .8)
        for k in range(5):
            m.box((-2.2 + k * .22, 1.1, -d + .5 + .05 * (k % 2)), (.1, .06, .34), shade(PINE, .9 + .05 * k), bevel=.008)
    for k in range(6 if level == 0 else 3):
        m.box((0, h + .13 + .07 * (k // 3), -1.2 + .32 * (k % 3)), (w * 1.7, .06, .28), shade(PINE, m.rng.uniform(.84, 1.1)), bevel=0)
    t = np.linspace(0, 1, 9)
    for k in range(4 if level == 0 else 2):
        x = 1.5 + k * .55
        q = np.stack([x + .55 * np.sin(t * 1.9), .24 + 2.3 * t, -d + .3 + .3 * (1 - t)], 1)
        m.sweep(q, .06, shade(PINE, m.rng.uniform(.8, 1.1)), 6)
    trestle(m, (1.9, .24, .4), 1.1, .7)
    trestle(m, (3.5, .24, .4), 1.1, .7)
    for k in range(3):
        m.box((2.7, 1.04 + .07 * k, .22 + .16 * k), (2.9, .06, .3), shade(PINE, 1. - .06 * k), bevel=.006 if level == 0 else 0)
    # Sign over the entrance: hammer and adze on a painted board.
    m.box((0, h - .05, d + .14), (2.3, .86, .07), shade(TRIM, .95), bevel=b)
    for s in (-1, 1):
        m.box((s * 1.13, h - .05, d + .19), (.06, .86, .05), BRASS, bevel=0)
        m.box((0, h - .05 + s * .41, d + .19), (2.3, .05, .05), BRASS, bevel=0)
        m.beam((-s * .42, h - .34, d + .21), (s * .3, h + .2, d + .21), .06, PINE, d=.04, bevel=0)
        m.push((s * .33, h + .22, d + .22), (0, 0, -s * .92))
        m.box((0, 0, 0), (.13, .32, .06) if s > 0 else (.1, .26, .05), BRASS, bevel=.012 if level == 0 else 0)
        m.pop()
    for s in (-1, 1):
        m.push((s * 2.95, h - 1.02, d - .1), (0, 0, 0))
        lantern(m, .62, True, level)
        m.pop()


def crane(m, level):
    """Slewing crane on a stone drum with a treadwheel. The jib reaches out along +z."""
    b = .02 if level == 0 else 0
    m.lathe([(0, 1.0), (1.42, 1.0), (1.55, .92), (1.55, .6), (1.66, .55), (1.72, -1.8), (0, -1.8)], shade(STONE, .95), 28 if level == 0 else 12)
    if level == 0:
        for k in range(14):
            a = k * math.tau / 14
            m.box((math.sin(a) * 1.5, .78, math.cos(a) * 1.5), (.6, .3, .2), shade(STEP, m.rng.uniform(.85, 1.05)), (0, a, 0), bevel=.02)
    m.tube((0, .9, 0), (0, 8.1, 0), .3, .24, OAK, 14 if level == 0 else 7)
    m.box((0, 1.12, 0), (2.3, .22, 2.3), OLD, bevel=b)
    tip = vec(0, 9.1, 5.7)
    for s in (-1, 1):
        m.beam((s * .3, 2.0, .2), tip + RT * s * .12, .24, OAK, bevel=b)
        m.beam((s * .95, 1.2, -.95), (s * .22, 6.4, -.1), .18, OAK, bevel=b)
        m.beam((s * .28, 7.9, 0), tip + RT * s * .1 - BK * .1, .09, IRON, bevel=0)
    for t in (.3, .52, .74):
        p = vec(0, 2.0, .2) * (1 - t) + tip * t
        m.box(p, (.72 - .38 * t, .13, .13), OLD, bevel=0)
    m.beam((0, 5.6, .1), vec(0, 2.0, .2) * .42 + tip * .58, .16, OAK, bevel=0)
    m.box((0, 8.15, 0), (.7, .24, .7), IRON, bevel=b)
    m.tube(tip - RT * .2, tip + RT * .2, .3, .3, OLD, 16 if level < 2 else 8)
    m.tube((0, 8.35, 0), (0, 9.7, 0), .04, .025, OAK, 8)
    if level < 2:
        for f in (False, True):
            m.sheet(lambda u, v: (.03 + u * 1.3, 9.62 - v * .8 * (1 - .28 * u) - .1 * u, .09 * u * np.sin(u * 7. + v)), 12, 4, (1.3, .8), shade(AWNING, .96), flip=f)
    # Treadwheel beside the post.
    c = vec(1.35, 3.05, -.75)
    R = 1.55
    for x in (-.42, .42):
        m.ring(c + RT * x, RT, R, .075, OAK, 28 if level == 0 else 14, 6 if level == 0 else 4)
        for k in range(4 if level < 2 else 2):
            a = k * math.pi / 4
            q = vec(0, math.sin(a), math.cos(a)) * R
            m.beam(c + RT * x - q, c + RT * x + q, .09, OLD, bevel=0)
    n = [30, 14, 8][level]
    for k in range(n):
        a = k * math.tau / n
        m.box(c + vec(0, math.sin(a), math.cos(a)) * (R - .04), (.84, .035, math.tau * R / n * .9), shade(PINE, m.rng.uniform(.8, 1.08)), (math.pi / 2 - a, 0, 0), bevel=0)
    m.tube(c - RT * 1.5, c + RT * .7, .11, .11, IRON, 10)
    for s in (-1, 1):
        m.beam((c[0] + .72, 1.15, c[2] + s * .9), (c[0] + .66, c[1], c[2]), .15, OAK, bevel=0)
    # Hoisting rope and a load of timber.
    m.rope(c + UP * .11 - RT * .9, (0, 7.6, .12), .025, ROPE, 0, 2, 5)
    m.rope((0, 7.6, .12), tip + UP * .3, .025, ROPE, 0, 2, 5)
    low = tip * vec(1, 0, 1) + UP * 4.3 + BK * .3
    m.rope(tip + BK * .3, low, .025, ROPE, 0, 2, 5)
    if level < 2:
        m.box(low - UP * .15, (.2, .34, .18), OLD, bevel=.03 if level == 0 else 0)
        m.ring(low - UP * .42, RT, .11, .028, IRON, 14, 5)
        for s in (-1, 1):
            m.rope(low - UP * .5, low - UP * 1.45 + RT * s * .95, .018, ROPE, 0, 2, 5)
        for k in range(5):
            log(m, low + vec(-1.35, -1.55 - .25 * (k // 3), (k % 3 - 1) * .27 + .13 * (k // 3)), low + vec(1.35, -1.55 - .25 * (k // 3), (k % 3 - 1) * .27 + .13 * (k // 3)), .13)
        m.push((-.95, 1.24, .95), (0, .6, 0))
        lantern(m, .7, False, level)
        m.pop()


def slip(m, level):
    """Slipway with a hull in frame between two scaffolds. y = 0 is the ground three metres above the water line."""
    b = .016 if level == 0 else 0
    fall = .165
    top = .55

    def y(z):
        return top - fall * (z + 6.)
    # Ways and cross timbers.
    for s in (-1, 1):
        m.beam((s * .95, y(-6.2), -6.2), (s * .95, y(7.4), 7.4), .34, shade(OAK, 1.05), d=.34, bevel=b)
        if level < 2:
            m.beam((s * .95, y(-6.2) + .2, -6.2), (s * .95, y(7.4) + .2, 7.4), .12, shade(OLD, .8), d=.06, bevel=0)
    for z in np.linspace(-5.9, 7., [14, 8, 4][level]):
        m.box((0, y(z) - .3, z), (4.6, .26, .3), shade(OLD, m.rng.uniform(.8, 1.05)), bevel=b)
        for s in (-1, 1):
            m.tube((s * 1.9, y(z) - 2.6, z), (s * 1.9, y(z) - .2, z), .15, .14, OAK, 8 if level == 0 else 5)
    # The hull in frame.
    tilt = math.atan(fall)
    m.push((0, y(-.2) + .62, -.2), (tilt, 0, 0))
    beam, deep, long = 1.75, 1.75, 4.5
    t = np.linspace(-1, 1, [21, 11, 7][level])
    s = np.linspace(0, 1, [10, 6, 4][level])
    m.box((0, .02, 0), (.2, .3, long * 2), OAK, bevel=b)
    if level < 2:
        for z in np.linspace(-3.6, 3.6, 6):
            m.box((0, -.34, z), (1.5, .42, .3), OLD, bevel=b)
    for k in t:
        if abs(k) > .97:
            continue
        x, yy = hull(np.array(k), s, beam, deep, .55)
        for e in (-1, 1):
            m.sweep(np.stack([x * e, yy + .14, np.full(len(s), k * long)], 1), .075, shade(PINE, m.rng.uniform(.82, 1.1)), 6 if level == 0 else 4)
    nu, nv = (24, 7) if level == 0 else (10, 3)
    for e in (-1, 1):
        for f in (False, True):
            m.sheet(lambda u, v, e=e: (hull(u * 2 - 1, v * .52, beam, deep, .55)[0] * e * 1.035, hull(u * 2 - 1, v * .52, beam, deep, .55)[1] + .13, (u * 2 - 1) * long), nu, nv, (long * 2, 1.7), D("a07c56", "plank"), flip=f)
        z = np.linspace(-1, 1, 19)
        for lift in ((1., .84) if level == 0 else (1.,)):
            x, yy = hull(z, np.full(19, lift), beam, deep, .55)
            m.sweep(np.stack([x * e * 1.04, yy + .16, z * long], 1), .07, shade(OAK, 1.1), 6 if level == 0 else 4)
    m.beam((0, 0, long - .04), (0, 2.75, long + .5), .2, OAK, bevel=b)
    m.beam((0, 0, -long + .04), (0, 2.35, -long - .1), .2, OAK, bevel=b)
    if level < 2:
        for k in (-.55, 0., .5):
            x, yy = hull(np.array(k), np.array(.8), beam, deep, .55)
            m.box((0, float(yy) + .14, k * long), (float(x) * 2, .12, .16), OLD, bevel=0)
        for k in range(4):
            m.box((-.5 + k * .3, 1.62, -.6), (.27, .05, 3.4), shade(PINE, m.rng.uniform(.85, 1.1)), bevel=0)
    m.pop()
    # Scaffolds on both sides with plank walks, ladders and lanterns.
    zs = np.linspace(-4.6, 3.4, 4)
    for s in (-1, 1):
        for z in zs:
            for x in (2.25, 3.1):
                m.tube((s * x, y(z) - 3.2, z), (s * x, 3.5 - .06 * (z + 4.6), z), .085, .07, shade(PINE, m.rng.uniform(.75, 1.)), 8 if level == 0 else 5)
            for q in (1.35, 2.75):
                m.beam((s * 2.1, q, z), (s * 3.25, q, z), .1, OLD, bevel=0)
        for q in (1.42, 2.82):
            for k in range(3 if level == 0 else 1):
                wide = .92 / (3 if level == 0 else 1)
                m.box((s * (2.68 + (k - (1 if level == 0 else 0)) * .31), q, -.6), (wide - .02, .055, 8.7), shade(PINE, m.rng.uniform(.82, 1.1)), bevel=0)
        if level < 2:
            m.rope((s * 3.1, 3.35, zs[0]), (s * 3.1, 2.95, zs[-1]), .02, ROPE, .16, 10, 5)
            for a, c in zip(zs, zs[1:]):
                m.beam((s * 3.12, -.2, a), (s * 3.12, 1.35, c), .07, OLD, bevel=0)
            ladder(m, (s * 2.68, -.1, -5.6), (s * 2.68, 1.6, -4.95), .5, 6)
            m.push((s * 3.1, 3.5 - (.0 if s < 0 else .48), zs[0] if s < 0 else zs[-1]), (0, 0, 0))
            lantern(m, .66, False, level)
            m.pop()
    # Sheer legs over the stern and flags.
    peak = vec(0, 7.2, -5.2)
    for s in (-1, 1):
        m.beam((s * 2.5, -.4, -6.), peak + RT * s * .1, .22, OAK, bevel=b)
    m.beam((-1.35, 3.6, -5.62), (1.35, 3.6, -5.62), .15, OAK, bevel=0)
    for s in (-1, 1):
        m.rope(peak, (s * 3.4, -.3, -7.3), .03, ROPE, .06, 8, 5)
        m.beam((s * 3.4, -.8, -7.3), (s * 3.5, .12, -7.38), .1, OAK, bevel=0)
    if level < 2:
        m.box(peak - UP * .1, (.36, .4, .3), IRON, bevel=b)
        m.rope(peak - UP * .3 + BK * .2, vec(0, 3.7, -4.7), .022, ROPE, 0, 2, 5)
        m.box((0, 3.6, -4.7), (.2, .34, .18), OLD, bevel=.03 if level == 0 else 0)
        banner(m, (0, 7.1, -5.2), 1.7, 1.5, .95)


def gate(m, level):
    """Entrance arch over the yard road, 5 m wide."""
    b = .018 if level == 0 else 0
    for s in (-1, 1):
        m.box((s * 2.6, -.35, 0), (.8, 1.5, .8), STONE, bevel=.03 if level == 0 else 0)
        m.box((s * 2.6, 2.3, 0), (.3, 3.9, .3), OAK, bevel=b)
        m.beam((s * 2.5, 2.9, 0), (s * 1.6, 4.05, 0), .16, OLD, bevel=0)
        if level < 2:
            m.push((s * 2.6, 2.75, .32), (0, 0, 0))
            lantern(m, .62, True, level)
            m.pop()
    m.beam((-3.3, 4.2, 0), (3.3, 4.2, 0), .3, OAK, bevel=b)
    m.beam((-2.7, 5.05, 0), (2.7, 5.05, 0), .16, OAK, bevel=b)
    for s in (-1, 1):
        m.box((s * 1.75, 4.62, 0), (.14, .8, .14), OAK, bevel=0)
    m.box((0, 4.63, 0), (3.2, .7, .1), shade(TRIM, .95), bevel=b)
    # Anchor on both sides of the board.
    for z in (-1, 1):
        q = z * .09
        m.box((0, 4.62, q), (.07, .5, .05), BRASS, bevel=0)
        m.box((0, 4.78, q), (.32, .06, .05), BRASS, bevel=0)
        m.ring((0, 4.93, q), BK, .06, .02, BRASS, 12, 5)
        a = np.linspace(-1.15, 1.15, 9)
        m.sweep(np.stack([.27 * np.sin(a), 4.65 - .27 * np.cos(a), np.full(9, q)], 1), .032, BRASS, 5)
        for s in (-1, 1):
            m.ball((s * .95, 4.63, q), (.12, .12, .03), BRASS, 10, 6)
    if level < 2:
        m.lathe([(0, 0), (.05, 0), (.09, -.05), (.12, -.2), (.2, -.33), (.17, -.34), (0, -.2)], BRASS, 16, (2.0, 4.02, 0))
        m.rope((2.0, 3.72, 0), (2.05, 2.6, 0), .012, ROPE, 0, 2, 5)


# ------------------------------------------------------------------ places of work
def wood(m, level):
    """Saw horses with a trunk, a chopping block and logs."""
    trestle(m, (-.8, 0, 0), .8, .62, math.pi / 2)
    trestle(m, (.8, 0, 0), .8, .62, math.pi / 2)
    log(m, (-1.6, .86, 0), (1.6, .86, .03), .2)
    m.tube((-.02, 0, 1.0), (-.02, .5, 1.0), .3, .27, D("6d5642", "bark"), 14, top=CHIPS)
    for k in range(5):
        log(m, (-1.5 + .02 * k, .17 + .29 * (k // 3), -1.35 + .36 * (k % 3) + .18 * (k // 3)), (1.3, .17 + .29 * (k // 3), -1.35 + .36 * (k % 3) + .18 * (k // 3)), .16)
    if level == 0:
        for _ in range(26):
            p = (m.rng.uniform(-1.4, 1.4), .015, m.rng.uniform(.1, 1.5))
            m.box(p, (m.rng.uniform(.05, .14), .014, m.rng.uniform(.03, .06)), shade(CHIPS, m.rng.uniform(.8, 1.2)), (0, m.rng.uniform(0, 3), 0), bevel=0)


def ore(m, level):
    """Heap of ore with an anvil and a barrow."""
    for k in range(34 if level == 0 else 14):
        a, r = m.rng.uniform(0, math.tau), m.rng.uniform(0, 1.) ** .6
        y = .62 * (1 - r) + .1
        q = m.rng.uniform(.14, .27)
        m.ball((math.cos(a) * r * 1.25, y, -.35 + math.sin(a) * r * .8), (q, q * .8, q), shade(ORE[k % 3], m.rng.uniform(.8, 1.15)), 7, 5, rot=(a, r * 5, 0))
    m.ball((0, .1, -.35), (1.15, .5, .75), shade(ORE[1], .7), 12, 6)
    m.box((1.75, .3, .35), (.42, .6, .42), OAK, bevel=.02)
    m.box((1.75, .7, .35), (.5, .2, .2), IRON, bevel=.03)
    m.box((2.05, .73, .35), (.2, .1, .12), IRON, bevel=.02)
    m.push((-1.75, .0, .45), (0, .5, 0))
    m.box((0, .45, 0), (.62, .3, .8), PINE, bevel=.012)
    for s in (-1, 1):
        m.beam((s * .26, .36, .6), (s * .3, .5, -1.0), .06, OAK, bevel=0)
        m.beam((s * .28, .42, -.35), (s * .3, 0, -.45), .06, OAK, bevel=0)
    m.tube((-.05, .2, .68), (.05, .2, .68), .2, .2, OLD, 14)
    for k in range(5):
        m.ball((m.rng.uniform(-.2, .2), .62, m.rng.uniform(-.3, .3)), (.14, .11, .14), shade(ORE[k % 3], 1.05), 7, 5)
    m.pop()


def ropes(m, level):
    """Rope walk, 8 m along x: wheel, trestles and three strands."""
    for x in (-2.6, -.2, 2.2):
        for z in (-.42, .42):
            m.box((x, .55, z), (.11, 1.1, .11), OAK, bevel=0)
        m.box((x, 1.1, 0), (.12, .1, 1.05), OAK, bevel=0)
        for z in (-.27, 0, .27):
            m.beam((x, 1.13, z), (x, 1.27, z), .03, IRON, bevel=0)
    for k, z in enumerate((-.27, 0, .27)):
        m.rope((-3.9, 1.2, z * .7), (3.6, 1.2, z), .032, shade(ROPE, .9 + .1 * k), .05, 14 if level == 0 else 5, 6)
    for z in (-.4, .4):
        m.beam((-4.2, 0, z), (-4.05, 1.75, z * .5), .13, OAK, bevel=0)
        m.beam((-3.5, 0, z), (-4.05, 1.4, z * .5), .1, OLD, bevel=0)
    m.ring((-4.08, 1.2, 0), RT, .62, .045, OAK, 24, 6)
    for k in range(3):
        a = k * math.pi / 3
        q = vec(0, math.sin(a), math.cos(a)) * .62
        m.beam(vec(-4.08, 1.2, 0) - q, vec(-4.08, 1.2, 0) + q, .055, OLD, bevel=0)
    m.box((3.75, .35, 0), (.5, .16, 1.0), OLD, bevel=.012)
    m.box((3.75, .85, 0), (.14, 1.0, .5), OAK, bevel=.012)
    for x in (3.55, 3.95):
        m.tube((x, .2, -.56), (x, .2, .56), .16, .16, OLD, 12)
    coil(m, (.9, 0, -1.0), .34, 4 if level == 0 else 2)
    coil(m, (1.75, 0, -.95), .28, 3 if level == 0 else 2)
    for k in range(3):
        m.push((-1.6 + k * .5, 0, -1.0), (0, k, 0))
        m.lathe([(0, 0), (.2, 0), (.23, .2), (.17, .5), (.05, .6), (0, .6)], D("b59a62", "thatch"), 10)
        m.pop()


def sails(m, level):
    """Sail maker's table, a finished sail on its frame and bolts of cloth."""
    m.box((0, .78, .1), (2.6, .08, 1.0), PINE, bevel=.012)
    for x in (-1.15, 1.15):
        for z in (-.28, .48):
            m.box((x, .38, z), (.1, .76, .1), OAK, bevel=0)

    def cloth(u, v):
        x = -.95 + u * 2.4
        out = np.clip(v - .62, 0, 1)
        return x, .845 + .018 * np.sin(u * 13) * np.sin(v * 9) - out * 1.5, -.36 + np.minimum(v, .66) * 1.52 + out * .06 + .03 * np.sin(u * 11) * out * 3
    m.sheet(cloth, 18 if level == 0 else 8, 14 if level == 0 else 7, (2.4, 1.5), CLOTH, flip=True)
    m.sheet(cloth, 18 if level == 0 else 8, 14 if level == 0 else 7, (2.4, 1.5), shade(CLOTH, .8))
    for x in (-1.7, 1.7):
        m.box((x, 1.35, -1.1), (.12, 2.7, .12), OAK, bevel=0)
        m.beam((x, .9, -1.1), (x, 0, -1.7), .08, OLD, bevel=0)
    m.tube((-1.9, 2.62, -1.1), (1.9, 2.62, -1.1), .06, .06, OAK, 9)

    def sail(u, v):
        return -1.5 + 3.0 * u + 0 * v, 2.55 - 2.05 * v - .09 * np.sin(u * math.pi) * v, -1.1 + .24 * np.sin(v * math.pi) * np.sin(u * math.pi)
    for f in (False, True):
        m.sheet(sail, 14 if level == 0 else 6, 10 if level == 0 else 5, (3., 2.), CLOTH if f else shade(CLOTH, .9), flip=f)
    for k in range(3):
        bolt(m, (1.75, .16 + .27 * (k // 2), .2 + .33 * (k % 2) + .16 * (k // 2)), (2.6, .16 + .27 * (k // 2), .3 + .33 * (k % 2) + .16 * (k // 2)), .155)
    put(m, basket, (-1.0, .84, .3), 0., .55)


def powder(m, level):
    """Powder mill in miniature: tub, casks and a canvas awning, well away from the others."""
    for x in (-1.5, 1.5):
        m.box((x, 1.1, -.9), (.11, 2.2, .11), OAK, bevel=0)
        m.box((x, .95, .9), (.11, 1.9, .11), OAK, bevel=0)

    def roofing(u, v):
        return -1.75 + 3.5 * u, 2.22 - .34 * v - .14 * np.sin(u * math.pi) * np.sin(v * math.pi), -1.15 + 2.3 * v + 0 * u
    for f in (False, True):
        m.sheet(roofing, 12 if level == 0 else 5, 8 if level == 0 else 4, (3.5, 2.3), AWNING if f else shade(AWNING, .8), flip=f)
    m.lathe([(0, .1), (.5, .1), (.52, .5), (.58, .5), (.56, 0), (0, 0)], OLD, 18 if level == 0 else 10, (-.55, 0, .1))
    m.ball((-.55, .34, .1), (.5, .12, .5), D("2c2a2a", "plain"), 14, 6)
    m.beam((-.4, .3, .15), (-.1, 1.25, .35), .06, PINE, bevel=0)
    for k, (x, z) in enumerate(((.75, -.45), (1.15, .1), (.55, .25))):
        m.push((x, 0, z), (0, k * 1.3, 0), .66)
        barrel(m, 20 if level == 0 else 9)
        m.pop()
    m.push((.82, .72, -.1), (0, .4, 0), .56)
    barrel(m, 18 if level == 0 else 8)
    m.pop()
    put(m, sack, (-1.15, 0, -.55), .5, .85)


def desk(m, level):
    """Foreman's table with plans, and a board with the orders of the day."""
    m.box((0, .82, 0), (1.5, .07, .8), PINE, bevel=.012)
    for x in (-.62, .62):
        for z in (-.3, .3):
            m.box((x, .4, z), (.09, .8, .09), OAK, bevel=0)
    m.box((-.15, .862, .02), (.85, .012, .56), shade(CREAM, 1.1), (0, .08, 0), bevel=0)
    bolt(m, (.35, .9, -.25), (.35, .9, .25), .045, shade(CREAM, 1.05))
    m.push((.58, .855, -.18), (0, .4, 0))
    lantern(m, .42, False, level)
    m.pop()
    for x in (-.85, .85):
        m.box((x, 1.1, -.75), (.11, 2.2, .11), OAK, bevel=0)
    m.box((0, 1.62, -.75), (1.75, 1.0, .07), shade(PINE, .9), bevel=.012)
    m.box((0, 2.25, -.72), (2.1, .07, .4), SHAKE, bevel=0)
    for k, (x, y, w, h) in enumerate(((-.5, 1.7, .5, .62), (.1, 1.62, .42, .5), (.56, 1.74, .34, .44))):
        m.box((x, y, -.70), (w, h, .014), shade(CREAM, 1.12 - .08 * k), (0, 0, .04 * (k - 1)), bevel=0)
        m.ball((x, y + h / 2 - .05, -.685), .02, BRASS, 7, 5)
    # A ship drawn on the largest sheet.
    a = np.linspace(-1.2, 1.2, 9)
    m.sweep(np.stack([-.5 + .16 * np.sin(a), 1.68 - .1 * np.cos(a), np.full(9, -.69)], 1), .01, OLD, 4)
    m.box((-.5, 1.78, -.69), (.012, .3, .01), OLD, bevel=0)



def bench(m, level):
    """Shipwrights' trestles with a plank being shaped, tools and shavings."""
    for x in (-.75, .75):
        trestle(m, (x, 0, 0), .6, .78, math.pi / 2)
    m.box((0, .88, 0), (2.3, .09, .36), PINE, bevel=.01)
    m.box((.5, .97, .02), (.3, .1, .09), OAK, bevel=.012)
    m.box((-.45, .945, .06), (.42, .02, .1), IRON, (0, .3, 0), bevel=0)
    m.beam((-.86, .95, .02), (-.62, .95, .1), .045, OLD, bevel=0)
    m.box((-1.45, .2, -.1), (.46, .3, .3), OLD, bevel=.012)
    m.tube((-1.66, .5, -.1), (-1.24, .5, -.1), .02, .02, OAK, 7)
    if level == 0:
        for _ in range(22):
            m.box((m.rng.uniform(-1.1, 1.1), .014, m.rng.uniform(-.5, .7)), (m.rng.uniform(.06, .15), .014, .03), shade(CHIPS, m.rng.uniform(.85, 1.25)), (0, m.rng.uniform(0, 3), 0), bevel=0)


def staked(m, w, d, level, step=2.2):
    """Staked out ground, w and d are half sizes."""
    n, k = max(2, round(w * 2 / step)), max(2, round(d * 2 / step))
    ring = [(-w + 2 * w * i / n, -d) for i in range(n)] + [(w, -d + 2 * d * i / k) for i in range(k)]
    ring += [(w - 2 * w * i / n, d) for i in range(n)] + [(-w, d - 2 * d * i / k) for i in range(k)]
    for x, z in ring:
        m.box((x, .1, z), (.09, 1.5, .09), shade(OLD, m.rng.uniform(.8, 1.1)), (m.rng.uniform(-.05, .05), 0, m.rng.uniform(-.05, .05)), bevel=0)
    if level < 2:
        for a, b in zip(ring, ring[1:] + ring[:1]):
            m.rope((a[0], .74, a[1]), (b[0], .74, b[1]), .014, ROPE, .09, 6, 5)


def timber(m, at, turn, long, rows, dye=PINE):
    m.push(at, (0, turn, 0))
    for j in range(rows):
        for k in range(4 - j % 2):
            m.box((m.rng.uniform(-.08, .08), .12 + j * .17, (k - 1.5 + .5 * (j % 2)) * .34), (long, .13, .29), shade(dye, m.rng.uniform(.78, 1.12)), bevel=0)
    m.pop()


def lot1(m, level):
    """Ground of the hall before it stands."""
    staked(m, 4.4, 2.9, level)
    timber(m, (-1.9, 0, .5), .12, 3.2, 4 if level == 0 else 3)
    timber(m, (2.3, 0, -.7), 1.35, 2.6, 3, OLD)
    for k in range(9 if level == 0 else 4):
        m.box((.4 + .62 * (k % 3), .13 + .24 * (k // 6), 1.5 + .4 * (k // 3 % 2)), (.54, .24, .34), shade(STEP, m.rng.uniform(.8, 1.1)), (0, m.rng.uniform(-.1, .1), 0), bevel=.02 if level == 0 else 0)


def lot2(m, level):
    """Ground of the crane: a ring of stones around the post hole."""
    for k in range(14 if level == 0 else 8):
        a = k * math.tau / (14 if level == 0 else 8)
        m.box((math.sin(a) * 1.4, .1, math.cos(a) * 1.4), (.6, .42 + m.rng.uniform(-.08, .08), .42), shade(STEP, m.rng.uniform(.78, 1.08)), (0, a, 0), bevel=.03 if level == 0 else 0)
    m.lathe([(0, .16), (1.25, .12), (1.3, -.6), (0, -.6)], D("6b5138", "earth"), 16)
    log(m, (-1.1, .36, -.3), (1.3, .36, .2), .2)


def lot3(m, level):
    """Ground of the slip: stakes, the first keel blocks and long timber."""
    staked(m, 2.9, 5.2, level, 2.6)
    for z in np.linspace(-4., 3.6, 5):
        m.box((0, .12, z), (1.7, .34, .42), shade(OLD, m.rng.uniform(.8, 1.08)), bevel=.015 if level == 0 else 0)
    timber(m, (1.75, 0, -1.2), math.pi / 2, 4.4, 3 if level == 0 else 2)


def goods(i, m, level):
    """One unit of the depot, about 1.5 x 0.65 m."""
    if i == 0:
        for j in range(5):
            for k in range(3):
                m.box((m.rng.uniform(-.04, .04), .06 + j * .1, (k - 1) * .2), (1.5, .075, .185), shade(PINE, m.rng.uniform(.8, 1.15)), bevel=.006 if level == 0 else 0)
            for x in (-.5, .5):
                m.box((x, .012 + j * .1, 0), (.06, .025, .6), OLD, bevel=0)
    elif i == 1:
        for x in (-.38, .38):
            m.box((x, .25, 0), (.68, .06, .54), OLD, bevel=0)
            for s in (-1, 1):
                m.box((x, .25, s * .28), (.72, .5, .05), PINE, bevel=.008 if level == 0 else 0)
                m.box((x + s * .34, .25, 0), (.05, .5, .54), shade(PINE, .9), bevel=.008 if level == 0 else 0)
            for k in range(10 if level == 0 else 5):
                m.ball((x + m.rng.uniform(-.22, .22), .46 + m.rng.uniform(-.03, .06), m.rng.uniform(-.17, .17)), (.12, .1, .12), shade(ORE[k % 3], m.rng.uniform(.85, 1.2)), 7, 5)
    elif i == 2:
        for x in (-.4, .4):
            coil(m, (x, 0, 0), .26, 5 if level == 0 else 3, .055)
    elif i == 3:
        for k in range(5):
            bolt(m, (-.7, .13 + .22 * (k // 3), (k % 3 - 1) * .25 + .125 * (k // 3)), (.7, .13 + .22 * (k // 3), (k % 3 - 1) * .25 + .125 * (k // 3)), .125, CLOTH if k % 2 else D("c9b48c", "canvas"))
    else:
        for x in (-.4, .4):
            m.push((x, 0, 0), (0, x * 3, 0), .62)
            barrel(m, 20 if level == 0 else 9)
            m.pop()


BIG = [("Yard1", hall), ("Yard2", crane), ("Yard3", slip), ("YardGate", gate), ("YardLot1", lot1), ("YardLot2", lot2), ("YardLot3", lot3)]
SMALL = [("Work0", wood), ("Work1", ore), ("Work2", ropes), ("Work3", sails), ("Work4", powder), ("Work5", bench), ("WorkDesk", desk)] + [("Goods%d" % i, lambda m, level, i=i: goods(i, m, level)) for i in range(5)]


def main():
    fresh()
    names = wanted()
    for number, (name, make) in enumerate(BIG + SMALL):
        if names and name not in names:
            continue
        for level in range(3 if number < len(BIG) else 2):
            m = Part(900 + number, .012)
            make(m, level)
            finish(m, name + TAGS[level], 1.2 if level < 2 else 0, 14 if level == 0 else 8, -.02)
    export("shipyard" if not names else "trial", not names)


if __name__ == "__main__":
    main()
