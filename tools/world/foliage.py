"""Blender 5.3 • leaf atlas: fronds, twigs, needles, grasses and blossoms modelled leaf by leaf and rendered with Cycles.

blender -b --factory-startup --python-exit-code 1 -P tools/world/foliage.py
Writes assets/world/leaves.png (colour and cut-out) and leaves_n.png (normals). Cells are named in CELLS, in 256 pixel units.
"""
import math
import random
import sys
from pathlib import Path
import bpy
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import ROOT, OUT, fbm, unit
from leafmap import CELLS, SIZE

rng = random.Random(77)
points, tris, cols = [], [], []
count = 0


def srgb(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])


def surface(p, c):
    """Lattice (rows, columns, 3) with colours."""
    global count
    r, k = p.shape[:2]
    a = (np.arange(r - 1)[:, None] * k + np.arange(k - 1)[None]).ravel() + count
    tris.append(np.concatenate([np.stack([a, a + 1, a + k + 1], 1), np.stack([a, a + k + 1, a + k], 1)]))
    points.append(p.reshape(-1, 3))
    cols.append(np.clip(c, 0, 1).reshape(-1, 3))
    count += r * k


def leaf(base, angle, length, width, z, green, tip=None, shape=None, bend=0., vein=0, relief=.012, rib=None, brown=0., nu=26, nv=13, tilt=0., spots=.14, fold=0.):
    """One leaf in the plane, growing from base. vein: pairs of side veins."""
    t, s = np.meshgrid(np.linspace(0, 1, nu), np.linspace(-1, 1, nv), indexing="ij")
    shape = shape or (lambda q: np.sin(np.pi * q ** .72) ** .8)
    half = np.maximum(shape(t), .0) * width / 2 + .0015
    turn = angle + bend * t
    dx, dy = np.cos(turn), np.sin(turn)
    cx = base[0] + np.cumsum(np.concatenate([np.zeros((1, nv)), dx[:-1] * length / (nu - 1)]), 0)
    cy = base[1] + np.cumsum(np.concatenate([np.zeros((1, nv)), dy[:-1] * length / (nu - 1)]), 0)
    x = cx - dy * s * half
    y = cy + dx * s * half
    a = np.abs(s)
    seed = rng.randrange(999)
    n = fbm(np.stack([x * 9, y * 9, t * 0 + z], -1), 3, seed)
    lines = np.zeros_like(t)
    if vein:
        lines = np.clip(1 - np.abs(((t * vein - a * .9) % 1) - .5) * 9, 0, 1) * np.clip(1.15 - a, 0, 1)
    mid = np.exp(-(s * half / max(width * .035, .003)) ** 2)
    dome = (1 - a ** 2) * half * .5 - fold * a * half
    zz = z + dome + relief * (lines * .5 + mid) + tilt * s * half + n * relief * .5
    g = srgb(green) if isinstance(green, str) else np.asarray(green)
    e = g * 1.15 if tip is None else (srgb(tip) if isinstance(tip, str) else np.asarray(tip))
    c = g + (e - g) * (t ** 1.6)[..., None]
    c = c * (1 + spots * n)[..., None]
    r = srgb(rib) if rib else np.minimum(g * 1.55 + .05, 1)
    c = c * (1 - (lines * .24)[..., None]) + r * (lines * .24)[..., None]
    c = c * (1 - (mid * .7)[..., None]) + r * (mid * .7)[..., None]
    if brown > 0:
        w = np.clip((t - 1 + brown * .5) / (brown * .4) + (a - .86) * 3 + n * .6, 0, 1)
        c = c * (1 - w[..., None] * .85) + srgb("8a6a3c") * w[..., None] * .85
    surface(np.stack([x, y, zz], -1), c)
    return np.stack([cx[:, nv // 2], cy[:, nv // 2]], 1)


def stem(path, r0, r1, colour, z, colour2=None):
    p = np.asarray(path, float)
    n = len(p)
    d = unit(np.gradient(p, axis=0))
    side = np.stack([-d[:, 1], d[:, 0]], 1)
    s = np.linspace(-1, 1, 7)
    r = np.linspace(r0, r1, n)
    q = p[:, None] + side[:, None] * (s[None] * r[:, None])[..., None]
    zz = z + np.sqrt(np.clip(1 - s ** 2, 0, 1))[None] * r[:, None]
    c0, c1 = srgb(colour), srgb(colour2 or colour)
    t = np.linspace(0, 1, n)[:, None]
    c = (c0 * (1 - t) + c1 * t)[:, None] * (1 + .12 * s[None, :, None])
    surface(np.concatenate([q, zz[..., None]], -1), np.broadcast_to(c, (n, 7, 3)))


def curve(a, angle, length, bend=0., n=24):
    t = np.linspace(0, 1, n)
    turn = angle + bend * t
    p = np.stack([np.cumsum(np.cos(turn)), np.cumsum(np.sin(turn))], 1) * length / n
    return p - p[0] + np.asarray(a, float)


def cell(name):
    x, y, w, h = CELLS[name]
    # Image rows run downwards, the scene upwards.
    return x, SIZE - y - h, w, h


def blossom(c, r, colour, heart, z, petals=5):
    a0 = rng.random() * 6
    for k in range(petals):
        a = a0 + k * math.tau / petals
        leaf((c[0] + math.cos(a) * r * .08, c[1] + math.sin(a) * r * .08), a, r, r * .95, z + .01 * (k % 2) + .006 * k, colour, None, lambda q: np.sin(np.pi * q ** .55) ** .7 * (.4 + .6 * q), .15, 5, .006, None, 0., 14, 11, .12, .08)
    for k in range(7):
        a, q = rng.random() * 6.3, rng.random() * r * .13
        leaf((c[0] + math.cos(a) * q, c[1] + math.sin(a) * q), a, r * .2, r * .09, z + .05, heart, None, None, 0, 0, .003, None, 0, 6, 5)


# ---------------------------------------------------------------- palm fronds
def frond(name, greens, tips, brown, spread, droop, seed, rib="b9b063", gaps=0.):
    rng.seed(seed)
    x, y, w, h = cell(name)
    mid = y + h / 2
    axis = lambda t: (x + .04 + t * (w - .22), mid + .03 * math.sin(t * 3.1))
    stem([axis(t) for t in np.linspace(0, .985, 40)], .042, .007, rib, .1, "9aa552")
    n = 88
    for k in range(n):
        t = .075 + .915 * (k / (n - 1)) ** .96
        for side in (-1, 1):
            if rng.random() < gaps:
                continue
            reach = h * .5 * spread * (.34 + .66 * math.sin(math.pi * min(1, t * .8 + .17)) ** .7) * rng.uniform(.88, 1.05)
            lean = 1.02 - .52 * t + rng.uniform(-.05, .05)
            length = min(reach / max(math.sin(lean), .3), (x + w - .02 - axis(t)[0]) / max(math.cos(lean), .1))
            g = srgb(greens[rng.randrange(len(greens))]) * rng.uniform(.86, 1.1)
            leaf(axis(t), side * lean, length, .043 + .01 * rng.random(), .06 + .03 * rng.random() - .02 * (k % 2), g, srgb(tips) * rng.uniform(.9, 1.1), lambda q: np.minimum(1, q * 9 + .35) * (1 - q ** 3.2) ** .9,
                 -side * droop * rng.uniform(.5, 1.3), 0, .006, "c3c274" if brown < .3 else None, brown * rng.uniform(.2, 1.4), 16, 7, .1 * side, .12)


def fern():
    rng.seed(5)
    x, y, w, h = cell("fern")
    mid = y + h / 2
    stem([(x + .03 + t * (w - .1), mid) for t in np.linspace(0, 1, 30)], .017, .003, "7d7a3d", .05, "6f8a3d")
    n = 40
    for k in range(n):
        t = .05 + .94 * k / (n - 1)
        reach = h * .47 * math.sin(math.pi * min(1, t * .74 + .3)) ** .8 * (1 - t * .25)
        for side in (-1, 1):
            a = side * (1.2 - .35 * t)
            base = (x + .03 + t * (w - .1), mid)
            line = curve(base, a, reach, -side * .25, 12)
            stem(line, .006, .002, "7f9445", .045)
            m = max(4, int(reach / .034))
            for j in range(m):
                q = (j + .6) / m
                p = line[min(11, int(q * 11.99))]
                for s in (-1, 1):
                    leaf(p, a + s * 1.05, .052 * (1.1 - q * .75) + .012, .026, .03 + .01 * rng.random(), srgb(["4d7a2f", "5b8a36", "426b2b"][rng.randrange(3)]) * rng.uniform(.88, 1.12), "7ea24a", None, 0, 0, .002, None, 0, 6, 5)


def banana():
    rng.seed(9)
    x, y, w, h = cell("banana")
    mid = y + h / 2
    base = (x + .04, mid)
    length = w - .1
    leaf(base, 0., length, h * .9, .05, "4f7f33", "7fa648", lambda q: np.sin(np.pi * np.clip(q * .93 + .055, 0, 1) ** .74) ** .55 * np.where(q < .05, q * 16 + .1, 1), .0, 46, .012, "b6bf6c", .18, 220, 41, 0., .16)
    # Wind tears: dark wedges along the side veins are cut out afterwards.
    cuts = []
    for k in range(15):
        t = rng.uniform(.14, .92)
        side = rng.choice((-1, 1))
        cuts.append((x + .04 + t * length, mid, side, rng.uniform(.3, .85) * h * .5, rng.uniform(.006, .024)))
    return cuts


def blades():
    rng.seed(12)
    x, y, w, h = cell("agave")
    mid = y + h / 2
    leaf((x + .03, mid), 0, w - .07, h * .86, .05, "6f8d6b", "93a67a", lambda q: np.minimum(1, .62 + q * 1.6) * (1 - q ** 3) ** .85, 0, 0, .004, "9db088", .05, 90, 17, 0, .12)
    for k in range(34):
        t = k / 34
        half = h * .43 * min(1, .62 + t * 1.6) * (1 - t ** 3) ** .85
        for s in (-1, 1):
            leaf((x + .03 + t * (w - .07), mid + s * half * .96), s * 1.1, .03, .016, .06, "7a5a35", None, None, 0, 0, .001, None, 0, 5, 5)
    x, y, w, h = cell("yucca")
    for k in range(5):
        yy = y + h * (k + .5) / 5
        g = ["5f7a45", "6d8548", "557044", "78904f", "647c43"][k]
        leaf((x + .02, yy), 0, w - .05, h / 5 * .86, .05, g, "a8a765", lambda q: np.minimum(1, .7 + q * 2) * (1 - q ** 2.4) ** .9, 0, 0, .003, None, .25, 60, 9, 0, .1)


def vine():
    rng.seed(21)
    x, y, w, h = cell("vine")
    mid = y + h / 2
    path = [(x + .02 + t * (w - .06), mid + .1 * h * math.sin(t * 9) + .05 * h * math.sin(t * 23)) for t in np.linspace(0, 1, 90)]
    stem(path, .012, .004, "5a4a2c", .03, "6d7a3b")
    for k in range(120):
        p = path[rng.randrange(88)]
        a = rng.choice((-1, 1)) * rng.uniform(.5, 1.7) + rng.uniform(-.3, .3)
        size = rng.uniform(.13, .25)
        leaf(p, a, size, size * .74, .04 + rng.random() * .1, srgb(["3d6a2c", "4c7a33", "5a8a3b", "35602a"][rng.randrange(4)]) * rng.uniform(.85, 1.12), None, lambda q: np.sin(np.pi * q ** .55) ** .75, rng.uniform(-.4, .4), 6, .008, None, .06, 16, 11, rng.uniform(-.2, .2))


def twig(name, seed, greens, size, aspect, number, vein, shape, brown=.05, flowers=(), fold=0.):
    """Rounded spray of leaves growing from the lower middle of the cell."""
    rng.seed(seed)
    x, y, w, h = cell(name)
    root = (x + w / 2, y + .03)
    boughs = []
    for k in range(9):
        a = math.pi / 2 + (k - 4) * .29 + rng.uniform(-.08, .08)
        length = h * (.86 - .07 * abs(k - 4)) * rng.uniform(.86, 1.) * (.94 if abs(k - 4) < 3 else .72)
        line = curve(root, a, length * .86, (k - 4) * -.06 + rng.uniform(-.2, .2), 20)
        boughs.append((line, a))
        stem(line, .02, .005, "6a5236", .02, "76803f")
    spots = []
    for _ in range(number):
        line, a = boughs[rng.randrange(9)]
        q = rng.uniform(.22, 1.) ** .7
        i = min(19, int(q * 19.99))
        spots.append((q, line[i], a))
    spots.sort(key=lambda e: rng.random() * .4 + e[0] * .6)
    for j, (q, p, a) in enumerate(spots):
        s = size * rng.uniform(.72, 1.15)
        turn = a + rng.uniform(-1.15, 1.15)
        end = (p[0] + math.cos(turn) * s, p[1] + math.sin(turn) * s)
        if not (x + .03 < end[0] < x + w - .03 and y + .01 < end[1] < y + h - .03):
            continue
        g = srgb(greens[rng.randrange(len(greens))]) * rng.uniform(.8, 1.12) * (.74 + .3 * j / len(spots))
        leaf(p, turn, s, s * aspect, .03 + .3 * j / len(spots), g, None, shape, rng.uniform(-.35, .35), vein, .01, None, brown if rng.random() < .3 else 0., 22, 13, rng.uniform(-.35, .35), .14, fold)
    for colour, heart, r, n in flowers:
        for k in range(n):
            for _ in range(20):
                q, p, a = spots[rng.randrange(len(spots) // 2, len(spots))]
                if x + r < p[0] < x + w - r and y + r < p[1] < y + h - r:
                    break
            blossom(p, r * rng.uniform(.8, 1.1), srgb(colour) * rng.uniform(.88, 1.08), heart, .4 + .02 * k)


def spray():
    """Flat conifer branch with short needles."""
    rng.seed(31)
    x, y, w, h = cell("cedar")
    root = (x + w / 2, y + .02)
    main = curve(root, math.pi / 2, h * .95, 0., 40)
    stem(main, .02, .005, "5b4632", .05, "6b5a3a")
    lines = [(main, .5)]
    for k in range(17):
        t = .07 + .88 * k / 16
        for s in (-1, 1):
            p = main[int(t * 39)]
            reach = w * .5 * math.sin(math.pi * min(1, t * .7 + .24)) ** .8 * (1.02 - t * .62) * rng.uniform(.85, 1.)
            line = curve(p, math.pi / 2 - s * (1.12 - .3 * t), reach, s * .22, 20)
            stem(line, .009, .003, "5b4a33", .045)
            lines.append((line, 0.))
            for j in range(3):
                q = line[6 + j * 4]
                for ss in (-1, 1):
                    line2 = curve(q, math.pi / 2 - s * (1.12 - .3 * t) + ss * .7, reach * (.34 - .08 * j), 0., 9)
                    lines.append((line2, 0.))
    for line, skip in lines:
        d = np.gradient(line, axis=0)
        length = np.linalg.norm(np.diff(line, axis=0), axis=1).sum()
        n = int(length / .0085)
        for k in range(n):
            f = k / max(n - 1, 1) * (len(line) - 1)
            i = min(len(line) - 2, int(f))
            p = line[i] + (line[i + 1] - line[i]) * (f - i)
            a = math.atan2(d[i][1], d[i][0])
            for s in (-1, 1):
                g = srgb(["3f5d3c", "4a6b43", "355238", "5b7a4c"][rng.randrange(4)]) * rng.uniform(.82, 1.12)
                leaf(p, a + s * rng.uniform(.45, .85), rng.uniform(.045, .068), .0088, .06 + rng.random() * .05, g, None, lambda q: (1 - q ** 3), s * -.2, 0, .001, None, 0, 4, 3)


def tuft(name, seed, greens, tips, number, width, height, heads=0, bend=1.):
    rng.seed(seed)
    x, y, w, h = cell(name)
    for k in range(number):
        u = rng.gauss(0, .19)
        base = (x + w * (.5 + max(-.4, min(.4, u))), y + .0)
        lean = -u * 1.25 + rng.uniform(-.28, .28)
        length = h * height * rng.uniform(.45, .97) * (1 - abs(u) * .5)
        b = (lean * .8 + rng.uniform(-.4, .4)) * bend
        top = curve(base, math.pi / 2 + lean, length, b, 14)[-1]
        if not (x + .03 < top[0] < x + w - .03 and top[1] < y + h - .02):
            continue
        g = srgb(greens[rng.randrange(len(greens))]) * rng.uniform(.8, 1.12)
        leaf(base, math.pi / 2 + lean, length, width * rng.uniform(.7, 1.25), .02 + rng.random() * .3, g * .72, srgb(tips) * rng.uniform(.88, 1.1), lambda q: (1 - q ** 1.7) ** .9 * np.minimum(1, .5 + q * 3), b, 0, .003, None, .12 if rng.random() < .4 else 0, 18, 5, rng.uniform(-.4, .4), .08)
        if k < heads:
            tip = top
            a = math.pi / 2 + lean + b
            for j in range(16):
                p = (tip[0] - math.cos(a) * j * .012, tip[1] - math.sin(a) * j * .012)
                for s in (-1, 1):
                    leaf(p, a + s * .5, .034, .013, .33, srgb("c2a873") * rng.uniform(.85, 1.1), None, None, 0, 0, .002, None, 0, 5, 5)


def meadow():
    tuft("flowers", 51, ["55752f", "628237", "4a692c"], "8fa552", 110, .02, .82)
    x, y, w, h = cell("flowers")
    rng.seed(52)
    for k in range(17):
        c = (x + w * rng.uniform(.14, .86), y + h * rng.uniform(.38, .9))
        stem(curve((x + w * (.5 + (c[0] - x - w / 2) / w * .6), y), math.atan2(c[1] - y, c[0] - (x + w * (.5 + (c[0] - x - w / 2) / w * .6))), math.hypot(c[0] - (x + w * (.5 + (c[0] - x - w / 2) / w * .6)), c[1] - y) * 1.04, 0, 12), .006, .004, "6f8440", .3)
        colour, heart = [("e2d9c4", "c99a34"), ("d8b53f", "8a5a22"), ("b98aa8", "d9b64a")][k % 3]
        blossom(c, .062, colour, heart, .42, 7)


def reeds():
    tuft("reed", 61, ["5d7a3c", "6b8743", "50703a"], "a5a65c", 60, .038, .95, 0, .35)
    x, y, w, h = cell("reed")
    rng.seed(62)
    for k in range(7):
        base = (x + w * rng.uniform(.3, .7), y)
        line = curve(base, math.pi / 2 + rng.uniform(-.12, .12), h * rng.uniform(.72, .9), 0, 14)
        stem(line, .009, .006, "7f8a4a", .36, "a08f55")
        a, b = line[-3], line[-1]
        stem([a + (b - a) * t for t in np.linspace(0, 1, 6)], .027, .027, "6b4a2c", .37, "7a5633")


def build():
    frond("palm", ["4b7430", "567f35", "41692c", "638b3c"], "8aa24d", .1, 1.02, .28, 1)
    frond("dry", ["9a7c4c", "8a6d42", "a98b58"], "b79a68", .5, 1.0, .7, 2, "a08a58", .16)
    fern()
    cuts = banana()
    blades()
    vine()
    round_ = lambda q: np.sin(np.pi * q ** .62) ** .72
    twig("broad", 41, ["47702d", "557f35", "3d632a", "64893c"], .36, .52, 330, 9, round_)
    twig("small", 43, ["35582a", "42682f", "4d7535", "2d4d26"], .235, .5, 620, 7, round_, .08)
    twig("hibiscus", 45, ["3f6d2f", "4d7d36", "37622b"], .27, .62, 330, 7, round_, .04, [("b5342c", "d9b24a", .2, 8), ("d6803a", "7a2b1e", .16, 4)])
    spray()
    tuft("grass", 47, ["56762f", "648437", "49692b", "71903f"], "9fae5c", 190, .024, .98, 7)
    tuft("straw", 49, ["8d8450", "9c8f58", "7c7a48"], "c9b57c", 170, .02, .98, 22)
    meadow()
    reeds()
    return cuts


def render(name, normals):
    scene = bpy.context.scene
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    emit = nodes.new("ShaderNodeEmission")
    links.new(emit.outputs[0], out.inputs[0])
    if normals:
        geo = nodes.new("ShaderNodeNewGeometry")
        scale = nodes.new("ShaderNodeVectorMath")
        scale.operation = "MULTIPLY_ADD"
        scale.inputs[1].default_value = (.5, .5, .5)
        scale.inputs[2].default_value = (.5, .5, .5)
        links.new(geo.outputs["Normal"], scale.inputs[0])
        links.new(scale.outputs[0], emit.inputs[0])
    else:
        att = nodes.new("ShaderNodeVertexColor")
        att.layer_name = "Dye"
        ao = nodes.new("ShaderNodeAmbientOcclusion")
        ao.samples = 6
        ao.inputs["Distance"].default_value = .16
        mix = nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        mix.blend_type = "MULTIPLY"
        mix.inputs[0].default_value = .85
        links.new(att.outputs["Color"], mix.inputs[6])
        links.new(ao.outputs["Color"], mix.inputs[7])
        links.new(mix.outputs[2], emit.inputs[0])
    obj = bpy.data.objects["Leaves"]
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    scene.render.filepath = str(ROOT / ".work" / ("leaf_%s.exr" % name))
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(scene.render.filepath)
    w, h = img.size
    px = np.empty(w * h * 4, np.float32)
    img.pixels.foreach_get(px)
    return px.reshape(h, w, 4)[::-1]


def save(name, px):
    h, w = px.shape[:2]
    img = bpy.data.images.new(name, w, h, alpha=True)
    img.colorspace_settings.name = "Non-Color"
    img.alpha_mode = "CHANNEL_PACKED"
    img.pixels.foreach_set(np.ascontiguousarray(px[::-1]).astype(np.float32).ravel())
    img.filepath_raw = str(OUT / (name + ".png"))
    img.file_format = "PNG"
    img.save()


def spread(rgb, a, steps=40):
    """Bleed colours into the transparent surroundings."""
    k = (a > .3).astype(np.float32)
    c = rgb * k[..., None]
    for _ in range(steps):
        s, n = c.copy(), k.copy()
        for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)):
            s += np.roll(c, d, ax)
            n += np.roll(k, d, ax)
        fill = (k == 0) & (n > 0)
        c[fill] = s[fill] / n[fill][:, None]
        k[fill] = 1
    c[k == 0] = c[k > 0].mean(0)
    return c


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    cuts = build()
    p, t, c = np.concatenate(points), np.concatenate(tris), np.concatenate(cols)
    mesh = bpy.data.meshes.new("Leaves")
    mesh.vertices.add(len(p))
    mesh.vertices.foreach_set("co", p.astype(np.float32).ravel())
    mesh.loops.add(len(t) * 3)
    mesh.loops.foreach_set("vertex_index", t.astype(np.int32).ravel())
    mesh.polygons.add(len(t))
    mesh.polygons.foreach_set("loop_start", np.arange(0, len(t) * 3, 3, dtype=np.int32))
    mesh.polygons.foreach_set("use_smooth", np.ones(len(t), bool))
    att = mesh.color_attributes.new("Dye", "FLOAT_COLOR", "POINT")
    att.data.foreach_set("color", np.concatenate([c, np.ones((len(c), 1))], 1).astype(np.float32).ravel())
    mesh.update(calc_edges=True)
    obj = bpy.data.objects.new("Leaves", mesh)
    scene = bpy.context.scene
    scene.collection.objects.link(obj)
    print("LEAVES", len(t), "tris", flush=True)
    cam = bpy.data.cameras.new("Cam")
    cam.type = "ORTHO"
    cam.ortho_scale = SIZE
    eye = bpy.data.objects.new("Cam", cam)
    eye.location = (SIZE / 2, SIZE / 2, 5)
    scene.collection.objects.link(eye)
    scene.camera = eye
    scene.world = bpy.data.worlds.new("W")
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = False
    scene.cycles.max_bounces = 0
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = 2048
    scene.render.image_settings.file_format = "OPEN_EXR"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Raw"
    colour = render("colour", False)
    a = colour[..., 3]
    rgb = colour[..., :3] / np.maximum(a, 1e-3)[..., None]
    # Tears of the banana leaf follow its side veins.
    k = 2048 / SIZE
    yy, xx = np.mgrid[0:2048, 0:2048]
    for x, y, side, reach, wide in cuts:
        v = (SIZE - (yy + .5) / k - y) * side
        u = (xx + .5) / k - x - v * .32
        q = np.clip((v - (.45 * SIZE / 8 * .5 + .0) + reach) / reach, 0, 1)
        a = np.where((v > .03) & (v < .5) & (np.abs(u) < wide * q), 0, a)
    rgb = spread(np.clip(rgb, 0, 1), a)
    save("leaves", np.concatenate([rgb, a[..., None]], -1))
    normal = render("normal", True)
    n = normal[..., :3] / np.maximum(normal[..., 3:], 1e-3)
    n = np.where(a[..., None] > .3, n, np.array([.5, .5, 1.]))
    n = unit(n * 2 - 1)
    n[..., :2] *= 1.
    save("leaves_n", np.concatenate([n * .5 + .5, np.ones_like(n[..., :1])], -1))
    for f in ("colour", "normal"):
        (ROOT / ".work" / ("leaf_%s.exr" % f)).unlink(missing_ok=True)
    for name, normal_map in (("leaves", 2), ("leaves_n", 1)):
        note = OUT / (name + ".png.import")
        if not note.exists():
            note.write_text('[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[params]\n\ncompress/mode=2\ncompress/high_quality=true\ncompress/normal_map=%d\nmipmaps/generate=true\nmipmaps/limit=-1\nprocess/fix_alpha_border=false\ndetect_3d/compress_to=0\n' % normal_map, encoding="utf-8")
    print("ATLAS done", flush=True)


main()
