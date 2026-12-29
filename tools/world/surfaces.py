"""Blender 5.3 • physically based surface library of the whole game.

Every material is one layer of three texture arrays (albedo, normal, occlusion/roughness/metal).
Six layers start from the CC0 photo scans in assets/materials, all others are modelled here as
real height fields in metres (stones, tiles, planks, bark, weave …), so colour, relief and
occlusion always belong together. Also writes MatterLayers.hlsl for the Unity shaders.

blender -b --factory-startup --python-exit-code 1 -P tools/world/surfaces.py [-- layer names]
"""
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import numpy as np
import OpenImageIO as oiio

ROOT = Path(__file__).resolve().parents[2]
PHOTOS = ROOT / "assets/materials"
OUT = ROOT / "Unity/Tides/Assets/Resources/assets/world"
N = 1024
COLS, ROWS = 4, 8
X, Y = np.meshgrid((np.arange(N) + .5) / N, (np.arange(N) + .5) / N)
X = X.astype(np.float32)
Y = Y.astype(np.float32)
FX = np.fft.fftfreq(N)[None, :] * N
FY = np.fft.fftfreq(N)[:, None] * N


def noise(seed, beta=2., low=1, high=512, ax=1., ay=1., angle=0.):
    """Periodic spectral noise, mean 0, deviation 1. ax and ay scale the detail along each axis:
    a large ax with a small ay gives fine streaks running along V."""
    rng = np.random.default_rng(seed)
    fx, fy = FX / ax, FY / ay
    if angle:
        c, s = np.cos(angle), np.sin(angle)
        fx, fy = (FX * c + FY * s) / ax, (-FX * s + FY * c) / ay
    k = np.sqrt(fx * fx + fy * fy)
    power = np.where((k >= low) & (k <= high), np.maximum(k, .5) ** (-beta * .5), 0)
    a = np.fft.ifft2(np.fft.fft2(rng.standard_normal((N, N))) * power).real
    return ((a - a.mean()) / a.std()).astype(np.float32)


def unit(a, spread=2.2):
    return np.clip(.5 + a / (2 * spread), 0, 1)


def smooth(lo, hi, v):
    t = np.clip((v - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    if np.ndim(t) == 2 and (np.ndim(a) in (1, 3) or np.ndim(b) in (1, 3)):
        t = t[..., None]
    return a * (1 - t) + b * t


def blur(a, sigma):
    """Periodic Gaussian blur, sigma in pixels."""
    g = np.exp(-2 * (np.pi * sigma / N) ** 2 * (FX * FX + FY * FY))
    if a.ndim == 3:
        return np.stack([blur(a[..., i], sigma) for i in range(a.shape[2])], -1)
    return np.fft.ifft2(np.fft.fft2(a) * g).real.astype(np.float32)


def warp(a, dx, dy):
    """Sample a periodic map at displaced positions (displacement in tile units)."""
    u = (X + dx) * N - .5
    v = (Y + dy) * N - .5
    iu, iv = np.floor(u).astype(int), np.floor(v).astype(int)
    fu, fv = (u - iu).astype(np.float32), (v - iv).astype(np.float32)
    if a.ndim == 3:
        fu, fv = fu[..., None], fv[..., None]

    def p(j, i):
        return a[j % N, i % N]
    return (p(iv, iu) * (1 - fu) + p(iv, iu + 1) * fu) * (1 - fv) + (p(iv + 1, iu) * (1 - fu) + p(iv + 1, iu + 1) * fu) * fv


def rgb(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)


def ramp(t, *stops):
    """Colour ramp from evenly spaced hex stops."""
    c = np.stack([rgb(s) for s in stops])
    t = np.clip(t, 0, 1) * (len(stops) - 1)
    i = np.minimum(t.astype(int), len(stops) - 2)
    f = (t - i)[..., None]
    return c[i] * (1 - f) + c[i + 1] * f


def cells(points, stretch=(1., 1.), dx=0., dy=0.):
    """Periodic Voronoi: id of the nearest point, distance to it and to the shared border."""
    best = np.full((N, N), 1e9, np.float32)
    second = np.full((N, N), 1e9, np.float32)
    idx = np.zeros((N, N), np.int32)
    idx2 = np.zeros((N, N), np.int32)
    px, py = X + dx, Y + dy
    # Only visit the window around each point: cells are far smaller than the tile.
    reach = min(.5, 2.6 / np.sqrt(len(points) / 1.0) * max(stretch) / min(stretch))
    half = int(np.ceil(reach * N))
    for k, (a, b) in enumerate(points):
        if half * 2 + 1 >= N:
            jj, ii = slice(None), slice(None)
            w = (jj, ii)
        else:
            jj = np.arange(int(b * N) - half, int(b * N) + half + 1) % N
            ii = np.arange(int(a * N) - half, int(a * N) + half + 1) % N
            w = np.ix_(jj, ii)
        x = px[w] if np.ndim(px) else px
        y = py[w] if np.ndim(py) else py
        u = ((x - a + .5) % 1 - .5) * stretch[0]
        v = ((y - b + .5) % 1 - .5) * stretch[1]
        d = u * u + v * v
        old, old2 = best[w], second[w]
        i1, i2 = idx[w], idx2[w]
        closer = d < old
        between = (~closer) & (d < old2)
        second[w] = np.where(closer, old, np.where(between, d, old2))
        idx2[w] = np.where(closer, i1, np.where(between, k, i2))
        best[w] = np.where(closer, d, old)
        idx[w] = np.where(closer, k, i1)
    pts = np.array(points, np.float32)
    du = ((pts[idx2, 0] - pts[idx, 0] + .5) % 1 - .5) * stretch[0]
    dv = ((pts[idx2, 1] - pts[idx, 1] + .5) % 1 - .5) * stretch[1]
    gap = np.sqrt(du * du + dv * dv)
    edge = (np.minimum(second, 9.) - best) / np.maximum(2 * gap, 1e-5)
    return idx, np.sqrt(best), edge


def relax(count, seed, stretch=(1., 1.), rounds=6):
    """Evenly spread random points on the torus."""
    rng = np.random.default_rng(seed)
    p = rng.random((count, 2))
    s = np.array(stretch)
    for _ in range(rounds):
        d = (p[:, None] - p[None] + .5) % 1 - .5
        d = d * s
        r = np.sqrt((d ** 2).sum(-1)) + 1e-6
        reach = 1.25 * np.sqrt(s[0] * s[1] / count)
        push = np.where(r < reach, (reach - r) / r, 0)[..., None] * d
        p = (p + push.sum(1) / s * .18) % 1
    return p


def photo(name, turn=False):
    def load(kind):
        im = oiio.ImageBuf(str(PHOTOS / f"{name}_{kind}.jpg")).get_pixels(oiio.FLOAT)
        im = im[..., :3] if im.shape[-1] >= 3 else np.repeat(im[..., :1], 3, -1)
        return np.rot90(im).copy() if turn else im
    normal = load("nor_gl")
    if turn:
        # The quarter turn of the image also turns the tangent vectors.
        n = normal * 2 - 1
        normal = np.stack([-n[..., 1], n[..., 0], n[..., 2]], -1) * .5 + .5
    color = load("Diffuse")
    lum = color @ np.array([.3, .59, .11], np.float32)
    ao = np.clip(1.08 - 2.2 * np.clip(blur(lum, 9) - lum, 0, 1), .25, 1)
    return dict(albedo=color, normal=normal, rough=load("Rough")[..., 0], ao=ao)


def solid(height, metres, albedo, rough, ao=1.):
    """Finish a modelled surface: height in metres, metres per tile."""
    px = metres / N
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) / (2 * px)
    gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) / (2 * px)
    n = np.stack([-gx, gy, np.ones_like(gx)], -1)
    n /= np.sqrt((n * n).sum(-1, keepdims=True))
    occl = np.zeros((N, N), np.float32)
    for s, w in ((3, .8), (9, .9), (28, .7)):
        occl += w * np.clip((blur(height, s) - height) / (px * s * 1.6), 0, 1.2)
    occl = np.clip(1 - ao * .62 * occl, .12, 1)
    albedo = albedo * (.52 + .48 * occl)[..., None]
    return dict(albedo=np.clip(albedo, 0, 1), normal=n * .5 + .5, rough=np.clip(np.broadcast_to(rough, (N, N)), .04, 1), ao=occl)


def pick(idx, seed, lo=0., hi=1.):
    """One random value per cell id."""
    return np.random.default_rng(seed).uniform(lo, hi, idx.max() + 1)[idx].astype(np.float32)


GREY = np.array([.3, .59, .11], np.float32)


# ---------------------------------------------------------------- timber
def plain():
    n = noise(3, 1.9)
    return solid(.0006 * n, 1., mix(rgb("b8b4ae"), rgb("c6c2bc"), unit(n)), .78 + .06 * noise(4, 1.2, 4))


def plank():
    d = photo("wood_floor_deck", True)
    # Sun-bleached, salty deck instead of the orange varnish of the scan.
    lum = (d["albedo"] @ GREY)[..., None]
    c = d["albedo"] * .52 + lum * np.array([1.05, .94, .8], np.float32) * .62
    grey = unit(noise(11, 2.1, 1, 30, 1.6, .6))[..., None]
    d["albedo"] = np.clip(c * (1.12 - .2 * grey) + .05 * grey, 0, 1)
    d["rough"] = np.clip(d["rough"] * .5 + .46, 0, 1)
    return d


def beam():
    d = photo("rough_wood")
    lum = (d["albedo"] @ GREY)[..., None]
    d["albedo"] = np.clip(d["albedo"] * .6 + lum * np.array([1.2, 1., .78], np.float32) * .42, 0, 1)
    return d


def boards(seed, count):
    """Vertical boards: id, position across the board, distance to the seam."""
    rng = np.random.default_rng(seed)
    w = rng.uniform(.75, 1.25, count)
    cut = np.concatenate([[0], np.cumsum(w / w.sum())])
    i = np.clip(np.searchsorted(cut, X, "right") - 1, 0, count - 1)
    t = (X - cut[i]) / (cut[i + 1] - cut[i])
    edge = np.minimum(X - cut[i], cut[i + 1] - X)
    return i.astype(np.int32), t.astype(np.float32), edge.astype(np.float32)


def grain(seed, ident):
    """Wood figure along V: wavy growth rings and pores."""
    shift = pick(ident, seed, 0, 1)
    bend = warp(noise(seed + 1, 2.4, 1, 24, 2.6, .5), shift, shift * 7.3)
    rings = np.sin((X * 23 + bend * 1.05 + shift * 20) * 2 * np.pi + 1.4 * noise(seed + 2, 2, 2, 60, 3, .35))
    pores = noise(seed + 3, .6, 12, 512, 5, .11)
    return rings * .5 + .5, pores


def paint():
    ident, t, edge = boards(21, 8)
    rings, pores = grain(22, ident)
    seam = smooth(0, .0045, edge)
    worn = noise(25, 1.7, 2, 512, 1.9, .55) + .55 * noise(26, 1.1, 20, 512, 3, .2)
    chip = smooth(1.5, 1.95, worn + 1.1 * (1 - smooth(0, .017, edge)) + .4 * rings)
    coat = 1 - chip
    wood = ramp(.35 * rings + .5 * unit(pores), "4f4234", "8a745a", "ab9576")
    colour = mix(rgb("bfbcb6"), rgb("d6d3cd"), unit(noise(28, 2.2, 1, 40)))
    colour = colour * (1 + .035 * pores[..., None]) * (.93 + .14 * pick(ident, 5))[..., None]
    dirt = smooth(.4, 1.9, noise(29, 2.1, 1, 60, 1.6, .5))
    colour = mix(colour, rgb("8d8370"), .3 * dirt)
    c = mix(wood, colour, coat) * (.28 + .72 * seam)[..., None]
    h = -.007 * (1 - smooth(0, .006, edge)) + .0007 * coat + .0004 * pores * (.4 + chip) + .0016 * (t - .5) ** 2
    return solid(h, 2., c, .5 + .3 * chip + .08 * unit(noise(30, 1.5)))


def shakes():
    m = 2.
    rows = 10
    v = Y * rows
    r = np.floor(v).astype(int)
    rng = np.random.default_rng(31)
    t = v - r
    c = np.zeros((N, N, 3), np.float32)
    h = np.zeros((N, N), np.float32)
    streak = noise(33, 1., 4, 512, 6, .12)
    wide = noise(34, 2, 1, 40, 2, .5)
    for k in range(rows):
        w = rng.uniform(.6, 1.4, 17)
        cut = np.concatenate([[0], np.cumsum(w / w.sum())])
        x = (X + rng.random()) % 1
        i = np.clip(np.searchsorted(cut, x, "right") - 1, 0, 16)
        edge = np.minimum(x - cut[i], cut[i + 1] - x) * m
        s = r == k
        tone = rng.random(17)[i] * .62 + .22 * unit(streak) + .16 * unit(wide)
        col = ramp(tone, "4a4038", "6e6156", "8b7f72", "a4988a", "93806a")
        dark = smooth(0, .006, edge) * (.5 + .5 * smooth(0, .16, t))
        hh = .02 * t - .012 * (1 - smooth(0, .007, edge)) + .0018 * streak + rng.uniform(-.004, .004, 17)[i]
        h = np.where(s, hh, h)
        c = np.where(s[..., None], col * dark[..., None], c)
    moss_mask = smooth(1., 2.3, noise(36, 2, 1, 80) + .5 * noise(37, 1, 20))
    c = mix(c, rgb("66704a"), .4 * moss_mask)
    return solid(h, m, c, .9)


def thatch():
    m = 2.
    rows = 5
    ragged = .16 * noise(41, 1.2, 6, 200, 1, .4)
    v = Y * rows + ragged * .5
    t = v - np.floor(v)
    lean = noise(42, 2.2, 1, 12) * .012
    a = warp(noise(43, .55, 30, 512, 1, .035), lean, 0)
    b = warp(noise(44, .9, 10, 512, 1, .06), -lean, 0)
    s = .62 * a + .5 * b
    h = .009 * s + .035 * t
    tone = unit(s, 2.4) * .75 + .25 * unit(noise(45, 2, 1, 30))
    c = ramp(tone, "3b2c1a", "7a6139", "ab8d56", "cdb27a", "e0cb98") * (.45 + .55 * smooth(0, .3, t))[..., None]
    return solid(h, m, c, .95, 1.1)


# ---------------------------------------------------------------- masonry
def plaster():
    m = 3.
    big, mid, fine = noise(51, 2.4, 1, 14), noise(52, 2., 6, 90), noise(53, .9, 60)
    trowel = noise(54, 1.6, 6, 120, .5, 1.6, .5) + noise(55, 1.6, 6, 120, .5, 1.7, -.7)
    lost = smooth(1.7, 1.95, noise(56, 1.9, 2, 200) + .32 * noise(57, 1.2, 20))
    pts = relax(34, 58)
    _, _, edge = cells(pts, dx=.02 * mid, dy=.02 * noise(59, 2, 6, 90))
    crack = (1 - smooth(.0002, .0014, edge)) * smooth(.45, 1.3, noise(60, 2.2, 1, 9))
    run = noise(61, 1.8, 3, 180, 3.2, .16)
    c = ramp(unit(.6 * big + .35 * mid), "c9bda5", "ddd2bb", "e8dfcb", "efe8d8")
    c = mix(c, rgb("a8997c"), .3 * smooth(.6, 2.2, run + .5 * big))
    c = mix(c, rgb("a5937a") * (1 + .1 * fine[..., None]), lost)
    c = c * (1 - .5 * crack - .035 * np.clip(-fine, 0, 2))[..., None]
    h = .0026 * big + .0011 * mid + .0005 * trowel + .00025 * fine - .0026 * crack - lost * (.005 - .001 * noise(62, 1.1, 16))
    return solid(h, m, c, .86 + .08 * lost)


def stones(seed, rows, per_row, jitter=.32):
    rng = np.random.default_rng(seed)
    p = []
    for r in range(rows):
        n = per_row + int(rng.integers(-1, 2))
        o = rng.random()
        for k in range(n):
            p.append(((k + o + rng.uniform(-jitter, jitter)) / n % 1, (r + .5 + rng.uniform(-jitter, jitter) * .8) / rows))
    return p


def masonry():
    m = 3.
    scan = photo("rock_face")
    lum = scan["albedo"] @ GREY
    lum = lum / lum.mean()
    wob = noise(71, 2., 5, 90)
    wob2 = noise(72, 2., 5, 90)
    pts = stones(73, 9, 7)
    ident, _, edge = cells(pts, (1., 1.45), .0055 * wob, .0055 * wob2)
    d = edge * m
    face = smooth(.004, .034, d + .003 * noise(74, 1.2, 14))
    rough = noise(75, 1.5, 4)
    tilt = pick(ident, 76, -1, 1) * (X * 3 % 1 - .5) * .006
    h = .034 * face ** .6 + .0042 * rough * face + tilt * face + .0013 * noise(77, .9, 30) + pick(ident, 78, -.006, .007) * face
    base = ramp(pick(ident, 79), "736a5d", "8f8473", "a89a80", "7f7462", "a08d70", "8a8173")
    c = base * (.42 + .6 * lum)[..., None] * (1 + .1 * rough)[..., None]
    mortar = ramp(unit(noise(80, 1.3, 8)), "a49980", "c0b69d")
    c = mix(mortar * .82, c, smooth(.003, .017, d))
    lichen = smooth(1.5, 2., noise(81, 1.5, 6, 200)) * face
    c = mix(c, rgb("b9b48f"), .45 * lichen)
    return solid(h, m, c, .84 + .08 * unit(rough))


def ashlar():
    """Cut stone blocks of towers and temples."""
    m = 3.
    rows = 7
    v = Y * rows
    r = np.floor(v).astype(int)
    rng = np.random.default_rng(91)
    ident = np.zeros((N, N), np.int32)
    edge = np.minimum(v - r, 1 - (v - r)) / rows
    for k in range(rows):
        n = [5, 4, 5, 4, 5, 5, 4][k]
        w = rng.uniform(.8, 1.2, n)
        cut = np.concatenate([[0], np.cumsum(w / w.sum())])
        x = (X + rng.random()) % 1
        i = np.clip(np.searchsorted(cut, x, "right") - 1, 0, n - 1)
        s = r == k
        ident = np.where(s, k * 6 + i, ident)
        edge = np.where(s, np.minimum(edge, np.minimum(x - cut[i], cut[i + 1] - x)), edge)
    d = edge * m + .0035 * noise(92, 1.6, 8, 300)
    face = smooth(.004, .02, d)
    chips = smooth(1.5, 2.3, noise(93, 1.6, 6, 260) + 1.2 * (1 - smooth(0, .05, d)))
    pit = noise(94, .8, 30)
    big = noise(95, 2.1, 1, 30)
    h = .013 * face + .0009 * pit + .003 * big - .009 * chips * face + pick(ident, 96, -.004, .004)
    c = ramp(.7 * pick(ident, 97) + .3 * unit(big), "a89c87", "bcb09a", "cabfa9", "b3a48b")
    c = c * (1 - .28 * chips + .05 * pit)[..., None]
    stain = smooth(.4, 2., noise(98, 1.9, 2, 200, 2.6, .2))
    c = mix(c, rgb("6d6454"), .4 * stain)
    c = mix(rgb("6e6554") * (1 + .1 * pit[..., None]), c, face)
    return solid(h, m, c, .86)


def brick():
    m = 1.5
    rows, cols = 20, 6
    wob, wob2 = noise(101, 2, 6, 80), noise(102, 2, 6, 80)
    v = (Y + .0016 * wob) * rows
    r = np.floor(v).astype(int) % rows
    x = (X + .0016 * wob2 + (r % 2) * .5 / cols) * cols
    i = np.floor(x).astype(int) % cols
    ident = (r * cols + i).astype(np.int32)
    tx, ty = x - np.floor(x), v - np.floor(v)
    d = np.minimum(np.minimum(tx, 1 - tx) * m / cols, np.minimum(ty, 1 - ty) * m / rows)
    d = d + .0016 * noise(103, 1.4, 20)
    face = smooth(.0045, .0095, d)
    pit = noise(104, 1., 20)
    lost = smooth(1.5, 2., noise(105, 1.6, 4, 250))
    h = .0075 * face + .0008 * pit * face + pick(ident, 106, -.003, .002) * face - .004 * lost * face
    c = ramp(pick(ident, 107), "7c4132", "97503a", "a95f45", "b87355", "8a5a4a", "6f463c")
    c = c * (1 + .11 * pit + .1 * noise(108, 2, 2, 60))[..., None]
    white = smooth(.7, 2.3, noise(109, 1.9, 2, 120))
    c = mix(c, rgb("c2ab94"), .32 * white + .25 * lost)
    c = mix(ramp(unit(noise(110, 1.2, 10)), "a0947e", "bdb29c"), c, face)
    return solid(h, m, c, .88)


def cobble():
    m = 2.4
    pts = relax(96, 121, rounds=14)
    ident, dist, edge = cells(pts, dx=.006 * noise(122, 2, 4, 60), dy=.006 * noise(123, 2, 4, 60))
    d = edge * m
    dome = np.sqrt(np.clip(1 - (1 - np.clip(d / .06, 0, 1)) ** 2, 0, 1))
    n = noise(124, 1.5, 6)
    lift = pick(ident, 125, -.008, .01)
    dirt = .021 + .0025 * noise(126, 1.6, 4)
    stone = .036 * dome + lift + .0013 * n
    h = np.maximum(stone, dirt)
    s = smooth(-.002, .004, stone - dirt)
    c = ramp(pick(ident, 127), "7b756c", "948b7d", "a89a83", "6a655e", "8a7a68", "b3a792") * (1 + .1 * n)[..., None]
    ground = ramp(unit(noise(128, 1.3, 6)), "7a664a", "a08a68", "b8a27e")
    return solid(h, m, mix(ground, c, s), mix(.95, .62 + .1 * unit(n), s))


def tiles():
    """Sun-baked barrel tiles: covers over pans, six courses."""
    m = 2.
    cols, rows = 10, 6
    rng = np.random.default_rng(131)
    h = np.full((N, N), -1., np.float32)
    ident = np.zeros((N, N), np.int32)
    n = noise(132, 1.6, 4)
    # Pans first, then the covers half a column further on top.
    for layer in (0, 1):
        for r in range(rows):
            for k in range(cols):
                ox = (k + .5 * layer + .25 + rng.uniform(-.025, .025)) / cols
                end = (r + 1 + rng.uniform(-.045, .045) + .12 * layer) / rows
                skew = rng.uniform(-.018, .018)
                v = (end - Y + 1) % 1 * m
                u = ((X - ox + skew * v + .5) % 1 - .5) * m
                size = 1.13 / rows * m
                on = v < size
                taper = 1 - .1 * v / size
                wide = (.082 if layer else .1) * taper
                q = u / wide
                inside = on & (np.abs(q) < 1)
                bow = np.sqrt(np.clip(1 - q * q * .94, 0, 1))
                z = (.052 * bow + .012 if layer else .035 * (1 - bow)) + .026 * (1 - v / size) + rng.uniform(-.004, .004)
                z = z - .012 * smooth(.012, 0, v)
                take = inside & (z > h)
                h = np.where(take, z, h)
                ident = np.where(take, layer * 100 + r * cols + k, ident)
    h = np.maximum(h, -.01) + .0009 * n
    c = ramp(pick(ident, 133), "8f4229", "b05a38", "c26f46", "a34e32", "cd8558", "7e3d2b", "b8653f")
    c = c * (1 + .1 * n + .1 * noise(134, 2, 1, 40))[..., None]
    soot = smooth(.2, 1.9, noise(135, 1.8, 2, 200, 1.6, .5)) * .5 + .35 * smooth(.02, -.005, h)
    c = mix(c, rgb("4f3c33"), np.clip(soot, 0, .75))
    lichen = smooth(1.35, 1.8, noise(136, 1.3, 10, 400))
    c = mix(c, rgb("c0b592"), .5 * lichen)
    return solid(h, m, c, .82 + .1 * unit(n), .85)


# ---------------------------------------------------------------- nature
def bark():
    m = 1.5
    sway = .011 * noise(141, 2.3, 1, 7)
    a = np.abs(warp(noise(142, 1.7, 3, 120, 1, .19), sway, 0)) / 1.15
    b = np.abs(warp(noise(143, 1.4, 8, 300, 1, .24), sway, 0)) / 1.2
    f = noise(144, .9, 20, 512, 1, .5)
    ridge = np.clip(a, 0, 1) * .75 + np.clip(b, 0, 1) * .25
    h = .022 * smooth(0, .8, ridge) + .0014 * f
    c = ramp(np.clip(.15 + .85 * ridge + .08 * f, 0, 1), "2c231c", "54463a", "7a6a5a", "978775")
    c = mix(c, rgb("8f9478"), .35 * smooth(.9, 2., noise(145, 1.8, 2, 100)) * ridge)
    return solid(h, m, c, .93, 1.1)


def palm():
    m = 1.
    v = Y * 11 + .1 * noise(151, 2, 1, 5) + .02 * noise(152, 1.4, 8, 200)
    r = np.floor(v)
    t = v - r
    k = (r.astype(int)) % 11
    scar = smooth(0, .1, t) * smooth(1., .86, t)
    fibre = noise(153, .8, 12, 512, 2.6, .12)
    split = smooth(1.5, 2., noise(154, 1.2, 8, 300, 1.4, .1))
    h = .009 * scar + .006 * (1 - t) + .0011 * fibre - .007 * split
    tone = np.array([.4, .62, .5, .7, .45, .58, .74, .48, .66, .38, .55])[k]
    c = ramp(.55 * tone + .3 * unit(fibre) + .12 * t, "4d4238", "7c6d5d", "a29380", "bfb29c")
    c = c * (.42 + .58 * scar)[..., None] * (1 - .55 * split)[..., None]
    return solid(h, m, c, .92)


def rock():
    d = photo("rock_face")
    lum = (d["albedo"] @ GREY)[..., None]
    d["albedo"] = np.clip(d["albedo"] * .3 + lum * np.array([1., .965, .91], np.float32) * .86, 0, 1)
    n = d["normal"] * 2 - 1
    n[..., :2] *= 1.5
    d["normal"] = n / np.sqrt((n * n).sum(-1, keepdims=True)) * .5 + .5
    return d


def sand():
    d = photo("coast_sand_01")
    lum = (d["albedo"] @ GREY)[..., None]
    d["albedo"] = np.clip(d["albedo"] * .7 + lum * np.array([1.08, 1., .86], np.float32) * .3, 0, 1)
    return d


def grass():
    return photo("grass_ground")


def moss():
    m = 1.5
    n = noise(161, 1.2, 8)
    b = noise(162, 2, 2, 40)
    pts = relax(900, 163, rounds=3)
    _, dist, _ = cells(pts)
    tuft = np.clip(1 - dist * 30, 0, 1)
    h = .012 * tuft + .003 * n + .01 * unit(b)
    c = ramp(np.clip(.25 * tuft + .35 * unit(n) + .4 * unit(b), 0, 1), "2c3a1c", "4c5f2b", "71833c", "93a052")
    return solid(h, m, c, .97)


def coral():
    m = .6
    pts = relax(520, 165, rounds=8)
    _, dist, edge = cells(pts)
    pore = smooth(.004, .012, dist)
    h = .004 * pore + .0006 * noise(166, 1.2, 10)
    c = ramp(.35 + .4 * pore + .2 * unit(noise(167, 2)), "8f7a6c", "c9b6a6", "eadccf")
    return solid(h, m, c, .85)


def earth():
    m = 3.
    n, big = noise(171, 1.4, 4), noise(172, 2.2, 1, 20)
    pts = relax(700, 173, rounds=2)
    ident, dist, _ = cells(pts)
    r = pick(ident, 174, .001, .0085)
    peb = np.sqrt(np.clip(1 - (dist / r) ** 2, 0, 1)) * (pick(ident, 175) > .35)
    h = .006 * big + .0018 * n + peb * r * m * .55
    c = ramp(unit(.6 * big + .5 * n), "7d6546", "9c8260", "b89d76", "cbb189")
    c = mix(c, ramp(pick(ident, 176), "6e665c", "9a8f80", "bcb09c"), smooth(.05, .4, peb))
    return solid(h, m, c, .93)


# ---------------------------------------------------------------- metal, rope, cloth
def iron():
    m = 1.
    n, f = noise(181, 1.9, 2, 200), noise(182, .9, 30)
    dents = relax(260, 183, rounds=3)
    _, dist, _ = cells(dents)
    ham = np.clip(1 - (dist / .04) ** 2, 0, 1)
    rust = smooth(.95, 2.1, noise(184, 1.7, 2, 300) + .3 * f)
    h = -.0009 * ham + .0004 * n + .0001 * f + .0003 * rust * noise(185, .8, 40)
    c = ramp(unit(n), "3b3d40", "4a4c50", "5a5d61")
    c = mix(c, ramp(unit(f), "57331f", "8a5230"), .8 * rust)
    d = solid(h, m, c, .44 + .1 * unit(n) + .38 * rust)
    d["metal"] = .92 * (1 - .85 * rust)
    return d


def brass():
    m = 1.
    n, scratch = noise(191, 2, 2, 100), noise(192, .7, 40, 512, .15, 2.4, .35)
    tarnish = smooth(.3, 1.8, noise(193, 1.8, 2, 300))
    h = .0003 * n + .00006 * scratch
    c = ramp(unit(n + .3 * scratch), "b98f45", "cfa659", "deb96d")
    c = mix(c, rgb("6e5330"), .55 * tarnish)
    d = solid(h, m, c, .27 + .26 * tarnish + .04 * unit(scratch))
    d["metal"] = np.full((N, N), .96, np.float32) - .25 * tarnish
    return d


def rope():
    m = .2
    p = (X + Y) * 3
    t = p - np.floor(p)
    q = 2 * t - 1
    dome = np.sqrt(np.clip(1 - q * q, 0, 1))
    fib = np.sin((X * 2 - Y) * 2 * np.pi * 26 + 2.4 * noise(201, 1.6, 3, 60)) * .5 + .5
    fuzz = noise(202, .6, 50)
    h = .013 * dome + .0009 * fib + .0004 * fuzz
    c = ramp(np.clip(.1 + .5 * dome + .3 * fib + .06 * fuzz, 0, 1), "3f2f1e", "7f6644", "ae9367", "cfb78a")
    return solid(h, m, c, .95, 1.2)


def threads(freq, seed):
    """Plain weave relief with uneven yarn."""
    wx, wy = .05 * noise(seed, 1.4, 4, 90), .05 * noise(seed + 1, 1.4, 4, 90)
    a = np.sin((X * freq + wx) * 2 * np.pi)
    b = np.sin((Y * freq + wy) * 2 * np.pi)
    c = np.sin((X * freq + wx) * np.pi) * np.sin((Y * freq + wy) * np.pi)
    return .25 + .5 * np.where(c > 0, a * a, b * b) + .12 * noise(seed + 2, .8, 30)


def folds(seed, low=2, high=14):
    """Soft creases of worn cloth."""
    a = np.abs(warp(noise(seed, 2.6, low, high), .04 * noise(seed + 1, 2.4, 1, 8), .04 * noise(seed + 2, 2.4, 1, 8)))
    return np.clip(1 - a * .7, 0, 1)


def wool():
    m = .5
    w = threads(96, 211)
    nap = noise(214, 1., 12)
    big = noise(215, 2.1, 1, 20)
    h = .0006 * w + .0003 * nap + .0016 * folds(216, 2, 7)
    c = ramp(np.clip(.32 + .3 * w + .1 * nap + .12 * big, 0, 1), "5e5a55", "8a857e", "aaa59d")
    return solid(h, m, c, .93)


def linen():
    m = .6
    w = threads(128, 221)
    f = folds(224, 2, 10)
    slub = noise(227, .8, 20, 512, .1, 2.) + noise(228, .8, 20, 512, 2., .1)
    h = .0003 * w + .0002 * slub + .0042 * f
    c = ramp(np.clip(.5 + .16 * w + .07 * slub + .1 * f, 0, 1), "b3a994", "d8cfbd", "eee7d8")
    return solid(h, m, c, .88)


def canvas():
    m = 1.8
    w = threads(256, 231)
    f = folds(234, 2, 9)
    seam = np.abs((X * 3 + .5) % 1 - .5) / 3 * m
    s = 1 - smooth(.016, .021, seam)
    stitch = (np.abs(seam - .013) < .0022) * (np.sin(Y * 2 * np.pi * 120) > -.2)
    stain = noise(237, 2.2, 1, 24)
    streak = noise(238, 1.8, 2, 90, 2.4, .25)
    h = .00025 * w + .007 * f + .0016 * s - .001 * stitch + .006 * unit(noise(239, 2.4, 1, 6))
    c = ramp(np.clip(.52 + .14 * w + .1 * stain + .07 * streak, 0, 1), "a2947a", "cdc1a6", "e3dac4", "eee7d6")
    c = c * (1 - .16 * s - .35 * stitch)[..., None]
    return solid(h, m, c, .9)


def leather():
    d = photo("brown_leather")
    worn = unit(noise(241, 2.2, 1, 60))
    d["albedo"] = np.clip(d["albedo"] * (.86 + .3 * worn[..., None]), 0, 1)
    d["rough"] = np.clip(d["rough"] * .8 + .1 - .1 * worn, 0, 1)
    return d


def wicker():
    m = .4
    n = 14
    u, v = X * n, Y * n * 2
    i, j = np.floor(u).astype(int), np.floor(v).astype(int)
    tu, tv = u - i, v - j
    over = (i + j) % 2 == 0
    band = np.sin(tv * np.pi) ** .6
    arch = np.sin(tu * np.pi)
    stake = np.clip(1 - np.abs(tu - .5) * 5, 0, 1)
    h = np.where(over, .003 + .004 * arch, .001) * band + .004 * stake * ~over
    f = noise(251, .8, 20, 512, .15, 2.)
    c = ramp(np.clip(.2 + h * 95 + .1 * f, 0, 1), "3d2c19", "86683d", "b7955c", "d3b57d")
    return solid(h, m, c, .8, 1.2)


# ---------------------------------------------------------------- bodies
def skin():
    m = .25
    pts = relax(2600, 261, rounds=2)
    _, dist, edge = cells(pts)
    line = 1 - smooth(0, .0016, edge)
    big = noise(262, 2., 2, 40)
    f = noise(263, 1., 40)
    h = -.0001 * line + .00004 * f + .0002 * big
    c = ramp(unit(big + .25 * f), "c0917c", "cc9f89", "d4a892")
    c = mix(c, rgb("b97764"), .22 * smooth(.2, 1.8, noise(264, 1.8, 3, 120)))
    freckle = smooth(2.1, 2.6, noise(265, 1.2, 24, 260))
    c = mix(c, rgb("8f5f4a"), .4 * freckle)
    return solid(h, m, c, .5 + .07 * unit(f) + .06 * line)


def hair():
    m = .2
    sway = .007 * noise(271, 2.2, 1, 5)
    a = warp(noise(272, .35, 20, 512, 1, .02), sway, 0)
    lock = warp(noise(273, 1.2, 4, 40, 1, .05), sway, 0)
    h = .0005 * a + .003 * lock
    c = ramp(np.clip(.45 + .17 * a + .14 * lock, 0, 1), "6b6560", "a39c95", "cfc8c0", "efe9e2")
    return solid(h, m, c, .42 + .08 * unit(a))


def hide():
    m = 1.
    a, b = relax(420, 281, rounds=5), relax(2200, 282, rounds=2)
    ia, da, ea = cells(a)
    _, db, eb = cells(b)
    wart = np.sqrt(np.clip(ea * 34, 0, 1))
    grainy = np.sqrt(np.clip(eb * 80, 0, 1))
    big = noise(283, 2.1, 1, 30)
    h = .006 * wart + .0014 * grainy + .004 * big
    c = ramp(np.clip(.2 + .35 * wart + .2 * grainy + .18 * big + .1 * pick(ia, 284), 0, 1), "57504c", "8a827c", "b3aaa2", "d3cbc2")
    return solid(h, m, c, .4 + .2 * unit(big))


def scales():
    m = .8
    cols, rows = 14, 20
    h = np.full((N, N), -1., np.float32)
    ident = np.zeros((N, N), np.int32)
    for r in range(rows):
        v = (Y * rows - r + rows / 2) % rows - rows / 2
        u = (X * cols + .5 * (r % 2)) % cols
        i = np.floor(u).astype(int)
        x = (u - i - .5) * 2
        y = v / 1.9
        shape = x * x * .9 + np.clip(y, 0, None) ** 2.6
        inside = (y > -.1) & (y < 1) & (shape < 1)
        z = .009 * y + .004 * (1 - x * x) - .004 * smooth(.8, 1., shape)
        take = inside & (z > h)
        h = np.where(take, z, h)
        ident = np.where(take, r * cols + i % cols, ident)
    h = np.maximum(h, -.004)
    c = ramp(.45 * pick(ident, 291) + .55 * unit(noise(292, 2, 1, 30)), "605c58", "908b85", "bbb5ae", "d8d3cc")
    ridge = noise(293, .7, 30, 512, 2, .3)
    return solid(h + .0002 * ridge, m, c * (1 + .06 * ridge)[..., None], .36 + .12 * unit(ridge))


# name, tile size in metres, relief strength, share of the texture's own hue
LAYERS = [
    ("plain", 1.0, .6, .3), ("plank", 2.4, 1.1, .7), ("beam", 1.7, 1.2, .7), ("iron", 1.0, 1.0, .8),
    ("rock", 3.0, 1.2, .6), ("leather", .7, 1.0, .6), ("wool", .5, 1.0, .3), ("plaster", 3.0, 1.2, .9),
    ("masonry", 3.0, 1.0, 1.0), ("tiles", 2.0, 1.0, 1.0), ("shakes", 2.0, 1.0, .9), ("thatch", 2.0, .9, 1.0),
    ("cobble", 2.4, 1.0, 1.0), ("bark", 1.5, 1.0, .9), ("palm", 1.0, 1.0, .9), ("brass", 1.0, 1.0, 1.0),
    ("rope", .2, .9, 1.0), ("canvas", 1.8, 1.0, 1.0), ("linen", .6, 1.0, 1.0), ("skin", .25, .4, .55),
    ("hair", .2, 1.0, .6), ("paint", 2.0, 1.0, .8), ("hide", 1.0, 1.0, .7), ("brick", 1.5, 1.0, 1.0),
    ("wicker", .4, 1.0, 1.0), ("scales", .8, 1.0, .7), ("earth", 3.0, 1.0, 1.0), ("sand", 2.6, 1.0, .8),
    ("grass", 3.0, 1.0, .8), ("moss", 1.5, 1.0, 1.0), ("coral", .6, 1.0, .8), ("ashlar", 3.0, 1.0, 1.0)]


def bake(entry):
    name = entry[0]
    d = globals()[name]()
    d.setdefault("metal", 0.)
    orm = np.stack([np.broadcast_to(d[k], (N, N)) for k in ("ao", "rough", "metal")], -1)
    np.savez(CACHE / f"{name}.npz", *[(np.clip(a, 0, 1) * 255 + .5).astype(np.uint8) for a in (d["albedo"], d["normal"], orm)])
    print("LAYER", name, flush=True)


def build():
    # Layer IDs are part of the mesh format. Refuse mismatches before writing textures.
    code = (ROOT / "Unity/Tides/Assets/Game/Code/ArtMatter.cs").read_text(encoding="utf-8")
    for index, (name, *_) in enumerate(LAYERS):
        if f"const long {name.upper()}={index};" not in code:
            raise ValueError(f"Update ArtMatter.cs for {name} at {index} first")
    if f"const long COUNT={len(LAYERS)};" not in code:
        raise ValueError("Check ArtMatter.COUNT before baking")
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    todo = [e for e in LAYERS if e[0] in wanted or "all" in wanted or not (CACHE / f"{e[0]}.npz").exists()]
    with ThreadPoolExecutor(6) as pool:
        list(pool.map(bake, todo))
    sheets = [np.zeros((ROWS * N, COLS * N, 3), np.uint8) for _ in range(3)]
    traits, extra = [], []
    for i, (name, metres, relief, chroma) in enumerate(LAYERS):
        maps = np.load(CACHE / f"{name}.npz")
        y, x = i // COLS * N, i % COLS * N
        for sheet, key in zip(sheets, maps.files):
            sheet[y:y + N, x:x + N] = maps[key]
        c = maps[maps.files[0]].astype(np.float32) / 255
        lin = np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
        mean = lin.reshape(-1, 3).mean(0)
        traits.append((1 / mean[0], 1 / mean[1], 1 / mean[2], 1 / metres))
        extra.append((relief, chroma))
    for sheet, name in zip(sheets, ("albedo", "normal", "orm")):
        spec = oiio.ImageSpec(COLS * N, ROWS * N, 3, oiio.UINT8)
        spec["Compression"] = {"albedo": "jpeg:92", "normal": "jpeg:89", "orm": "jpeg:86"}[name]
        spec["jpeg:subsampling"] = "4:4:4" if name == "normal" else "4:2:0"
        path = str(OUT / f"matter_{name}.jpg")
        out = oiio.ImageOutput.create(path)
        out.open(path, spec)
        out.write_image(sheet)
        out.close()
    n = len(LAYERS)
    hlsl = "// Generated by tools/world/surfaces.py. rgb = 1 / mean linear colour, a = tiles per metre.\n"
    hlsl += "static const float4 TRAIT[%d] = {%s};\n" % (n, ", ".join("float4(%.4f, %.4f, %.4f, %.5f)" % t for t in traits))
    hlsl += "// x = relief strength, y = share of the texture's own hue.\n"
    hlsl += "static const float2 EXTRA[%d] = {%s};\n" % (n, ", ".join("float2(%.2f, %.2f)" % t for t in extra))
    shaders = ROOT / "Unity/Tides/Assets/Game/Shaders"
    (shaders / "MatterLayers.hlsl").write_text(hlsl, encoding="utf-8", newline="\n")
    print("SURFACES", n, flush=True)


CACHE = ROOT / ".work/surfaces"
CACHE.mkdir(parents=True, exist_ok=True)
OUT.mkdir(parents=True, exist_ok=True)
build()
