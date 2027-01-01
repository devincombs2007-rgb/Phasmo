# More true bodies (see forms.py for the pipeline): Winter Widow, Echo, Visitor, Burned.
# usage: python3 forms2.py winter_widow echo ...   Writes Models/true_<name>.bytes, its textures and materials, and bakes its clips.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from formkit import *
from spirit import gaunt
from forms import HANDS, NECK, ARMS, TORSO, LEGS, FEET, both, teeth_of

# ------------------------------------------------------------------ small things that grow on a body
def grow(src, picks, mat, shape, name="growth"):
    """Little shapes planted at vertices of src, each moving with whatever that vertex moves with.
    shape(part, index, point, normal) adds the geometry."""
    P = verts(src); N = normals(src); names = [g.name for g in src.vertex_groups]
    p = Part(name); spans = []
    for i, v in enumerate(picks):
        a = len(p.bm.verts); shape(p, i, P[v], N[v])
        spans.append((a, len(p.bm.verts), [(names[g.group], g.weight) for g in src.data.vertices[v].groups if g.weight > .02]))
    o = p.obj()
    for a, b, ws in spans:
        for n, w in ws: (o.vertex_groups.get(n) or o.vertex_groups.new(name=n)).add(list(range(a, b)), float(w), "REPLACE")
    return o

def scatter(src, mask, count, seed, apart=0.0):
    """Vertex indices picked at random where mask holds, no two closer than apart."""
    P = verts(src); ids = list(np.nonzero(mask)[0]); random.Random(seed).shuffle(ids); out = []
    for i in ids:
        if len(out) >= count: break
        if not apart or all(np.linalg.norm(P[i] - P[j]) > apart for j in out): out.append(i)
    return out

def rim(o):
    """True for the vertices on a torn or cut edge."""
    bm = bmesh.new(); bm.from_mesh(o.data); k = np.array([v.is_boundary for v in bm.verts]); bm.free(); return k

def drifts(src, picks, mat, seed, lo=.005, hi=.010, name="drift"):
    """Clumps of snow lying on a surface: soft flattened lumps, a few to a place."""
    rnd = random.Random(seed)
    def one(p, i, at_, n):
        n = Vector(n).normalized(); u = n.orthogonal().normalized(); w = n.cross(u)
        for k in range(rnd.randint(2, 4)):
            R = rnd.uniform(lo, hi); c = Vector(at_) + u * rnd.uniform(-hi, hi) * 1.2 + w * rnd.uniform(-hi, hi) * 1.2 - n * R * .10
            turn = rnd.uniform(0, 1); tip = c + n * R * .34
            ring = [c + (u * math.cos(a) + w * math.sin(a)) * R * rnd.uniform(.75, 1.25) - n * R * .06 for a in [2 * math.pi * (j + turn) / 6 for j in range(6)]]
            mid = [c.lerp(q, .62) + n * R * .24 for q in ring]
            for j in range(6):
                jj = (j + 1) % 6; p.quad(mat, ring[j], ring[jj], mid[jj], mid[j]); p.quad(mat, mid[j], mid[jj], tip, tip.lerp(mid[j], .02))
    o_ = grow(src, picks, mat, one, name)
    bm = bmesh.new(); bm.from_mesh(o_.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0004); bm.to_mesh(o_.data); bm.free(); [setattr(f, "use_smooth", True) for f in o_.data.polygons]; return o_

def icicles(src, picks, mat, seed, lo=.015, hi=.06, r=.0036, name="ice"):
    rnd = random.Random(seed)
    def one(p, i, at_, n):
        L = rnd.uniform(lo, hi) * (1 if rnd.random() < .8 else 1.7); w = r * rnd.uniform(.6, 1.35)
        top = Vector(at_) + Vector((0, 0, .004)); side = Vector((rnd.uniform(-.004, .004), rnd.uniform(-.004, .004), 0))
        p.tube(mat, [top, top + side * .4 + Vector((0, 0, -L * .45)), top + side + Vector((0, 0, -L))], w, 5, r2=.0002)
    return grow(src, picks, mat, one, name)

# ------------------------------------------------------------------ Winter Widow: she sat up for him with the door wide open
def winter_widow():
    o, J, src = load("Female_Adult_04", {**both("UpperArm", (1.02, .84)), **both("Forearm", (1.05, .80)), "Neck": (1.14, .80), "handL": (1.14, .86), "handR": (1.14, .86), "Spine": (1, .90), "Spine1": (1, .90)}, cut=("opacity",))
    sculpt(o, J, gaunt(1.15, 1.1))
    push(o, "MBottomLip", (0, 0, -.004)); push(o, "jaw", (0, -.001, -.004)); push(o, "LMouthCorner", (0, 0, -.003)); push(o, "RMouthCorner", (0, 0, -.003))
    H = Paint(o, J, src, "head", ["head"]); H.bald(303); H.dead((.72, .84, 1.0), 301, warm=.05, contrast=1.15, mottle=.7, vein=.9)
    H.mix((.05, .045, .05), H.scalp() * .92)
    H.sockets(.9, (.05, .05, .13)); H.hollow(.9); H.lips((.09, .09, .22), 1.0)
    # the cold has taken the nose, the ears and the high cheeks
    nose = H.blob(head(J, "MNose") + V(0, .012, -.004), (.016, .016, .014)); H.mix((.10, .04, .10), nose * .85)
    for x in (-1, 1):
        H.mix((.16, .06, .14), H.blob((x * .050, .085, .055), (.016, .03, .012)) * .55 * smooth(.35, .7, H.noise(120, 304)))
        H.mix((.09, .04, .11), H.blob((x * .078, .01, .075), (.014, .03, .035)) * .8)
    H.eyes("milk", iris=(.50, .60, .72))
    # frozen tears, then rime: heaviest on the brows, the lashes, the lips and the tip of the nose
    rt = random.Random(305)
    for side_ in ("REye", "LEye"):
        e = head(J, side_)
        for i in range(4): H.run(e[0] + rt.uniform(-.013, .013), e[2] - .006, rt.uniform(.025, .085), rt.uniform(.0007, .0015), (.72, .82, .95), .68, 305 + i * 7 + (side_ == "LEye") * 31)
    brow = H.blob((0, .11, .103), (.06, .03, .008)); lash = H.blob(head(J, "REye") + V(0, .016, .008), (.018, .02, .0045)) + H.blob(head(J, "LEye") + V(0, .016, .008), (.018, .02, .0045))
    lipm = H.blob((head(J, "MUpperLip") + head(J, "MBottomLip")) / 2 + V(0, .004, .006), (.022, .02, .006))
    speck = smooth(.56, .70, H.noise(420, 306, 2)); patch = smooth(.46, .68, H.noise(34, 307))
    rime = np.clip((brow + lash * .9 + lipm * .55 + nose * .5) * (.35 + speck) + speck * patch * .28 + smooth(.35, .9, H.N[..., 2]) * speck * .35, 0, 1) * (1 - H.eyeball())
    H.mix((.86, .91, .98), rime * .9); H.r = np.clip(H.r * (1 - rime) + .22 * rime, 0, 1); H.h += rime * H.noise(500, 308, 2) * .0007
    H.save("true_winter_widow_head", up=2, mask=True)
    B = Paint(o, J, src, "body", ["body"], skin=HANDS + NECK, hands=HANDS)
    cloth = B.c.copy(); B.dead((.72, .82, 1.0), 310, warm=.05, mottle=.8); skin = B.c.copy()
    dress_ = np.clip((cloth @ LUM) * .14 + .018, 0, 1)[..., None] * np.array((.92, .95, 1.08))
    flecks = smooth(.62, .74, B.noise(300, 311, 2)) * (smooth(.2, .9, B.N[..., 2]) * .8 + smooth(.55, .75, B.noise(9, 312)) * .35)
    dress_ = dress_ + (np.array((.72, .77, .86)) - dress_) * np.clip(flecks, 0, 1)[..., None]
    k = smooth(.4, .6, B.w["skin"])[..., None]; B.c = dress_ * (1 - k) + skin * k; B.r = np.where(k[..., 0] > .5, .5, .88)
    # frostbite: the fingers go blue, then black, from the tips back
    tip = np.zeros(B.Q.shape[:-1])
    for side in "RL":
        for f in "01234":
            end = at(J, f"{side} Finger{f}2"); base = at(J, f"{side} Finger{f}1") if f != "0" else at(J, f"{side} Finger01")
            d = end - base; d /= max(np.linalg.norm(d), 1e-6); far = end + d * .016
            tip = np.maximum(tip, smooth(.062, .022, np.linalg.norm(B.P - far, axis=-1)))
    B.mix((.17, .07, .17), smooth(.05, .5, tip) * .8 * k[..., 0]); B.mix((.022, .012, .020), smooth(.45, .95, tip) * .96 * k[..., 0])
    B.mix((.86, .91, .98), smooth(.62, .76, B.noise(380, 313, 2)) * k[..., 0] * .45)
    B.save("true_winter_widow_body", smooth_=.35)
    grain("true_winter_widow_wool", (.050, .052, .064), 314, kind="wool", var=.5)
    grain("true_winter_widow_shawl", (.165, .175, .205), 315, kind="knit", var=.6, meters=.22)
    grain("true_winter_widow_snow", (.74, .79, .88), 316, kind="wool", var=.22, meters=.05, smooth_=.38)
    flat("true_winter_widow_ice", (.62, .76, .90), .94, two=True)
    flat("true_winter_widow_iron", (.055, .05, .048), .45, .7)
    flat("true_winter_widow_glass", (.30, .36, .40), .9)
    dress(o, {"head": "true_winter_widow_head", "body": "true_winter_widow_body"})
    H_ = hair(o, J, "true_winter_widow_hair", (.17, .165, .18), 317, n=120, length=.34, curtain=4, wet=.55, crown=.185, rad=(.078, .096, .108))

    # the shawl, over her head and shoulders
    Q = verts(o) - at(J, "head"); P0 = verts(o); N0 = normals(o); sp2 = at(J, "Spine2")[2]
    face = (Q[:, 1] > .030) & (Q[:, 2] > -.075) & (Q[:, 2] < .150 - 2.2 * Q[:, 0] ** 2) & (np.abs(Q[:, 0]) < .072)
    def over(P, W):
        upper = W(*FACE, "Neck", "Spine2", "Spine1", "L Clavicle", "R Clavicle", "L UpperArm", "R UpperArm") > .5
        return upper & ~face & (P[:, 2] > sp2 - .045 - .06 * smooth(.0, -.08, P[:, 1])) & (np.abs(P[:, 0]) < .255)
    shawl = shell(o, J, over, "true_winter_widow_shawl", gap=.019, wrinkle=.010, seed=318, name="shawl", ragged=.10)
    back = skirt(J, o, "true_winter_widow_shawl", at(J, "Neck")[2] - .05, at(J, "Spine")[2] - .03, (.185, .135), (.235, .175), 319, cols=48, rows=20, folds=11, depth=.022, ragged=.20, arc_=(math.pi * .93, math.pi * 2.07))
    # her long black dress
    gown = skirt(J, o, "true_winter_widow_wool", at(J, "Spine")[2] + .045, .055, (.128, .108), (.27, .24), 320, cols=80, rows=34, folds=13, depth=.045, tear=.12, ragged=.07, trail=.05)
    drape_weights([gown], o, J); drape_weights([back], o, J)
    sleeves = shell(o, J, lambda P, W: W(*ARMS) > .6, "true_winter_widow_wool", gap=.007, wrinkle=.008, seed=323, name="sleeves", ragged=.22)
    # snow lying on her, wherever it could settle, and caked round the hem
    S_ = verts(shawl); Ns_ = normals(shawl)
    by_face = (S_[:, 1] > at(J, "head")[1] + .02) & (S_[:, 2] < at(J, "head")[2] + .175) & (S_[:, 2] > at(J, "head")[2] - .06)
    snow = drifts(shawl, scatter(shawl, (Ns_[:, 2] > .50) & ~by_face & (fbm3(S_, 14, 321, 3) > .44), 190, 322, .012), "true_winter_widow_snow", 323, .0045, .0095, "snow")
    G_ = verts(gown); hem = drifts(gown, scatter(gown, G_[:, 2] < .075 + .11 * fbm3(G_, 13, 334, 3), 190, 332, .012), "true_winter_widow_snow", 333, .005, .011, "hem")
    # icicles from the edges of the shawl, the sleeves, the dress and her chin
    S = verts(shawl); edge = rim(shawl) & ~((S[:, 2] > at(J, "head")[2] + .03) & (S[:, 1] > at(J, "head")[1] + .02))
    ice1 = icicles(shawl, scatter(shawl, edge & (S[:, 2] < at(J, "head")[2] - .03), 70, 324, .016), "true_winter_widow_ice", 325, .018, .065)
    B_ = verts(back); ice2 = icicles(back, scatter(back, B_[:, 2] < B_[:, 2].min() + .10, 26, 326, .022), "true_winter_widow_ice", 327, .02, .075)
    Ns = normals(sleeves); ice3 = icicles(sleeves, scatter(sleeves, Ns[:, 2] < -.55, 44, 328, .022), "true_winter_widow_ice", 329, .012, .045, .0028)
    chin = (Q[:, 1] > .075) & (np.abs(Q[:, 0]) < .022) & (Q[:, 2] > -.045) & (Q[:, 2] < -.012) & (N0[:, 2] < -.35)
    ice4 = icicles(o, scatter(o, chin, 7, 330, .007), "true_winter_widow_ice", 331, .010, .030, .0022)
    # the lamp she held up for him, long since out
    hand = at(J, "R Finger2"); d = at(J, "R Finger2") - at(J, "handR"); d /= np.linalg.norm(d)
    u = np.cross(d, (0, 1, 0)); u /= np.linalg.norm(u); w = np.cross(d, u)
    L = Part("lamp"); I = "true_winter_widow_iron"; c = lambda a, b=0.0, e=0.0: Vector(hand + d * a + u * b + w * e)
    L.tube(I, [c(.012, -.045), c(-.012, -.028), c(-.018, 0), c(-.012, .028), c(.012, .045), c(.052, .038)], .0032, 6)
    L.tube(I, [c(.012, -.045), c(.052, -.038)], .0032, 6)
    L.tube(I, [c(.050), c(.066), c(.082)], .012, 14, r2=.050); L.tube(I, [c(.080), c(.090)], .052, 14)
    L.tube("true_winter_widow_glass", [c(.090), c(.125), c(.160), c(.185)], .034, 14)
    for k_ in range(4):
        a = math.pi / 4 + k_ * math.pi / 2; L.tube(I, [c(.088, .043 * math.cos(a), .043 * math.sin(a)), c(.188, .043 * math.cos(a), .043 * math.sin(a))], .0028, 5)
    L.tube(I, [c(.184), c(.197)], .050, 14); L.tube(I, [c(.197), c(.222)], .046, 14, r2=.040)
    lamp = rigid(L.obj(), "handR")
    finish("true_winter_widow", o, J, [H_, shawl, back, gown, hem, snow, sleeves, ice1, ice2, ice3, ice4, lamp])

# ------------------------------------------------------------------ Echo: nothing of its own, only what it has heard
def bare_paint(B):
    """Paints the avatar's trunks out: skin carried over from round about."""
    c = B.c; cloth = (c @ LUM < .16) | (c[..., 2] > c[..., 0] * .92)
    cloth = ndi.binary_dilation(cloth, iterations=10)
    fill = ndi.gaussian_filter(np.where(cloth[..., None], 0, c), (24, 24, 0)) / np.maximum(ndi.gaussian_filter((~cloth).astype(float), 24), .02)[..., None]
    fill = np.where(fill.max(2, keepdims=True) > .1, fill, np.array([.62, .47, .38]))
    fill = fill * (1 + (B.noise(240, 5, 3) - .5)[..., None] * .22)
    B.c = np.where(cloth[..., None], fill, c); B.nor = np.where(cloth[..., None], np.array([.5, .5, 1.0]), B.nor)

def mouth(o, J, bvh, inside, facing, up, w, h, seed, name):
    """A second mouth, open, grown on the skin: lips, the dark behind them, and small flat teeth."""
    n = Vector(facing).normalized(); up = Vector(up); up = (up - n * up.dot(n)).normalized(); right = up.cross(n)
    c = Vector(inside); rnd = random.Random(seed)
    def skin(a, k, gap):
        q = c + right * (math.cos(a) * w * k) + up * (math.sin(a) * h * k * (1 + .14 * math.sin(a * 3 + seed)))
        return Vector(hit(bvh, q, n, gap, .16))
    centre = Vector(hit(bvh, c, n, 0, .16)); P = verts(o); i = int(np.argmin(((P - np.array(centre)) ** 2).sum(1)))
    def build(p, _i, _at, _n):
        N = 28
        ring = lambda k, gap: [skin(2 * math.pi * j / N, k, gap) for j in range(N)]
        outer, mid, core = ring(1.0, .0016), ring(.62, .0019), ring(.28, .0019); deep = Vector(hit(bvh, c, n, .0019, .16))
        for j in range(N):
            k = (j + 1) % N
            p.quad("true_echo_gum", outer[j], outer[k], mid[k], mid[j]); p.quad("true_echo_dark", mid[j], mid[k], core[k], core[j])
            p.quad("true_echo_dark", core[j], core[k], deep, deep + (core[j] - deep) * .01)
        for side, k_, r_ in (("upper", 1.07, .0052), ("lower", 1.08, .0062)):
            a0, a1 = (0, math.pi) if side == "upper" else (math.pi, 2 * math.pi)
            pts = [skin(a0 + (a1 - a0) * j / 18, k_ + rnd.uniform(-.025, .025), .0004 + .0012 * math.sin(math.pi * j / 18)) for j in range(19)]
            r_ *= min(1.0, h / .022) * .92
            p.tube("true_echo_lip", pts[:10], r_ * .15, 10, r2=r_); p.tube("true_echo_lip", pts[9:], r_, 10, r2=r_ * .15)
        for a0 in (0, math.pi):   # small crowded human teeth, from the top and the bottom, no two alike
            count = 9
            for t in range(count):
                if rnd.random() < .08: continue
                a = a0 + math.pi * (.10 + .80 * (t + rnd.uniform(-.22, .22) + .5) / count)
                base = skin(a, .94, .0022); tip = skin(a, rnd.uniform(.54, .74), .0042); th = min(w, .040) * rnd.uniform(.062, .088)
                p.tube("true_echo_tooth", [base, base.lerp(tip, .45), base.lerp(tip, .85), tip], th * .8, 7, r2=th * .95)
                p.tube("true_echo_tooth", [tip, tip + (tip - base) * .10], th * .95, 7, r2=th * .25)
    return grow(o, [i], "true_echo_dark", build, name)

def puckered(S, centre, facing, up, w, h, seed):
    """Creases running into the edge of a mouth, and the flush of skin that has only just opened."""
    n = np.array(facing, float); n /= np.linalg.norm(n); u = np.array(up, float); u = u - n * (u @ n); u /= np.linalg.norm(u); r = np.cross(u, n)
    D = S.P - centre; x = D @ r / w; y = D @ u / h; rad = np.sqrt(x * x + y * y); a = np.arctan2(y, x); near = smooth(2.2, 1.35, rad) * smooth(.95, 1.15, rad) * smooth(.06, .02, np.abs(D @ n))
    lines = np.abs(np.sin(a * 13 + 5 * S.noise(70, seed) + rad * 2)) ** 9
    S.mul((.55, .34, .34), lines * near * .8); S.h -= lines * near * .0012
    S.mix((.30, .075, .08), smooth(1.55, 1.05, rad + .35 * (S.noise(120, seed + 1) - .5)) * smooth(.06, .02, np.abs(D @ n)) * .7)

def echo():
    o, J, src = load("Sports_Male_01", {**both("UpperArm", (1.10, .72)), **both("Forearm", (1.16, .68)), **both("Thigh", (1.02, .74)), **both("Calf", (1.04, .68)),
                                        "handL": (1.18, .82), "handR": (1.18, .82), "Neck": (1.32, .80), "Spine": (1.02, .80), "Spine1": (1.03, .80), "Spine2": (1.03, .88), "hips": (1, .86)})
    sculpt(o, J, gaunt(1.3, 1.5))
    # the eyes are shut for good: lids drawn together, the hollows filled over, the nose worn away
    for s_ in "RL": push(o, f"{s_}EyeBlinkTop", (0, 0, -.0095)); push(o, f"{s_}EyeBlinkBottom", (0, 0, .0025))
    for x in (-1, 1): dent(o, J, (x * .030, .093, .092), (.022, .030, .018), (0, .007, 0))
    dent(o, J, (0, .128, .058), (.018, .030, .030), (0, -.017, 0))
    push(o, "jaw", (0, -.002, -.010)); push(o, "MBottomLip", (0, 0, -.006))
    H = Paint(o, J, src, "head", ["head"]); H.bald(401); H.dead((.90, .87, .82), 402, warm=.07, contrast=1.1, vein=1.5)
    for s_ in "RL":   # a healed seam where each eye was
        e = head(J, f"{s_}Eye") + V(0, .016, -.003)
        skin_ = (H.c * H.blob((0, .11, .135), (.04, .04, .018))[..., None]).sum((0, 1)) / max(H.blob((0, .11, .135), (.04, .04, .018)).sum(), 1e-6)
        H.mix(skin_, np.clip(H.blob(e, (.019, .03, .011)) * 1.6, 0, 1))
        line = np.exp(-((H.Q[..., 2] - e[2] + .10 * np.abs(H.Q[..., 0] - e[0])) / .0017) ** 2) * smooth(.022, .012, np.abs(H.Q[..., 0] - e[0])) * smooth(.05, .075, H.Q[..., 1])
        H.mix((.20, .07, .08), line * .85); H.h -= line * .0012
        for k_ in range(5):
            x = e[0] + (k_ - 2) * .0062
            stitch = np.exp(-((H.Q[..., 0] - x) / .0009) ** 2) * smooth(.006, .002, np.abs(H.Q[..., 2] - e[2])) * smooth(.05, .075, H.Q[..., 1])
            H.mix((.12, .05, .06), stitch * .55)
    m = (head(J, "MUpperLip") + head(J, "MBottomLip")) / 2 + V(0, -.010, -.006)
    H.mix((.025, .004, .006), H.blob(m, (.017, .045, .017)) * 1.4); H.lips((.22, .05, .07), .9); H.mul((.72, .45, .48), H.blob(m, (.045, .05, .034)) * .75)
    H.run(.012, m[2] - .012, .07, .0028, (.10, .01, .012), .9, 403); H.run(-.018, m[2] - .010, .05, .0018, (.10, .01, .012), .85, 404)

    h0 = at(J, "head"); bvh = surface(o); neck = at(J, "Neck"); s2 = at(J, "Spine2"); sp = at(J, "Spine"); arm = at(J, "L UpperArm")
    spots = [  # inside point, facing, up, half width, half height
        (h0 + V(0, .030, .142), (0, 1, .22), (0, 0, 1), .030, .013),                     # across the forehead
        (h0 + V(.035, .045, .050), (1, .42, 0), (0, -.3, 1), .012, .021),                # on the cheek
        (V(0, neck[1], neck[2] + .028), (0, 1, 0), (0, 0, 1), .017, .034),               # down the throat
        (V(-.012, s2[1], s2[2] + .055), (-.08, 1, 0), (.18, 0, 1), .058, .030),          # the chest
        (V(.028, sp[1] + .01, sp[2] + .085), (.12, 1, 0), (-.3, 0, 1), .034, .056),      # the belly
        (arm + V(.035, .0, -.01), (-.35, .45, .85), (.6, .1, .8), .026, .016),           # the shoulder
    ]
    for inside, facing, up, w, hh in spots[:3]:   # the skin drawn up and puckered round the new ones
        puckered(H, hit(bvh, inside, facing, 0, .16), facing, up, w, hh, 430)
    H.save("true_echo_head", up=2, mask=True)
    B = Paint(o, J, src, "body", ["body"], hands=HANDS); bare_paint(B); B.dead((.90, .86, .82), 405, warm=.08, contrast=1.15, vein=1.6)
    for inside, facing, up, w, hh in spots:
        c = hit(bvh, inside, facing, 0, .16); d = np.linalg.norm((B.P - c) / np.array((w * 1.7, max(w, hh) * 1.5, hh * 1.8)), axis=-1)
        d2 = np.linalg.norm(B.P - c, axis=-1)
        B.mul((.66, .34, .38), np.exp(-(d2 / (max(w, hh) * 1.35)) ** 4) * (.55 + .45 * B.noise(60, 406)))
        B.mix((.30, .06, .08), np.exp(-(d2 / (max(w, hh) * 1.08)) ** 6) * .55)
    for inside, facing, up, w, hh in spots[2:]: puckered(B, hit(bvh, inside, facing, 0, .16), facing, up, w, hh, 431)
    B.mix((.10, .03, .03), B.w["hands"] * smooth(.52, .70, B.noise(34, 407)) * .8)
    B.r = B.r * .8; B.save("true_echo_body", smooth_=.45)
    flat("true_echo_dark", (.012, .002, .003), .25, two=True); flat("true_echo_gum", (.115, .022, .028), .45, two=True)
    grain("true_echo_lip", (.40, .19, .19), 409, kind="linen", meters=.018, var=.45, two=False, smooth_=.42); grain("true_echo_tooth", (.70, .65, .51), 411, kind="linen", meters=.015, var=.4, two=False, smooth_=.45)
    grain("true_echo_rag", (.23, .205, .17), 408, kind="burlap", var=.6)
    dress(o, {"head": "true_echo_head", "body": "true_echo_body"})
    mouths = [mouth(o, J, bvh, *sp_, 410 + i, f"mouth{i}") for i, sp_ in enumerate(spots)]
    wrap = shell(o, J, lambda P, W: (W("hips", "L Thigh", "R Thigh", "Spine") > .5) & (P[:, 2] < sp[2] + .005), "true_echo_rag", gap=.007, wrinkle=.006, seed=420, name="wrap")
    flap = skirt(J, o, "true_echo_rag", sp[2] - .02, at(J, "L Calf")[2] + .02, (.150, .120), (.185, .175), 421, cols=60, rows=18, folds=9, depth=.03, tear=.55, ragged=.35)
    drape_weights([flap], o, J)
    finish("true_echo", o, J, [wrap, flap, *mouths])

# ------------------------------------------------------------------ Burned: it still smells of the fire that took it
def cracked(P, freq, seed):
    """How far each point is from a crack between plates of char (0 = in the bottom of one), in cells."""
    w = np.stack([fbm3(P, freq, seed + i, 2) for i in (3, 4, 5)], -1) - .5; f1, f2 = cells(P + w * .6 / freq, freq, seed); return f2 - f1

ALIGHT = []   # places that are still burning whatever the noise says: (centre, radius)
def still_alight(P):
    hot = smooth(.56, .70, fbm3(P, 9.5, 612, 3))
    for c, r in ALIGHT: hot = np.maximum(hot, np.exp(-(np.linalg.norm(P - c, axis=-1) / r) ** 4))
    return hot

def embers(o, freq, seed, width, name="embers"):
    """The cracks that are still red inside: the body's own skin in those lines, lifted a hair and left glowing."""
    q = o.copy(); q.data = o.data.copy(); q.name = name; bpy.context.collection.objects.link(q)
    bm = bmesh.new(); bm.from_mesh(q.data)
    fs = list(bm.faces); C = np.array([list(f.calc_center_median()) for f in fs]); hot = still_alight(C)
    bmesh.ops.delete(bm, geom=[f for f, k in zip(fs, hot) if k < .08], context="FACES"); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=2, use_grid_fill=True); bm.normal_update()
    fs = list(bm.faces); C = np.array([list(f.calc_center_median()) for f in fs]); d = cracked(C, freq, seed); hot = still_alight(C)
    keep = (d < width * (.30 + .9 * hot)) & (hot > .25)
    for f, h_, d_ in zip(fs, hot, d): f.material_index = 0 if h_ > .80 and d_ < width * .6 else 1
    bmesh.ops.delete(bm, geom=[f for f, k in zip(fs, keep) if not k], context="FACES"); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    for v in bm.verts: v.co += v.normal * .0007
    bm.to_mesh(q.data); bm.free(); q.data.materials.clear(); q.data.materials.append(material("true_burned_ember")); q.data.materials.append(material("true_burned_coal"))
    return q

def char_paint(B, seed, freq, raw=1.0):
    """Skin burnt to charcoal: black plates that split, raw red where they have come away, grey ash on top."""
    grainy = B.noise(260, seed, 3)[..., None]; base = np.array((.052, .038, .031)) * (.45 + 1.15 * grainy) * (.7 + .6 * B.noise(22, seed + 1)[..., None])
    keep = B.eyeball()[..., None]
    B.c = base * (1 - keep) + B.c * keep; B.r = np.full(B.r.shape, .80); B.nor = B.nor * .55 + np.array((.5, .5, 1)) * .45
    wet = smooth(.60, .68, B.noise(17, seed + 2)) * raw; rim_ = np.clip(smooth(.54, .61, B.noise(17, seed + 2)) - wet, 0, 1) * raw
    flesh = np.array((.33, .115, .080)) * (.6 + .8 * B.noise(90, seed + 3)[..., None]); B.c = B.c * (1 - wet[..., None]) + flesh * wet[..., None]
    B.mix((.46, .27, .15), wet * smooth(.62, .74, B.noise(150, seed + 4))); B.mix((.016, .006, .004), rim_ * .8); B.r = B.r * (1 - wet) + .62 * wet; B.h -= wet * .0012
    d = cracked(B.P, freq, seed + 10); line = (1 - smooth(.02, .17, d)) * (1 - B.eyeball())
    B.mix((.17, .022, .008), line * .9); B.h -= line * .0019; B.h += smooth(.1, .5, d) * .0006
    B.mix((.34, .07, .012), (1 - smooth(.0, .09, d)) * still_alight(B.P) * (1 - B.eyeball()))
    ash = smooth(.51, .68, B.noise(34, seed + 5)) * smooth(.0, .6, B.N[..., 2] + .35 * B.N[..., 1]) * (1 - B.eyeball()) * (1 - wet)
    B.mix((.38, .36, .33), ash * B.noise(240, seed + 6, 2) * 1.5); B.r = B.r + (.92 - B.r) * ash

def burned():
    fingers = {f"{q} Finger{f}{e}": (1.18, .74) for q in "LR" for f in "01234" for e in ("", "1", "2")}
    o, J, src = load("Sports_Male_01", {**both("UpperArm", (1.06, .76)), **both("Forearm", (1.10, .70)), **both("Thigh", (1.0, .80)), **both("Calf", (1.02, .74)), "Neck": (1.2, .80), "Spine": (1.0, .78), "Spine1": (1.02, .84), "Spine2": (1.02, .90), "hips": (1, .84), "handL": (1.14, .80), "handR": (1.14, .80), **fingers}, cut=("opacity",))
    sculpt(o, J, gaunt(1.4, 1.5))
    # the lips have drawn back off the teeth, the lids off the eyes, and the nose and ears are mostly gone
    push(o, ("MUpperLip", "LUpperlip", "RUpperlip"), (0, -.005, .0095)); push(o, ("MBottomLip", "LMouthBottom", "RMouthBottom"), (0, -.005, -.007)); push(o, "jaw", (0, -.001, -.013))
    push(o, "LMouthCorner", (-.009, -.006, -.002)); push(o, "RMouthCorner", (.009, -.006, -.002))
    push(o, ("REyeBlinkTop", "LEyeBlinkTop"), (0, 0, .005)); push(o, ("REyeBlinkBottom", "LEyeBlinkBottom"), (0, 0, -.004))
    nose = head(J, "MNose"); dent(o, J, tuple(nose + V(0, .004, -.002)), (.017, .022, .018), (0, -.020, .003))
    for x in (-1, 1):
        P = verts(o); Q = P - at(J, "head"); g = np.exp(-(((Q - V(x * .088, .008, .083)) / V(.022, .034, .038)) ** 4).sum(1)) * smooth(.064, .074, Q[:, 0] * x); root = at(J, "head") + V(x * .070, .018, .080)
        put(o, root + (P - root) * (1 - g[:, None] * .55))
    trim(o, J, "body", lambda q: q[2] > -.02)
    ALIGHT[:] = [(at(J, "head") + V(.048, .070, .135), .030), (at(J, "head") + V(-.030, .105, .020), .018)]   # the brow on one side, the corner of the jaw on the other
    P = verts(o); put(o, P + normals(o) * (.0015 * smooth(.05, .35, cracked(P, 46, 621)) * (1 - weights(o, "M*", "REye*", "LEye*", "jaw")))[:, None])
    mid = (head(J, "MUpperLip") + head(J, "MBottomLip")) / 2
    H = Paint(o, J, src, "head", ["head"]); photo = H.c.copy(); char_paint(H, 611, 46)
    gape = np.exp(-((H.Q[..., 0] / .033) ** 4 + ((H.Q[..., 2] - mid[2]) / .0135) ** 4)) * smooth(.055, .075, H.Q[..., 1]) * (1 - H.eyeball()); H.mix((.020, .004, .003), np.clip(gape * 1.4, 0, 1))
    for x in (-1, 1):   # raw round the eyes, where the lids were; two black slits for a nose
        e = head(J, "REye" if x > 0 else "LEye") + V(0, .012, 0); H.mix((.36, .05, .035), H.blob(e, (.019, .03, .013)) * 1.1 * (1 - H.eyeball()))
        H.mix((.004, .001, .001), np.clip(H.blob(nose + V(x * .0065, .0, -.006), (.0042, .03, .0085)) * 2, 0, 1))
    t = teeth_of(H, photo); H.mix((.50, .40, .24), t * .9)
    H.eyes("pale"); H.mix((.80, .78, .68), H.eyeball() * smooth(.0040, .0090, np.hypot(H.X - .263, H.Y - .931)) * .75); H.mix((.50, .45, .36), H.eyeball() * .22)
    H.r = np.where(H.eyeball() > .5, .06, H.r); H.save("true_burned_head", up=2, mask=True)
    B = Paint(o, J, src, "body", ["body"], hands=HANDS); B.eyeball = lambda: np.zeros((B.n, B.n)); bare_paint(B); char_paint(B, 611, 46); B.mix((.012, .009, .008), B.w["hands"] * smooth(.4, .6, B.noise(20, 613)) * .85); B.save("true_burned_body", smooth_=.3)
    flat("true_burned_ember", (.50, .13, .01), .2, glow=(.62, .11, .006)); flat("true_burned_coal", (.22, .025, .006), .2, glow=(.14, .012, .002))
    grain("true_burned_rag", (.070, .052, .040), 614, kind="linen", var=.9); grain("true_burned_tooth", (.80, .70, .48), 615, kind="linen", meters=.02, two=False, smooth_=.5, var=.5)
    dress(o, {"head": "true_burned_head", "body": "true_burned_body"})
    glow_ = embers(o, 46, 621, .062)
    # every tooth it has, bare
    sf = surface(o); h = at(J, "head"); r = random.Random(616); p = Part("teeth")
    def face_(x, z):
        q = sf.ray_cast(Vector((h[0] + x, h[1] + .4, h[2] + z)), Vector((0, -1, 0)), .6)[0]
        return None if q is None or q.y - h[1] < .045 else np.array(q)
    for row in (1, -1):
        x = -.031 + (.0025 if row < 0 else 0)
        while x < .032:
            w = r.uniform(.0050, .0064); c = x + w / 2; line = mid[2] - 2.0 * c * c; half = .0118 * max(.25, 1 - (c / .040) ** 4); root = face_(c, line + row * (half + .002))
            if root is not None:
                L = half * r.uniform(.72, .98) + .002; root = root + V(0, -.0035, 0); tip = root + V(0, .0048, -row * L)
                p.tube("true_burned_tooth", [tuple(root), tuple((root + tip) / 2 + V(0, .0022, 0)), tuple(tip)], w * .46, 8, w * .34)
            x += w + r.uniform(.0003, .0009)
    teeth = rigid(p.obj(), "head")
    # what is left of its clothes, the edges still creeping red
    hip = at(J, "hips")[2]; knee = at(J, "L Calf")[2]
    trousers = shell(o, J, lambda P, W: (W("hips", *LEGS, "Spine") > .6) & (P[:, 2] < hip + .06) & (P[:, 2] > knee - .17), "true_burned_rag", gap=.009, wrinkle=.011, tear=.18, seed=617, name="trousers", ragged=.4)
    shirt = shell(o, J, lambda P, W: (W("Spine1", "Spine2", "L Clavicle", "R Clavicle", "L UpperArm") > .55) & (P[:, 0] + .45 * (P[:, 2] - at(J, "Spine2")[2]) < .015), "true_burned_rag", gap=.009, wrinkle=.012, tear=.17, seed=618, name="shirt", ragged=.42)
    edges = []
    for k_, cloth in enumerate((trousers, shirt)):
        bm = bmesh.new(); bm.from_mesh(cloth.data); dl = bm.verts.layers.deform.active; p = Part("edge"); spans = []
        for e in bm.edges:
            if not e.is_boundary: continue
            a_, b_ = np.array(e.verts[0].co), np.array(e.verts[1].co)
            if still_alight((a_ + b_) / 2) < .5: continue
            n0 = len(p.bm.verts); p.tube("true_burned_coal", [tuple(a_), tuple(b_)], .0008, 4); spans.append((n0, len(p.bm.verts), [(cloth.vertex_groups[g].name, w_) for g, w_ in e.verts[0][dl].items() if w_ > .02]))
        bm.free()
        if not spans: continue
        q = p.obj()
        for a_, b_, ws in spans:
            for n_, w_ in ws: (q.vertex_groups.get(n_) or q.vertex_groups.new(name=n_)).add(list(range(a_, b_)), float(w_), "REPLACE")
        edges.append(q)
    p = Part("stubble")
    for i in range(70):   # what is left of its hair
        a = r.uniform(0, 2 * math.pi); el = r.uniform(.4, 1.5); d = V(math.cos(el) * math.sin(a), math.cos(el) * math.cos(a), math.sin(el))
        q = hit(sf, tuple(h + V(0, .035, .095)), d, -.001, far=.16)
        if q[1] - h[1] > .07 and q[2] - h[2] < .16: continue
        k1 = q + d * r.uniform(.008, .022) + V(r.uniform(-.008, .008), -.006, 0); p.tube("true_burned_rag", [tuple(q), tuple(k1), tuple(k1 + V(r.uniform(-.01, .01), r.uniform(-.012, .004), r.uniform(-.006, .01)))], .0005, 3, .0001)
    stubble = rigid(p.obj(), "head")
    finish("true_burned", o, J, [glow_, teeth, trousers, shirt, *edges, stubble])

# ------------------------------------------------------------------ Visitor: it was never a person
def visitor():
    fingers = {f"{q} Finger{f}{e}": (2.05 if f != "0" else 1.6, .70) for q in "LR" for f in "01234" for e in ("", "1", "2")}
    o, J, src = load("Male_Adult_05", {**both("UpperArm", (1.20, .80)), **both("Forearm", (1.42, .72)), **both("Thigh", (1.08, .84)), **both("Calf", (1.10, .82)), "Neck": (1.75, .66), "Spine1": (1.04, .82), "Spine2": (1.04, .90), "handL": (1.12, .78), "handR": (1.12, .78), **fingers}, cut=("opacity",))
    push(o, ("REyeBlinkTop", "LEyeBlinkTop"), (0, 0, .0048)); push(o, ("REyeBlinkBottom", "LEyeBlinkBottom"), (0, 0, -.003))
    # the face comes apart down the middle, from the hair to under the chin
    z0, z1 = -.052, .158
    def gap(z): return .031 * np.clip(np.sin(np.pi * np.clip((z - z0) / (z1 - z0), 0, 1)), 0, 1) ** .65
    bm = bmesh.new(); bm.from_mesh(o.data); h = at(J, "head")
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(h[0], 0, 0), plane_no=(1, 0, 0))
    cut = [e for e in bm.edges if all(abs(v.co.x - h[0]) < 2e-5 and v.co.y - h[1] > .035 and z0 < v.co.z - h[2] < z1 for v in e.verts)]
    bmesh.ops.split_edges(bm, edges=cut); side = {}
    for f in bm.faces:
        c = f.calc_center_median()
        for v in f.verts:
            if abs(v.co.x - h[0]) < 2e-5: side[v] = 1.0 if c.x > h[0] else -1.0
    for v in bm.verts:
        q = np.array(v.co) - h; s_ = side.get(v, 1.0 if q[0] > 0 else -1.0)
        w = float(gap(q[2]) * smooth(.015, .065, q[1]) * math.exp(-(q[0] / .050) ** 2))
        v.co.x += s_ * w; v.co.y += .006 * w / .031 * math.exp(-(q[0] / .012) ** 2)
    bm.to_mesh(o.data); bm.free(); o.data.update()
    H = Paint(o, J, src, "head", ["head"]); photo = H.c.copy(); H.bald(661); H.dead((1.0, .93, .84), 662, warm=.10, vein=.2, mottle=.12, contrast=.8); H.c = np.clip(H.c * 1.16 + .06, 0, 1); H.nor = H.nor * .6 + np.array((.5, .5, 1)) * .4
    off = np.abs(H.Q[..., 0]) - gap(H.Q[..., 2]); zone = smooth(z0 - .006, z0 + .006, H.Q[..., 2]) * smooth(z1 + .004, z1 - .012, H.Q[..., 2]) * smooth(.02, .055, H.Q[..., 1]) * (1 - H.eyeball())
    H.mix((.46, .16, .13), smooth(.016, .007, off + .006 * (H.noise(160, 663) - .5)) * zone * .8); H.mix((.16, .008, .012), smooth(.0085, .0035, off + .004 * (H.noise(220, 664) - .5)) * zone)
    H.r = H.r * (1 - smooth(.008, .003, off) * zone) + .18 * smooth(.008, .003, off) * zone
    for k_ in range(9):   # the skin round the tear has split a little further
        z_ = .135 - k_ * .019; s_ = 1 if k_ % 2 else -1
        line = np.exp(-((H.Q[..., 2] - z_ - (np.abs(H.Q[..., 0]) - float(gap(z_))) * (.7 if k_ % 3 else -.5)) / .0010) ** 2) * smooth(.022, .004, off) * (H.Q[..., 0] * s_ > 0) * zone; H.mix((.20, .03, .03), line); H.h -= line * .001
    hairline = head(J, "MMiddleEyebrow")[2] + .058; comb = noise3(H.Q * V(8, 1, 1), 120, 665)
    slick = np.clip(H.scalp() * smooth(hairline - .002, hairline + .004, H.Q[..., 2] + .02 * smooth(.06, .02, H.Q[..., 1])), 0, 1)[..., None]
    H.c = H.c * (1 - slick) + np.array((.060, .042, .030)) * (.4 + 1.6 * comb[..., None]) * slick; H.h += slick[..., 0] * (comb - .5) * .001   # hair like a shop dummy's
    H.mix((.55, .44, .38), np.exp(-((H.Q[..., 0] - .030) / .0016) ** 2) * slick[..., 0] * .8)
    H.eyes("black"); e = np.hypot(H.X - .263 - .008, H.Y - .931 + .008); H.mix((.92, .93, .90), smooth(.0065, .0045, e))
    H.save("true_visitor_head", up=2, mask=True)
    B = Paint(o, J, src, "body", ["body"], skin=HANDS + NECK); suit = B.c.copy(); B.dead((1.0, .93, .84), 666, warm=.1, vein=.25, mottle=.15, contrast=.8); skin = np.clip(B.c * 1.14 + .05, 0, 1); k = smooth(.4, .6, B.w["skin"])[..., None]
    suit = np.clip((suit @ LUM) * .22 + .030, 0, 1)[..., None] * np.array((.93, .96, 1.10)); B.c = suit * (1 - k) + skin * k; B.r = np.where(k[..., 0] > .5, .5, .8); B.save("true_visitor_body", smooth_=.3)
    grain("true_visitor_serge", (.085, .095, .125), 667, kind="cloth", var=.3, meters=.2); grain("true_visitor_linen", (.68, .67, .62), 668, kind="linen", var=.2, meters=.3); grain("true_visitor_tooth", (.74, .70, .58), 669, kind="linen", meters=.02, two=False, var=.35, smooth_=.5)
    flat("true_visitor_void", (.006, .001, .002), .15, two=True); flat("true_visitor_eye", (.62, .55, .26), .9, glow=(.13, .10, .025)); flat("true_black", (.012, .01, .01), .2)
    dress(o, {"head": "true_visitor_head", "body": "true_visitor_body"})
    # what is behind the face: nothing, and in it something looking out
    sf = surface(o); p = Part("void")
    def depth(x, z):
        q = sf.ray_cast(Vector((h[0] + x, h[1] + .4, h[2] + z)), Vector((0, -1, 0)), .6)[0]
        return None if q is None else q.y - h[1]
    def back(u, v):
        z = z0 + .017 + (z1 - z0 - .023) * v; x = (float(gap(z)) + .006) * (2 * u - 1)
        return (h[0] + x, h[1] + .074 - .022 * math.exp(-(x / .016) ** 2) * math.sin(math.pi * min(.98, max(.02, v))) - .5 * x * x / .04, h[2] + z)
    p.sheet("true_visitor_void", back, 20, 28)
    for x_, y_, z_, rr in ((.003, .071, .120, .0040), (-.009, .064, .100, .0024), (.012, .066, .066, .0020), (-.005, .062, .040, .0062), (.008, .058, .018, .0022)):
        p.ball("true_visitor_eye", tuple(h + V(x_, y_, z_)), rr, n=12); p.ball("true_black", tuple(h + V(x_, y_ + rr * .95, z_)), rr * .34, (.45, .4, 2.4), n=8)
    inner = rigid(p.obj(), "head")
    r = random.Random(670); p = Part("teeth")
    for s_ in (-1, 1):
        z = z0 + .016 + (.003 if s_ > 0 else 0)
        while z < z1 - .022:
            w_ = float(gap(z)); x = s_ * (w_ + .0028); d_ = depth(x, z)
            if d_ is not None and d_ > .045:
                root = h + V(x, d_ - .004, z); L = (.006 + w_ * .42) * r.uniform(.6, 1.35); tip = root + V(-s_ * L, r.uniform(.0, .006), r.uniform(-.005, .002))
                cone(p, "true_visitor_tooth", root, tip, r.uniform(.0016, .0028), 6)
            z += r.uniform(.0058, .0082)
    teeth = rigid(p.obj(), "head")
    # its idea of Sunday best: every button right and every sleeve too short
    neck = at(J, "Neck"); hip = at(J, "hips")[2]
    open_ = lambda P: (P[:, 1] > at(J, "Spine2")[1] + .02) & (np.abs(P[:, 0]) < .004 + .062 * smooth(at(J, "Spine")[2], neck[2] - .02, P[:, 2]))
    coat = shell(o, J, lambda P, W: (W(*TORSO, "L UpperArm", "R UpperArm") + .78 * W("L Forearm", "R Forearm") > .55) & (P[:, 2] > hip - .07) & (P[:, 2] < neck[2] - .005) & ~open_(P), "true_visitor_serge", gap=.012, wrinkle=.003, seed=671, name="coat")
    shirt = shell(o, J, lambda P, W: (W("Spine", "Spine1", "Spine2", "L Clavicle", "R Clavicle") > .5) & open_(P * V(.8, 1, 1)) & (P[:, 2] < neck[2] - .004), "true_visitor_linen", gap=.008, wrinkle=.001, seed=672, name="shirt")
    p = Part("collar")
    for k_ in range(3): p.tube("true_visitor_linen", [tuple(hit(sf, (neck[0], neck[1] + .012, neck[2] + .016 - k_ * .010), (math.sin(a), math.cos(a), 0), .006, far=.10)) for a in np.linspace(0, 2 * math.pi, 40)], .0062, 7)
    collar = rigid(p.obj(), "Neck")
    p = Part("tie"); top = hit(sf, (0, neck[1], neck[2] - .028), (0, 1, 0), .024, far=.2); p.ball("true_black", tuple(top), .012, (1, .7, 1), n=10)
    chest = [top] + [hit(sf, (0, at(J, "Spine1")[1] * .6, neck[2] - .028 - i * .05), (0, 1, 0), .022, far=.24) for i in range(1, 6)]
    for i in range(5):
        a_, b_ = chest[i], chest[i + 1]; wa, wb = .008 + i * .0036, .008 + (i + 1) * .0036
        if i == 4: wb = .001
        p.quad("true_black", a_ - V(wa, 0, 0), a_ + V(wa, 0, 0), b_ + V(wb, 0, 0), b_ - V(wb, 0, 0))
    tie = p.obj(); drape_weights([tie], o, J)
    tails = skirt(J, o, "true_visitor_serge", hip + .04, hip - .14, (.158, .122), (.175, .140), 673, cols=56, rows=8, folds=8, depth=.008, ragged=.01, arc_=(math.pi / 2 + .30, math.pi * 2.5 - .30))
    drape_weights([tails], o, J)
    finish("true_visitor", o, J, [inner, teeth, coat, shirt, collar, tie, tails])

FORMS = dict(winter_widow=winter_widow, echo=echo, burned=burned, visitor=visitor)
if __name__ == "__main__":
    for key in sys.argv[1:] or list(FORMS): reset(); ADD.clear(); MATS.clear(); MATS.update(json.load(open(RES + "/materials.json"))); FORMS[key]()
