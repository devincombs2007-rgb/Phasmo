"""Draws frames of a .dam model so animation can be looked at: python3 preview.py out.png model clip[:t,t,..] [...]
Options: --view front|side|back|three  --size 300x420  --bright 1.4  (t is 0..1 through the clip)."""
import sys, os, json, subprocess, ctypes, numpy as np
from PIL import Image, ImageDraw
from dam import Dam, fk
HERE = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(HERE, "../../Assets/Resources"); MATS = json.load(open(RES + "/materials.json"))
_lib = None; _tex = {}

def lib():
    global _lib
    if _lib is None:
        so = "/tmp/phasmo_raster.so"
        if not os.path.exists(so) or os.path.getmtime(so) < os.path.getmtime(HERE + "/raster.c"): subprocess.check_call(["gcc", "-O2", "-shared", "-fPIC", HERE + "/raster.c", "-o", so, "-lm"])
        _lib = ctypes.CDLL(so)
    return _lib

def texture(name):
    if name in _tex: return _tex[name]
    m = MATS.get(name, {}); t = m.get("tex"); img = None
    for ext in (".png", ".jpg"):
        p = f"{RES}/Textures/{t}{ext}"
        if t and os.path.exists(p): img = Image.open(p).convert("RGBA"); break
    if img is None: img = Image.new("RGBA", (4, 4), tuple(int(255*c) for c in m.get("color", [.6, .6, .6])) + (255,))
    elif max(img.size) > 1024: img = img.resize((1024, 1024))
    a = np.ascontiguousarray(np.asarray(img)); _tex[name] = (a, int(bool(m.get("leaf")))); return _tex[name]

def skin(d, G):
    M = G @ d.bind; v = np.c_[d.pos, np.ones(len(d.pos))]; n = d.nor
    B = np.einsum("vk,vkij->vij", d.W, M[d.J])
    return np.einsum("vij,vj->vi", B, v)[:, :3], np.einsum("vij,vj->vi", B[:, :3, :3], n)

class Scene:
    """A camera looking at the origin. yaw 0 = from the front (model faces +z)."""
    def __init__(s, w=300, h=420, yaw=35, pitch=6, dist=4.2, at=(0, 1.0, 0), fov=30, bright=1.5, bg=(34, 38, 46)):
        s.w, s.h = w, h; y, p = np.radians(yaw), np.radians(pitch)
        eye = np.array(at) + dist*np.array([np.sin(y)*np.cos(p), np.sin(p), np.cos(y)*np.cos(p)])
        f = np.array(at) - eye; f = f/np.linalg.norm(f); r = np.cross([0, 1, 0], f); r /= np.linalg.norm(r); u = np.cross(f, r)
        s.cam = (eye, r, u, f); s.fl = h/2/np.tan(np.radians(fov)/2); s.bright = bright
        s.img = np.zeros((h, w, 3), np.uint8); s.img[:] = bg; s.z = np.full((h, w), 1e9, np.float32)
    def project(s, P):
        eye, r, u, f = s.cam; q = P - eye; x, y, z = q @ r, q @ u, q @ f; zz = np.maximum(z, 1e-3)
        return np.ascontiguousarray(np.c_[s.w/2 + x*s.fl/zz, s.h/2 - y*s.fl/zz, z], dtype=np.float32)
    def mesh(s, P, N, uv, tris, mat):
        tex, leaf = texture(mat); N = N/np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)
        key = np.array([.5, .7, .5]); key /= np.linalg.norm(key); rim = np.array([-.7, .3, -.6]); rim /= np.linalg.norm(rim)
        sh = np.ascontiguousarray((.35 + .75*np.abs(N @ key)*(N @ key > 0) + .35*np.maximum(N @ rim, 0))*s.bright, dtype=np.float32)
        p = s.project(P); uv = np.ascontiguousarray(uv, dtype=np.float32); tris = np.ascontiguousarray(tris, dtype=np.int32)
        fp = lambda a: a.ctypes.data_as(ctypes.c_void_p)
        lib().raster(fp(p), fp(uv), fp(sh), fp(tris), len(tris), fp(tex), tex.shape[1], tex.shape[0], leaf, fp(s.img), fp(s.z), s.w, s.h)
    def model(s, d, G=None, at=None):
        if d.bones and G is not None: P, N = skin(d, G)
        else: P, N = d.pos.astype(float), d.nor.astype(float)
        if at is not None: P = P @ at[:3, :3].T + at[:3, 3]; N = N @ at[:3, :3].T
        for mat, tris in d.subs: s.mesh(P, N, d.uv, tris, mat)
    def floor(s, step=.25, n=8, y=0.0, scroll=0.0):
        im = Image.fromarray(s.img); dr = ImageDraw.Draw(im)
        for i in range(-n, n+1):
            for a, b in (((i*step, y, -n*step), (i*step, y, n*step)), ((-n*step, y, i*step - scroll % step), (n*step, y, i*step - scroll % step))):
                q = s.project(np.array([a, b]))
                if q[:, 2].min() > .1: dr.line([tuple(q[0, :2]), tuple(q[1, :2])], fill=(70, 76, 88))
        s.img = np.asarray(im).copy()
    def image(s, label=None):
        im = Image.fromarray(s.img)
        if label: ImageDraw.Draw(im).text((6, 4), label, fill=(235, 230, 210))
        return im

def sheet(images, cols):
    w, h = images[0].size; rows = (len(images)+cols-1)//cols; out = Image.new("RGB", (w*cols, h*rows), (10, 10, 12))
    for i, im in enumerate(images): out.paste(im, ((i % cols)*w, (i//cols)*h))
    return out

def frame(d, clip, t):
    n, loop, keys = d.clips[clip]; f = t*(n if loop else n-1); a = int(f) % n if loop else min(n-1, int(f)); return fk(d, keys[a])

if __name__ == "__main__":
    args = sys.argv[1:]; opt = {"--view": "three", "--size": "260x380", "--bright": "1.5", "--dist": "4.6", "--at": "1.0"}
    for k in list(opt):
        if k in args: i = args.index(k); opt[k] = args[i+1]; del args[i:i+2]
    out, model = args[0], args[1]; d = Dam(f"{RES}/Models/{model}.bytes"); w, h = map(int, opt["--size"].split("x")); yaw = {"front": 0, "side": 90, "back": 180, "three": 35}[opt["--view"]]
    cells = []; cols = 1
    for spec in args[2:]:
        clip, _, ts = spec.partition(":"); ts = [float(v) for v in ts.split(",")] if ts else [i/8 for i in range(8)]; cols = max(cols, len(ts))
        for t in ts:
            sc = Scene(w, h, yaw, dist=float(opt["--dist"]), at=(0, float(opt["--at"]), 0), bright=float(opt["--bright"])); sc.floor(); sc.model(d, frame(d, clip, t)); cells.append(sc.image(f"{clip} {t:.2f}"))
    sheet(cells, cols).save(out)
