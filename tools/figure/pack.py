"""Joins the pieces of both sexes and the motions into one file for the game: python tools/figure/pack.py

Motions: Universal Animation Library 1 and 2 (Quaternius, CC0). They are kept as turns away from the rest pose, so every body can use them.
Layout: "TIDEFIG1", length of the header, header (JSON), data. All places count from the start of the data.
"""
import json, os, struct, sys
import numpy as np
from base import *

U1 = template(os.path.join(BOX, 'ual1', 'Animation Library[Standard]'), '*/AnimationLibrary*Standard.glb')
U2 = template(os.path.join(BOX, 'ual2', 'Universal Animation Library 2 [Standard]'), '*/UAL2_Standard.glb')
LEFT_OUT = {'A_TPose', 'Roll_RM', 'Sword_Attack_RM', 'Hit_Knockback_RM', 'Zombie_Idle_Loop', 'Zombie_Scratch', 'Zombie_Walk_Fwd_Loop', 'Spell_Simple_Enter', 'Spell_Simple_Exit', 'Spell_Simple_Idle_Loop', 'Spell_Simple_Shoot', 'Pistol_Aim_Down', 'Pistol_Aim_Up', 'Idle_Shield_Break', 'Idle_Shield_Loop', 'Shield_Dash_RM', 'Shield_OneShot', 'Driving_Loop', 'Sword_Dash_RM', 'Slide_Exit', 'Slide_Loop', 'Slide_Start', 'ClimbUp_1m_RM', 'Crouch_Fwd_Loop', 'Punch_Enter', 'NinjaJump_Idle_Loop', 'NinjaJump_Land', 'NinjaJump_Start'}
RATE = 30
OLD = {'root': 'root', 'pelvis': 'DEF-hips', 'spine_01': 'DEF-spine.001', 'spine_02': 'DEF-spine.002', 'spine_03': 'DEF-spine.003', 'neck_01': 'DEF-neck', 'Head': 'DEF-head'}
for s in 'lr':
    S = s.upper(); OLD.update({f'clavicle_{s}': f'DEF-shoulder.{S}', f'upperarm_{s}': f'DEF-upper_arm.{S}', f'lowerarm_{s}': f'DEF-forearm.{S}', f'hand_{s}': f'DEF-hand.{S}', f'thigh_{s}': f'DEF-thigh.{S}', f'calf_{s}': f'DEF-shin.{S}', f'foot_{s}': f'DEF-foot.{S}', f'ball_{s}': f'DEF-toe.{S}'})
    for f in ('index', 'middle', 'thumb'):
        for k in '12': OLD[f'{f}_0{k}_{s}'] = ('DEF-thumb' if f == 'thumb' else 'DEF-f_' + f) + f'.0{k}.{S}'
TURN = np.array([-1, 1, -1, 1.])
MOVED = [i for i, b in enumerate(BONES) if b[2]]


def slerp(a, b, t):
    b = np.where((a * b).sum(-1, keepdims=True) < 0, -b, b); r = a + (b - a) * t; return r / np.linalg.norm(r, axis=-1, keepdims=True)


def motions():
    out = {}
    for path, old in ((U1, True), (U2, False)):
        g = G(path); rest = world(g); kids = [n.get('children', []) for n in g.n]; roots = [i for i, u in enumerate(g.up) if u < 0]
        for a in g.j['animations']:
            name = a['name']
            if name in LEFT_OUT: continue
            tr = {}
            for c in a['channels']:
                q = a['samplers'][c['sampler']]; tr[(c['target']['node'], c['target']['path'])] = (g.acc(q['input'])[:, 0], g.acc(q['output']), q.get('interpolation', 'LINEAR'))
            end = max(t[0][-1] for t in tr.values()); n = int(round(end * RATE)) + 1; T = np.linspace(0, end, n); W = {}
            def go(i, p, q):
                t, l, _ = g.local(i); t = np.broadcast_to(t, (n, 3)); l = np.broadcast_to(l, (n, 4))
                for key in ('translation', 'rotation'):
                    if (i, key) not in tr: continue
                    x, v, how = tr[(i, key)]
                    if how == 'CUBICSPLINE': v = v.reshape(len(x), 3, -1)[:, 1]
                    k = np.clip(np.searchsorted(x, T, side='right') - 1, 0, max(len(x) - 2, 0)); k1 = np.minimum(k + 1, len(x) - 1); f = np.clip((T - x[k]) / np.maximum(x[k1] - x[k], 1e-6), 0, 1)[:, None]
                    if how == 'STEP': f = f * 0
                    if key == 'translation': t = v[k] + (v[k1] - v[k]) * f
                    else: l = slerp(v[k], v[k1], f)
                P, Q = p + qrot(q, t), qmul(q, l); W[g.n[i].get('name')] = (P, Q)
                for c in kids[i]: go(c, P, Q)
            for r in roots: go(r, np.zeros((n, 3)), np.tile([0, 0, 0, 1.], (n, 1)))
            key = lambda k: OLD[k] if old else k
            D = {}
            for i in MOVED: k = key(BONES[i][2]); D[BONES[i][0]] = qmul(W[k][1], qinv(rest[k][1])) * TURN
            Q = np.zeros((n, len(MOVED), 4))
            for m, i in enumerate(MOVED):
                up = BONES[i][1]; q = D[BONES[i][0]] if up is None else qmul(qinv(D[up]), D[BONES[i][0]]); q = q / np.linalg.norm(q, axis=1, keepdims=True); Q[:, m] = q * np.where(q[:, 3:] < 0, -1, 1)
            for f in range(1, n): Q[f] *= np.where((Q[f] * Q[f - 1]).sum(-1, keepdims=True) < 0, -1, 1)
            hip, h0 = W[key('pelvis')][0], rest[key('pelvis')][0]; move = (hip - h0) * FLIP / h0[1]
            # Natural pace: how fast the standing foot runs backwards.
            v = []
            for s_ in 'lr':
                b = W[key('ball_' + s_)][0]; low = b[:, 1].min(); sp = np.gradient(b[:, 2], 1 / RATE); v += list(-sp[(b[:, 1] < low + .02)])
            out[name] = (Q, move, end, float(np.median(v)) / h0[1])
    return out


HELD = {'cutlass': 'Cutlass', 'cutlass_fine': 'Cutlass', 'cutlass_star': 'Cutlass', 'pistol': 'Northstar', 'hilt': 'Glove'}


def main():
    blobs, at = [], 0; head = {'bones': [[n, INDEX[u] if u else -1] for n, u, _ in BONES], 'moved': MOVED, 'rate': RATE, 'clips': {}, 'sexes': {}}
    def put(a):
        nonlocal at
        b = np.ascontiguousarray(a).tobytes(); b += b'\0' * (-len(b) % 4); blobs.append(b); at += len(b); return at - len(b)
    for name, (Q, move, end, pace) in motions().items(): head['clips'][name] = {'n': len(Q), 'end': end, 'pace': pace, 'turn': put(np.round(Q * 32767).astype('<i2')), 'move': put(move.astype('<f4'))}; print('%-24s %5.2f s pace %.2f hips y %.2f..%.2f z %.2f..%.2f' % (name, end, pace * .949, move[:, 1].min(), move[:, 1].max(), move[:, 2].min(), move[:, 2].max()))
    for sex in ('Male', 'Female'):
        d = np.load(os.path.join(ROOT, '.work', 'figur', sex + '.npz')); parts = {}
        for k in d.files:
            if k.endswith('/at') and k != 'bones/at':
                n, lod, _ = k.split('/'); g = lambda f: d[f'{n}/{lod}/{f}']; p, q = g('at'), g('no')
                if n in HELD: i = INDEX[HELD[n]]; R = d['bones/turn'][i]; p, q = p @ R.T + d['bones/at'][i], q @ R.T  # made around the grip, laid into the hand here
                corner = np.concatenate([p, q, g('uv')], 1).astype('<f4'); w = np.round(g('weight') * 255).astype('i4'); w[:, 0] += 255 - w.sum(1)
                info = np.column_stack([g('slot'), g('mat'), np.round(g('ao') * 255).astype('u1'), np.zeros(len(w), 'u1'), g('bone'), w.astype('u1')]).astype('u1')
                parts.setdefault(n, []).append({'n': len(corner), 'm': int(g('tri').size), 'corner': put(corner), 'info': put(info), 'index': put(g('tri').astype('<i4'))})
        head['sexes'][sex] = {'parts': parts, 'at': np.round(d['bones/at'], 5).tolist(), 'turn': np.round(d['bones/turn'].reshape(-1, 9), 6).tolist()}
    h = json.dumps(head, separators=(',', ':')).encode(); h += b' ' * (-len(h) % 4); out = os.path.join(ROOT, 'Unity', 'Tides', 'Assets', 'StreamingAssets', 'res', 'assets', 'captain', 'figure.bin')
    with open(out, 'wb') as f: f.write(b'TIDEFIG1' + struct.pack('<I', len(h)) + h); [f.write(b) for b in blobs]
    print(os.path.getsize(out) // 1024, 'KB')


if __name__ == '__main__': main()
