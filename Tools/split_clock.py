"""Takes the door off the grandfather clock and hangs a pendulum inside: clock.bytes -> clockcase, clockdoor, clockbob.
The door's pivot is its hinge and the pendulum's is where it hangs (Homestead.Longcase puts them back). Run: python3 Tools/split_clock.py"""
import os, struct, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE + "/anim")
from dam import Dam
MODELS = HERE + "/../Assets/Resources/Models/"
HINGE = np.array([-.137, 0, .1]); HANG = np.array([0, 1.34, 0])

def save(name, pos, nor, uv, subs):
    """Only the vertices the triangles use."""
    used = np.unique(np.concatenate([t.ravel() for _, t in subs])); new = np.zeros(len(pos), int); new[used] = np.arange(len(used))
    b = bytearray(b"DAM1") + struct.pack("<ii", len(used), len(subs))
    for a in (pos, nor, uv): b += np.asarray(a[used], "<f4").tobytes()
    for mat, t in subs:
        e = mat.encode(); b += struct.pack("<H", len(e)) + e + struct.pack("<i", t.size) + np.asarray(new[t], "<i4").tobytes()
    open(MODELS + name + ".bytes", "wb").write(b + struct.pack("<i", 0))

class Made:
    def __init__(s): s.p, s.n, s.uv, s.t = [], [], [], {}
    def quad(s, mat, corners, normal):
        a = len(s.p); c = np.array(corners, float); want = np.array(normal, float)
        order = (0, 1, 2, 0, 2, 3) if np.dot(np.cross(c[1] - c[0], c[2] - c[0]), want) > 0 else (0, 2, 1, 0, 3, 2)
        s.p += list(c); s.n += [want] * 4; s.uv += [(0, 0), (.3, 0), (.3, 1), (0, 1)]; s.t.setdefault(mat, []).extend(a + i for i in order)
    def disc(s, mat, y, radius, z, depth, sides=32):
        ring = [(radius * np.cos(a), y + radius * np.sin(a)) for a in np.linspace(0, 2 * np.pi, sides + 1)]
        for (x0, y0), (x1, y1) in zip(ring, ring[1:]):
            for face, out in ((z + depth, 1), (z - depth, -1)): s.quad(mat, [(0, y, face), (x0, y0, face), (x1, y1, face), (0, y, face)], (0, 0, out))
            s.quad(mat, [(x0, y0, z - depth), (x1, y1, z - depth), (x1, y1, z + depth), (x0, y0, z + depth)], ((x0 + x1) / 2, (y0 + y1) / 2 - y, 0))
    def box(s, mat, w, y0, y1, depth):
        for z, out in ((depth, 1), (-depth, -1)): s.quad(mat, [(-w, y0, z), (w, y0, z), (w, y1, z), (-w, y1, z)], (0, 0, out))
        for x, out in ((w, 1), (-w, -1)): s.quad(mat, [(x, y0, -depth), (x, y1, -depth), (x, y1, depth), (x, y0, depth)], (out, 0, 0))

def main():
    d = Dam(MODELS + "clock.bytes"); mat, T = d.subs[0]
    d = Dam(MODELS + "clock.bytes"); mat, T = d.subs[0]
    # Loose pieces of the mesh, joined wherever two triangles share a corner.
    seen = {}; ids = np.array([seen.setdefault(tuple(v), len(seen)) for v in np.round(d.pos, 4)]); up = list(range(len(seen)))
    def root(a):
        while up[a] != a: up[a] = up[up[a]]; a = up[a]
        return a
    for a, b, c in ids[T]: up[root(b)] = root(a); up[root(c)] = root(a)
    piece = np.array([root(ids[t[0]]) for t in T]); centre = d.pos[T].mean(1)
    # The door is the front of the trunk, the biggest piece there, plus anything small stuck on it.
    trunk = max((q for q in set(piece) if abs(d.pos[T[piece == q]][..., 1].mean() - .9) < .1), key=lambda q: np.ptp(d.pos[T[piece == q]][..., 0]) * (piece == q).sum())
    door = (piece == trunk) & (centre[:, 2] > .095)
    for q in set(piece) - {trunk}:
        v = d.pos[T[piece == q]].reshape(-1, 3)
        if np.abs(v[:, 0]).max() < .137 and v[:, 1].min() > .45 and v[:, 1].max() < 1.36 and v[:, 2].min() > .095: door |= piece == q
    save("clockdoor", d.pos - HINGE, d.nor, d.uv, [(mat, T[door])])

    inside = Made(); w, lo, hi, back, front = .137, .43, 1.38, -.14, .095
    inside.quad("dark_wood", [(-w, lo, back), (w, lo, back), (w, hi, back), (-w, hi, back)], (0, 0, 1))
    for x, out in ((-w, 1), (w, -1)): inside.quad("dark_wood", [(x, lo, back), (x, lo, front), (x, hi, front), (x, hi, back)], (out, 0, 0))
    for y, out in ((lo, 1), (hi, -1)): inside.quad("dark_wood", [(-w, y, back), (w, y, back), (w, y, front), (-w, y, front)], (0, out, 0))
    n = len(d.pos); pos = np.vstack([d.pos, inside.p]); nor = np.vstack([d.nor, inside.n]); uv = np.vstack([d.uv, inside.uv])
    save("clockcase", pos, nor, uv, [(mat, T[~door])] + [(m, t) for m, t in d.subs[1:]] + [(m, np.array(t).reshape(-1, 3) + n) for m, t in inside.t.items()])

    bob = Made(); bob.box("brass", .007, -.66, 0, .004); bob.disc("brass", -.70, .062, 0, .012)
    save("clockbob", np.array(bob.p), np.array(bob.n), np.array(bob.uv), [(m, np.array(t).reshape(-1, 3)) for m, t in bob.t.items()])
    print("door triangles:", int(door.sum()))

main()
