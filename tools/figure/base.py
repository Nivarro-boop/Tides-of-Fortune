"""Shared basis for the figure: free template bodies and clothes (Quaternius, CC0), moved onto one skeleton.

Space of the game: metres, y up, the figure looks along -z, its right hand lies at +x.
"""
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(__file__))
from gltf import G, qrot, qmul, qinv

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
BOX = os.path.join(ROOT, '.work', 'vorlagen')
UBC = os.path.join(BOX, 'ubc', 'Universal Base Characters[Standard]')
def template(root, pattern):
    """Match the portable glTF export, regardless of the pack's engine labels."""
    from pathlib import Path
    files = list(Path(root).glob(pattern))
    if len(files) != 1:
        raise FileNotFoundError(f"Expected one template matching {pattern} in {root}, found {len(files)}")
    return str(files[0])


BODY = os.path.dirname(template(UBC, 'Base Characters/*/Superhero_Male_FullBody.gltf'))
HAIR = os.path.dirname(template(UBC, 'Hairstyles/Rigged to Head Bone/*/Eyebrows_Regular.gltf'))
WEAR = os.path.dirname(template(os.path.join(BOX, 'outfits', 'Modular Character Outfits - Fantasy[Standard]'), 'Exports/*/Modular Parts/Female_Peasant_Arms.gltf'))

# Bones of the figure: name, parent, name in the templates. Every bone stands upright at rest, so a pose is the pure turn away from rest.
BONES = [('Hips', None, 'pelvis'), ('Ribs', 'Spine', 'spine_03'), ('Head', 'Neck', 'Head'),
         ('Right arm', 'Right shoulder', 'upperarm_r'), ('Right wrist', 'Right hand', None), ('Left arm', 'Left shoulder', 'upperarm_l'), ('Left wrist', 'Left hand', None),
         ('Right leg', 'Hips', 'thigh_r'), ('Right boot', 'Right shin', 'foot_r'), ('Left leg', 'Hips', 'thigh_l'), ('Left boot', 'Left shin', 'foot_l'),
         ('Blink', 'Head', None), ('Cutlass', 'Right hand', None), ('Glove', 'Hips', None), ('Hat', 'Head', None), ('Northstar', 'Right hand', None),
         ('Right coat', 'Hips', None), ('Right hem', 'Right coat', None), ('Left coat', 'Hips', None), ('Left hem', 'Left coat', None),
         ('Hair', 'Head', None), ('Hair tips', 'Hair', None), ('Sash', 'Hips', None), ('Plume', 'Head', None),
         ('Belly', 'Hips', 'spine_01'), ('Spine', 'Belly', 'spine_02'), ('Neck', 'Ribs', 'neck_01'),
         ('Right shoulder', 'Ribs', 'clavicle_r'), ('Right forearm', 'Right arm', 'lowerarm_r'), ('Right hand', 'Right forearm', 'hand_r'),
         ('Left shoulder', 'Ribs', 'clavicle_l'), ('Left forearm', 'Left arm', 'lowerarm_l'), ('Left hand', 'Left forearm', 'hand_l'),
         ('Right shin', 'Right leg', 'calf_r'), ('Right toes', 'Right boot', 'ball_r'), ('Left shin', 'Left leg', 'calf_l'), ('Left toes', 'Left boot', 'ball_l'),
         ('Right back', 'Hips', None), ('Right back hem', 'Right back', None), ('Left back', 'Hips', None), ('Left back hem', 'Left back', None), ('Jaw', 'Head', None),
         ('Right thumb', 'Right hand', 'thumb_01_r'), ('Right thumb tip', 'Right thumb', 'thumb_02_r'), ('Right finger', 'Right hand', 'index_01_r'), ('Right finger tip', 'Right finger', 'index_02_r'),
         ('Right grip', 'Right hand', 'middle_01_r'), ('Right grip tip', 'Right grip', 'middle_02_r'),
         ('Left thumb', 'Left hand', 'thumb_01_l'), ('Left thumb tip', 'Left thumb', 'thumb_02_l'), ('Left finger', 'Left hand', 'index_01_l'), ('Left finger tip', 'Left finger', 'index_02_l'),
         ('Left grip', 'Left hand', 'middle_01_l'), ('Left grip tip', 'Left grip', 'middle_02_l')]
INDEX = {b[0]: i for i, b in enumerate(BONES)}
OF = {b[2]: b[0] for b in BONES if b[2]}
OF['root'] = 'Hips'
for s, S in (('l', 'Left'), ('r', 'Right')):
    for f, F in (('index', 'finger'), ('middle', 'grip'), ('ring', 'grip'), ('pinky', 'grip'), ('thumb', 'thumb')):
        OF[f'{f}_01_{s}'] = f'{S} {F}'
        for k in ('02', '03', '04_leaf', '04_end'): OF[f'{f}_{k}_{s}'] = f'{S} {F} tip'
    OF['foot_end_' + s] = OF['ball_leaf_' + s] = f'{"Left" if s == "l" else "Right"} toes'
FLIP = np.array([-1, 1, -1.])  # the templates look along +z


def world(g):
    r = {}
    def go(i, p, q):
        t, l, s = g.local(i)
        P, Q = p + qrot(q, t), qmul(q, l)
        r[g.n[i].get('name')] = (P, Q)
        for c in g.n[i].get('children', []): go(c, P, Q)
    for i, u in enumerate(g.up):
        if u < 0: go(i, np.zeros(3), np.array([0, 0, 0, 1.]))
    return r


class Skin:
    """Corners, triangles and bone weights (by name of the figure's bones) of one template mesh in the space of the game."""
    def __init__(s, at, normal, uv, tri, weight): s.at, s.normal, s.uv, s.tri, s.weight = at, normal, uv, tri, weight
    def cut(s, keep):
        """Keeps the triangles whose corners are all marked."""
        t = s.tri[keep[s.tri].all(1)]
        return s.only(t)
    def only(s, t):
        used, back = np.unique(t, return_inverse=True)
        return Skin(s.at[used], s.normal[used], s.uv[used], back.reshape(-1, 3), s.weight[used])


def read(path, want=None, onto=None):
    """All meshes of a file (or those whose name holds `want`). `onto`: joints of the body that the clothes are moved to."""
    g = G(path)
    w = world(g)
    out = []
    for n in g.n:
        if 'mesh' not in n or 'skin' not in n: continue
        if want and want.lower() not in n['name'].lower(): continue
        joints = [g.n[j]['name'] for j in g.j['skins'][n['skin']]['joints']]
        for p in g.j['meshes'][n['mesh']]['primitives']:
            a = p['attributes']
            at, no, uv = g.acc(a['POSITION']), g.acc(a['NORMAL']), g.acc(a['TEXCOORD_0'])
            jo, we = g.acc(a['JOINTS_0']).astype(int), g.acc(a['WEIGHTS_0'])
            if 'JOINTS_1' in a: jo, we = np.hstack([jo, g.acc(a['JOINTS_1']).astype(int)]), np.hstack([we, g.acc(a['WEIGHTS_1'])])
            we = we / np.maximum(we.sum(1, keepdims=True), 1e-9)
            if onto is not None:
                new, turn = np.zeros_like(at), np.zeros_like(no)
                for k in range(jo.shape[1]):
                    for j in np.unique(jo[:, k]):
                        m = (jo[:, k] == j) & (we[:, k] > 0)
                        if not m.any(): continue
                        name = joints[j]
                        P, Q = w[name]
                        T, R = onto.get(name, (P, Q))
                        q = qmul(R, qinv(Q))
                        if name in ('pelvis', 'spine_01', 'spine_02', 'spine_03', 'neck_01', 'Head', 'root') or 'clavicle' in name: q = np.array([0, 0, 0, 1.])
                        new[m] += we[m, k:k + 1] * (qrot(q, at[m] - P) + T)
                        turn[m] += we[m, k:k + 1] * qrot(q, no[m])
                at, no = new, turn / np.maximum(np.linalg.norm(turn, axis=1, keepdims=True), 1e-9)
            full = np.zeros((len(at), len(BONES)))
            for k in range(jo.shape[1]): np.add.at(full, (np.arange(len(at)), np.array([INDEX[OF.get(joints[j], 'Head')] for j in range(len(joints))])[jo[:, k]]), we[:, k])
            out.append((n['name'], Skin(at * FLIP, no * FLIP, uv, g.acc(p['indices']).reshape(-1, 3), full)))
    return out


# Places of the template pictures in the common picture of 4096 x 4096 (see atlas.py).
PAGES = {'m': (0, 0, 2048), 'f': (2048, 0, 2048), 'w': (0, 2048, 2048), 'h1': (2048, 2048, 1024), 'h2': (3072, 2048, 1024), 'r': (2048, 3072, 1024), 'e': (3072, 3072, 256)}
def page(s, key):
    x, y, n = PAGES[key]; s.uv = (np.clip(s.uv, .002, .998) * n + [x, y]) / 4096; return s


def joints(path): return world(G(path))
def file(kind, name): return os.path.join({'body': BODY, 'hair': HAIR, 'wear': WEAR}[kind], name + '.gltf')
