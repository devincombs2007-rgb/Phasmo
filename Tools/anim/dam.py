"""Reads and rewrites PHASMO's .dam models (see Tools/blender/kit.py export). Unity axes: x right, y up, z forward."""
import struct, numpy as np

class Dam:
    def __init__(s, path):
        b = open(path, "rb").read(); o = [4]
        assert b[:4] == b"DAM1", path
        def take(n): v = b[o[0]:o[0]+n]; o[0] += n; return v
        def i32(): return struct.unpack("<i", take(4))[0]
        def text(): return take(struct.unpack("<H", take(2))[0]).decode()
        def arr(t, n): return np.frombuffer(take(n*4), t).copy()
        nv = i32(); ns = i32()
        s.pos = arr("<f4", nv*3).reshape(-1, 3); s.nor = arr("<f4", nv*3).reshape(-1, 3); s.uv = arr("<f4", nv*2).reshape(-1, 2)
        s.subs = []
        for _ in range(ns):
            name = text(); n = i32(); s.subs.append((name, arr("<i4", n).reshape(-1, 3)))
        nb = i32(); s.bones = []; s.clips = {}
        if nb:
            for _ in range(nb):
                name = text(); parent = i32(); bind = np.frombuffer(take(64), "<f4").reshape(4, 4).copy(); s.bones.append((name, parent, bind))
            s.J = arr("<i4", nv*4).reshape(-1, 4); s.W = arr("<f4", nv*4).reshape(-1, 4)
            s.head = o[0]                       # everything before the clips is kept byte for byte
            for _ in range(i32()):
                name = text(); n = i32(); loop = i32() != 0; s.clips[name] = (n, loop, arr("<f4", n*nb*7).reshape(n, nb, 7))
        s.raw = b; s.path = path
        s.names = [q[0] for q in s.bones]; s.parent = [q[1] for q in s.bones]; s.ix = {n: i for i, n in enumerate(s.names)}
        s.bind = np.array([q[2] for q in s.bones], float) if nb else None
        s.rest = np.linalg.inv(s.bind) if nb else None          # bone -> model, as sculpted

    def write(s, path=None):
        """Only the animation changes: mesh, weights and skeleton are the original bytes."""
        out = bytearray(s.raw[:s.head]); out += struct.pack("<i", len(s.clips))
        for name, (n, loop, keys) in s.clips.items():
            e = name.encode(); out += struct.pack("<H", len(e)) + e + struct.pack("<ii", n, int(loop)); out += np.asarray(keys, "<f4").tobytes()
        open(path or s.path, "wb").write(out)

def qmat(q):
    """(..., 4) xyzw -> (..., 3, 3)."""
    q = q / np.linalg.norm(q, axis=-1, keepdims=True); x, y, z, w = [q[..., i] for i in range(4)]
    return np.stack([1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w), 2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w), 2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)], -1).reshape(q.shape[:-1] + (3, 3))

def matq(m):
    """(3, 3) -> xyzw."""
    t = np.trace(m)
    if t > 0:
        r = np.sqrt(1+t)*2; q = [(m[2, 1]-m[1, 2])/r, (m[0, 2]-m[2, 0])/r, (m[1, 0]-m[0, 1])/r, r/4]
    else:
        i = int(np.argmax(np.diag(m))); j, k = (i+1) % 3, (i+2) % 3
        r = np.sqrt(max(1e-12, 1+m[i, i]-m[j, j]-m[k, k]))*2; q = [0, 0, 0, (m[k, j]-m[j, k])/r]; q[i] = r/4; q[j] = (m[j, i]+m[i, j])/r; q[k] = (m[k, i]+m[i, k])/r
    return np.array(q)

def fk(d, key):
    """One frame of keys (nb, 7) -> (nb, 4, 4) bone -> model."""
    n = len(d.bones); G = np.zeros((n, 4, 4)); R = qmat(np.asarray(key[:, 3:], float))
    for i in range(n):
        M = np.eye(4); M[:3, :3] = R[i]; M[:3, 3] = key[i, :3]
        G[i] = M if d.parent[i] < 0 else G[d.parent[i]] @ M
    return G
