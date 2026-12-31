# The basketball: pebbled leather with the eight-panel seams, painted and bumped into its own textures, on a sphere
# (Models/basketball.bytes). Radius matches HideoutCourt.Radius. Run again after changing anything here.
import sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from PIL import Image
from scipy.spatial import cKDTree

W, H, R = 2048, 1024, .12

def textures():
    rng = np.random.default_rng(11)
    lon = (np.arange(W) + .5) / W * 2 * np.pi - np.pi; lat = np.pi / 2 - (np.arange(H) + .5) / H * np.pi
    lon, lat = np.meshgrid(lon, lat)
    d = np.stack([np.cos(lat) * np.sin(lon), np.sin(lat), np.cos(lat) * np.cos(lon)], -1)        # y up
    # seams: the two great circles, then a closed curve round each side that pinches in at the middle, the ")(" of a ball
    seam = np.minimum(np.abs(np.arcsin(np.clip(d[..., 0], -1, 1))), np.abs(np.arcsin(np.clip(d[..., 1], -1, 1))))
    theta = np.arccos(np.clip(np.abs(d[..., 0]), 0, 1)); phi = np.arctan2(d[..., 1], d[..., 2])
    side = np.abs(theta - np.radians(47 + 10 * np.cos(2 * phi)))
    seam = np.minimum(seam, side)
    # pebbles: rounded bumps packed evenly over the whole ball
    n = 15000; i = np.arange(n) + .5; y = 1 - 2 * i / n; a = i * 2.39996323
    pts = np.stack([np.sqrt(1 - y * y) * np.cos(a), y, np.sqrt(1 - y * y) * np.sin(a)], -1)
    pts += rng.normal(0, .004, pts.shape); pts /= np.linalg.norm(pts, axis=1, keepdims=True)
    near, which = cKDTree(pts).query(d.reshape(-1, 3), workers=2); near = near.reshape(H, W); which = which.reshape(H, W)
    spacing = math.sqrt(4 * math.pi / n)
    bump = np.sqrt(np.clip(1 - (near / (spacing * .56)) ** 2, 0, 1))
    half = .016; inside = np.clip((half + .004 - seam) / .006, 0, 1)                             # 1 in the channel
    edge = np.clip((seam - half) / .03, 0, 1)
    height = bump * .0007 * edge - inside * .0016 - (1 - edge) * .0004                           # metres
    # colour
    def noise(cells):
        g = rng.random((cells + 1, cells * 2 + 1)); g[:, -1] = g[:, 0]
        return np.array(Image.fromarray((g * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), float) / 255
    wear = noise(6) * .6 + noise(24) * .4
    leather = np.array([168, 76, 30], float) * (.80 + .26 * bump + .03 * rng.random(n)[which])[..., None] * (.90 + .20 * wear)[..., None]
    black = np.array([22, 17, 14], float)
    colour = leather * (1 - inside[..., None]) + black * inside[..., None]
    # normal map (green up), from the slope of the height along the ball
    du = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) / (2 * (2 * np.pi / W) * R * np.maximum(np.cos(lat), .06))
    dv = (np.roll(height, 1, 0) - np.roll(height, -1, 0)) / (2 * (np.pi / H) * R); dv[0] = dv[-1] = 0
    nm = np.stack([-du, -dv, np.ones_like(du)], -1); nm /= np.linalg.norm(nm, axis=-1, keepdims=True)
    out = RES + "/Textures/"
    Image.fromarray(np.clip(colour, 0, 255).astype(np.uint8)).save(out + "basketball.jpg", quality=92)
    Image.fromarray(((nm * .5 + .5) * 255).astype(np.uint8)).save(out + "basketball_n.jpg", quality=93)

def sphere(nu=72, nv=36):
    p = Part("basketball"); t = bmesh.new(); layer = t.loops.layers.uv.new(p.uv.name)
    def point(i, j):
        lon = i / nu * 2 * math.pi - math.pi; lat = j / nv * math.pi - math.pi / 2
        return (math.cos(lat) * math.sin(lon) * R, -math.cos(lat) * math.cos(lon) * R, math.sin(lat) * R)     # Blender z up
    verts = {}
    def v(i, j):
        key = (0, j) if j in (0, nv) else (i % nu, j)
        if key not in verts: verts[key] = t.verts.new(point(*key))
        return verts[key]
    for j in range(nv):
        for i in range(nu):
            c = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
            if j == 0: c = [(i, 0), (i + 1, 1), (i, 1)]
            if j == nv - 1: c = [(i, j), (i + 1, j), (i, nv)]
            f = t.faces.new([v(*q) for q in c])
            for loop, (a, b) in zip(f.loops, c): loop[layer].uv = (a / nu, b / nv)
    p._add(t, "basketball", Matrix(), smooth=True, uv="keep")
    return p.obj()

if __name__ == "__main__":
    textures(); reset()
    print("OUT basketball", export(RES + "/Models/basketball.bytes", sphere()))
