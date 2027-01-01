# Helpers for the true bodies (forms.py): paint skin by where it is on the body rather than where it is in the atlas,
# cut clothes from the body's own surface, hang props on bones, and write the finished thing.
import os, sys, math, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from spirit import *
from mathutils.bvhtree import BVHTree

def V(*a): return np.array(a, float)
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
LUM = np.array([.3, .55, .15])

# ---------------------------------------------------------------- the body
def load(who, shape=None, cut=()):
    """A Rocketbox body, subdivided and reshaped. cut drops material slots ("opacity" = its own hair)."""
    o, J, d = body(who); d += "/Textures"; pre = os.path.basename(glob.glob(d + "/*_head_color.tga")[0])[:-15]
    if cut:
        bm = bmesh.new(); bm.from_mesh(o.data); mats = [m.name for m in o.data.materials]
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if any(c in mats[f.material_index] for c in cut)], context="FACES"); bm.to_mesh(o.data); bm.free()
    subdivide(o, 1)
    # a stray vertex with no face and no bone would be left at floor height by reshape(), and leave the body hanging in the air
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS"); bm.to_mesh(o.data); bm.free()
    if shape: J = reshape(o, J, shape)
    return o, J, d + "/" + pre

def trim(o, J, material_, gone):
    """Takes off part of the avatar: faces of one material whose middle (from the head bone) gone() picks out."""
    bm = bmesh.new(); bm.from_mesh(o.data); mats = [m.name for m in o.data.materials]; h = at(J, "head")
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if material_ in mats[f.material_index] and gone(np.array(f.calc_center_median()) - h)], context="FACES"); bm.to_mesh(o.data); bm.free(); o.data.update()
def at(J, bone): return np.array(J[bone][1].to_translation())
def head(J, bone): return at(J, bone) - at(J, "head")

def verts(o):
    n = len(o.data.vertices); P = np.empty(n * 3, 'f4'); o.data.vertices.foreach_get("co", P); return P.reshape(-1, 3).astype(float)
def put(o, P): o.data.vertices.foreach_set("co", P.astype('f4').ravel()); o.data.update()
def normals(o):
    n = len(o.data.vertices); N = np.empty(n * 3, 'f4'); o.data.vertex_normals.foreach_get("vector", N); return N.reshape(-1, 3).astype(float)
def weights(o, *bones):
    """How much each vertex belongs to any of these bones (names may end in * for a prefix)."""
    names = [g.name for g in o.vertex_groups]
    want = {i for i, n in enumerate(names) if any(n == b or (b.endswith("*") and n.startswith(b[:-1])) for b in bones)}
    W = np.zeros(len(o.data.vertices))
    for v in o.data.vertices:
        for g in v.groups:
            if g.group in want: W[v.index] += g.weight
    return np.clip(W, 0, 1)

FACE = ("head", "jaw", "REye*", "LEye*", "M*", "R*Brow", "L*Brow", "RInnerEyebrow", "LInnerEyebrow", "ROuterEyebrow", "LOuterEyebrow", "RCheek", "LCheek", "RCaninus", "LCaninus", "RUpperlip", "LUpperlip", "RMasseter", "LMasseter", "RMouth*", "LMouth*")

def push(o, bone, delta, k=1.0):
    """Moves everything that follows a bone (a lip, a cheek, the jaw): the rig's own weights shape the expression."""
    names = [bone] if isinstance(bone, str) else bone; P = verts(o); W = weights(o, *names); put(o, P + W[:, None] * np.array(delta) * k)

def dent(o, J, centre, radius, delta=(0, 0, 0), swell=0.0, only=None):
    """A soft push about a point given from the head bone. swell moves along the surface normal."""
    P = verts(o); Q = P - at(J, "head"); g = np.exp(-(((Q - np.array(centre)) / np.array(radius)) ** 2).sum(1)); g[g < .01] = 0
    if only is not None: g = g * only
    P = P + g[:, None] * np.array(delta)
    if swell: P = P + g[:, None] * normals(o) * swell
    put(o, P)

def head_scale(J, k, wide=1.0):
    """reshape() entries that scale the whole head and face."""
    S = {"head": (k, k * wide)}
    for b in J:
        p = b
        while p and p != "head": p = J[p][0]
        if p: S[b] = (k, k * wide)
    return S

def relax(o, J, centre, radius, times=40, k=.7):
    """Skin grown over: smooths the surface inside a region given from the head bone."""
    P = verts(o); E = np.empty(len(o.data.edges) * 2, 'i4'); o.data.edges.foreach_get("vertices", E); E = E.reshape(-1, 2)
    g = np.clip(np.exp(-((((P - at(J, "head")) - np.array(centre)) / np.array(radius)) ** 4).sum(1)) * 1.3, 0, 1)
    deg = np.bincount(E.ravel(), minlength=len(P)).astype(float)
    for _ in range(times):
        S = np.zeros_like(P); np.add.at(S, E[:, 0], P[E[:, 1]]); np.add.at(S, E[:, 1], P[E[:, 0]]); P = P + (S / np.maximum(deg, 1)[:, None] - P) * (g * k)[:, None]
    put(o, P)

def crown(o, J, direction=(0, 0, 1), centre=(0, .04, .10), gap=0.0):
    """A point on the skull, out from its middle in a direction."""
    return hit(surface(o), at(J, "head") + np.array(centre), direction, gap, far=.16)

def chain(name, mat, pts, link=.046, r=.0045):
    """Iron links along a line, each turned a quarter from the last."""
    p = Part(name); pts = [V(*q) for q in pts]; seg = [np.linalg.norm(b - a) for a, b in zip(pts, pts[1:])]; L = sum(seg); step = link * .7
    def along(s):
        for a, b, l in zip(pts, pts[1:], seg):
            if s <= l: return a + (b - a) * (s / max(l, 1e-6))
            s -= l
        return pts[-1]
    for i in range(int(L / step)):
        c = along((i + .5) * step); d = along(min(L, (i + 1) * step)) - along(i * step); d = d / max(np.linalg.norm(d), 1e-6)
        u = np.cross(d, (0, 0, 1) if abs(d[2]) < .9 else (1, 0, 0)); u /= np.linalg.norm(u); side = u if i % 2 else np.cross(d, u)
        p.tube(mat, [c + d * math.cos(a) * link * .52 + side * math.sin(a) * link * .3 for a in np.linspace(0, 2 * math.pi, 11)], r, 5)
    return p.obj()

def cone(p, mat, base, tip, r, n=7, r2=.0004):
    """A spike from base to tip: claws, icicles, shards."""
    p.tube(mat, [tuple(base), tuple((np.array(base) + np.array(tip)) / 2), tuple(tip)], r, n, r2); return p

# ---------------------------------------------------------------- noise in space: no seams where the atlas is cut
def _hash(i, j, k, seed):
    h = (i * 73856093) ^ (j * 19349663) ^ (k * 83492791) ^ (seed * 2654435761); h &= 0xffffffff
    h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff; h ^= h >> 16; return h / 4294967295.0
def noise3(P, freq, seed):
    """Value noise, 0..1, at points (..., 3) in metres."""
    Q = P * freq; I = np.floor(Q).astype(np.int64); f = Q - I; f = f * f * (3 - 2 * f); out = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[..., 0] if dx else 1 - f[..., 0]) * (f[..., 1] if dy else 1 - f[..., 1]) * (f[..., 2] if dz else 1 - f[..., 2])
                out = out + w * _hash(I[..., 0] + dx, I[..., 1] + dy, I[..., 2] + dz, seed)
    return out
def fbm3(P, freq, seed, octaves=4):
    out = 0; amp = 1; tot = 0
    for o in range(octaves): out = out + amp * noise3(P, freq * 2 ** o, seed + o * 17); tot += amp; amp *= .55
    return out / tot
def cells(P, freq, seed):
    """Worley: distance to the nearest and second nearest scattered point. Their difference is a crack network."""
    Q = P * freq; I = np.floor(Q).astype(np.int64); f1 = np.full(P.shape[:-1], 9.0); f2 = f1.copy()
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            for dz in (-1, 0, 1):
                i, j, k = I[..., 0] + dx, I[..., 1] + dy, I[..., 2] + dz
                d = np.sqrt((Q[..., 0] - i - _hash(i, j, k, seed)) ** 2 + (Q[..., 1] - j - _hash(i, j, k, seed + 1)) ** 2 + (Q[..., 2] - k - _hash(i, j, k, seed + 2)) ** 2)
                m = d < f1; f2 = np.where(m, f1, np.minimum(f2, d)); f1 = np.where(m, d, f1)
    return f1, f2

# ---------------------------------------------------------------- painting
def posmap(o, mats, n, attrs):
    """For every texel of the faces with these materials: position, normal and the given per-vertex values there."""
    me = o.data; me.calc_loop_triangles(); nt = len(me.loop_triangles)
    L = np.empty(nt * 3, 'i4'); me.loop_triangles.foreach_get("loops", L); L = L.reshape(-1, 3)
    TV = np.empty(nt * 3, 'i4'); me.loop_triangles.foreach_get("vertices", TV); TV = TV.reshape(-1, 3)
    mi = np.empty(nt, 'i4'); me.loop_triangles.foreach_get("material_index", mi)
    uv = np.empty(len(me.loops) * 2, 'f4'); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    A = np.hstack([verts(o), normals(o)] + [a[:, None] for a in attrs]); out = np.zeros((n, n, A.shape[1]), 'f4'); mask = np.zeros((n, n), bool)
    names = [m.name for m in me.materials]
    for t in np.nonzero(np.isin(mi, [i for i, m in enumerate(names) if any(k in m for k in mats)]))[0]:
        p = uv[L[t]]; x = p[:, 0] * n - .5; y = (1 - p[:, 1]) * n - .5
        x0, x1 = int(math.floor(x.min())) - 1, int(math.ceil(x.max())) + 2; y0, y1 = int(math.floor(y.min())) - 1, int(math.ceil(y.max())) + 2
        if x1 - x0 > n // 2 or y1 - y0 > n // 2: continue
        gx, gy = np.meshgrid(np.arange(x0, x1), np.arange(y0, y1)); d = (y[1] - y[2]) * (x[0] - x[2]) + (x[2] - x[1]) * (y[0] - y[2])
        if abs(d) < 1e-9: continue
        a = ((y[1] - y[2]) * (gx - x[2]) + (x[2] - x[1]) * (gy - y[2])) / d; b = ((y[2] - y[0]) * (gx - x[2]) + (x[0] - x[2]) * (gy - y[2])) / d; c = 1 - a - b
        m = (a >= -.02) & (b >= -.02) & (c >= -.02)
        v = a[m][:, None] * A[TV[t, 0]] + b[m][:, None] * A[TV[t, 1]] + c[m][:, None] * A[TV[t, 2]]
        out[gy[m] % n, gx[m] % n] = v; mask[gy[m] % n, gx[m] % n] = True
    idx = ndi.distance_transform_edt(~mask, return_distances=False, return_indices=True); out = out[idx[0], idx[1]]
    return out[..., :3].astype(float), out[..., 3:6].astype(float), [out[..., 6 + i].astype(float) for i in range(len(attrs))]

class Paint:
    """One atlas being painted. c colour, h bumps (metres, roughly), r roughness; P and N where each texel is."""
    def __init__(s, o, J, src, part, mats, n=1024, **regions):
        load_ = lambda k: Image.open(f"{src}_{part}_{k}.tga").convert("RGB").resize((n, n), Image.LANCZOS)
        s.c = np.asarray(load_("color"), float) / 255; s.nor = np.asarray(load_("normal"), float) / 255
        spec = f"{src}_{part}_specular.tga"; s.spec = np.asarray(load_("specular"), float).mean(2) / 255 if os.path.exists(spec) else np.zeros((n, n))
        keys = list(regions); P, N, A = posmap(o, mats, n, [weights(o, *regions[k]) for k in keys])
        s.P = P; s.N = N; s.Q = P - at(J, "head"); s.J = J; s.n = n; s.w = dict(zip(keys, A)); s.h = np.zeros((n, n)); s.r = .68 - .4 * s.spec
        Y, X = np.mgrid[0:n, 0:n] / n; s.X, s.Y = X, Y
    # shapes
    def blob(s, c, r): return np.exp(-(((s.Q - np.array(c)) / np.array(r)) ** 2).sum(-1))
    def noise(s, f, seed, o=4): return fbm3(s.P, f, seed, o)
    def lum(s): return s.c @ LUM
    # paint
    def mix(s, col, k): k = np.clip(k, 0, 1)[..., None]; s.c = s.c * (1 - k) + np.array(col) * k
    def mul(s, col, k): k = np.clip(k, 0, 1)[..., None]; s.c = s.c * (1 - k + k * np.array(col))
    def dead(s, tone, seed, warm=.15, contrast=1.3, mottle=1.0, vein=1.0):
        """Drains a photographed skin: keeps every pore, loses the life."""
        l = s.lum(); hue = s.c / np.maximum(l, .02)[..., None]; base = ndi.gaussian_filter(l, s.n * .02); l = np.clip((np.clip(base * .82 + (l - base) * 2.0, 0, 1) - .45) * contrast + .42, 0, 1)
        s.c = l[..., None] * (np.array(tone) * (1 - warm) + hue * warm)
        m = smooth(.52, .72, s.noise(28, seed)) * mottle; s.mul((.72, .5, .72), m * .55)
        m = smooth(.55, .75, s.noise(45, seed + 5)) * mottle; s.mul((.86, .95, .70), m * .45)
        if vein: s.mix((.20, .22, .34), s.veins(30, seed + 9) * .55 * vein)
    def veins(s, f, seed):
        w = np.stack([fbm3(s.P, f * .9, seed + i, 3) for i in (1, 2, 3)], -1) - .5; a = fbm3(s.P + w * .05, f, seed, 3)
        return np.exp(-((a - .5) / .014) ** 2) * smooth(.35, .65, fbm3(s.P, f * .25, seed + 7, 2))
    def cracks(s, f, seed, width=.05):
        w = np.stack([fbm3(s.P, f, seed + i, 2) for i in (3, 4, 5)], -1) - .5; f1, f2 = cells(s.P + w * .6 / f, f, seed); return 1 - smooth(0, width * 2, f2 - f1)
    def creases(s, k=1.0, freq=70, seed=5):
        """Old skin: fine folds running mostly across, darker in the bottom of each."""
        w = np.stack([fbm3(s.P, 25, seed + i, 2) for i in (1, 2, 3)], -1) - .5; f1, f2 = cells((s.Q + w * .03) * np.array((1.0, 1.0, 3.2)), freq, seed)
        line = (1 - smooth(0, .11, f2 - f1)) * smooth(.3, .65, s.noise(30, seed + 4)) * (1 - s.eyeball()); s.h -= line * .0007 * k; s.mul((.62, .52, .50), line * .65 * k)
    def eyeball(s): return smooth(.056, .049, np.hypot(s.X - .263, s.Y - .931))
    def eyes(s, kind, iris=(.30, .33, .33)):
        """The eyeball atlas: white (no iris), black, milk (a ghost of an iris), pale (a pinprick pupil), red."""
        e = np.hypot(s.X - .263, s.Y - .931); ball = s.eyeball(); vv = (veins(s.n, 26, 5) * smooth(.022, .05, e))[..., None]
        if kind == "black": q = np.zeros((s.n, s.n, 3)) + np.array([.012, .008, .008])
        else:
            q = np.array({"white": (.74, .73, .68), "milk": (.52, .53, .47), "pale": (.70, .68, .56), "red": (.28, .03, .02)}[kind]) * (1 - .3 * smooth(.018, .052, e))[..., None]
            if kind == "milk": k = (smooth(.026, .018, e) * .45)[..., None]; q = q * (1 - k) + np.array(iris) * k; q = q * (1 - .93 * smooth(.0075, .0045, e))[..., None]
            if kind == "pale": q = q * (1 - .96 * smooth(.0062, .0040, e))[..., None]
            q = q * (1 - .75 * vv) + np.array([.34, .03, .02]) * .75 * vv
        s.c = s.c * (1 - ball[..., None]) + q * ball[..., None]; s.r = s.r * (1 - ball) + (.08 if kind != "milk" else .2) * ball
    def sockets(s, k=1.0, col=(.03, .008, .012), size=1.0):
        for side in ("REye", "LEye"):
            e = head(s.J, side) + V(0, .012, -.002); off = 1 - s.eyeball()
            s.mix(col, s.blob(e, (.017 * size, .03, .011 * size)) * .9 * k * off); s.mul((.40, .26, .32), s.blob(e + V(0, 0, -.006), (.030 * size, .04, .024 * size)) * .8 * k * off)
    def lips(s, col=(.06, .02, .03), k=.85):
        c = (head(s.J, "MUpperLip") + head(s.J, "MBottomLip")) / 2; s.mix(col, s.blob(c, (.027, .022, .010)) * 1.25 * k)
    def hollow(s, k=1.0):
        """Starved: dark under the cheekbones, at the temples, round the jaw."""
        for x in (-1, 1): s.mul((.5, .45, .48), s.blob((x * .045, .085, .038), (.018, .04, .026)) * .7 * k); s.mul((.6, .52, .55), s.blob((x * .068, .055, .115), (.016, .03, .03)) * .55 * k)
    def run(s, x, z0, length, width, col, k=.92, seed=1, front=True):
        """Something dribbling straight down from a point on the face."""
        wob = (noise3(s.Q, 55, seed) - .5) * .008 + (noise3(s.Q, 140, seed + 2) - .5) * .003; t = np.clip((z0 - s.Q[..., 2]) / length, 0, 1)
        m = np.exp(-((s.Q[..., 0] - x - wob) / (width * (1.15 - .55 * t))) ** 2) * smooth(z0 + .004, z0 - .002, s.Q[..., 2]) * smooth(1.0, .75, t)
        if front: m = m * smooth(.05, .075, s.Q[..., 1])
        m = m * (1 - s.eyeball()); s.mix(col, m * k); s.r = s.r * (1 - m) + .12 * m; s.h += m * .0006
    def tears(s, col=(.02, .012, .012), n=4, length=.12, seed=3, k=.92):
        r = random.Random(seed)
        for side in ("REye", "LEye"):
            e = head(s.J, side)
            for i in range(n): s.run(e[0] + r.uniform(-.014, .014), e[2] - .006, length * r.uniform(.45, 1.25), r.uniform(.0012, .0038), col, k, seed + i * 7 + (side == "LEye") * 31)
    def scalp(s):
        """Where hair grows: above the hairline and down the back of the head."""
        q = s.Q; line = head(s.J, "MMiddleEyebrow")[2] + .055
        return np.clip(smooth(line - .006, line + .012, q[..., 2]) + smooth(.045, .02, q[..., 1]) * smooth(.035, .075, q[..., 2]) + smooth(.062, .074, np.abs(q[..., 0])) * smooth(.085, .06, q[..., 1]) * smooth(.105, .12, q[..., 2]), 0, 1) * (1 - s.eyeball())
    def bald(s, seed=2):
        """Paints the hair out: skin the colour of the face, with pores."""
        face = s.blob((0, .10, .14), (.045, .04, .025)); tone = (s.c * face[..., None]).sum((0, 1)) / max(face.sum(), 1e-6)
        skin = tone * (1 + (s.noise(420, seed, 2) - .5)[..., None] * .13 + (s.noise(30, seed + 3) - .5)[..., None] * .14)
        k = s.scalp()[..., None]; s.c = s.c * (1 - k) + skin * k; s.nor = s.nor * (1 - k) + np.array([.5, .5, 1]) * k
    def save(s, name, up=1, smooth_=None, q=90, mask=False):
        """colour (optionally doubled, keeping the photograph's grain), normal with the painted bumps, roughness."""
        nor = s.nor.copy(); gx = ndi.sobel(s.h, 1) * s.n; gy = ndi.sobel(s.h, 0) * s.n; nor[..., 0] = np.clip(nor[..., 0] - gx * .22, 0, 1); nor[..., 1] = np.clip(nor[..., 1] + gy * .22, 0, 1)
        c = Image.fromarray((np.clip(s.c, 0, 1) * 255).astype('uint8'))
        if up > 1: c = c.resize((s.n * up,) * 2, Image.LANCZOS).filter(ImageFilter.UnsharpMask(1.6, 60, 1))
        tex(name, np.asarray(c, float) / 255, nor, None, q)
        if smooth_ is not None: MATS[name]["smooth"] = smooth_; ADD[name]["smooth"] = smooth_
        if mask:   # Unity's mask map: no metal, no occlusion, smoothness in alpha (wet eyes and lips glint in the torch)
            r = Image.fromarray((np.clip(1 - s.r, 0, .96) * 255).astype('uint8')).resize((s.n // 2,) * 2, Image.LANCZOS); w = Image.new("L", r.size, 255); z = Image.new("L", r.size, 0); Image.merge("RGBA", (z, w, z, r)).save(f"{TEX}/{name}_m.png", optimize=True)

# ---------------------------------------------------------------- flat materials and small textures
def flat(name, col, smooth_=.3, metal=0, glow=None, two=False):
    """A material that is just a colour (given as it should look, like the others in materials.json)."""
    d = dict(tex="", meters=1, metal=metal, color=list(col), smooth=smooth_)
    if glow: d["glow"] = list(glow)
    if two: d["two"] = 1
    MATS[name] = ADD[name] = d; return name
def grain(name, col, seed, n=512, kind="cloth", smooth_=.15, two=True, var=.35, meters=.35):
    """A tiling cloth / linen / wool / burlap texture of our own."""
    r = np.random.default_rng(seed); Y, X = np.mgrid[0:n, 0:n]
    t = lambda s, sd: np.asarray(Image.fromarray((np.tile(r.random((s, s)), (3, 3)) * 255).astype('uint8')).resize((3 * n, 3 * n), Image.BICUBIC), float)[n:2 * n, n:2 * n] / 255
    period = {"cloth": 4, "linen": 6, "burlap": 12, "wool": 8, "knit": 16}[kind]
    weave = .5 + .25 * np.sin(2 * math.pi * X / period + t(64, 1) * 5) * np.sin(2 * math.pi * Y / period + t(64, 2) * 5) + .25 * (t(n // 3, 3) - .5)
    if kind == "wool": weave = weave * .5 + t(n // 5, 4) * .5
    stain = smooth(.5, .8, t(7, 5) * .6 + t(23, 6) * .4)
    f = (1 - var / 2 + var * weave) * (1 - .45 * stain) * (.85 + .3 * t(12, 7))
    c = np.clip(np.array(col) * f[..., None], 0, 1)
    gx, gy = np.roll(weave, -1, 1) - np.roll(weave, 1, 1), np.roll(weave, -1, 0) - np.roll(weave, 1, 0); st_ = {"burlap": 1.4, "wool": 1.2, "knit": 1.6}.get(kind, .8)
    nor = np.dstack([.5 - gx * st_, .5 + gy * st_, np.ones((n, n))])
    tex(name, c, nor); MATS[name].update(smooth=smooth_, meters=meters); ADD[name].update(smooth=smooth_, meters=meters)
    if two: MATS[name]["two"] = 1; ADD[name]["two"] = 1
    return name
def leafmat(name, rgba, smooth_=.3):
    Image.fromarray((np.clip(rgba, 0, 1) * 255).astype('uint8'), "RGBA").save(f"{TEX}/{name}.png", optimize=True)
    MATS[name] = ADD[name] = dict(tex=name, meters=0, metal=0, color=[1, 1, 1], own=1, leaf=1, smooth=smooth_); return name

# ---------------------------------------------------------------- clothes and props
def boxuv(o, m=.35):
    me = o.data; uv = me.uv_layers.active.data
    for p in me.polygons:
        n = p.normal; a = max(range(3), key=lambda i: abs(n[i]))
        for li in p.loop_indices:
            c = me.vertices[me.loops[li].vertex_index].co; u, v = ((c.y, c.z), (c.x, c.z), (c.x, c.y))[a]; uv[li].uv = (u / m, v / m)

def shell(o, J, keep, mat, gap=.008, wrinkle=.005, tear=0.0, seed=0, name="cloth", hang=0.0, ragged=0.0):
    """A garment cut from the body's own surface and lifted off it, so it moves exactly as the body does.
    keep(P, W) picks vertices: P positions, W(*bones) weights. tear eats holes; ragged frays the edges."""
    q = o.copy(); q.data = o.data.copy(); q.name = name; bpy.context.collection.objects.link(q)
    P = verts(q); k = keep(P, lambda *b: weights(q, *b))
    if ragged: k = k & ~((fbm3(P, 40, seed + 3) > 1 - ragged) & (np.abs(fbm3(P, 14, seed + 4) - .5) < .2))
    bm = bmesh.new(); bm.from_mesh(q.data); bm.verts.ensure_lookup_table()
    T = fbm3(P, 22, seed + 1, 3); gone = [f for f in bm.faces if not all(k[v.index] for v in f.verts) or (tear and np.mean([T[v.index] for v in f.verts]) > 1 - tear)]
    bmesh.ops.delete(bm, geom=gone, context="FACES"); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS"); bm.to_mesh(q.data); bm.free(); q.data.update()
    P = verts(q); N = normals(q)
    # smooth the normals so folds of the body underneath do not crumple the cloth
    from scipy.spatial import cKDTree
    t = cKDTree(P); _, ix = t.query(P, k=min(12, len(P))); N = N[ix].mean(1); N /= np.maximum(np.linalg.norm(N, axis=1), 1e-6)[:, None]
    P = P + N * (gap + wrinkle * (fbm3(P, 24, seed + 2, 3) - .35) * 2.2)[:, None]
    if hang: P[:, 2] -= hang * smooth(.4, .8, fbm3(P, 16, seed + 6))
    put(q, P); q.data.materials.clear(); q.data.materials.append(material(mat)); [setattr(p, "use_smooth", True) for p in q.data.polygons]
    for p in q.data.polygons: p.material_index = 0
    boxuv(q, MATS[mat].get("meters") or .35); return q

def skirt(J, o, mat, top, bottom, r0, r1, seed, cols=72, rows=30, folds=14, depth=.05, tear=0.0, ragged=.1, y=None, trail=0.0, arc_=None):
    """A hanging length of cloth from a waist or shoulder line: pleated, torn at the hem. r0/r1 = (half width, half depth)."""
    r = random.Random(seed); ph = [r.uniform(0, 6.3) for _ in range(4)]; bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap"); cy = at(J, "Spine")[1] * .6 if y is None else y
    a0, a1 = arc_ or (0, 2 * math.pi); full = arc_ is None; n = cols if full else cols + 1; grid = []
    hem = [r.uniform(0, ragged) * (1 if r.random() < .65 else 2.6) for _ in range(n)]; hem = [(hem[i - 1] + 2 * hem[i] + hem[(i + 1) % n]) / 4 for i in range(n)]
    for j in range(rows + 1):
        v = j / rows; row = []
        for i in range(n):
            a = a0 + (a1 - a0) * i / cols; w = r0[0] + (r1[0] - r0[0]) * v ** 1.25; d = r0[1] + (r1[1] - r0[1]) * v ** 1.25
            f = 1 + depth * smooth(0, .35, v) / max(w, .05) * (math.sin(a * folds + ph[0] + math.sin(v * 4 + ph[2])) * .7 + math.sin(a * folds * .43 + ph[1]) * .6)
            z = top - (top - bottom - hem[i] * (top - bottom)) * v
            back = max(0, -math.sin(a)); row.append(bm.verts.new((math.cos(a) * w * f, cy + math.sin(a) * d * f - trail * back * v * v, max(.004, z))))
        grid.append(row)
    for j in range(rows):
        for i in range(cols):
            vs = (grid[j][i], grid[j][(i + 1) % n], grid[j + 1][(i + 1) % n], grid[j + 1][i])[::-1]
            f = bm.faces.new(vs); f.smooth = True
            for l in f.loops: jj = j if l.vert in (grid[j][i], grid[j][(i + 1) % n]) else j + 1; ii = i if l.vert in (grid[j][i], grid[j + 1][i]) else i + 1; l[uv].uv = (ii / cols * 2 * math.pi * (r0[0] + r1[0]) / 2 / (MATS[mat].get("meters") or .35), -jj / rows * (top - bottom) / (MATS[mat].get("meters") or .35))
    if tear:
        bm.faces.ensure_lookup_table(); C = np.array([list(f.calc_center_median()) for f in bm.faces]); T = fbm3(C, 11, seed + 9, 3); low = (top - C[:, 2]) / (top - bottom)
        bmesh.ops.delete(bm, geom=[f for f, t, l in zip(list(bm.faces), T, low) if t > 1 - tear * l], context="FACES")
    me = bpy.data.meshes.new("skirt"); bm.to_mesh(me); bm.free(); q = bpy.data.objects.new("skirt", me); bpy.context.collection.objects.link(q); me.materials.append(material(mat)); return q

def drape_weights(parts, o, J, upper=False):
    """Loose cloth follows the nearest bits of the body (never the arms unless asked)."""
    from scipy.spatial import cKDTree
    P = verts(o); names = [x.name for x in o.vertex_groups]
    bad = ("Finger", "Hand", "Forearm") + (() if upper else ("UpperArm",))
    keep = [b for b in names if b in J and not any(s in b for s in bad) and not b.startswith("hand") and not b.startswith("jaw")]
    keep = [b for b in keep if not (b.startswith("M") or "Eye" in b or "Cheek" in b or "Mouth" in b or "lip" in b or "Caninus" in b or "Masseter" in b)]
    W = np.stack([weights(o, b) for b in keep], 1); good = W.sum(1) > .7; tr = cKDTree(P[good]); WG = W[good]
    for q in parts:
        Q = verts(q); d, i = tr.query(Q, k=40); k = 1 / (d + .04) ** 2; w = (WG[i] * k[..., None]).sum(1) / k.sum(1)[:, None]
        gs = [q.vertex_groups.get(b) or q.vertex_groups.new(name=b) for b in keep]
        for a in range(len(Q)):
            top = np.argsort(-w[a])[:4]; tot = w[a, top].sum() or 1
            for b in top:
                if w[a, b] > .02: gs[b].add([a], float(w[a, b] / tot), "REPLACE")

def rigid(obj, bone):
    """Everything in this object goes with one bone."""
    g = obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone); g.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE"); return obj

def blend_weights(obj, fn):
    """fn(position) -> {bone: weight}, for chains, cords and anything that spans a joint."""
    for v in obj.data.vertices:
        for b, w in fn(np.array(v.co)).items():
            if w > 0: (obj.vertex_groups.get(b) or obj.vertex_groups.new(name=b)).add([v.index], float(w), "REPLACE")
    return obj

def surface(o):
    return BVHTree.FromPolygons([v.co.copy() for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])

def hit(bvh, frm, direction, gap=0.0, far=.135):
    """From inside, out to the skin: the outermost surface within reach, and the point gap beyond it."""
    d = Vector(direction).normalized(); o = Vector(frm); p = o.copy(); best = None
    for _ in range(8):
        q, n, _i, dist = bvh.ray_cast(p, d, far - (p - o).length)
        if q is None: break
        best = q.copy(); p = q + d * .0008
        if (p - o).length >= far: break
    return np.array((best if best is not None else o + d * .085) + d * gap)

def head_band(o, J, mat, axis, width, gap=.004, n=64, start=0, sweep=2 * math.pi, centre=(0, .055, .085), thick_n=4, jitter=.0, seed=0):
    """A strip of cloth bound round the head. axis 'y' = over the crown and under the chin, 'z' = round the brow."""
    bvh = surface(o); h = at(J, "head"); c = h + np.array(centre); r = random.Random(seed)
    p = Part("band"); pts = []
    for i in range(n + 1):
        a = start + sweep * i / n
        d = V(math.sin(a), 0, math.cos(a)) if axis == "y" else V(math.sin(a), math.cos(a), 0)
        side = V(0, 1, 0) if axis == "y" else V(0, 0, 1)
        row = []
        for j in range(thick_n + 1):
            s = (j / thick_n - .5) * width; q = hit(bvh, c + side * s, d, gap + r.uniform(0, jitter))
            row.append(q)
        pts.append(row)
    for i in range(n):
        for j in range(thick_n):
            p.quad(mat, pts[i][j], pts[i + 1][j], pts[i + 1][j + 1], pts[i][j + 1], uv=True)
    ob = p.obj(); return rigid(ob, "head")

def wisps(name, col, seed, per=30, smooth_=.25, n=512):
    """A hair card of our own: four columns of separate fine hairs that thin out to nothing, not a ribbon."""
    r = np.random.default_rng(seed); rgba = np.zeros((n, n, 4)); w = n // 4; y = np.linspace(0, 1, n)
    rgba[..., :3] = np.array(col)
    for c in range(4):
        for i in range(per):
            x0 = r.uniform(.08, .92) * w; bend = r.uniform(-.14, .14) * w; ph = r.uniform(0, 6.3); amp = r.uniform(1.0, 9.0); L = r.uniform(.45, 1.0); tone = r.uniform(.45, 1.35); th = r.uniform(.55, 1.25)
            x = x0 + bend * y * y + amp * np.sin(y * r.uniform(4, 13) + ph) * y; rows = np.nonzero(y < L)[0]
            for row in rows:
                half = th * (1 - .75 * (y[row] / L) ** 3); a, b = int(max(c * w + 1, c * w + x[row] - half)), int(min((c + 1) * w - 1, c * w + x[row] + half + 1.6))
                if b > a: rgba[row, a:b, :3] = np.clip(np.array(col) * tone, 0, 1); rgba[row, a:b, 3] = 1
    return leafmat(name, rgba, smooth_)

def hair(o, J, name, col, seed, n=170, length=.5, curtain=14, rad=(.080, .100, .115), crown=.198, y=.015, wet=.5, width=1.0, fine=False):
    """Long hair from the crown, in our own colour. fine: separate hairs of our own instead of the dyed card."""
    if fine: wisps(name, col, seed + 1, smooth_=wet)
    else:
        src = np.asarray(Image.open(f"{TEX}/ghost_hair.png").convert("RGBA"), float) / 255
        c = src.copy(); l = src[..., :3] @ LUM; c[..., :3] = np.clip(l[..., None] / max(l[src[..., 3] > .5].mean(), 1e-3) * np.array(col), 0, 1)
        leafmat(name, c, wet)
    h = J["head"][1].to_translation(); H = strands((0, h.y + y, h.z + crown), rad, n, seed, length, curtain, 5, surface_outside(o)); H.data.materials.clear(); H.data.materials.append(material(name))
    return H
def surface_outside(o): return shell_of(o)
def unveil(H, J, y=.045, z=.150):
    """Takes away whole locks that would fall in front of the face (given from the head bone)."""
    h = at(J, "head"); bm = bmesh.new(); bm.from_mesh(H.data); seen = set(); gone = []
    for f0 in bm.faces:
        if f0 in seen: continue
        island = [f0]; seen.add(f0)
        for f in island:
            for e in f.edges:
                for g in e.link_faces:
                    if g not in seen: seen.add(g); island.append(g)
        if any(v.co.y - h[1] > y and v.co.z - h[2] < z for f in island for v in f.verts): gone += island
    bmesh.ops.delete(bm, geom=gone, context="FACES"); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS"); bm.to_mesh(H.data); bm.free(); H.data.update(); return H

def hair_weights(H, J):
    """Near the crown it moves with the head; the ends hang from the neck and back."""
    hz = J["head"][1].to_translation().z
    def f(p):
        t = float(np.clip((hz + .02 - p[2]) / .35, 0, 1)); return {"head": 1 - t, "Neck": .4 * t, "Spine2": .6 * t}
    return blend_weights(H, f)

def opacity(o, J, src, name, tint, gain=1.0):
    """The avatar's own hair and lashes, dyed."""
    f = f"{src}_opacity_color.tga"
    if not os.path.exists(f): return
    im = np.asarray(Image.open(f).convert("RGBA").resize((512, 512), Image.LANCZOS), float) / 255
    l = im[..., :3] @ LUM; c = im.copy(); c[..., :3] = np.clip(l[..., None] * gain * np.array(tint), 0, 1); leafmat(name, c)

def dress(o, mats):
    """Swaps the avatar's materials for ours: mats = {"head": name, "body": name, "opacity": name}."""
    for i, m in enumerate(o.data.materials):
        for k, v in mats.items():
            if k in m.name: o.data.materials[i] = material(v); break

def finish(name, o, J, parts=()):
    """Joins, rigs, writes and animates."""
    parts = [p for p in parts if p is not None]
    for q in parts:
        if not q.data.uv_layers: q.data.uv_layers.new(name="UVMap")
        q.data.uv_layers.active.name = "UVMap"; [setattr(p, "use_smooth", p.use_smooth) for p in q.data.polygons]
    bpy.ops.object.select_all(action="DESELECT"); [q.select_set(True) for q in [o, *parts]]; bpy.context.view_layer.objects.active = o
    if parts: bpy.ops.object.join()
    o.name = name; P = verts(o); low = P[:, 2].min()
    a = attach(o, J)
    def rest(t): pass
    commit(); nv, nt = export(f"{RES}/Models/{name}.bytes", o, a, {"stand": (1, True, rest)})
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "../anim")); import bake; bake.bake(name)
    print("OUT", name, nv, nt, round(os.path.getsize(f"{RES}/Models/{name}.bytes") / 1e6, 2), "MB", "floor", round(float(low), 3), flush=True)

def claws(J, mat, length=.03, r=.0048, curl=.35, thumbs=True):
    """Long nails past the end of every finger, each moving with its last joint."""
    out = []
    for q in "LR":
        for f in ("01234" if thumbs else "1234"):
            a, b = (f"{q} Finger01", f"{q} Finger02") if f == "0" else (f"{q} Finger{f}1", f"{q} Finger{f}2")
            d = at(J, b) - at(J, a); d /= np.linalg.norm(d); tip = at(J, b) + d * .016
            p = Part("claw"); mid = tip + d * length * .5 + V(0, 0, -length * curl * .2); end = tip + d * length + V(0, 0, -length * curl)
            p.tube(mat, [tuple(tip - d * .006), tuple(mid), tuple(end)], r, 6, .0003); out.append(rigid(p.obj(), b))
    return out
