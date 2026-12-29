"""All pieces of the figure for one sex: bust, hands, clothes, hats, hair, beards, gear."""
import os
import numpy as np
from base import *
from sew import *

TAU = 2 * np.pi
def I(n): return INDEX[n]


class Wardrobe:
    def __init__(s, sex):
        s.man = sex == 'Male'; s.sex = sex
        path = file('body', f'Superhero_{sex}_FullBody'); s.j = {k: v[0] * FLIP for k, v in joints(path).items() if k}
        raw = joints(path); got = dict(read(path)); s.eyes = page(got['Eyes'], 'e'); s.brows = page(got['Eyebrows'], 'h1' if s.man else 'h2')
        s.body = page([v for k, v in got.items() if 'uper' in k][0], 'm' if s.man else 'f')
        s.raw = raw; s.parts = {}
        ys = [0, .086, .542, .949, 1.311, 1.455, 1.6, 1.81]
        top = s.body.at[:, 1].max()
        s.own = [0, s.j['foot_r'][1], s.j['calf_r'][1], s.j['pelvis'][1], s.j['spine_03'][1], s.j['upperarm_r'][1], s.j['Head'][1], top]
        s.of = ys
        s.c = Cloth(s.body)
        a = [s.j[k] for k in ('upperarm_r', 'lowerarm_r', 'hand_r')]
        s.c.ax, s.c.ay, s.c.az = [p[0] for p in a], [p[1] for p in a], [p[2] for p in a]
        s.wrist = a[2][0]; s.elbow = a[1][0]; s.shoulder = a[0][0]
        s.w = 1. if s.man else .9   # breadth
        s.collect()

    def Y(s, y): return float(np.interp(y, s.of, s.own))
    def wear(s, name): return page(read(file('wear', f'{s.sex}_{name}'), None, s.raw)[0][1], 'r' if 'Ranger' in name else 'w')
    def tuft(s, name): return page(read(file('hair', name))[0][1], 'h2' if name in ('Hair_Buns', 'Hair_Long', 'Eyebrows_Female') else 'h1')

    def collect(s):
        P = s.parts
        b, y, x, z = s.body, s.body.at[:, 1], np.abs(s.body.at[:, 0]), s.body.at[:, 2]
        head = (y > s.Y(1.44)) & (x < .16) | (z < .0) & (x < .105) & (y > s.Y(1.24))
        P['bust'] = Part().skin(s.jaw(b.cut(head)), SKIN, ATLAS)
        P['hands'] = Part().skin(b.cut(x > s.wrist - .06), SKIN, ATLAS)
        P['forearms'] = Part().skin(b.cut((x > s.elbow - .05) & (x < s.wrist - .02)), SKIN, ATLAS)
        P['eyes'] = Part().skin(s.eyes, FIXED, ATLAS)
        P['brows'] = Part().skin(s.brows, HAIRY, ATLAS)
        P['lids'] = s.lids()
        P['trousers'] = Part().skin(s.wear('Peasant_Legs'), TROUSERS, ATLAS)
        P['boots'] = Part().skin(s.wear('Peasant_Feet'), FIXED, ATLAS)
        s.shirts(); s.coats(); s.belts(); s.hats(); s.hairs(); s.gear()

    def jaw(s, k):
        """The chin follows the jaw bone, so the figure can speak."""
        mouth = s.Y(1.632) if s.man else s.Y(1.63); h = I('Head'); j = I('Jaw')
        y, z = k.at[:, 1], k.at[:, 2]; w = smooth(mouth + .001, mouth - .010, y) * smooth(.012, -.045, z) * smooth(s.Y(1.545), s.Y(1.575), y)
        k.weight[:, j] = k.weight[:, h] * w; k.weight[:, h] *= 1 - w
        return k

    def lids(s):
        p = Part(); e = s.eyes.at; r = e[e[:, 0] > 0]; c = (r.min(0) + r.max(0)) / 2; c[2] = r[:, 2].max() - .001; s.eye = c
        rad = float(np.linalg.norm(r - c, axis=1).max()) + .0012
        a = np.linspace(-1.25, 1.25, 9); q = np.linspace(.70, 1.95, 7)
        P = np.array([[c + rad * np.array([np.sin(u) * np.cos(v), np.sin(v), -np.cos(u) * np.cos(v)]) for u in a] for v in q])
        # At rest the lid is folded back over the ball; the bone turns it down.
        p.add(P, spread(P) * 0 + [.5, .5], sheet(P), 'Blink', SKIN, SILK); return p.mirror()

    # ------------------------------------------------ shirts
    def trunk(s, rows, angles, gap, limit=None, times=3, tree=None):
        O, D, R = s.c.around(rows, angles, limit or s.shoulder + .004, times, tree); return O + D * (R + np.asarray(gap))[..., None], D
    def rows(s, low, n, m, top=1.03):
        """Heights from `low` to the armpit, then up over the shoulder."""
        y1 = s.Y(1.37); return [(mix(s.Y(low), y1, k / (n - 1)), 0) for k in range(n)] + [(y1, e) for e in np.linspace(0, top, m + 1)[1:]]

    def shirts(s):
        R = s.rows(.93, 13, 9, .98 if s.man else 1.02); half = np.linspace(0, np.pi, 19)
        for name, mat, slot in (('shirt', LINEN, SHIRT), ('jersey', STRIPES, COAT)):
            P, D = s.trunk(R, np.concatenate([half, half[1:-1] + np.pi]), .010, times=2)
            P = P[:, :19].copy(); P[:, [0, -1], 0] = 0
            h = np.array([r[1] for r in R]); a = half
            # Open neck: a slit that widens upwards.
            open_ = np.clip((h - .12) / .85, 0, 1) ** .8 * (.52 if name == 'shirt' else .30)
            if name == 'shirt': open_ = open_ + .10 * smooth(1.18, 1.36, P[:, 0, 1] / s.Y(1.) )
            for k in range(len(P)):
                if open_[k] > 0:
                    t = open_[k] + (np.pi - open_[k]) * a / np.pi; P[k] = np.column_stack([np.interp(t, a, P[k][:, c]) for c in range(3)])
            wr = .0035 * np.sin(np.arange(19)[None] * 2.1 + P[..., 1] * 34) * smooth(s.Y(1.25), s.Y(1.0), P[..., 1]); P += wr[..., None] * D[:, :19]
            uv = spread(P)
            if mat == STRIPES: uv[..., 1] = P[..., 1]
            p = Part().add(P, uv, sheet(P, flip=True), s.c.soft(P).reshape(-1, len(BONES)), slot, mat)
            edge = P[[k for k in range(len(P)) if open_[k] > 0], 0]; s.hem(p, np.vstack([edge, P[-1]]), .0055, slot, LINEN, 8)
            P_ = p.mirror(); s.parts[name] = P_
        # Sleeves: wide and gathered at the cuff, or rolled up above the elbow.
        for name, end, mat, slot in (('sleeves', s.wrist - .012, LINEN, SHIRT), ('rolled', s.elbow - .015, LINEN, SHIRT), ('jersey_sleeves', s.wrist - .03, STRIPES, COAT), ('jersey_rolled', s.elbow - .015, STRIPES, COAT)):
            xs = np.linspace(s.shoulder - .05, end, 17 if 'rolled' not in name else 11); t = (xs - xs[0]) / (xs[-1] - xs[0]); O, D, Q = s.c.sleeve(xs, 16, .095 * s.w)
            full = name == 'sleeves'; puff = .010 + (.030 if full else .006) * smooth(.25, .85, t) * smooth(1.0, .9, t) + .004 * (1 - t)
            fold = .0045 * np.sin(np.arange(16)[None] * TAU / 16 * 5 + xs[:, None] * 22) * smooth(.1, .5, t)[:, None]
            q = Q + puff[:, None] + fold * (1 if full else .5); q[:, 8:9] += .008 * full * smooth(.3, .8, t)[:, None]
            P = O + D * q[..., None]; uv = spread(P)
            if mat == STRIPES: uv[..., 1] = P[..., 0]; uv[..., 0] = np.arange(16)[None] * .02
            w = s.c.soft(P).reshape(-1, len(BONES)); p = Part().add(P, uv, sheet(P, True), w, slot, mat)
            x = xs[-1]; c = O[-1, 0]; r = Q[-1].mean() + .010
            ring = np.array([[(x - .004 + dx), r + dr] for dx, dr in ((-.018, -.002), (-.018, .006), (0, .009), (.016, .007), (.018, -.002))]) if 'rolled' not in name else np.array([[(x + dx), r + dr] for dx, dr in ((-.05, .0), (-.05, .010), (-.02, .016), (.010, .013), (.014, -.004))])
            a = np.linspace(0, TAU, 16, endpoint=False); C = np.array([[c + [h - c[0], k * np.cos(b), k * np.sin(b)] for b in a] for h, k in ring]); p.add(C, spread(C), sheet(C, True), s.c.soft(C, 1).reshape(-1, len(BONES)), slot, LINEN if mat == LINEN else WOOL)
            s.parts[name] = p.mirror()

    def hem(s, p, line, r, slot, mat, sides=6, weight=None, n=None, flat=None):
        q, uv, t = tube(curve(line, n or max(8, len(line))), r, sides, flat); p.add(q, uv, t, s.c.weights(q) if weight is None else weight, slot, mat); return p

    # ------------------------------------------------ coats
    def tails(s, P, back):
        """Weights of a skirt: the front half hangs on the coat bones, the rear half on the back bones."""
        w = np.zeros(P.shape[:2] + (len(BONES),)); y = P[..., 1]; top, mid, low = s.Y(1.0), s.Y(.80), s.Y(.62)
        a = smooth(top, mid + .06, y); b = smooth(mid + .05, low, y); f = np.broadcast_to(back, y.shape); u = s.c.soft(P, 3)
        for names, k in ((('Right coat', 'Right hem'), 1 - f), (('Right back', 'Right back hem'), f)):
            w[..., I(names[0])] += k * a * (1 - b); w[..., I(names[1])] += k * a * b
        legs = [I(n) for n in ('Right leg', 'Left leg', 'Right shin', 'Left shin', 'Right boot', 'Left boot')]; hip = u[..., legs].sum(-1); u[..., legs] = 0; u[..., I('Hips')] += hip
        return w + u * (1 - a)[..., None]

    def coat(s, name, slot, lining, low, belly, sleeves=True, collar=True, gold=1.):
        man, Y = s.man, s.Y; out = Part(); n = 21
        up = s.rows(1.0, 11, 9, .93 if man else .98); g = np.array([.030 if h[1] == 0 else .022 for h in up]); ys = np.array([h[0] + .1 * h[1] for h in up])
        ang = np.linspace(0, TAU, 48, endpoint=False); O, D, R = s.c.around(up, ang, s.shoulder + .012, 4)
        y_ = np.array([h[0] for h in up]); e_ = np.array([h[1] for h in up])
        # Half opening of the front by height, in metres to the side.
        gap = np.where(e_ > 0, mix(.050, .088, np.minimum(e_ / .75, 1)), .045 + (belly - .045) * np.exp(-((y_ - Y(1.13)) / .10) ** 2) + .02 * smooth(Y(1.15), Y(1.0), y_))
        P = np.zeros((len(up), n, 3))
        for k in range(len(up)):
            r = R[k] + g[k]; a0 = gap[k] / max(r[0], .08); t = np.linspace(a0, np.pi, n); rr = np.interp(t, np.append(ang, TAU), np.append(r, r[0])); d = ahead(t) * np.cos(e_[k]) + np.array([0, np.sin(e_[k]), 0]); P[k] = O[k, 0] + d * rr[:, None]
        side = np.linspace(0, 1, n)
        if low < .98:
            m = 13; base = P[0]; ax = np.array([0, 0, s.c.axis(Y(1.0))]); long = []
            t = np.arctan2(base[:, 0], -(base[:, 2] - ax[2])); r = np.hypot(base[:, 0], base[:, 2] - ax[2])
            for k in range(1, m):
                f = k / (m - 1); y = mix(Y(1.0), Y(low), f); q = f * (1. - low) / .48
                flare = (.115 * q ** .85) * (.75 + .25 * np.cos(2 * t)) + .020 * smooth(0, .3, q)
                fold = .016 * q * np.sin(t * 9 + .6) + .007 * q * np.sin(t * 17 + 2) ; spread_ = mix(t, np.pi * side ** 1 * 0 + mix(t[0] + .30 * q, np.pi - .10 * q, side), min(1, q * 1.2))
                rr = np.interp(spread_, t, r) + flare + fold * np.sin(np.pi * np.clip(side, .04, .96)) ** .5
                long.append(np.column_stack([np.sin(spread_) * rr, np.full(n, y) + .020 * q * np.cos(t), ax[2] - np.cos(spread_) * rr]))
            P = np.concatenate([np.array(long)[::-1], P])
            W = np.concatenate([s.tails(P[:m - 1], smooth(.35, .75, side)[None]), s.c.soft(P[m - 1:], 3)])
            # The seam between both halves lies in one place above the waist.
        else: W = s.c.soft(P, 3); m = 1
        P[m - 1:, -1, 0] = 0; P[-1, 12:, 1] = np.maximum(P[-1, 12:, 1], P[-1, 11, 1]); P[-2, 12:, 1] = np.maximum(P[-2, 12:, 1], P[-2, 11, 1])
        out.add(P, spread(P), sheet(P, flip=True), W.reshape(-1, len(BONES)), slot, WOOL)
        # Lining, a little inside. Hidden places are left out.
        nrm = unit(np.cross(np.gradient(P, axis=1), np.gradient(P, axis=0))); inn = P - nrm * np.sign((nrm * (P - [0, 1, 0]) * [1, 0, 1]).sum(-1, keepdims=True)) * .007
        T = sheet(P); r_, c_ = np.divmod(T, n); keep = ((r_ < m + 1) | (c_ < 5)).all(1); out.add(inn, spread(P), T[keep], W.reshape(-1, len(BONES)), lining, SILK)
        # Trim along the edge and the hem.
        q, uv, t = tube(P[:, 0], .0048, 6); out.add(q, uv, t, np.repeat(np.vstack([W[:, 0]]), 6, 0).tolist() + [W[0, 0], W[-1, 0]], GOLD, METAL)
        if m > 1:
            q, uv, t = tube(P[0], .0048, 6); out.add(q, uv, t, np.repeat(W[0], 6, 0).tolist() + [W[0, 0], W[0, -1]], GOLD, METAL)
            q, uv, t = tube(P[:m, -1], .0036, 5); out.add(q, uv, t, np.repeat(W[:m, -1], 5, 0).tolist() + [W[0, -1], W[m - 1, -1]], GOLD, METAL)
        # Broad facing with buttons and laced loops.
        rows = np.arange(max(m - 6, 1), len(P) - 5)
        def face(k, u, lift): 
            c = u / max(np.linalg.norm(P[k, 1] - P[k, 0]), 1e-4); i = int(min(c, n - 2)); f = c - i; return P[k, i] * (1 - f) + P[k, i + 1] * f + nrm_out[k, i] * lift
        nrm_out = nrm * np.sign((nrm * (P - [0, 1, 0]) * [1, 0, 1]).sum(-1, keepdims=True))
        F = np.array([[face(k, u, l) for u, l in ((.0, .004), (.014, .008), (.034, .0085), (.050, .004))] for k in range(max(m - 9, 0), len(P) - 6)]); Wf = np.repeat(W[max(m - 9, 0):len(P) - 6, :1], 4, 1)
        out.add(F, spread(F), sheet(F, flip=True), Wf.reshape(-1, len(BONES)), lining if gold < 2 else slot, WOOL)
        q, uv, t = tube(F[:, 3], .0032, 5); out.add(q, uv, t, np.repeat(Wf[:, 0], 5, 0).tolist() + [Wf[0, 0], Wf[-1, 0]], GOLD, METAL)
        L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P[:, 0], axis=0), axis=1))])
        for d in np.arange(L[max(m - 6, 1)], L[-7], .062):
            k = np.interp(d, L, np.arange(len(L))); i = int(k); f = k - i; c = face(i, .030, .009) * (1 - f) + face(min(i + 1, len(P) - 1), .030, .009) * f; s.button(out, c, nrm_out[i, 1], .0105, W[i, 1])
        if sleeves: s.coat_sleeve(out, slot, lining, gold)
        if collar: s.collar(out, P, slot, lining, gold)
        if m > 1: s.pocket(out, P, W, m, slot, nrm_out)
        if gold >= 2: s.epaulette(out)
        s.parts[name] = out.mirror(); return P

    def button(s, p, c, n, r, w, slot=GOLD):
        n = unit(np.asarray(n, float)); x = unit(np.cross(n, [0, 1, .2])); y = np.cross(n, x); a = np.linspace(0, TAU, 8, endpoint=False); q = [c + n * .006]
        for rr, h in ((.7, .0045), (1, .0)): q += [c + (x * np.cos(k) + y * np.sin(k)) * r * rr + n * h for k in a]
        i = np.arange(8); j = (i + 1) % 8; t = np.vstack([np.column_stack([0 * i, 1 + i, 1 + j]), np.column_stack([1 + i, 9 + i, 1 + j]), np.column_stack([1 + j, 9 + i, 9 + j])]); q = np.array(q)
        f = np.cross(q[t[0, 1]] - q[t[0, 0]], q[t[0, 2]] - q[t[0, 0]]); t = t if f @ n > 0 else t[:, ::-1]; p.add(q, q[:, :2], t, np.repeat(np.asarray(w).reshape(1, -1), len(q), 0), slot, METAL)

    def coat_sleeve(s, p, slot, lining, gold):
        xs = np.linspace(s.shoulder - .035, s.wrist - .045, 17); t = (xs - xs[0]) / (xs[-1] - xs[0]); O, D, Q = s.c.sleeve(xs, 18, .100 * s.w, 4); a = np.arange(18) * TAU / 18
        puff = .020 + .014 * np.exp(-((t - .13) / .12) ** 2) + .008 * smooth(.4, 1, t); fold = .005 * np.sin(a[None] * 3 + xs[:, None] * 60) * np.exp(-((xs - s.elbow) / .07) ** 2)[:, None] + .0025 * np.sin(a[None] * 2 + xs[:, None] * 38)
        P = O + D * (Q + puff[:, None] + fold)[..., None]; w = s.c.soft(P, 2).reshape(-1, len(BONES)); p.add(P, spread(P), sheet(P, True), w, slot, WOOL)
        # Big turned-back cuff.
        r = float(np.interp(s.wrist - .09, xs, Q.mean(1))); x0 = s.wrist - .035; prof = [(-.115, .022), (-.122, .046), (-.118, .053), (-.06, .046), (.0, .037), (.012, .034), (.010, .024), (-.03, .020)]
        C = np.array([[[x0 + h, O[-1, 0, 1] + (r + k) * np.cos(b), O[-1, 0, 2] + (r + k) * np.sin(b)] for b in a] for h, k in prof]); wc = np.zeros((C.shape[0] * 18, len(BONES))); wc[:, I('Right forearm')] = 1
        p.add(C, spread(C), sheet(C, True), wc, lining if gold < 2 else ACCENT, WOOL)
        for h, k in ((-.121, .050), (.012, .031)):
            q, uv, tt = tube([[x0 + h, O[-1, 0, 1] + (r + k) * np.cos(b), O[-1, 0, 2] + (r + k) * np.sin(b)] for b in np.linspace(0, TAU, 19)], .0045, 5, cap=False); p.add(q, uv, tt, 'Right forearm', GOLD, METAL)
        for k in range(3):
            b = np.pi * .5 + (k - 1) * .0 + np.pi; dirv = np.array([0, np.cos(b + (k - 1) * .42), np.sin(b + (k - 1) * .42)]); c = np.array([x0 - .055, O[-1, 0, 1], O[-1, 0, 2]]) + dirv * (r + .047); w1 = np.zeros(len(BONES)); w1[I('Right forearm')] = 1; s.button(p, c, dirv, .011, w1)
        # White cuff of the shirt below.
        ring = [(-.03, .012), (.010, .014), (.026, .021), (.031, .017), (.022, .004), (.010, -.014)]; C = np.array([[[x0 + h, O[-1, 0, 1] + (r + k + .004 * (i % 2) * (h > .01)) * np.cos(b), O[-1, 0, 2] + (r + k + .004 * (i % 2) * (h > .01)) * np.sin(b)] for i, b in enumerate(a)] for h, k in ring]); wc = np.zeros((len(ring) * 18, len(BONES))); wc[:, I('Right forearm')] = .6; wc[:, I('Right hand')] = .4
        p.add(C, spread(C), sheet(C, True), wc, SHIRT, LINEN)

    def collar(s, p, P, slot, lining, gold):
        n = P.shape[1]; base = P[-1]; prev = P[-2]; out = unit((base - [0, 0, s.c.axis(s.Y(1.5))]) * [1, 0, 1]); side = np.linspace(0, 1, n); tall = (.062 if gold < 2 else .070) * smooth(-.25, .25, side)
        C = np.array([base - [0, .004, 0], base + out * .004 + np.array([0, 1, 0]) * tall[:, None] * .5, base + out * (.012 + .012 * (1 - side))[:, None] + np.array([0, 1, 0]) * tall[:, None], base + out * (.030 + .02 * (1 - side))[:, None] + np.array([0, 1, 0]) * (tall * .86)[:, None], base + out * (.036 + .03 * (1 - side))[:, None] + np.array([0, 1, 0]) * (tall * .30)[:, None]])
        w = s.c.soft(C, 3); w[..., I('Neck')] *= .5; w[..., I('Head')] = 0; w /= w.sum(-1, keepdims=True); p.add(C, spread(C), sheet(C, flip=True), w.reshape(-1, len(BONES)), slot, WOOL)
        inn = C[:3] - out * .005; p.add(inn, spread(inn), sheet(inn), w[:3].reshape(-1, len(BONES)), lining, SILK)
        for k in (4,): q, uv, t = tube(C[k], .0042, 5); p.add(q, uv, t, np.repeat(w[k], 5, 0).tolist() + [w[k, 0], w[k, -1]], GOLD, METAL)
        q, uv, t = tube(C[2:, 0], .0042, 5); p.add(q, uv, t, np.repeat(w[2:, 0], 5, 0).tolist() + [w[2, 0], w[4, 0]], GOLD, METAL)
        # Lapel: the upper front folds outwards.
        k0, k1 = len(P) - 8, len(P); rows = np.arange(k0, k1); f = np.linspace(0, 1, len(rows)); wide = .012 + .058 * np.sin(np.pi * np.clip(f * .62 + .06, 0, 1)) * smooth(-.05, .2, f)
        L = []
        for i, k in enumerate(rows):
            c = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P[k], axis=0), axis=1))]); L.append([np.array([np.interp(u, c, P[k][:, x]) for x in range(3)]) + unit(P[k, 1] - [0, P[k, 1, 1], .03]) * h for u, h in ((0, .0), (wide[i] * .12, .015), (wide[i] * .55, .017), (wide[i], .010))])
        L = np.array(L); wl = s.c.soft(L, 2); p.add(L, spread(L), sheet(L, flip=True), wl.reshape(-1, len(BONES)), lining if gold < 2 else ACCENT, WOOL); q, uv, t = tube(L[:, 3], .0042, 5); p.add(q, uv, t, np.repeat(wl[:, 3], 5, 0).tolist() + [wl[0, 3], wl[-1, 3]], GOLD, METAL)

    def pocket(s, p, P, W, m, slot, nrm):
        """Flap with three buttons on the skirt."""
        r0, r1 = m - 5, m - 3; c = np.arange(6, 12); Q = np.array([[P[k, i] * (1 - f) + P[k + 1, i] * f + nrm[k, i] * l for i in c] for k, f, l in ((m - 3, .5, .003), (m - 3, .3, .011), (m - 5, .3, .013), (m - 5, .1, .004))]); w = np.array([W[k][c] for k in (m - 3, m - 3, m - 5, m - 5)])
        p.add(Q, spread(Q), sheet(Q), w.reshape(-1, len(BONES)), slot, WOOL); q, uv, t = tube(np.vstack([Q[0, 0], Q[2, 0], *Q[2, 1:], Q[0, -1]]), .0038, 5); ww = np.vstack([w[0, 0], w[2], w[0, -1]]); p.add(q, uv, t, np.repeat(ww, 5, 0).tolist() + [ww[0], ww[-1]], GOLD, METAL)
        for i in (1, 2.5, 4): a, b = int(np.floor(i)), int(np.ceil(i)); s.button(p, (Q[2, a] + Q[2, b]) / 2 + [0, .012, 0], nrm[m - 5, 6 + a], .010, w[2, a])

    def epaulette(s, p):
        c = np.array([s.shoulder + .004, s.j['upperarm_r'][1], s.c.az[0]]); r = s.c.reach([c[0] - .02, c[1], c[2]], [0, 1, 0], s.c.all, .3) + .034; o = c + [-.012, r, 0]; w = np.zeros(len(BONES)); w[I('Right shoulder')] = .62; w[I('Right arm')] = .38
        A = np.linspace(0, TAU, 20, endpoint=False); prof = [(0, .015), (.6, .013), (.88, .008), (1, .000), (.96, -.008)]; tilt = lambda q: q + np.array([0, -1, 0]) * (q[..., 0:1] - o[0]) * .32
        P = tilt(np.array([[o + [np.cos(a) * .060 * k, h, np.sin(a) * .062 * k] for a in A] for k, h in prof])); p.add(P, spread(P), sheet(P, True, True), np.repeat(w[None], P[..., 0].size, 0), GOLD, METAL)
        S = tilt(np.array([[o + [x, .013 - .02 * abs(z / .03) ** 3, z] for z in np.linspace(-.027, .027, 5)] for x in np.linspace(-.085, .0, 5)])); p.add(S, spread(S), sheet(S), np.repeat(w[None], 25, 0), ACCENT, WOOL)
        for a in np.linspace(-1.9, 1.9, 21):
            b = tilt((o + [np.cos(a) * .058, -.002, np.sin(a) * .060])[None])[0]; q, uv, t = tube([b, b + [np.cos(a) * .010, -.022, np.sin(a) * .010], b + [np.cos(a) * .010, -.050, np.sin(a) * .011]], [.005, .0062, .0045], 5); ww = w.copy(); p.add(q, uv, t, np.repeat(ww[None], len(q), 0), GOLD, METAL)

    def coats(s):
        s.outer = {}
        s.outer['coat'] = s.coat('coat', COAT, LINING, .56, .085)
        s.outer['admiral'] = s.coat('admiral', COAT, LINING, .60, .060, gold=2.)
        s.outer['vest'] = s.coat('vest', COAT, LINING, .90, .10, sleeves=False, collar=False)

    # ------------------------------------------------ belts, sash
    def band(s, p, mid, normal, wide, thick, slot, mat, tree, gap=.004, n=40, weight=None, wrinkle=0., taper=None):
        """A strap lying flat around the trunk in a slanted plane."""
        N = unit(np.asarray(normal, float)); x = unit(np.cross([0, 1e-3, 1.], N)) if abs(N[1]) < .9 else unit(np.cross(N, [0, 0, 1.])); z = np.cross(x, N); a = np.linspace(0, TAU, n, endpoint=False); d = np.cos(a)[:, None] * -z + np.sin(a)[:, None] * x
        offs = np.linspace(-.5, .5, 5 if wrinkle else 3); R = np.array([[s.c.reach(np.asarray(mid) + N * wide * o, k, tree, .5) for k in d] for o in offs]); R = np.where(np.isnan(R), np.nanmedian(R), R); R = np.minimum(R, s.shoulder * 1.9); R = blur(R.max(0, keepdims=True), 3, rows=False)[0]
        pr = [(-.5, 0)] + [(o, thick) for o in np.linspace(-.46, .46, 7 if wrinkle else 2)] + [(.5, 0)]
        P = np.array([[np.asarray(mid) + N * wide * o + d[k] * (R[k] + gap + t + (wrinkle * np.sin(o * 21 + 2.2 * np.sin(a[k] * 2)) if t else 0)) for k in range(n)] for o, t in pr])
        w = (s.c.soft(P, 2) if weight is None else np.broadcast_to(weight, P.shape[:2] + (len(BONES),))); p.add(P, spread(P), sheet(P, True, True), w.reshape(-1, len(BONES)), slot, mat); return P, d

    def buckle(s, p, c, n, up, size, w, slot=GOLD):
        n, up = unit(np.asarray(n, float)), unit(np.asarray(up, float)); x = np.cross(up, n); a, b = size; pts = [c + x * a * i + up * b * j + n * .004 for i, j in ((-1, -1), (0, -1.08), (1, -1), (1.06, 0), (1, 1), (0, 1.08), (-1, 1), (-1.06, 0), (-1, -1), (0, -1.08))]
        q, uv, t = tube(curve(pts, 26), .0072, 6, cap=False); p.add(q, uv, t, np.repeat(w[None], len(q), 0), slot, METAL); q, uv, t = tube([c - x * a * .95 + n * .006, c + x * a * .95 + n * .010], .0045, 5); p.add(q, uv, t, np.repeat(w[None], len(q), 0), slot, METAL)

    def belts(s):
        Y = s.Y; m = lambda y: np.array([0, Y(y), s.c.axis(Y(y))]); tr = s.parts['trousers'].done(); sh = s.parts['shirt'].done()
        base = bvh(s.body.cut(s.body.weight[:, [I('Right arm'), I('Left arm')]].sum(1) < .5), sh, tr); hips = np.zeros(len(BONES)); hips[I('Hips')] = .55; hips[I('Belly')] = .45
        p = Part(); P, d = s.band(p, m(1.045), [0, 1, 0], .105, .016, ACCENT, SILK, base, wrinkle=.0045, weight=hips); s.parts['sash'] = p
        # Knot and two tails at the left hip.
        k = int(np.argmin(np.abs(d @ unit(np.array([-.75, 0, -.66])) - 1))); c = P[4, k] + d[k] * .012; W = np.zeros(len(BONES)); W[I('Hips')] = 1
        q, uv, t = tube([c + [0, .030, 0], c + d[k] * .012, c - [0, .032, 0]], [.012, .026, .014], 8); p.add(q, uv, t, np.repeat(W[None], len(q), 0), ACCENT, SILK)
        for i, (len_, off) in enumerate(((.36, .010), (.28, -.028))):
            f = np.linspace(0, 1, 8); x = np.cross([0, 1, 0], d[k]); T = np.array([[c + d[k] * (.010 + .020 * g + .010 * np.sin(g * 5 + i)) + x * (off + (e * (.020 + .030 * g)) + off * g * .8) - np.array([0, 1, 0]) * (.02 + len_ * g + .02 * e * g) + d[k] * .006 * np.cos(e * 5) * g for e in (-1, -.35, .35, 1)] for g in f]); w = np.zeros((8, 4, len(BONES))); w[..., I('Sash')] = np.minimum(1, f * 2.2)[:, None]; w[..., I('Hips')] = 1 - w[..., I('Sash')]
            p.add(T, spread(T), sheet(T), w.reshape(-1, len(BONES)), ACCENT, SILK); p.add(T - d[k] * .003, spread(T), sheet(T, flip=True), w.reshape(-1, len(BONES)), ACCENT, SILK)
        p = Part(); over = bvh(s.body.cut(s.body.weight[:, [I('Right arm'), I('Left arm')]].sum(1) < .5), sh, tr, s.parts['sash'].done()); P, d = s.band(p, m(1.035), [0, 1, .05], .048, .006, LEATHER, HIDE, over, .002, weight=hips); s.buckle(p, P[1:3, 0].mean(0) + d[0] * .004, d[0], [0, 1, 0], (.038, .034), hips); s.parts['belt'] = p; s.waist = P
        # Baldric from the right shoulder to the left hip.
        p = Part(); v = s.parts['coat'].done(); arm = v.weight[:, [I('Right arm'), I('Left arm'), I('Right forearm'), I('Left forearm')]].sum(1); keep = (arm < .45) & (v.at[:, 1] > Y(.94)); tree = bvh(s.body.cut(s.body.weight[:, [I('Right arm'), I('Left arm')]].sum(1) < .5), sh, tr, s.parts['sash'].done(), Skin(v.at, v.normal, v.uv, v.tri[keep[v.tri].all(1)], v.weight)); bare = over
        for name, tt in (('baldric', bare), ('baldric_coat', tree)):
            p = Part(); mid = m(1.235); P, d = s.band(p, mid, [.80, .62, .03], .052, .005, LEATHER, HIDE, tt, .003, 44); k = int(np.argmax((d * [0, .35, -1]).sum(1))); w = s.c.weights(P[1:2, k])[0]; s.buckle(p, P[1:3, k].mean(0) + d[k] * .003, d[k], [.80, .62, .03], (.030, .033), w); s.parts[name] = p
        s.sheath()

    def sheath(s):
        """Scabbard at the left hip, the hilt on its own bone so that it vanishes when the blade is drawn."""
        Y = s.Y; o = np.array([-(.205 if s.man else .185), Y(.99), .02]); d = unit(np.array([-.13, -.80, .60])); out = unit(np.array([-1, -.1, -.2])); W = np.zeros(len(BONES)); W[I('Hips')] = 1; p = Part()
        f = np.linspace(0, 1, 12); L = .66; line = o + d * (f * L)[:, None] + np.array([0, .10, .05]) * (f ** 2)[:, None] ; w = np.zeros((12, len(BONES))); w[:, I('Hips')] = 1 - .55 * f; w[:, I('Left leg')] = .55 * f
        q, uv, t = tube(line, np.interp(f, [0, .9, 1], [.022, .017, .010]), 8, (.42, 1.), up=out); p.add(q, uv, t, np.repeat(w, 8, 0).tolist() + [w[0], w[-1]], LEATHER, HIDE)
        for a, b, r in ((0, .07, .0245), (.40, .43, .0225), (.92, 1.0, .018)):
            i = np.linspace(a, b, 3); l = np.column_stack([np.interp(i, f, line[:, k]) for k in range(3)]); q, uv, t = tube(l, r, 8, (.46, 1.05), up=out); ww = np.column_stack([np.interp(i, f, w[:, k]) for k in range(len(BONES))]); p.add(q, uv, t, np.repeat(ww, 8, 0).tolist() + [ww[0], ww[-1]], GOLD, METAL)
        s.parts['sheath'] = p; s.hilt_at = (o, d, out)

    # ------------------------------------------------ hats
    def skull(s):
        b = s.body; return bvh(b.cut(b.at[:, 1] > s.Y(1.60)))
    def hats(s):
        P = s.parts; top = s.own[-1]; o = np.array([0, top - .070, .013]); s.hat_at = o; a = np.linspace(0, TAU, 36, endpoint=False); d = ahead(a); tree = s.skull()
        ring = np.array([s.c.reach(o + [0, .012, 0], k, tree, .4) for k in d]); ring = np.maximum(blur(ring[None], 6, rows=False)[0], 0) + .016; tip = lambda q: (lambda r: r + o)(np.stack([(q - o)[..., 0], (q - o)[..., 1] * np.cos(.10) - (q - o)[..., 2] * np.sin(.10) * 1., (q - o)[..., 2] * np.cos(.10) + (q - o)[..., 1] * np.sin(.10)], -1))
        def crown(p, prof, slot, mat, inner=True):
            C = np.array([[o + k * ring[i] * r + [0, h, 0] for i, k in enumerate(d)] for r, h in prof]); C = tip(C); p.add(C, spread(C), sheet(C, True, True), 'Hat', slot, mat); return C
        dome = [(1.0, -.004), (1.02, .02), (1.0, .05), (.94, .078), (.80, .100), (.55, .114), (.25, .120), (.01, .121)]
        def brim(p, wide, lift, slot, mat, trim, under=None):
            """wide(a), lift(a, f): the brim from the head outwards."""
            f = np.linspace(0, 1, 9); B = np.array([[o + k * (ring[i] - .002 + wide(a[i], g)) + [0, lift(a[i], g), 0] for i, k in enumerate(d)] for g in f]); B = tip(B); n = unit(np.cross(np.gradient(B, axis=0), np.roll(B, -1, 1) - np.roll(B, 1, 1))); n = n * np.sign(n[1:2, :, 1:2].mean() + 1e-9)
            p.add(B + n * .0035, spread(B), sheet(B, True), 'Hat', slot, mat); p.add(B - n * .0035, spread(B), sheet(B, True, True), 'Hat', under or slot, mat)
            q, uv, t = tube(np.vstack([B[-1], B[-1, :1]]), .0062, 6, cap=False); p.add(q, uv, t, 'Hat', trim, METAL if trim == GOLD else mat); return B
        # Tricorn: three sides of the brim fold up, corners in front and at both rear sides.
        p = Part(); crown(p, dome, FELT, WOOL); corner = lambda x: np.abs((((x + np.pi / 3) % (TAU / 3)) - np.pi / 3) / (np.pi / 3))  # 0 at a corner, 1 in the middle of a side
        wide = lambda x, g: g * mix(.150, .052, smooth(.0, .85, corner(x))) - .018 * smooth(.35, 1, g) * smooth(.3, 1, corner(x))
        lift = lambda x, g: mix(.018 * g + .030 * g ** 3, .105 * smooth(.12, 1, g), smooth(.05, .80, corner(x))) - .006
        B = brim(p, wide, lift, FELT, WOOL, GOLD, FELT); s.cockade(p, B, a, .72); s.feather(p, B, a, -.95, .30, ACCENT, .034); P['hat0'] = p
        # Kerchief: tight over the skull, knot and tails behind.
        p = Part(); el = np.linspace(-.12, 1.5, 10); oo = o + [0, .004, 0]; K = np.array([[oo + (k * np.cos(e) + np.array([0, np.sin(e), 0])) * (max(s.c.reach(oo, k * np.cos(e) + np.array([0, np.sin(e), 0]), tree, .4), 0) + .0135) for k in d] for e in el]); K = tip(K); K[:, :, 1] -= .012 * np.cos(a / 1)[None] * -1 * smooth(.6, -.1, el)[:, None]; r = np.arange(10)[:, None]
        K += (d[None] * (.0022 * np.sin(a * 11 + el[:, None] * 5) * smooth(1.4, .2, el)[:, None])[..., None]); p.add(K, spread(K), sheet(K, True, True), 'Hat', ACCENT, SILK); q, uv, t = tube(np.vstack([K[0], K[0, :1]]), .0075, 7, (.55, 1.35), cap=False); p.add(q, uv, t, 'Hat', ACCENT, SILK)
        c = K[0, 18] + [0, -.004, .012]; q, uv, t = tube([c - [.018, 0, 0], c, c + [.018, 0, 0]], [.008, .017, .008], 8); p.add(q, uv, t, 'Hat', ACCENT, SILK)
        for sx, ln in ((1, .17), (-1, .13)):
            f = np.linspace(0, 1, 7); T = np.array([[c + [sx * (.010 + .030 * g) + e * (.010 + .013 * g), -ln * g + .008 * e, .012 + .035 * np.sin(g * 2.4) + .006 * np.cos(e * 4)] for e in (-1, 0, 1)] for g in f]); w = np.zeros((7, 3, len(BONES))); w[..., I('Hair')] = f[:, None]; w[..., I('Hat')] = 1 - f[:, None]
            p.add(T, spread(T), sheet(T), w.reshape(-1, len(BONES)), ACCENT, SILK); p.add(T + [0, 0, .003], spread(T), sheet(T, flip=True), w.reshape(-1, len(BONES)), ACCENT, SILK)
        P['hat1'] = p
        # Top hat.
        p = Part(); crown(p, [(1, -.004), (1.0, .03), (.98, .08), (1.0, .13), (1.10, .175), (1.12, .180), (1.08, .184), (.6, .186), (.01, .187)], FELT, WOOL); crown(p, [(1.02, .004), (1.05, .006), (1.05, .036), (1.02, .038)], ACCENT, SILK); brim(p, lambda x, g: g * .052, lambda x, g: .030 * g ** 2 * np.abs(np.sin(x)) ** 2 - .010 * g * np.abs(np.cos(x)) - .004, FELT, WOOL, FELT); P['hat3'] = p
        # Wide hat with one side pinned up and a big plume.
        p = Part(); crown(p, [(r, h * 1.04) for r, h in dome], FELT, WOOL); crown(p, [(1.03, .004), (1.06, .006), (1.05, .030), (1.02, .032)], ACCENT, SILK); up = lambda x: np.exp(-((((x + np.pi / 2 - .3) + np.pi) % TAU - np.pi) / .75) ** 2)
        B = brim(p, lambda x, g: g * (.125 - .055 * up(x)), lambda x, g: up(x) * .105 * smooth(0, 1, g) + (1 - up(x)) * (-.012 * g + .010 * np.sin(x * 2 + 1) * g) - .004, FELT, WOOL, GOLD); s.feather(p, B, a, -.95, .44, ACCENT, .055); s.cockade(p, B, a, -1.15, .5); P['hat4'] = p
        # Straw hat and cook's cap for people of the harbours.
        p = Part(); crown(p, [(r, h * .9) for r, h in dome], WOOD, STRAW); crown(p, [(1.03, .004), (1.05, .006), (1.05, .028), (1.02, .030)], ACCENT, SILK); brim(p, lambda x, g: g * .115, lambda x, g: -.016 * g + .008 * np.sin(x * 3) * g - .004, WOOD, STRAW, WOOD); P['hat5'] = p
        p = Part(); crown(p, [(1.02, -.004), (1.04, .0), (1.04, .045), (1.02, .05)], SHIRT, LINEN); C = np.array([[o + k * ring[i] * r * (1 + .06 * np.sin(a[i] * 8) * (h > .06)) + [0, h, .01] for i, k in enumerate(d)] for r, h in ((1.0, .045), (1.22, .075), (1.34, .11), (1.22, .15), (.8, .172), (.3, .176), (.01, .174))]); C = tip(C); p.add(C, spread(C), sheet(C, True, True), 'Hat', SHIRT, LINEN); P['hat6'] = p
        s.rim = lambda q: tip(q)  # plane of the hat
        s.tip = tip

    def cockade(s, p, B, a, at, up=.62):
        k = int(np.argmin(np.abs((a - at + np.pi) % TAU - np.pi))); g = int(up * 8); c = B[g, k]; n = unit(B[g, k] - [0, B[g, k, 1], .02]) + [0, .15, 0]; w = np.zeros(len(BONES)); w[I('Hat')] = 1
        x = unit(np.cross([0, 1, 0], n)); y = np.cross(unit(n), x)
        for r, h, slot, mat in ((.022, .008, ACCENT, SILK), (.013, .013, SHIRT, SILK)):
            A = np.linspace(0, TAU, 16, endpoint=False); q = np.vstack([c + unit(n) * (h + .003)] + [c + unit(n) * (h - .002 * (i % 2)) + (x * np.cos(b) + y * np.sin(b)) * r for i, b in enumerate(A)]); i = np.arange(16); p.add(q, q[:, :2], np.column_stack([0 * i, 1 + (i + 1) % 16, 1 + i]), np.repeat(w[None], 17, 0), slot, mat); p.add(q, q[:, :2], np.column_stack([0 * i, 1 + i, 1 + (i + 1) % 16]), np.repeat(w[None], 17, 0), slot, mat)
        s.button(p, c + unit(n) * .013, n, .007, w)

    def feather(s, p, B, a, at, length, slot, wide=.030):
        k = int(np.argmin(np.abs((a - at + np.pi) % TAU - np.pi))); c = B[4, k] + [0, .004, 0]; out = unit((c - [0, c[1], .013]) * [1, 0, 1]); back = np.array([0, 0, 1.]); f = np.linspace(0, 1, 11)
        line = np.array([c + (out * .25 + back) * length * g + np.array([0, 1, 0]) * (.36 * length * np.sin(g * 2.5) - .10 * length * g ** 3) for g in f]); x = unit(np.cross(np.gradient(line, axis=0), [0, 1, 0])); w = np.zeros((11, len(BONES))); w[:, I('Plume')] = smooth(0, .6, f); w[:, I('Hat')] = 1 - w[:, I('Plume')]
        W = wide * np.sin(np.pi * np.clip(f * .86 + .10, 0, 1)) ** .7; y = unit(np.cross(x, np.gradient(line, axis=0))); T = np.stack([line - x * W[:, None] - y * W[:, None] * .5, line - x * W[:, None] * .5 - y * W[:, None] * .1, line, line + x * W[:, None] * .5 - y * W[:, None] * .1, line + x * W[:, None] - y * W[:, None] * .5], 1); T[1::2, [0, 4]] += (unit(np.gradient(line, axis=0)) * .012)[1::2, None]
        ww = np.repeat(w[:, None], 5, 1).reshape(-1, len(BONES)); uv = np.stack(np.broadcast_arrays(np.linspace(-1, 1, 5)[None] * .05, f[:, None] * length), -1)
        p.add(T, uv, sheet(T), ww, slot, STRAND); p.add(T - y[:, None] * .0015, uv, sheet(T, flip=True), ww, slot, STRAND); q, u, t = tube(line, np.linspace(.0028, .001, 11), 4); p.add(q, u, t, np.repeat(w, 4, 0).tolist() + [w[0], w[-1]], SHIRT, SILK)

    # ------------------------------------------------ hair and beards
    def locks(s, p, points, r, flat=(1.25, .62), n=9, weight=None, slot=HAIRY, sides=6, away=None, shape=None):
        """One thick strand, broad near the root and pointed at the end."""
        l = curve(points, n); f = np.linspace(0, 1, n); rad = r * (np.interp(f, [0, .15, .55, 1], [.55, 1, .9, .12]) if shape is None else shape(f)); c = np.array([0, l[0, 1], .013]); up = unit(l - c) if away is None else np.broadcast_to(away, l.shape); q, uv, t = tube(l, rad, sides, flat, up=up)
        w = weight(q) if callable(weight) else np.repeat(weight[None], len(q), 0); p.add(q, uv * [1, 1], t, w, slot, STRAND); return l

    def long_weight(s, q):
        """Hair near the skull stays with it, lower down it swings."""
        w = np.zeros((len(q), len(BONES))); y = q[:, 1]; b = smooth(s.Y(1.68), s.Y(1.56), y); t = smooth(s.Y(1.60), s.Y(1.46), y); w[:, I('Head')] = 1 - b; w[:, I('Hair')] = b * (1 - t); w[:, I('Hair tips')] = b * t; return w

    def hairs(s):
        P = s.parts; get = lambda n: Part().skin(s.shifted(s.tuft(n), n), HAIRY, ATLAS)
        cap = get('Hair_Buzzed' if s.man else 'Hair_BuzzedFemale'); long = get('Hair_Long'); a = long.done(); long.weight = [s.long_weight(a.at)]
        first = get('Hair_SimpleParted') if s.man else get('Hair_Buns')
        P['hair0'] = first; P['hair1'] = long
        # Third style: long matted locks with beads.
        p = Part().join(cap); rng = np.random.default_rng(5); o = s.hat_at; tree = s.skull()
        def root(a, e, lift=.010): d = ahead(a) * np.cos(e) + np.array([0, np.sin(e), 0]); return o + d * (max(s.c.reach(o, d, tree, .4), 0) + lift)
        def lock(a, e, ln, r, bead):
            q0 = root(a, e); out = ahead(a); q1 = root(a * 1.02, e - .5, .017); side = out * [1, 0, 1]; q1b = root(a * 1.03, -.35, .020); q2 = q1b + side * .012 + [0, -.06, .006]; q3 = q2 + side * (.016 + .012 * rng.random()) + [rng.normal(0, .006), -ln * .5, .010]; q4 = q3 + [rng.normal(0, .010), -ln * .5, .004 * rng.normal()] - side * .012
            l = s.locks(p, [q0, q1, q1b, q2, q3, q4], r, (1.1, .9), 12, s.long_weight, shape=lambda f: np.interp(f, [0, .1, .8, 1], [.6, 1, .85, .35]) * (1 + .10 * np.sin(f * 40)))
            if bead:
                k = 9; q, uv, t = tube([l[k] - unit(l[k + 1] - l[k]) * .007, l[k] + unit(l[k + 1] - l[k]) * .007], r * 1.35, 7); p.add(q, uv, t, s.long_weight(q), GOLD if bead == 1 else ACCENT, METAL if bead == 1 else SILK)
        for i, a_ in enumerate(np.linspace(1.28, TAU - 1.28, 15)): lock(a_, .30 + .08 * (i % 2), .16 + .05 * rng.random(), .0105, [0, 1, 0, 0, 2][i % 5])
        for i, a_ in enumerate(np.linspace(1.75, TAU - 1.75, 10)): lock(a_, .85, .19 + .05 * rng.random(), .0110, [0, 0, 1][i % 3])
        for i, a_ in enumerate(np.linspace(.9, TAU - .9, 11)):  # brushed back over the top
            q = [root(a_ * .35 if a_ < np.pi else TAU - (TAU - a_) * .35, .62, .008), root(a_ * .7 if a_ < np.pi else TAU - (TAU - a_) * .7, 1.0, .018), root(a_, .75, .017), root(a_, .1, .015)]; s.locks(p, q, .014, (1.3, .6), 8, s.long_weight(np.array([[0, 2., 0]]))[0])
        for x in (-.36, -.18, 0, .18, .36):  # the parting: from the forehead to the back of the head
            b = np.pi - x * 2.2; s.locks(p, [root(x, .55, .006), root(x * 1.4, .95, .020), root(x * 3.2, 1.40, .020), root(b, 1.0, .020), root(b, .35, .016)], .0155, (1.35, .6), 10, s.long_weight(np.array([[0, 2., 0]]))[0])
        P['hair2'] = p
        # Under a hat: what lies above its rim is cut away, a short cap closes the gap.
        for k in range(3): P[f'hair{k}_hat'] = s.under(P[f'hair{k}'] if k or not s.man else cap)
        P['ring'] = s.earring(); 
        if s.man:
            P['beard1'] = Part().skin(s.chin(s.tuft('Hair_Beard')), HAIRY, ATLAS); P['beard2'] = s.great_beard()

    def shifted(s, k, name):
        """Hair made for the other sex is moved onto this head."""
        if s.man and name in ('Hair_Long', 'Hair_Buns'): k.at = (k.at - [0, 1.70, .013]) * [1.02, 1.0, 1.02] + [0, 1.741, .010]
        if not s.man and name in ('Hair_SimpleParted',): k.at = k.at - [0, .043, 0]
        return k
    def chin(s, k):
        w = smooth(s.Y(1.645), s.Y(1.630), k.at[:, 1]) * smooth(.01, -.03, k.at[:, 2]); k.weight[:, I('Head')] = 1 - w; k.weight[:, I('Jaw')] = w; return k
    def under(s, p):
        a = p.done(); o = s.hat_at; q = a.at - o; h = q[:, 1] * np.cos(.10) + q[:, 2] * np.sin(.10); r = np.hypot(q[:, 0], q[:, 2]); keep = h < -.010; t = a.tri[keep[a.tri].any(1)]; out = Part()
        # Corners above the rim are pressed down to it and inwards.
        up = h > -.010; a.at[up] -= (np.array([0, np.cos(.10), np.sin(.10)]) * (h[up] + .010)[:, None]); a.at[up] = o + (a.at[up] - o) * [.90, 1, .90]; out.add(a.at, a.uv, t, a.weight, a.slot, a.mat, a.normal); return s.trim(out)
    def trim(s, p):
        a = p.done(); u, back = np.unique(a.tri, return_inverse=True); return Part().add(a.at[u], a.uv[u], back.reshape(-1, 3), a.weight[u], a.slot[u], a.mat[u], a.normal[u])
    def earring(s):
        p = Part(); h = s.body.at; m = (h[:, 1] > s.Y(1.645)) & (h[:, 1] < s.Y(1.67)) & (h[:, 0] > .05); c = h[m][np.argmax(h[m][:, 0])]; A = np.linspace(0, TAU, 13); q, uv, t = tube([c + [.002, -.010 + .010 * np.cos(b), .010 * np.sin(b)] for b in A], .0018, 5, cap=False); return p.add(q, uv, t, 'Head', GOLD, METAL)

    def great_beard(s):
        p = Part(); b = s.chin(s.tuft('Hair_Beard')); p.skin(b, HAIRY, ATLAS); face = s.skull(); rng = np.random.default_rng(3); J = np.zeros(len(BONES)); J[I('Jaw')] = 1; o = np.array([0, s.Y(1.60), -.005]); jawtree = bvh(s.body.cut(s.body.at[:, 1] > s.Y(1.52)))
        def at(a, y, l=.006): q = np.array([0, s.Y(y), -.01]); d = ahead(a); r = s.c.reach(q, d, jawtree, .3); return q + d * ((.05 if np.isnan(r) else r) + l)
        def lk(a, y, ln, r, fw=.25, curl=0.):
            q0 = at(a, y); out = ahead(a); q1 = at(a, y - .022, .012); q2 = q1 + out * .010 + [0, -ln * .45, 0]; q3 = q2 + [-np.sin(a) * ln * .22 + curl, -ln * .55, .012 - .3 * fw * ln]; s.locks(p, [q0, q1, q2, q3], r, (1.3, .75), 9, J, away=out)
        for a in np.linspace(-1.25, 1.25, 11): lk(a, 1.628 - .010 * np.cos(a) + .012 * abs(a), .085 - .024 * abs(a), .0135)
        for a in np.linspace(-1.05, 1.05, 9): lk(a, 1.608 + .010 * abs(a), .125 - .035 * abs(a), .0150)
        for a in np.linspace(-.7, .7, 6): lk(a, 1.592 + .006 * abs(a), .165 - .04 * abs(a), .0150, .1)
        # Two braids with gold beads.
        for sx in (1, -1):
            c = at(sx * .42, 1.590, .012); f = np.linspace(0, 1, 15); l = np.array([c + [sx * .012 * np.sin(g * 2), -.21 * g, -.020 * np.sin(g * 2.6)] for g in f]); rad = .0115 * (1 + .22 * np.abs(np.sin(f * 17))) * np.interp(f, [0, .85, 1], [1, .75, .25]); q, uv, t = tube(l, rad, 7); p.add(q, uv * [1, 1.6], t, np.repeat(J[None], len(q), 0), HAIRY, STRAND)
            for k in (4, 11): q, uv, t = tube([l[k] + [0, .008, 0], l[k] - [0, .008, 0]], .0135, 8); p.add(q, uv, t, np.repeat(J[None], len(q), 0), GOLD, METAL)
        # Moustache with turned-up ends.
        H = np.zeros(len(BONES)); H[I('Head')] = .75; H[I('Jaw')] = .25
        for sx in (1, -1):
            for k, (y, ln) in enumerate(((1.652, .055), (1.648, .068), (1.644, .060))):
                a = at(sx * .06, y, .008); b_ = at(sx * .42, y - .010, .014); c = at(sx * .85, y - .016, .020); e = c + [sx * .014, .004 + .012 * (k == 1), .004]; s.locks(p, [a, b_, c, e], .0095, (.8, 1.1), 8, H, away=np.array([0, 0, -1.]))
        return p

    # ------------------------------------------------ weapons and gear
    def grip(s):
        """Frame of the closed right hand: origin in the palm, blade direction, direction of the knuckles."""
        return None
    def gear(s):
        P = s.parts
        for name, rare in (('cutlass', 0), ('cutlass_fine', 1), ('cutlass_star', 2)): P[name] = s.sword('Cutlass', rare)
        P['pistol'] = s.pistol('Northstar')
        o, d, out = s.hilt_at; p = s.sword('Glove', 0, only_hilt=True); P['hilt'] = p
        for t in ('Ranger_Acc_Pauldron',) if s.man else ('Ranger_Acc_Pauldrons',):
            k = s.wear(t); q = Part().skin(k, STEEL, ATLAS); P['pauldron'] = q
        for name, lift, wide in (('plate', .024, 1.25), ('plate_coat', .019, .80)):  # over a shirt, under a coat
            p = Part(); bv = bvh(s.parts['shirt'].done()); R = [(s.Y(y), 0) for y in np.linspace(1.10, 1.37, 7)] + [(s.Y(1.37), e) for e in (.12, .25, .38, .50, .60)]; A = np.linspace(-wide, wide, 17); O, D, r = s.c.around(R, A, s.shoulder - .03, 2); C = O + D * (r + lift + .012 * np.exp(-(A / .10) ** 2))[..., None]; p.add(C, spread(C), sheet(C, flip=True), s.c.soft(C, 4).reshape(-1, len(BONES)), STEEL, METAL)
            w = s.c.soft(C, 4); 
            for line, ww in ((C[0], w[0]), (C[-1], w[-1]), (C[:, 0], w[:, 0]), (C[:, -1], w[:, -1]), (C[3], w[3])): q, uv, t = tube(line, .006, 5); p.add(q, uv, t, np.repeat(ww, 5, 0).tolist() + [ww[0], ww[-1]], GOLD, METAL)
            P[name] = p
        p = Part(); n = np.linspace(-.95, .95, 15); top = s.Y(1.40); L = []
        for a in n: q = np.array([0, top - .10 * np.cos(a / .95 * np.pi / 2), .0]); k = ahead(a); L.append(q + k * (np.nan_to_num(s.c.reach(q, k, s.c.trunk, .4), nan=.1) + .014))
        w = s.c.weights(np.array(L)); q, uv, t = tube(L, .0035, 5); p.add(q, uv, t, np.repeat(w, 5, 0).tolist() + [w[0], w[-1]], GOLD, METAL); s.button(p, L[7] - np.array([0, .016, 0]), [0, .1, -1], .019, w[7]); P['charm'] = p

    def sword(s, bone, rare, only_hilt=False):
        """The hand holds the origin of the bone, the blade rises along y, edge and guard look to -z."""
        p = Part(); f = np.linspace(0, 1, 14); L = .74 if rare else .68; line = np.array([[0, .055 + L * g, .085 * g ** 2.2 - .02 * g] for g in f]); wide = np.interp(f, [0, .55, .80, 1], [.021, .024, .031, .002]) * (1.1 if rare else 1)
        if not only_hilt:
            for sx in (1, -1):
                B = np.array([[l + [sx * t, 0, z * w] for z, t in ((-1, .0002), (-.35, .0042), (.55, .0046), (1, .002))] for l, w in zip(line, wide)]); p.add(B, spread(B), sheet(B, flip=sx > 0), bone, STEEL if rare < 2 else ACCENT * 0 + STEEL, METAL)
        q, uv, t = tube([[0, -.062, 0], [0, -.02, -.004], [0, .02, -.003], [0, .046, 0]], [.0125, .0155, .0145, .013], 8, (.85, 1)); p.add(q, uv, t, bone, LEATHER, HIDE)
        for y in np.linspace(-.045, .035, 5): q, uv, t = tube([[0, y - .0022, -.003], [0, y + .0022, -.003]], .0168, 8, (.86, 1)); p.add(q, uv, t, bone, GOLD, METAL)
        q, uv, t = tube([[0, .047, .050], [0, .052, .02], [0, .052, -.02], [0, .046, -.055]], [.010, .008, .008, .006], 6, (1, .7)); p.add(q, uv, t, bone, GOLD, METAL)
        G_ = curve([[0, .050, -.040], [0, .030, -.062], [0, -.02, -.066], [0, -.066, -.030], [0, -.072, 0]], 12); q, uv, t = tube(G_, .0055, 6, (2.4, .7), up=(0, 0, 1)); p.add(q, uv, t, bone, GOLD, METAL)
        P, c = lathe([(.001, -.092), (.010, -.090), (.016, -.080), (.013, -.068), (.008, -.062)], 10); p.add(P, spread(P), sheet(P, True, True), bone, GOLD, METAL)
        if rare == 2: P, c = lathe([(.001, .040), (.012, .046), (.012, .056), (.001, .062)], 8, (0, 0, -.012)); p.add(P, spread(P), sheet(P, True, True), bone, ACCENT, SILK)
        return p

    def pistol(s, bone):
        """Flintlock: the hand holds the origin, the barrel looks to -z."""
        p = Part(); q, uv, t = tube([[0, -.075, .030], [0, -.050, .018], [0, -.010, .004], [0, .022, -.018], [0, .032, -.06], [0, .032, -.18]], [.016, .0145, .0145, .0165, .016, .011], 8, (.80, 1.1)); p.add(q, uv, t, bone, WOOD, HIDE)
        q, uv, t = tube([[0, .046, -.010], [0, .046, -.12], [0, .046, -.24]], [.0125, .0105, .0095], 10); p.add(q, uv, t, bone, STEEL, METAL)
        for z, r in ((-.235, .0135), (-.15, .0125), (-.03, .0145)): q, uv, t = tube([[0, .046, z - .006], [0, .046, z + .006]], r, 10); p.add(q, uv, t, bone, GOLD, METAL)
        P, c = lathe([(.001, -.102), (.014, -.098), (.021, -.086), (.017, -.072)], 10, (0, 0, .036)); p.add(P, spread(P), sheet(P, True, True), bone, GOLD, METAL)
        q, uv, t = tube([[.013, .040, .0], [.015, .060, .012], [.015, .074, -.002]], [.006, .0055, .004], 6); p.add(q, uv, t, bone, STEEL, METAL); q, uv, t = tube(curve([[0, .012, -.020], [0, -.012, -.030], [0, -.022, -.012], [0, -.010, .002]], 9), .0028, 5, cap=False); p.add(q, uv, t, bone, GOLD, METAL)
        return p
