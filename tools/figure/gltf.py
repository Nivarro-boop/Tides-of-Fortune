"""Reads glTF files with numpy: nodes, skins, clips, meshes."""
import json, struct, os, numpy as np
KIND = {5120: 'i1', 5121: 'u1', 5122: '<i2', 5123: '<u2', 5125: '<u4', 5126: '<f4'}
WIDE = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}
class G:
    def __init__(s, path):
        b = open(path, 'rb').read()
        if b[:4] == b'glTF':
            n = struct.unpack('<I', b[12:16])[0]; s.j = json.loads(b[20:20 + n]); s.b = [b[28 + n:]]
        else:
            s.j = json.loads(b); s.b = [open(os.path.join(os.path.dirname(path), x['uri'].replace('%20', ' ')), 'rb').read() for x in s.j['buffers']]
        s.n = s.j['nodes']; s.up = [-1] * len(s.n)
        for i, k in enumerate(s.n):
            for c in k.get('children', []): s.up[c] = i
        s.id = {k.get('name', str(i)): i for i, k in enumerate(s.n)}
    def acc(s, i):
        a = s.j['accessors'][i]; v = s.j['bufferViews'][a['bufferView']]; t = np.dtype(KIND[a['componentType']]); w = WIDE[a['type']]
        o = v.get('byteOffset', 0) + a.get('byteOffset', 0); st = v.get('byteStride', t.itemsize * w); buf = s.b[v.get('buffer', 0)]
        if st == t.itemsize * w: r = np.frombuffer(buf, t, a['count'] * w, o).reshape(a['count'], w)
        else: r = np.stack([np.frombuffer(buf, t, w, o + k * st) for k in range(a['count'])])
        r = r.astype('f8' if t.kind == 'f' else 'i8')
        if a.get('normalized'): r = r / float(np.iinfo(t).max)
        return r
    def local(s, i):
        k = s.n[i]; return np.array(k.get('translation', [0, 0, 0]), float), np.array(k.get('rotation', [0, 0, 0, 1]), float), np.array(k.get('scale', [1, 1, 1]), float)
def qmul(a, b):
    ax, ay, az, aw = np.moveaxis(np.asarray(a), -1, 0); bx, by, bz, bw = np.moveaxis(np.asarray(b), -1, 0)
    return np.stack([aw*bx+ax*bw+ay*bz-az*by, aw*by-ax*bz+ay*bw+az*bx, aw*bz+ax*by-ay*bx+az*bw, aw*bw-ax*bx-ay*by-az*bz], -1)
def qinv(a): return np.asarray(a) * np.array([-1, -1, -1, 1.])
def qrot(q, v):
    q = np.asarray(q); v = np.asarray(v); u = q[..., :3]; w = q[..., 3:]; t = 2 * np.cross(u, v); return v + w * t + np.cross(u, t)
def ang(a, b): return 2 * np.arccos(np.clip(np.abs((a * b).sum(-1)), 0, 1))
