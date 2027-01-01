# Cuts the floor in the middle of the ritual circle out of the built cellar models, with everything lying on it, into a
# wedge-shaped pieces of their own (ritualfloor0..7) that fall into the pit when the portal opens. It works on the finished .dam files,
# so it needs none of the downloaded source models that cellar.py does. Run it once after every cellar.py build; on
# models that have already been cut it does nothing.
#   python3 split_ritual.py
import json, math, os, struct, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from demon_root import read

RES = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Resources")
HOUSE = json.load(open(RES + "/house.json"))
RX, RZ = HOUSE["ritualX"], HOUSE["ritualZ"]
LOW = next(r for r in HOUSE["rooms"] if r["name"] == "Cellar")["y"]
HOLE, SIDES, WEDGES = 1.25, 64, 8
RING = [(RX + HOLE * math.cos(2 * math.pi * i / SIDES), RZ + HOLE * math.sin(2 * math.pi * i / SIDES)) for i in range(SIDES)]


def half(poly, a, b, inside):
    """The part of a polygon on one side of the line a-b. A vertex is [x, y, z, nx, ny, nz, u, v]."""
    def side(p):
        s = (b[0] - a[0]) * (p[2] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])
        return s if inside else -s
    out = []
    for i, p in enumerate(poly):
        q = poly[(i + 1) % len(poly)]
        sp, sq = side(p), side(q)
        if sp >= 0: out.append(p)
        if (sp > 0 > sq) or (sp < 0 < sq): out.append(p + (q - p) * (sp / (sp - sq)))
    return out


def cut(tri):
    """A flat triangle split into what lies in the circle and what lies round it."""
    rest, outside = list(tri), []
    for i in range(SIDES):
        a, b = RING[i], RING[(i + 1) % SIDES]
        away = half(rest, a, b, False)
        if len(away) >= 3: outside.append(away)
        rest = half(rest, a, b, True)
        if len(rest) < 3: break
    return (rest if len(rest) >= 3 else None), outside


def split(d):
    """Returns (what stays, what goes with the plug), each a dict of material -> list of triangles."""
    P = d["pos"]
    V = np.hstack([d["pos"], d["nor"], d["uv"]]).astype("f8")
    # Loose things are moved whole: find which triangles hang together (they share a corner).
    parent = {}

    def find(k):
        while parent.setdefault(k, k) != k:
            parent[k] = parent[parent[k]]; k = parent[k]
        return k

    key = [tuple(np.round(p, 4)) for p in P]
    for _, t in d["subs"]:
        for a, b, c in t.reshape(-1, 3):
            for x, y in ((a, b), (b, c)): parent[find(key[x])] = find(key[y])
    members = {}
    for k in list(parent): members.setdefault(find(k), []).append(k)
    goes = set()
    for root, pts in members.items():
        a = np.array(pts); lo, hi = a.min(0), a.max(0); mid = (lo + hi) / 2
        flat = hi[1] - lo[1] < .002
        if not flat and hi[1] < LOW + 1.3 and max(hi[0] - lo[0], hi[2] - lo[2]) < 1.6 and math.hypot(mid[0] - RX, mid[2] - RZ) < HOLE:
            goes.add(root)
    keep, plug, loose = {}, {}, {}
    for name, t in d["subs"]:
        for tri in t.reshape(-1, 3):
            corners = [V[i].copy() for i in tri]
            if find(key[tri[0]]) in goes:
                loose.setdefault(find(key[tri[0]]), []).append((name, corners)); continue
            ys = [c[1] for c in corners]
            if max(ys) - min(ys) < .001 and abs(ys[0] - LOW) < .02:     # lying on the floor: cut along the circle
                inner, outer = cut(corners)
                for poly, into in [(inner, plug)] if inner else []:
                    for k in range(1, len(poly) - 1): into.setdefault(name, []).append([poly[0], poly[k], poly[k + 1]])
                for poly in outer:
                    for k in range(1, len(poly) - 1): keep.setdefault(name, []).append([poly[0], poly[k], poly[k + 1]])
            else:
                keep.setdefault(name, []).append(corners)
    return keep, plug, list(loose.values())


def write(path, subs):
    index, verts, out = {}, [], []
    for name, tris in subs.items():
        ids = []
        for tri in tris:
            a, b, c = tri
            if np.linalg.norm(np.cross(b[:3] - a[:3], c[:3] - a[:3])) < 1e-9: continue
            for v in tri:
                k = tuple(np.round(v, 5))
                if k not in index: index[k] = len(verts); verts.append(v)
                ids.append(index[k])
        if ids: out.append((name, np.array(ids, "<i4")))
    V = np.array(verts, "<f4")
    b = bytearray(b"DAM1") + struct.pack("<ii", len(V), len(out))
    b += V[:, 0:3].tobytes() + V[:, 3:6].tobytes() + V[:, 6:8].tobytes()
    for name, ids in out: b += struct.pack("<H", len(name)) + name.encode() + struct.pack("<i", ids.size) + ids.tobytes()
    b += struct.pack("<i", 0)
    open(path, "wb").write(b)
    return len(V), sum(i.size for _, i in out) // 3


def main():
    models = RES + "/Models/"
    # Already done: the floor has nothing left in the middle of the circle.
    if os.path.exists(models + "ritualfloor0.bytes") and not floor_in_middle(read(models + "cellar.bytes")):
        print("already cut"); return
    # Broken into wedges round the middle, so the floor gives way a piece at a time.
    wedges = [{} for _ in range(WEDGES)]

    def wedge(points):
        mid = np.mean([v[:3] for v in points], axis=0)
        return wedges[int((math.atan2(mid[2] - RZ, mid[0] - RX) / (2 * math.pi) % 1) * WEDGES) % WEDGES]

    for name in ("cellar", "cellardress"):
        keep, plug, loose = split(read(models + name + ".bytes"))
        print(name, write(models + name + ".bytes", keep))
        for m, tris in plug.items():
            for tri in tris: wedge(tri).setdefault(m, []).append(tri)
        for thing in loose:      # the chair and the rest go over the edge whole
            into = wedge([v for _, tri in thing for v in tri])
            for m, tri in thing: into.setdefault(m, []).append(tri)
    for i, w in enumerate(wedges):
        print("ritualfloor%d" % i, write(models + "ritualfloor%d.bytes" % i, w))


def floor_in_middle(d):
    """Is there floor under the very centre of the circle?"""
    for _, t in d["subs"]:
        for a, b, c in d["pos"][t].reshape(-1, 3, 3):
            if max(abs(a[1] - LOW), abs(b[1] - LOW), abs(c[1] - LOW)) > .02: continue
            s = [(q[0] - p[0]) * (RZ - p[2]) - (q[2] - p[2]) * (RX - p[0]) for p, q in ((a, b), (b, c), (c, a))]
            if min(s) > 0 or max(s) < 0: return True
    return False


if __name__ == "__main__":
    main()
