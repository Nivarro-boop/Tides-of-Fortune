"""Clothes, hats and weapons of the crew. Garments are lattices that fall over a sculpted dummy."""
from figure import *
from flesh import comb

LINEN = D("ece2cc", "linen")
WHITE = D("f2ecdf", "linen")
HIDE = D("5b3422", "leather")
DARK_HIDE = D("2f2019", "leather")
BRASS = D("cfa04a", "brass")
STEEL = D("9aa0a4", "iron")
BLACK = D("23222a", "wool")


def dummy():
    """The body below the clothes, arms left out."""
    c = Clay((-30, 0, -24), (30, 164, 24), .005, .01)
    c.k = .03
    c.egg((0, 126, 1), (14.4, 19, 10.4), k=0)
    c.egg((6.4, 132, -5.6), (6.6, 6, 4.2), k=3, both=True)
    c.limb((3, 148, 2.2), (15.4, 143, 1.2), 4.4, 4.3, k=4, both=True)
    c.egg((0, 108, 0), (13.0, 16, 9.7), k=5)
    c.egg((0, 95.5, .8), (15.8, 11.5, 10.8), k=4)
    c.egg((7, 91, 5.6), (7.5, 8, 6.4), k=3, both=True)
    c.limb((9.2, 91, 1), (9.6, 52, -.5), 8.4, 5.9, k=2, both=True)
    c.egg((9.6, 50.5, -1.5), 5.7, k=2, both=True)
    c.limb((9.6, 49, .5), (9.6, 10, 1.5), 5.2, 3.7, k=2, both=True)
    c.egg((9.6, 36, 3), (5., 11, 5), k=2, both=True)
    c.limb((0, 145, 1.6), (0, 158, 0), 6.0, k=3)
    c.gradient()
    return c


def sleeve_dummy(rolled=False):
    """Right arm, hanging straight."""
    c = Clay((-32, 78, -13), (-4, 156, 13), .004, .01)
    x = -ARM_X * 100
    c.egg((x + .3, SHOULDER * 100 - 1.6, .8), (5.4, 6.0, 5.6), k=0)
    c.limb((x + .2, SHOULDER * 100 - 4, .6), (x, ELBOW * 100, .6), 4.8, 4.1, k=3)
    c.egg((x + .4, 130, -1.4), (3.4, 7, 3.2), k=2)
    c.limb((x, ELBOW * 100, .5), (x, WRIST * 100, 0), 4.5, 2.9, k=2)
    c.egg((x, 107, 0), (4.6, 7.5, 4.5), k=2)
    c.gradient()
    return c


class Drape:
    """Cloth on a lattice (rows down, columns around), solved by position corrections."""

    def __init__(self, p, clay, closed, wide=1., long_=1., bend=.12, gap=.004, pin=None, seed=1, crumple=.0015, lace=None):
        self.p = np.asarray(p, float).copy()
        self.clay, self.gap, self.closed = clay, gap, closed
        m, n = self.p.shape[:2]
        g = np.random.default_rng(seed)
        idx = np.arange(m * n).reshape(m, n)
        self.w = np.ones(m * n) if pin is None else 1. - np.asarray(pin, float).ravel()
        f = self.p.reshape(-1, 3)
        wide = np.broadcast_to(np.asarray(wide, float).reshape(-1, 1) if np.ndim(wide) == 1 else wide, (m, n)).ravel()
        long_ = np.broadcast_to(np.asarray(long_, float).reshape(-1, 1) if np.ndim(long_) == 1 else long_, (m, n)).ravel()
        links = []

        def add(a, b, k, su, sv):
            a, b = a.ravel(), b.ravel()
            d = f[b] - f[a]
            # Extra cloth: rest lengths beyond the space there is, so it has to fold.
            rest = np.linalg.norm(d, axis=1) * (wide[a] ** su) * (long_[a] ** sv)
            links.append((a, b, rest, k))
        if closed:
            add(idx, np.roll(idx, -1, 1), 1., 1, 0)
            add(idx, np.roll(idx, -2, 1), bend, 1, 0)
            add(idx[:-1], np.roll(idx, -1, 1)[1:], .35, .5, .5)
            add(idx[1:], np.roll(idx, -1, 1)[:-1], .35, .5, .5)
        else:
            add(idx[:, :-1], idx[:, 1:], 1., 1, 0)
            add(idx[:, :-2], idx[:, 2:], bend, 1, 0)
            add(idx[:-1, :-1], idx[1:, 1:], .35, .5, .5)
            add(idx[1:, :-1], idx[:-1, 1:], .35, .5, .5)
        add(idx[:-1], idx[1:], 1., 0, 1)
        add(idx[:-2], idx[2:], bend, 0, 1)
        if lace is not None:
            # The front edges stay together between these rows.
            a, b = idx[lace[0]:lace[1], 0], idx[lace[0]:lace[1], -1]
            links.append((a, b, np.full(len(a), lace[2]), 1.))
        self.links = links
        # No thread is longer than its cloth: the way to the pinned rows above and below is limited.
        run_ = np.linalg.norm(np.diff(self.p, axis=0), axis=2) * long_.reshape(m, n)[1:]
        self.reach = np.concatenate([np.zeros((1, n)), np.cumsum(run_, 0)])
        held = np.zeros((m, n), bool) if pin is None else np.asarray(pin) > .5
        self.tops = int(np.argmin(held.all(1))) - 1 if held[0].all() else -1
        self.ends = m - int(np.argmin(held[::-1].all(1))) if held[-1].all() else -1
        self.q = f + g.normal(0, crumple, f.shape) * self.w[:, None]
        self.shape = (m, n)

    def run(self, steps=110, iters=12, gravity=9., damp=.96, push=None):
        q, w = self.q, self.w[:, None]
        old = q.copy()
        dt = 1 / 60
        count = np.zeros((len(q), 1))
        pre = []
        for a, b, rest, k in self.links:
            s = self.w[a] + self.w[b]
            pre.append((a, b, rest, k, (self.w[a] / np.maximum(s, 1e-9))[:, None], (self.w[b] / np.maximum(s, 1e-9))[:, None]))
            count[a] += 1
            count[b] += 1
        for step in range(steps):
            v = (q - old) * damp
            old = q.copy()
            q = q + (v + vec(0, -gravity * dt * dt, 0)) * w
            if push is not None:
                q = q + push(q, step / steps) * w * dt * dt
            for _ in range(iters):
                d = np.zeros_like(q)
                for a, b, rest, k, wa, wb in pre:
                    e = q[b] - q[a]
                    l = np.sqrt((e * e).sum(1))
                    s = (l - rest) / np.maximum(l, 1e-9) * k
                    s = np.where(s < 0, s * .45, s)
                    e = e * s[:, None]
                    d[a] += e * wa
                    d[b] -= e * wb
                q = q + d / count * 1.9
            q = self.leash(q, w)
            q = self.collide(q, old, w)
        self.p = q.reshape(*self.shape, 3)
        return self

    def leash(self, q, w):
        p = q.reshape(*self.shape, 3)
        for row in (self.tops, self.ends):
            if row < 0:
                continue
            d = p - p[row][None]
            l = np.linalg.norm(d, axis=2)
            far = np.abs(self.reach - self.reach[row][None]) * 1.01
            k = np.where(l > far, far / np.maximum(l, 1e-9), 1.)
            p = np.where((w.reshape(self.shape) > 0)[..., None], p[row][None] + d * k[..., None], p)
        return p.reshape(-1, 3)

    def deepen(self, k=1.7, passes=3):
        """Exaggerates the folds against the smoothed cloth."""
        p = self.p
        s = p.copy()
        for _ in range(passes):
            t = s.copy()
            if self.closed:
                t = (np.roll(s, -1, 1) + np.roll(s, 1, 1)) * .25 + s * .5
            else:
                t[:, 1:-1] = (s[:, 2:] + s[:, :-2]) * .25 + s[:, 1:-1] * .5
            s = t.copy()
            t[1:-1] = (s[2:] + s[:-2]) * .25 + s[1:-1] * .5
            s = t
        q = (s + (p - s) * k).reshape(-1, 3)
        self.p = self.collide(q, q.copy(), self.w[:, None]).reshape(p.shape)
        return self

    def collide(self, q, old, w):
        dist = self.clay.near(q)
        hit = dist < self.gap
        if hit.any():
            n = self.clay.slope(q[hit])
            q[hit] += n * (self.gap - dist[hit])[:, None] * w[hit]
            # Wool on wool hardly slides.
            old[hit] += (q[hit] - old[hit]) * .5
        q[:, 1] = np.maximum(q[:, 1], .01)
        return q


def shell_normals(p, closed):
    if closed:
        du = np.roll(p, -1, 1) - np.roll(p, 1, 1)
    else:
        du = np.gradient(p, axis=1)
    return unit(np.cross(du, np.gradient(p, axis=0)))


def lay(b, p, closed, dye, size=2.1, step=(1, 1), out=None, n=None, flip=False):
    """Lattice as a smooth surface. UVs run along the cloth. step thins it for lower levels."""
    n = shell_normals(p, closed) if n is None else n
    if out is not None:
        c = p.mean((0, 1)) if np.ndim(out) == 0 else out
        s = np.sign(((p - c) * n * (1, .2, 1)).sum())
        n = n * s
    elif flip:
        n = -n
    if closed:
        p = np.concatenate([p, p[:, :1]], 1)
        n = np.concatenate([n, n[:, :1]], 1)
    u = np.linalg.norm(np.diff(p, axis=1), axis=2).mean(0)
    v = np.linalg.norm(np.diff(p, axis=0), axis=2).mean(1)
    u = np.concatenate([[0], np.cumsum(u)])
    v = np.concatenate([[0], np.cumsum(v)])
    uv = np.stack(np.broadcast_arrays(u[None], v[:, None]), -1) * size
    r = _thin(len(p), step[0])
    c = _thin(p.shape[1], step[1])
    d = dye(p, uv) if callable(dye) else dye
    if np.ndim(d) == 3:
        d = np.asarray(d)[np.ix_(r, c)]
    b.grid(p[np.ix_(r, c)], uv[np.ix_(r, c)], d, n=n[np.ix_(r, c)])


def _thin(n, step):
    i = np.arange(0, n, step)
    return np.append(i, n - 1) if i[-1] != n - 1 else i


def hem(b, path, r, dye, sides=5, flat=1., step=1, closed=False):
    path = np.asarray(path)
    if closed:
        path = np.concatenate([path, path[:1]])
    b.sweep(path[_thin(len(path), step)], r, dye, sides, caps=False, flat=flat)


def tinted(dye, fn):
    """Colour per lattice point from multipliers."""
    def out(p, uv):
        d = np.empty((*p.shape[:2], 4))
        d[:] = dye
        d[..., :3] = np.clip(d[..., :3] * fn(p, uv), 0, 1)
        return d
    return out


def worn(p, uv):
    """Sun, salt and dirt on cloth."""
    return (1 + .1 * fbm(p * 9, 3, 11) + .05 * fbm(p * 40, 2, 12))[..., None]


# ------------------------------------------------------------------ patterns
def around(clay, y0, n, front=0., offset=.01, axis=(0, 0), arc=1.):
    """Ring of points on the dummy at height y0. Column 0 lies in front (-z), going towards -x."""
    a = np.linspace(-np.pi * arc, np.pi * arc, n, endpoint=arc < 1) if arc < 1 else np.arange(n) * 2 * np.pi / n
    d = np.stack([-np.sin(a), np.zeros(n), -np.cos(a)], 1)
    o = vec(axis[0], y0, axis[1])
    p = o + d * .3
    for _ in range(70):
        p -= d * np.clip(clay.near(p) - offset, -.01, .01)[:, None] * .9
    return p, a


def tube(clay, ys, n, offset, axis=(0, 0), side=None):
    """Horizontal rings on the dummy, one per height. side: keep x below this (half of a pair of trousers)."""
    rows = []
    for i, y in enumerate(ys):
        ax = axis(y) if callable(axis) else axis
        off = offset(y) if callable(offset) else offset
        p, _ = around(clay, y, n, 0, off, ax)
        if side is not None:
            p[:, 0] = np.minimum(p[:, 0], side)
        rows.append(p)
    return np.stack(rows)


def cape(clay, n, length, rows, offset, start=(1.492, .072), edge=None, flare=None, end=None):
    """Falls from the neck over the shoulders. edge(y): half opening in front in metres, None closes it.
    end: height of the lower hem, one or per column."""
    want = rows
    if end is not None:
        rows = int(length / .012)
    a = np.arange(n) * 2 * np.pi / n if edge is None else np.linspace(.06, 2 * np.pi - .06, n)
    d = np.stack([-np.sin(a), np.zeros(n), -np.cos(a)], 1)
    p = vec(0, start[0], .014) + d * start[1] * (1, 1, 1.05)
    out = [p]
    h = length / rows
    for i in range(rows):
        q = clay.slope(p)
        near = np.clip(1 - np.abs(clay.near(p) - offset) / .05, 0, 1)[:, None]
        r = unit(np.stack([p[:, 0], np.zeros(n), p[:, 2] - .01], 1))
        down = np.clip((1.46 - p[:, 1]) / .05, 0, 1)[:, None]
        dirn = r * (1 - down) * .8 + vec(0, -1, 0) * (.25 + down)
        if flare is not None:
            dirn = dirn + r * np.array([flare(y) for y in p[:, 1]])[:, None]
        if edge is not None:
            # Columns keep their share of the way around, the outer two follow the opening.
            e = np.array([edge(y) for y in p[:, 1]])
            rad = np.maximum(np.hypot(p[:, 0], p[:, 2] - .01), .05)
            half = np.arcsin(np.clip(e / rad, 0, .95))
            goal = half + (2 * np.pi - 2 * half) * np.linspace(0, 1, n)
            now = np.arctan2(-p[:, 0], -(p[:, 2] - .01)) % (2 * np.pi)
            turn_ = (goal - now + np.pi) % (2 * np.pi) - np.pi
            side = np.stack([-np.cos(now), np.zeros(n), np.sin(now)], 1)
            dirn = dirn + side * np.clip(turn_ * rad / h * .5, -1.2, 1.2)[:, None]
        dirn = unit(dirn - q * (dirn * q).sum(1)[:, None] * near)
        p = p + dirn * h
        gap = clay.near(p) - offset
        p = p - clay.slope(p) * np.minimum(gap, 0)[:, None]
        out.append(p)
    out = np.stack(out)
    if end is None:
        return out
    # Every column ends at its own height, evenly divided.
    goal = np.broadcast_to(np.asarray(end, float), (n,))
    fine = np.empty((want + 1, n, 3))
    for j in range(n):
        y = out[:, j, 1]
        k = int(np.argmax(y < goal[j])) if (y < goal[j]).any() else rows
        f = k - 1 + (y[k - 1] - goal[j]) / max(y[k - 1] - y[k], 1e-6) if k else 0
        at = np.linspace(0, min(f, rows), want + 1)
        for c in range(3):
            fine[:, j, c] = np.interp(at, np.arange(rows + 1), out[:, j, c])
    return fine


# ------------------------------------------------------------------ bones
def trunk(p):
    """Ribs and hips, coat tails follow the thighs, shoulders follow the arms a little."""
    x, y = p[:, 0], p[:, 1]
    a = np.where(y > 1.02, 0., 0.)
    b = np.full(len(p), 1.)
    w = ramp(1.02, 1.15, y)
    low = y <= 1.02
    b[low] = np.where(x[low] < 0, 7., 9.)
    w[low] = .62 * ramp(.96, .6, y[low]) * ramp(0, .05, np.abs(x[low]))
    high = y > 1.3
    a[high] = 1.
    b[high] = np.where(x[high] < 0, 3., 5.)
    w[high] = .42 * ramp(.125, .2, np.abs(x[high])) * ramp(1.33, 1.42, y[high])
    return np.stack([a + 32 * b, w], 1)


def leg_bones(p):
    y = p[:, 1]
    up = y > .7
    pair = np.where(up, 0 + 32. * 7, 7 + 32. * 8)
    w = np.where(up, ramp(1.0, .86, y), ramp(KNEE + .06, KNEE - .06, y))
    return np.stack([pair, w], 1)


arm_bones = joint(3, 4, ELBOW - .05, ELBOW + .05)


# ------------------------------------------------------------------ small things
def button(b, at, n, r=.0075, dye=BRASS, lod=0):
    if lod > 1:
        return
    n = unit(n)
    x = unit(np.cross(n, UP if abs(n[1]) < .9 else RT))
    y = np.cross(n, x)
    k = 8 if lod == 0 else 5
    t = np.linspace(0, 2 * np.pi, k + 1)
    ring = np.cos(t)[:, None] * x + np.sin(t)[:, None] * y
    rows = [(1, 0), (.95, .35), (.6, .6), (0, .7)] if lod == 0 else [(1, 0), (0, .6)]
    p = np.stack([at + ring * r * q + n * r * h for q, h in rows])
    nn = np.stack([unit(ring * q * 1.1 + n * (.25 + h)) for q, h in rows])
    b.grid(p, np.broadcast_to(np.stack([t * r, t * 0], 1), (len(rows), k + 1, 2)), dye, n=nn)


def buckle(b, at, n, up, w, h, dye=BRASS, lod=0):
    """Frame and prong on a belt."""
    n, up = unit(n), unit(up)
    x = np.cross(up, n)
    c = [at + x * sx * w / 2 + up * sy * h / 2 + n * .004 for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    r = .0042 if lod == 0 else .0055
    for i in range(4):
        b.tube(c[i], c[(i + 1) % 4], r, r, dye, 6 if lod == 0 else 3, caps=False)
        if lod == 0:
            b.ball(c[i], r * 1.35, dye, 6, 4)
    if lod == 0:
        b.tube(at + n * .006, at + x * w * .55 + n * .008, .003, .0022, dye, 5)


def ruffle(b, line, out_, down, width, waves, depth, dye, lod=0, rows=5, seed=1):
    """Gathered frill hanging from a line. out_: direction of the waves, down: direction of the fall."""
    g = np.random.default_rng(seed)
    n = [len(line) * 3, len(line) * 2, len(line)][lod]
    s = np.linspace(0, 1, n)
    x = np.linspace(0, 1, len(line))
    top = np.stack([np.interp(s, x, line[:, i]) for i in range(3)], 1)
    ph = s * waves * 2 * np.pi + np.interp(s, np.linspace(0, 1, 9), g.normal(0, .8, 9))
    t = np.linspace(0, 1, [rows, 3, 2][lod])
    p = np.stack([top + down * width * k + out_ * (np.sin(ph) * depth * k ** .7 + depth * .6 * k)[:, None] + np.cross(out_, down) * (np.cos(ph) * depth * .5 * k)[:, None] for k in t])
    lay(b, p, False, dye, out=top.mean(0) - out_ * .2)


# ------------------------------------------------------------------ garments
def shirt_body(clay, rows=40, cols=76, seed=1):
    edge = lambda y: .003 + .05 * ramp(1.34, 1.48, y)
    p = cape(clay, cols, .75, rows, .010, (1.488, .068), edge, end=.995)
    pin = np.zeros((rows + 1, cols))
    pin[:2] = 1
    pin[-2:] = 1
    t = np.linspace(0, 1, rows + 1)
    long_ = np.interp(t, [0, .3, .7, 1], [1., 1.02, 1.12, 1.1])
    wide = np.interp(t, [0, .25, .7, 1], [1.02, 1.1, 1.26, 1.2])
    shut = int(np.argmax(p[:, 0, 1] < 1.345))
    d = Drape(p, clay, False, wide, long_, .05, .007, pin, seed, .003, lace=(shut, rows + 1, .004))
    d.run(95, 12).deepen(1.6)
    return d.p


def collar(b, clay, dye, lod, open_=.055, stand=.034, fall=.05, spread=.6, trim=None):
    """Turned-down collar, open in front."""
    n = [40, 18, 8][lod]
    a = np.linspace(.36, 2 * np.pi - .36, n)
    d = np.stack([-np.sin(a), np.zeros(n), -np.cos(a)], 1)
    f = np.abs(np.cos(a / 2))
    base = vec(0, 1.484, .008) + d * vec(.063, 0, .066)
    base[:, 1] -= .034 * f ** 3
    prof = [(0., 0., 0.), (.001, stand * .7, .05), (.003, stand, .15), (.0085, stand * .98, .3), (.0155, stand * .45, .65), (.024, stand - fall, 1.)]
    rows = []
    for r, y, t in prof:
        q = base + d * r + UP * y
        # The points spread and lie on the chest.
        q += np.stack([np.sign(-np.sin(a)) * f ** 6 * spread * .035 * t, -.02 * f ** 6 * t, 0 * a], 1)
        if t > .5:
            gap = clay.near(q) - .016
            q -= clay.slope(q) * np.minimum(gap, 0)[:, None]
        rows.append(q)
    p = np.stack(rows)
    lay(b, p, False, dye, step=([1, 2, 5][lod], 1), out=vec(0, 1.48, .01))
    if trim is not None and lod < 2:
        hem(b, p[-1], .0028, trim, 4, step=1)


def sash(b, clay, dye, lod, y0=1.0, width=.085, offset=.02, tails=True, seed=3):
    """Wound cloth belt with a knot at the left hip."""
    g = np.random.default_rng(seed)
    n = [56, 24, 12][lod]
    m = [4, 3, 1][lod]
    for i in range(m):
        y = y0 + width * ((i + .5) / m - .5)
        ring, a = around(clay, y, n, offset=offset + .004 * (i % 2))
        ring[:, 1] += .008 * np.sin(a + i * 1.7) + .005 * np.sin(a * 3 + i)
        r = width / m * (.98 + .12 * np.sin(np.append(a, 0) * 5 + i * 2))
        b.sweep(np.concatenate([ring, ring[:1]]), r, shade(dye, [1., .86, .95, .82, .92][i]), [8, 5, 4][lod], False, flat=.3)
    if not tails:
        return
    k, a = around(clay, y0, 64, offset=offset + .018)
    at = k[int(64 * .83)]
    out_ = unit(at * (1, 0, 1))
    if lod < 2:
        b.ball(at, (.03, .027, .024), shade(dye, .95), [10, 6][lod], [7, 4][lod], rot=(0, .6, .5))
        b.ball(at + vec(.004, -.016, -.014), (.021, .024, .018), shade(dye, .85), [8, 5][lod], [6, 4][lod])
    side = unit(np.cross(UP, out_))
    for s, L in ((-1, .3), (1, .37)):
        r, c = [(12, 6), (6, 4), (3, 2)][lod]
        t = np.linspace(0, 1, r)[:, None]
        u = np.linspace(-1, 1, c)[None]
        w = .022 + .024 * t
        wave = .009 * np.sin(u * 4.2 + t * 5 + s) * (.4 + t)
        p = at + (0, -.012, 0) + side * ((u * w + s * (.012 + .045 * t))[..., None]) + UP * (-L * t * (1 - .05 * u * s) + 0 * u)[..., None] + out_ * (wave + .008 + .03 * np.sin(t * 1.7) + .01 * s)[..., None]
        lay(b, p, False, tinted(dye, lambda p, uv: (.95 + .1 * np.sin(uv[..., 0] * 260))[..., None]), out=vec(0, .9, 0))
        if lod == 0:
            for i in range(c * 2 - 1):
                q = p[-1][i // 2] if i % 2 == 0 else (p[-1][i // 2] + p[-1][i // 2 + 1]) / 2
                b.tube(q, q - UP * .022 + side * .002 * math.sin(i * 2.4), .0017, .0011, shade(dye, .9), 3, False)


def belt(b, clay, lod, y=.985, w=.042, offset=.026, dye=HIDE, tilt=0., size=(.062, .056)):
    n = [48, 24, 12][lod]
    ring, a = around(clay, y, n, offset=offset)
    ring[:, 1] += tilt * np.sin(a)
    out_ = unit(ring * (1, 0, 1))
    p = np.stack([ring + UP * w / 2 - out_ * .003, ring + UP * w * .42 + out_ * .0015, ring - UP * w * .42 + out_ * .0015, ring - UP * w / 2 - out_ * .003])
    lay(b, p, True, tinted(dye, worn), out=0.)
    f = ring[0]
    buckle(b, f + vec(0, 0, -.003), vec(0, 0, -1), UP, *size, lod=lod)
    if lod == 0:
        q = around(clay, y, 96, offset=offset + .004)[0]
        for i in range(8, 20, 3):
            button(b, q[-i], unit(q[-i] * (1, 0, 1)), .0034, D("2b1c14", "leather"))


def baldric(b, clay, lod, offset=.028, dye=HIDE, trim=None):
    """Sword belt from the right shoulder to the left hip."""
    n = [60, 30, 14][lod]
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    rings = []
    for dv in (-.026, .026):
        y = 1.215 + .255 * np.sin(a) + dv * np.sqrt(1 - .5 * np.sin(a) ** 2)
        d = np.stack([-np.sin(a), np.zeros(n), -np.cos(a)], 1)
        o = np.stack([np.zeros(n), y, np.zeros(n)], 1)
        p = o + d * .32
        for _ in range(80):
            p -= d * np.clip(clay.near(p) - offset, -.01, .01)[:, None] * .9
        rings.append(p)
    lo, hi = rings
    out_ = unit((lo + hi) / 2 * (1, 0, 1))
    p = np.stack([hi - out_ * .004, hi * .92 + lo * .08 + out_ * .0015, hi * .08 + lo * .92 + out_ * .0015, lo - out_ * .004])
    lay(b, p, True, tinted(dye, worn), out=0.)
    if lod < 2:
        for k in (0, 3):
            hem(b, p[k] + out_ * .004, .0022, trim or shade(dye, .6), 4, closed=True)
    i = int(n * .035)
    mid = (lo[i] + hi[i]) / 2
    buckle(b, mid + out_[i] * .003, out_[i], unit(hi[i] - lo[i]), .06, .064, lod=lod)


def seams(b, p, cols, dye, lod, r=.0016):
    if lod == 0:
        for c in cols:
            hem(b, p[:, c], r, dye, 3, step=2)


def torso_shirt(lod_data=None):
    """Outfit 1: striped linen shirt, open at the neck, sash."""
    clay = dummy()
    p = shirt_body(clay)
    stripe = D("ece2cc", "linen", 0)

    def dyes(p_, uv):
        d = np.empty((*p_.shape[:2], 4))
        d[:] = stripe
        d[..., :3] *= worn(p_, uv)
        return np.clip(d, 0, 1)
    for lod in range(3):
        b = Body(200, .003)
        b.bones = trunk
        s = [1, 2, 4][lod]
        # Broad stripes in the colour of the coat, woven in: every second band of rows.
        band = 1
        m = len(p) - 1
        nrm = shell_normals(p, False)
        flip = np.sign((nrm * (p - p.mean((0, 1)))).sum())
        nrm = nrm * flip
        u = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=1), axis=2).mean(0))])
        v = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=2).mean(1))])
        uv = np.stack(np.broadcast_arrays(u[None], v[:, None]), -1)
        dn, dc = dyes(p, uv), dyes(p, uv)
        dc[..., :3] = np.clip(worn(p, uv) * .95, 0, 1)
        dc[..., 3] = D("ffffff", "linen", COAT)[3]
        cols = _thin(p.shape[1], s)
        if lod == 2:
            rows = _thin(len(p), 4)
            b.grid(p[np.ix_(rows, cols)], uv[np.ix_(rows, cols)], dn[np.ix_(rows, cols)], n=nrm[np.ix_(rows, cols)])
        else:
            i = 0
            while i < m:
                band = 1 if (i % 3) == 1 else 2
                rows = np.array([i, min(i + band, m)]) if lod else np.arange(i, min(i + band, m) + 1)
                src = dc if band == 1 else dn
                b.grid(p[np.ix_(rows, cols)], uv[np.ix_(rows, cols)] * 2.1, src[np.ix_(rows, cols)], n=nrm[np.ix_(rows, cols)])
                i += band
        collar(b, clay, LINEN, lod)
        if lod == 0:
            hem(b, p[2:, 0] + vec(0, 0, -.002), .003, shade(LINEN, .8), 4, step=2)
            hem(b, p[2:, -1] + vec(0, 0, -.002), .003, shade(LINEN, .8), 4, step=2)
            for r in (7, 9):
                b.rope(p[r, 0], p[r, -1], .0016, D("b79a6d", "rope"), .002, 4, 4)
        sash(b, clay, D("ffffff", "linen", ACCENT), lod)
        b.done("Torso1" + LEVELS[lod], ao=.07, rays=14)


def sleeve(kind):
    """0 coat with turned-up cuff, 1 shirt rolled above the elbow, 2 admiral, 3 shirt to the wrist."""
    clay = sleeve_dummy()
    x = -ARM_X
    rolled = kind == 1
    end = ELBOW - .035 if rolled else WRIST + .035
    ys = np.concatenate([[SHOULDER + .046, SHOULDER + .041, SHOULDER + .031], np.linspace(SHOULDER + .016, end, 22 if rolled else 38)])
    coat = kind in (0, 2)
    ease = (lambda y: .010) if coat else (lambda y: .005 + .012 * float(ramp(SHOULDER + .04, SHOULDER - .05, y)))
    p = tube(clay, ys, 32, ease, (x, .004))
    pin = np.zeros(p.shape[:2])
    pin[:4] = 1
    pin[-2:] = 1
    m = len(ys)
    t = np.linspace(0, 1, m)
    d = Drape(p, clay, True, np.interp(t, [0, .15, .8, 1], [1, 1.1, 1.12, 1.02]) if coat else np.interp(t, [0, .15, .75, 1], [1.05, 1.32, 1.3, 1.1]), 1.09 if coat else 1.13, .08 if coat else .035, .006 if not coat else .009, pin, 5 + kind, .003)
    # Gravity pulls folds towards the elbow, the inner side buckles more.
    d.run(85, 12, 6.).deepen(1.7 if coat else 1.9)
    p = d.p
    cloth = D("ffffff", "wool", COAT) if coat else LINEN
    for lod in range(3):
        b = Body(210 + kind)
        b.bones = arm_bones
        s = [1, 2, 4][lod]
        lay(b, p, True, tinted(cloth, worn), step=(s, [1, 3, 5][lod]), out=np.stack([np.full(m, x), ys, np.zeros(m)], 1)[:, None])
        if rolled:
            k = [18, 10, 6][lod]
            for i in range([3, 2, 1][lod]):
                ring, a = around(clay, end + .012 * i - .008, k, offset=.012 + .004 * (i == 1), axis=(x, .004))
                ring[:, 1] += .004 * np.sin(a * 2 + i * 2)
                b.sweep(np.concatenate([ring, ring[:1]]), .0125 - .002 * i, shade(LINEN, .93 - .07 * i), [7, 5, 3][lod], False)
        if coat:
            gold = kind == 2
            k = [26, 12, 7][lod]
            prof = [(WRIST + .03, .013), (WRIST + .034, .021), (WRIST + .10, .029), (WRIST + .165, .034), (WRIST + .168, .026), (WRIST + .15, .014)]
            rings = []
            for y, o in (prof if lod < 2 else prof[1:4]):
                ring, a = around(clay, y, k, offset=o, axis=(x, 0))
                ring[:, 1] += .012 * np.sin(a) * (y > WRIST + .08)
                rings.append(ring)
            q = np.stack(rings)
            lay(b, q, True, D("ffffff", "wool", ACCENT) if gold else shade(D("ffffff", "wool", COAT), .72), out=np.stack([np.full(len(q), x), q[:, :, 1].mean(1), np.zeros(len(q))], 1)[:, None])
            if lod < 2:
                hem(b, q[3], .0042 if gold else .003, BRASS if gold else shade(D("ffffff", "wool", COAT), .5), 4, closed=True)
                hem(b, q[1], .0042 if gold else .003, BRASS if gold else shade(D("ffffff", "wool", COAT), .5), 4, closed=True)
                for i in range(3):
                    a = 1.1 + i * .5
                    at = np.array([np.interp(a, np.arange(k) * 2 * np.pi / k, q[3 if lod == 0 else 2][:, j]) for j in range(3)]) - vec(0, .03, 0)
                    button(b, at, unit((at - (x, 0, 0)) * (1, 0, 1)), .009, BRASS, lod)
        if not rolled:
            # Frill of the shirt at the wrist.
            line, _ = around(clay, WRIST + .034, [14, 9, 6][lod], offset=.006, axis=(x, 0))
            line = np.concatenate([line, line[:1]])
            rad = unit((line - (x, 0, 0)) * (1, 0, 1))
            n = [54, 20, 7][lod]
            s_ = np.linspace(0, 1, n)
            q = np.stack([np.interp(s_, np.linspace(0, 1, len(line)), line[:, j]) for j in range(3)], 1)
            r_ = unit((q - (x, 0, 0)) * (1, 0, 1))
            wave = np.sin(s_ * 2 * np.pi * 13)
            rows = [q + r_ * (.002 + (.007 + .006 * wave)[:, None] * k) - UP * (.055 * k) for k in ((0, .35, .7, 1) if lod == 0 else (0, 1))]
            lay(b, np.stack(rows), False, WHITE, out=vec(x, WRIST, 0))
        b.done("Sleeve%d%s" % (kind, LEVELS[lod]), ao=.05, rays=12, strength=.7)


def trousers(kind):
    """0 breeches for boots, 1 wide sailor trousers, 2 white breeches with stockings."""
    clay = dummy()
    end = {0: .42, 1: .17, 2: .44}[kind]
    ys = np.linspace(1.035, end, {0: 34, 1: 46, 2: 34}[kind])
    ease = {0: lambda y: .008 + .022 * ramp(.98, .72, y) * ramp(.44, .56, y), 1: lambda y: .008 + .03 * ramp(.98, .5, y), 2: lambda y: .006 + .012 * ramp(.98, .72, y) * ramp(.46, .56, y)}[kind]
    ax = lambda y: (-.052 - (LEG_X - .052) * float(ramp(.98, .84, y)), .0)
    n = 40
    rows = []
    for y in ys:
        p, _ = around(clay, y, n, offset=ease(y), axis=ax(y))
        lim = -.001 - .0 * y if y > .83 else -.006
        p[:, 0] = np.minimum(p[:, 0], lim)
        rows.append(p)
    p = np.stack(rows)
    pin = np.zeros(p.shape[:2])
    pin[:2] = 1
    pin[p[..., 0] > -.004] = 1
    if kind != 1:
        pin[-2:] = 1
    t = np.linspace(0, 1, len(ys))
    d = Drape(p, clay, True, {0: 1.14, 1: 1.1, 2: 1.05}[kind], {0: 1.1, 1: 1.05, 2: 1.05}[kind], .07, .006, pin, 9 + kind)
    d.run(90, 12, 7.).deepen(1.6)
    p = d.p
    p[..., 0] = np.minimum(p[..., 0], -.0005)
    cloth = {0: D("4a4038", "wool"), 1: D("c9b691", "canvas"), 2: D("e6dcc6", "linen")}[kind]
    for lod in range(3):
        b = Body(230 + kind)
        b.bones = leg_bones
        s = [1, 2, 4][lod]
        mid = np.stack([np.array([ax(y)[0] for y in ys]), ys, np.zeros(len(ys))], 1)[:, None]
        lay(b, p, True, tinted(cloth, worn), step=(s, [1, 2, 5][lod]), out=mid)
        if kind == 1 and lod < 2:
            hem(b, p[-1], .004, shade(cloth, .8), 4, step=lod + 1, closed=True)
        if kind == 2:
            ring, a = around(clay, .452, [20, 10, 6][lod], offset=.01, axis=(-LEG_X, 0))
            b.sweep(np.concatenate([ring, ring[:1]]), .011, shade(cloth, .9), [6, 4, 3][lod], False, flat=.5)
            if lod == 0:
                q = ring[5] + unit(ring[5] - (-LEG_X, .452, 0)) * .008
                buckle(b, q, unit((q - (-LEG_X, .452, 0)) * (1, 0, 1)), UP, .02, .02)
        b.done("Legs%d%s" % (kind, LEVELS[lod]), ao=.07, rays=12, strength=.7)


def footwear(kind):
    """0 bucket boots, 1 shoes on bare ankles, 2 buckled shoes and stockings, 3 plain high boots."""
    x = LEG_X * 100
    c = Clay((-12, -1, -23), (12, 56, 13), .0025, .01, (-x, 0, 0))
    c.k = .012
    high = kind in (0, 3)
    c.egg((0, 6, 4.2), (3.9, 6, 4.6), k=0)
    c.limb((0, 12, 1.2), (0, 6.2, -8.5), 4.3, 3.7, k=2.2)
    c.egg((-.4, 4.4, -12.5), (4.6, 3.3, 7.4), k=2.)
    c.egg((-.6, 4., -16.2), (4.1, 2.9, 4.6), k=1.6)
    if high:
        c.limb((0, 44, .2), (0, 12, 1.4), 6.7, 4.6, k=2.)
        c.egg((0, 33, 2.4), (5.7, 9.5, 5.6), k=2.)
        # Leather sags above the ankle.
        def sag(px, y, z):
            a = np.arctan2(px + x * .01, z)
            return np.float32(.0032) * np.sin(y * 95 + np.sin(a * 2 + y * 20) * 1.4 + a * .7) * np.exp(-((y - .15) / .075) ** 2) + np.float32(.002) * np.sin(y * 60 + a * 3) * np.exp(-((y - .33) / .1) ** 2)
        c.swell(sag, (-11, 4, -9), (11, 50, 12))
    # Flat ground, welted sole and heel.
    def sole(px, y, z):
        u = (px + x * .01) * 100
        w = z * 100
        half = np.interp(w, [-21, -19, -15, -9, -3, 3, 7, 9], [1.2, 3.6, 4.9, 4.5, 3.5, 3.8, 3.6, 1.])
        mid = np.interp(w, [-21, -10, 0, 9], [-.9, -.5, 0, 0])
        lift = .5 * ramp(-14, -20, w)
        d = np.maximum(np.abs(u - mid) - half, np.maximum(w - 8.8, -20.2 - w))
        v = np.maximum(y * 100 - 2.6 - lift, np.where(w > 1.2, .0, 1.4 + lift) - y * 100)
        return np.maximum(d, v) * .0085
    c.field(sole, (-8, -1, -22), (8, 5, 10), k=.12)
    c.field(lambda px, y, z: y - np.float32(.0), (-12, -1, -23), (12, 1.0, 13), k=.05, cut=True)
    if not high:
        # Low cut around the ankle.
        c.field(lambda px, y, z: -(y * 100 - 8.6 - 1.3 * ramp(0, 6, z * 100) + 1.6 * np.exp(-((z * 100 + 5) / 2.5) ** 2)) * .01, (-12, 5, -23), (12, 60, 13), k=.3, cut=True)
    leather = {0: HIDE, 1: D("4d3626", "leather"), 2: D("241d1c", "leather"), 3: D("2a211d", "leather")}[kind]

    def dyes(p, n):
        d = np.empty((len(p), 4))
        d[:] = leather
        w = np.exp(-((p[:, 2] + .17) / .05) ** 2) * ramp(.09, .03, p[:, 1])
        d[:, :3] *= (1 + .5 * w + .16 * fbm(p * 28, 3, 4))[:, None]
        s = (p[:, 1] < .0265 + .005 * ramp(-.14, -.2, p[:, 2]))
        d[s, :3] = np.array(shade(D("2b211b"), 1.))[:3]
        return np.clip(d, 0, 1)
    for lod in range(3):
        b = Body(250 + kind)
        b.bones = rigid(8)
        c.into(b, ([2600, 760, 200] if high else [1500, 480, 130])[lod], dyes, uv=lambda p, n: box_uv(p, n) * 1.6)
        o = vec(-LEG_X, 0, 0)
        if kind == 0:
            k = [28, 14, 7][lod]
            a = np.arange(k) * 2 * np.pi / k
            prof = [(.47, .064), (.505, .083), (.51, .092), (.49, .098), (.425, .094), (.372, .088), (.368, .081), (.4, .078)]
            if lod == 2:
                prof = [prof[i] for i in (0, 2, 5)]
            rows = []
            for y, r in prof:
                f = r * (1 + .05 * np.sin(a * 2 + .6) + .03 * np.sin(a * 5))
                rows.append(o + np.stack([-np.sin(a) * f, y + .014 * np.cos(a) + .006 * np.sin(a * 3), -np.cos(a) * f * 1.05], 1))
            lay(b, np.stack(rows), True, tinted(shade(HIDE, 1.1), worn), out=o + vec(0, .44, 0))
            if lod == 0:
                hem(b, rows[5], .0025, shade(HIDE, .6), 4, closed=True)
        if kind == 3 and lod < 2:
            for y in (.44, .405):
                k = [20, 10][lod]
                a = np.arange(k) * 2 * np.pi / k
                r = .071 if y > .42 else .069
                ring = o + np.stack([-np.sin(a) * r, np.full(k, y), .002 - np.cos(a) * r], 1)
                hem(b, ring, .006, shade(leather, .8), 5, flat=.5, closed=True)
        if kind in (0, 3) and lod < 2:
            # Strap over the instep.
            t = np.linspace(-1.9, 1.9, [13, 7][lod])
            ring = o + np.stack([np.sin(t) * .053, .105 + .012 * np.cos(t), .008 - np.cos(t) * .062], 1)
            hem(b, ring, .0095, shade(leather, .75), 5, flat=.28)
            buckle(b, o + vec(-.045, .108, -.03), vec(-1, .3, -.7), UP, .024, .026, lod=lod)
        if kind == 2 and lod < 2:
            buckle(b, o + vec(0, .086, -.082), unit(vec(0, 1, -.62)), unit(vec(0, .62, 1)), .044, .036, D("d8d4c8", "brass"), lod)
        if kind in (1, 2):
            # Calf below the knee band or the hem.
            leg = Clay((-9, 4, -9), (9, 50, 10), .003, .01, (-x, 0, 0))
            leg.limb((0, 49, .3), (0, 7, 2.2), 5.4, 3.5, k=0).egg((0, 35.5, 3), (5.1, 10.5, 5), k=2)
            leg.limb((0, 9, 1.5), (0, 5, -4), 3.4, 3., k=1.5)
            leg.into(b, [620, 220, 70][lod], tint("skin", SKIN, lambda p, n: np.full((len(p), 3), .9)) if kind == 1 else tinted3(WHITE), inside=lambda p: (p[:, 1] < .06) | (p[:, 1] > .47))
        b.done("Feet%d%s" % (kind, LEVELS[lod]), ao=.05, rays=12, strength=.7)


def tinted3(dye):
    return lambda p, n: np.clip(np.concatenate([np.asarray(dye[:3]) * (1 + .06 * fbm(p * 30, 3, 6))[:, None], np.full((len(p), 1), dye[3])], 1), 0, 1)
