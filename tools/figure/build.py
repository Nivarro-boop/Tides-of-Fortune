"""Builds the figure for the game: blender -b --disable-autoexec -P tools/figure/build.py -- [Male|Female]
Writes .work/figur/<sex>.npz (pieces in two levels of detail, joints); pack.py joins both sexes and the motions."""
import sys, os, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh, numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree
from wardrobe import *

# Share of the triangles that remains far away.
FAR = {'bust': .22, 'hands': .10, 'forearms': .4, 'eyes': .12, 'brows': .10, 'trousers': .45, 'boots': .20, 'shirt': .22, 'jersey': .28, 'sleeves': .35, 'rolled': .4, 'jersey_sleeves': .35, 'jersey_rolled': .4, 'coat': .15, 'admiral': .14, 'vest': .15, 'sash': .3, 'belt': .4,
       'baldric': .4, 'baldric_coat': .4, 'sheath': .4, 'hat0': .25, 'hat1': .3, 'hat3': .22, 'hat4': .25, 'hat5': .22, 'hat6': .4, 'hair0': .4, 'hair1': .3, 'hair2': .22, 'hair0_hat': .5, 'hair1_hat': .35, 'hair2_hat': .25, 'beard1': .35, 'beard2': .2, 'pauldron': .3, 'plate': .3, 'cutlass': .4, 'cutlass_fine': .4, 'cutlass_star': .4, 'pistol': .5}
NEVER = {'lids', 'ring', 'hilt'}  # only near


def shade(W):
    """Soft shadow in the folds: how much sky every corner sees."""
    rng = np.random.default_rng(1); d = unit(rng.normal(size=(28, 3))); out = {}
    full = 'bust forearms hands trousers boots shirt sash belt'.split()
    trees = {k: bvh(*[W.parts[n].done() for n in full + extra]) for k, extra in (('body', []), ('coat', ['coat']), ('vest', ['vest', 'rolled']), ('shirt', ['sleeves']))}
    for name, p in W.parts.items():
        a = p.done()
        if name in ('cutlass', 'cutlass_fine', 'cutlass_star', 'pistol', 'hilt'): out[name] = np.ones(a.n); continue
        t = trees['coat' if name in ('coat', 'admiral', 'baldric_coat', 'trousers', 'boots', 'sheath') else 'vest' if name == 'vest' else 'shirt' if name in ('shirt', 'sleeves') else 'body']; own = bvh(a) if name not in ('bust', 'hands', 'forearms', 'trousers', 'boots', 'shirt', 'sash', 'belt', 'coat', 'vest', 'eyes') else None
        q = np.zeros(a.n)
        for i in range(a.n):
            n = a.normal[i]; o = Vector(a.at[i] + n * .004); see = 0.; all_ = 0.
            for k in d:
                c = float(k @ n)
                if c < 0: k, c = -k, -c
                if c < .08: continue
                all_ += c; v = Vector(k); h = t.ray_cast(o, v, .30); f = 1. if h[0] is None else h[3] / .30 * .6
                if own and f == 1.: h = own.ray_cast(o, v, .30); f = 1. if h[0] is None else h[3] / .30 * .6
                see += c * f
            q[i] = see / max(all_, 1e-6)
        out[name] = np.clip(.25 + .85 * q, 0, 1)
    return out


def coarse(a, ao, share):
    """Fewer triangles; weights, dyes and light come from the nearest corner of the fine piece."""
    kind = a.slot * 100 + a.mat; key = np.column_stack([np.round(a.at * 5e4).astype(np.int64), kind]); u, first, back = np.unique(key, axis=0, return_index=True, return_inverse=True); back = back.ravel(); tri = back[a.tri]; good = (tri[:, 0] != tri[:, 1]) & (tri[:, 1] != tri[:, 2]) & (tri[:, 0] != tri[:, 2]); tri = tri[good]; old = a.tri[good]
    b = bmesh.new(); vs = [b.verts.new(p) for p in a.at[first]]; b.verts.ensure_lookup_table(); uv = b.loops.layers.uv.new()
    for t, o in zip(tri, old):
        try: f = b.faces.new([vs[i] for i in t])
        except ValueError: continue
        f.material_index = int(kind[o[0]])
        for l, c in zip(f.loops, o): l[uv].uv = a.uv[c]
    me = bpy.data.meshes.new('x'); b.to_mesh(me); b.free(); o = bpy.data.objects.new('x', me); bpy.context.scene.collection.objects.link(o); m = o.modifiers.new('d', 'DECIMATE'); m.ratio = share; m.use_collapse_triangulate = True
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); e.calc_loop_triangles(); n = len(e.loop_triangles); co = np.empty(len(e.vertices) * 3); e.vertices.foreach_get('co', co); co = co.reshape(-1, 3); lt = np.empty(n * 3, int); e.loop_triangles.foreach_get('loops', lt); lv = np.empty(len(e.loops), int); e.loops.foreach_get('vertex_index', lv); q = np.empty(len(e.loops) * 2); e.uv_layers[0].data.foreach_get('uv', q); q = q.reshape(-1, 2); mi = np.repeat([e.polygons[t.polygon_index].material_index for t in e.loop_triangles], 3)
    rows = np.column_stack([lv[lt], np.round(q[lt] * 1e4).astype(int), mi]); u, first, back = np.unique(rows, axis=0, return_index=True, return_inverse=True); p = co[u[:, 0]]; tree = {}
    out = Part(); src = np.zeros(len(u), int)
    for k in np.unique(kind):
        ids = np.flatnonzero(kind == k); t = KDTree(len(ids)); [t.insert(a.at[i], int(i)) for i in ids]; t.balance(); tree[k] = t
    for i in range(len(u)): src[i] = tree[u[i, 3]].find(p[i])[1] if u[i, 3] in tree else 0
    bpy.data.objects.remove(o); bpy.data.meshes.remove(me)
    out.add(p, q[lt][first], back.reshape(-1, 3), a.weight[src], a.slot[src], a.mat[src], a.normal[src]); return out.done(), ao[src]


def mounts(W):
    """Rest places of the bones that the templates do not have: name -> (place, axes as columns)."""
    Y = W.Y; E = np.eye(3); o = W.hat_at; ax = W.c.axis; palm = {}
    for S, k, sx in (('Right', 'r', 1), ('Left', 'l', -1)):
        h, m = W.j['hand_' + k], W.j['middle_01_' + k]; palm[S] = h + (m - h) * .92 + np.array([0, -.030, 0])
    R = np.column_stack([[0, 1, 0], [0, 0, -1], [-1, 0, 0]]).astype(float); knot = np.array([-.16, Y(1.03), -.12])
    out = {'Blink': (np.array([0, W.eye[1], W.eye[2]]), E), 'Jaw': (np.array([0, Y(1.665), .0]), E), 'Hat': (o, E), 'Plume': (o + [-.07, .06, .02], E), 'Hair': (np.array([0, Y(1.66), .06]), E), 'Hair tips': (np.array([0, Y(1.55), .09]), E), 'Sash': (knot, E), 'Cutlass': (palm['Right'], R), 'Northstar': (palm['Right'], R), 'Glove': (W.hilt_at[0] - W.hilt_at[1] * .055, np.column_stack([np.cross(-W.hilt_at[1], [0, 0, 1.]) / np.linalg.norm(np.cross(-W.hilt_at[1], [0, 0, 1.])), -W.hilt_at[1], np.cross(np.cross(-W.hilt_at[1], [0, 0, 1.]) / np.linalg.norm(np.cross(-W.hilt_at[1], [0, 0, 1.])), -W.hilt_at[1])]))}
    for S, sx in (('Right', 1), ('Left', -1)):
        out[S + ' coat'] = (np.array([sx * .11, Y(1.0), -.07]), E); out[S + ' hem'] = (np.array([sx * .13, Y(.80), -.12]), E); out[S + ' back'] = (np.array([sx * .08, Y(1.0), .13]), E); out[S + ' back hem'] = (np.array([sx * .10, Y(.80), .19]), E)
        # Held things were made for a hanging arm: the tip points along (0,-.94,-.34), the edge along (0,.33,-.94), the hand lies at (0,-.267,-.043).
        t, e = unit(np.array([0, -.94, -.34])), unit(np.array([0, .34, -.94])); A = np.column_stack([t, e, np.cross(t, e)]); B = np.column_stack([[0, 0, -1.], [sx, 0, 0.], np.cross([0, 0, -1.], [sx, 0, 0.])]); M = B @ A.T; out[S + ' wrist'] = (palm[S] - M @ np.array([0, -.267, -.043]), M)
    return out


def main(sex):
    t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); W = Wardrobe(sex); ao = shade(W); print(sex, 'light %.1f s' % (time.time() - t0)); data = {}
    for name, p in W.parts.items():
        a = p.done(); levels = [(a, ao[name])]
        if name not in NEVER: levels.append(coarse(a, ao[name], FAR.get(name, .5)))
        for k, (q, light) in enumerate(levels):
            w = q.weight; top = np.argsort(-w, axis=1)[:, :4]; ww = np.take_along_axis(w, top, 1); ww /= np.maximum(ww.sum(1, keepdims=True), 1e-9)
            for f, v in (('at', q.at.astype('f4')), ('no', np.nan_to_num(q.normal).astype('f4')), ('uv', q.uv.astype('f4')), ('tri', q.tri.astype('i4')), ('slot', q.slot.astype('u1')), ('mat', q.mat.astype('u1')), ('ao', light.astype('f4')), ('bone', top.astype('u1')), ('weight', ww.astype('f4'))): data[f'{name}/{k}/{f}'] = v
    P = np.zeros((len(BONES), 3)); R = np.repeat(np.eye(3)[None], len(BONES), 0); extra = mounts(W)
    for i, (n, up, src) in enumerate(BONES):
        if n in extra: P[i], R[i] = extra[n]
        else: P[i] = W.j[src]
    data['bones/at'] = P; data['bones/turn'] = R; os.makedirs(os.path.join(ROOT, '.work', 'figur'), exist_ok=True); np.savez(os.path.join(ROOT, '.work', 'figur', sex + '.npz'), **data)
    print(sex, 'done %.1f s' % (time.time() - t0), {k: (len(data[f'{k}/0/tri']), len(data.get(f'{k}/1/tri', []))) for k in W.parts})
main(sys.argv[sys.argv.index('--') + 1])
