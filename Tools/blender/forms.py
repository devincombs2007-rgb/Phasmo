# The true bodies: what each thing really is, under the face it wears. One builder per ghost type (Core/Ghosts.cs Body).
# usage: python3 forms.py haint wailer ...   (needs the Rocketbox checkout, see people.py). Writes Models/true_<name>.bytes,
# its textures and materials, then Tools/anim/bake.py gives it its clips and Tools/anim/quirks.py its way of moving.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from formkit import *

HANDS = ("handR", "handL", "R Finger*", "L Finger*")
NECK = ("Neck", "head")
ARMS = ("L UpperArm", "R UpperArm", "L Forearm", "R Forearm")
TORSO = ("Spine", "Spine1", "Spine2", "L Clavicle", "R Clavicle", "hips")
LEGS = ("L Thigh", "R Thigh", "L Calf", "R Calf")
FEET = ("L Foot", "R Foot", "L Toe0", "R Toe0")
def both(k, v): return {"L " + k: v, "R " + k: v}

# ------------------------------------------------------------------ Haint: laid out for burial, and got up again
def haint():
    o, J, src = load("Male_Adult_05", {**both("UpperArm", (1.04, .88)), **both("Forearm", (1.08, .84)), **both("Calf", (1.02, .9)), "Neck": (1.3, .84), "handL": (1.08, .92), "handR": (1.08, .92)})
    # mouth drawn down, cheeks fallen in, eyes sunk
    push(o, "LMouthCorner", (-.001, -.002, -.007)); push(o, "RMouthCorner", (.001, -.002, -.007))
    for x in (-1, 1): dent(o, J, (x * .046, .092, .045), (.018, .03, .024), (-x * .006, -.009, 0)); dent(o, J, (x * .032, .095, .098), (.019, .03, .014), (0, -.006, 0)); dent(o, J, (x * .030, .112, .118), (.022, .02, .010), (0, .004, .001))
    H = Paint(o, J, src, "head", ["head"]); photo = H.c.copy(); H.dead((.66, .76, .93), 101, warm=.08, vein=1.2)
    H.sockets(.95); H.hollow(1.1); H.lips((.05, .06, .13), .8)
    beard = smooth(.42, .62, photo @ LUM) * smooth(.062, .04, H.Q[..., 2]) * smooth(.02, .05, H.Q[..., 1]); H.mix((.55, .57, .6), beard * .55)
    H.eyes("milk"); H.r = H.r * .9 + .06; H.save("true_haint_head", up=2, mask=True)
    B = Paint(o, J, src, "body", ["body"], skin=HANDS + NECK)
    suit = B.c.copy(); B.dead((.62, .73, .92), 102); skin = B.c.copy()
    l = (suit @ LUM); suit = np.clip(l * .16 + .012, 0, 1)[..., None] * np.array((1.0, .96, .98)); dust = smooth(.5, .72, B.noise(14, 103)) * .5 + smooth(.3, .9, B.N[..., 2]) * .45
    suit = suit + (np.array((.16, .145, .125)) - suit) * np.clip(dust * B.noise(220, 104, 2) * 1.2, 0, 1)[..., None]
    k = smooth(.4, .6, B.w["skin"])[..., None]; B.c = suit * (1 - k) + skin * k; B.r = np.where(k[..., 0] > .5, .6, .85); B.save("true_haint_body")
    grain("true_haint_coat", (.052, .047, .048), 5, kind="wool"); grain("true_haint_linen", (.52, .49, .40), 6, kind="linen", meters=.2)
    flat("true_copper", (.36, .28, .17), .55, .85); flat("true_black", (.012, .01, .01), .2)
    dress(o, {"head": "true_haint_head", "body": "true_haint_body"}); opacity(o, J, src, "true_haint_hair", (.74, .76, .82), 1.5); dress(o, {"opacity": "true_haint_hair"})
    hip = at(J, "hips")[2]; knee = at(J, "L Calf")[2]
    coat = shell(o, J, lambda P, W: (W(*TORSO, *ARMS) > .55) & (P[:, 2] > hip - .06), "true_haint_coat", gap=.012, wrinkle=.006, seed=7, name="coat")
    tails = skirt(J, o, "true_haint_coat", hip + .10, knee - .04, (.165, .135), (.22, .18), 8, depth=.018, folds=9, ragged=.06, arc_=(math.pi / 2 + .22, math.pi * 2.5 - .22))
    drape_weights([tails], o, J)
    # the jaw bound shut with a strip of linen, knotted on the crown, and a penny still on one eye
    band = head_band(o, J, "true_haint_linen", "y", .034, gap=.0042, n=110, centre=(0, .074, .085), thick_n=6)
    top = at(J, "head") + V(0, .074, .222)
    p = Part("knot"); p.ball("true_haint_linen", tuple(top), .011, (1.2, .9, .7), n=10)
    for s_ in (-1, 1): p.tube("true_haint_linen", [tuple(top), tuple(top + V(s_ * .016, -.008, .016)), tuple(top + V(s_ * .034, -.016, .008))], .0055, 5, .0012)
    knot = rigid(p.obj(), "head")
    e = at(J, "REye") + V(.001, .0215, -.001); p = Part("penny"); p.cyl("true_copper", tuple(e), .0128, .0028, rot=(84, 0, -8), n=24, bevel=.0006); p.cyl("true_copper", tuple(e + V(0, .0018, 0)), .0086, .0008, rot=(84, 0, -8), n=18, bevel=0)
    penny = rigid(p.obj(), "head")
    finish("true_haint", o, J, [coat, tails, band, knot, penny])

# ------------------------------------------------------------------ Wailer: still screaming
def wailer():
    o, J, src = load("Sports_Female_01", {**THIN, "Neck": (1.42, .7)})
    sculpt(o, J, gaunt(1.15, 1.25))
    # the jaw has come off its hinge: the mouth hangs open far past where a mouth can go
    push(o, "jaw", (0, -.006, -.034)); push(o, ("MBottomLip", "LMouthBottom", "RMouthBottom"), (0, .002, -.009))
    push(o, "MUpperLip", (0, 0, .006)); push(o, ("LUpperlip", "RUpperlip"), (0, 0, .004)); push(o, "LMouthCorner", (.004, -.004, -.014)); push(o, "RMouthCorner", (-.004, -.004, -.014))
    dent(o, J, (0, .10, -.012), (.05, .06, .032), (0, 0, -.016))
    for x in (-1, 1): dent(o, J, (x * .030, .112, .120), (.018, .02, .009), (-x * .002, 0, .004))
    H = Paint(o, J, src, "head", ["head"]); H.dead((.97, .95, .96), 201, warm=.1, vein=1.1, mottle=.7)
    H.sockets(.9, (.11, .015, .015), 1.1); H.lips((.09, .012, .018), .9)
    m = head(J, "MBottomLip") * .6 + head(J, "MUpperLip") * .4 + V(0, -.012, -.018)
    H.mix((.03, .004, .005), H.blob(m, (.019, .05, .024)) * 1.5 * (1 - H.eyeball())); H.mul((.70, .46, .48), H.blob(m, (.048, .055, .05)) * .7); H.lips((.16, .025, .03), .95)
    teeth = smooth(.15, .13, H.X) * smooth(.735, .75, H.Y) * smooth(.905, .89, H.Y) * smooth(.42, .6, H.lum()); H.mix((.62, .55, .38), teeth * .9); H.r = H.r * (1 - teeth) + .2 * teeth
    H.tears((.016, .008, .008), 4, .15, 202)
    for x in (-1, 1):   # what her own nails have done
        for i in range(4): H.run(x * (.030 + i * .0095), .072 - .004 * i, .075, .0013, (.22, .015, .012), .85, 210 + i + (x > 0) * 9, True)
    H.eyes("pale"); H.mix((.02, .012, .01), H.scalp() * .85); H.save("true_wailer_head", up=2, mask=True)
    B = Paint(o, J, src, "body", ["body"], hands=HANDS); B.dead((.95, .93, .95), 203, warm=.1, vein=1.3)
    B.mix((.10, .02, .02), B.w["hands"] * smooth(.5, .68, B.noise(35, 204))); B.save("true_wailer_body", smooth_=.4)
    grain("true_wailer_gown", (.60, .585, .54), 11, kind="linen", var=.28, meters=0, two=False)
    dress(o, {"head": "true_wailer_head", "body": "true_wailer_body"}); opacity(o, J, src, "true_wailer_lash_hair", (.08, .06, .05), 1.0); dress(o, {"opacity": "true_wailer_lash_hair"})
    H_ = hair(o, J, "true_wailer_hair", (.085, .062, .048), 12, n=170, length=.62, curtain=2, wet=.25)
    sleeves = shell(o, J, lambda P, W: W(*ARMS, "L Clavicle", "R Clavicle") > .6, "true_wailer_gown", gap=.006, wrinkle=.008, tear=.16, seed=13, name="sleeves", ragged=.34)
    G = shroud(o, J, 14, .22, cols=96, rows=64, flare=.13, mat="true_wailer_gown", tear=1.15)
    rig_extras([(H_, 1), (G, 0)], o, J)
    finish("true_wailer", o, J, [H_, sleeves, G])

# ------------------------------------------------------------------ Coal Man: came up out of the pit
def coal_man():
    o, J, src = load("Male_Adult_18", {"Neck": (.9, 1.14), **both("Clavicle", (1.1, 1)), "Spine1": (1, 1.1), "Spine2": (1.02, 1.14), **both("UpperArm", (1.03, 1.12)), **both("Forearm", (1.1, 1.14)), "handL": (1.16, 1.14), "handR": (1.16, 1.14)})
    trim(o, J, "body", lambda q: q[2] > .015 or q[2] > -.075 and (abs(q[0]) > .062 or q[1] < -.02))   # the hood of the coverall
    push(o, "jaw", (0, -.002, -.007)); push(o, ("REyeBlinkTop", "LEyeBlinkTop"), (0, 0, .0035)); push(o, ("REyeBlinkBottom", "LEyeBlinkBottom"), (0, 0, -.0015))
    for x in (-1, 1): dent(o, J, (x * .044, .095, .048), (.018, .03, .022), (-x * .004, -.006, 0)); dent(o, J, (x * .030, .112, .122), (.026, .02, .010), (0, .006, -.001))
    H = Paint(o, J, src, "head", ["head"]); photo = H.c.copy(); H.bald(301); H.dead((.86, .80, .74), 302, warm=.12, vein=.3, mottle=.3, contrast=1.2)
    # death has bleached him: whatever the photograph's own tone, the skin under the dirt is the grey-white of a body long without air
    face = (np.abs(H.Q[..., 0]) < .055) & (H.Q[..., 1] > .075) & (H.Q[..., 2] > .03) & (H.Q[..., 2] < .15)
    l = H.lum(); lift = np.clip((l - np.median(l[face])) * 1.25 + .58, 0, 1)[..., None] * np.array((1.0, .95, .90)); keep = np.clip(H.eyeball() + smooth(.15, .13, H.X) * smooth(.72, .74, H.Y) * smooth(.92, .90, H.Y), 0, 1)[..., None]; H.c = lift * (1 - keep) + H.c * keep
    l = H.lum(); skin = H.c.copy()
    # a grey dead man under the dirt: coal ground into him in patches, thick on the brow and in the creases, wiped by tears and sleeves elsewhere
    smear = smooth(.50, .66, H.noise(19, 303)) * .62 + smooth(.56, .74, H.noise(60, 304)) * .38 + smooth(.142, .168, H.Q[..., 2]) * .55 + smooth(.045, .005, H.Q[..., 2]) * .3
    for x in (-1, 1): smear = smear + H.blob((x * .032, .102, .120), (.022, .03, .014)) * .45 - H.blob((x * .046, .095, .062), (.022, .04, .026)) * .45
    smear = smear - H.blob((0, .135, .085), (.012, .03, .035)) * .3
    smear = np.clip(smear, 0, .86) * (.72 + .28 * H.noise(300, 313, 2)); H.mix((.085, .074, .064), smear); H.mix((.03, .025, .022), H.veins(46, 305) * smooth(.25, .5, smear) * .6)
    H.tears((.66, .62, .57), 2, .085, 306, .65); H.sockets(.45, (.03, .016, .012)); H.lips((.19, .15, .14), .85); H.creases(.7, 95, 314)
    teeth = smooth(.15, .13, H.X) * smooth(.735, .75, H.Y) * smooth(.905, .89, H.Y) * smooth(.4, .6, photo @ LUM); H.mix((.56, .48, .33), teeth * .9)
    H.eyes("pale"); H.mix((.93, .91, .84), H.eyeball() * smooth(.010, .016, np.hypot(H.X - .263, H.Y - .931)) * .75)
    H.r = np.where(H.eyeball() > .5, .06, .80 - .16 * teeth); H.save("true_coal_head", up=2, mask=True)
    B = Paint(o, J, src, "body", ["body"], hands=HANDS); l = B.lum(); c = np.clip(l * .30 + .016, 0, 1)[..., None] * np.array((1.0, .95, .90))
    dust = np.clip(smooth(.46, .72, B.noise(9, 308)) * .7 + smooth(.25, .9, B.N[..., 2]) * .6, 0, 1); c = c + (np.array((.20, .17, .135)) - c) * (dust * B.noise(160, 309, 2))[..., None]
    hands = smooth(.4, .6, B.w["hands"])[..., None]; B.dead((.62, .56, .52), 310, warm=.12, vein=.4); hl = B.lum(); B.c = np.clip((hl - np.median(hl[B.w["hands"] > .6])) * 1.2 + .52, 0, 1)[..., None] * np.array((1.0, .95, .90)); B.mix((.05, .042, .038), smooth(.36, .62, B.noise(22, 311)) * .85); B.c = c * (1 - hands) + B.c * hands; B.save("true_coal_body", smooth_=.24)
    dress(o, {"head": "true_coal_head", "body": "true_coal_body"})
    grain("true_coal_cap", (.17, .115, .062), 21, kind="cloth", meters=.2, two=False, var=.22); grain("true_coal_belt", (.085, .052, .03), 22, kind="cloth", meters=.15)
    flat("true_brass", (.52, .38, .13), .55, .9); flat("true_iron", (.20, .17, .15), .45, .85); flat("true_dull", (.16, .17, .17), .88, .1)
    h = at(J, "head")
    # the helmet: boiled leather, a rolled brim and a ridge over the top
    p = Part("helmet"); c0 = h + V(0, .031, .136)
    p.lathe("true_coal_cap", tuple(c0), [(.097, .000), (.126, -.007), (.136, -.006), (.137, -.001), (.130, .004), (.110, .008), (.104, .018), (.102, .040), (.097, .064), (.086, .084), (.068, .100), (.044, .110), (.020, .115), (.002, .116)], n=56)
    helmet = p.obj(); P = verts(helmet); q = P - c0; P[:, 1] = c0[1] + q[:, 1] * 1.14; P[:, 2] += np.clip(q[:, 1] / .14, -1, 1) * .012; put(helmet, P)
    p = Part("ridge"); p.tube("true_coal_cap", [tuple(c0 + V(0, 1.14 * .103 * math.cos(a), .012 + .108 * math.sin(a))) for a in np.linspace(.12, math.pi - .12, 28)], .0062, 10)
    p.tube("true_coal_belt", [tuple(c0 + V(.1045 * math.cos(a), 1.14 * .1045 * math.sin(a), .020 + math.sin(a) * .012)) for a in np.linspace(0, 2 * math.pi, 57)], .0055, 8)
    ridge = p.obj(); rigid(helmet, "head"); rigid(ridge, "head")
    at_ = c0 + V(0, .137, .045); p = Part("lamp")
    p.cyl("true_brass", tuple(at_ + V(0, -.004, 0)), .019, .030, rot=(90, 0, 0), n=40, bevel=.003); p.lathe("true_brass", tuple(at_ + V(0, .010, 0)), [(.019, 0), (.029, .010), (.031, .013), (.028, .015), (.024, .012)], n=48, rot=(-90, 0, 0))
    p.ball("true_dull", tuple(at_ + V(0, .0215, 0)), .0232, (1, .28, 1), n=40); p.cyl("true_brass", tuple(at_ + V(0, -.004, .028)), .0085, .020, n=32, bevel=.002); p.ball("true_brass", tuple(at_ + V(0, -.004, .040)), .0085, n=24)
    p.box("true_iron", tuple(at_ + V(0, -.020, -.004)), (.030, .012, .040), bevel=.004)
    lamp = rigid(p.obj(), "head")
    # a chain wound round the right forearm, its end swinging below the knuckles
    e = at(J, "R Forearm"); w = at(J, "handR"); d = (w - e) / np.linalg.norm(w - e); u = np.cross(d, (0, 1, 0)); u /= np.linalg.norm(u); v = np.cross(d, u)
    coil = [e + d * ((.38 + .6 * t / 3.4) * np.linalg.norm(w - e)) + (u * math.cos(t * 2 * math.pi) + v * math.sin(t * 2 * math.pi)) * (.062 - .012 * t / 3.4) for t in np.linspace(0, 3.4, 60)]
    wrap = rigid(chain("coil", "true_iron", coil), "R Forearm")
    end = coil[-1]; dangle = rigid(chain("dangle", "true_iron", [end, w + v * .05 + d * .03, w + v * .06 + d * .36, w + v * .075 + d * .50], link=.06, r=.006), "handR")
    waist = at(J, "hips")[2] + .05
    belt = shell(o, J, lambda P, W: (np.abs(P[:, 2] - waist) < .032) & (W("hips", "Spine", "Spine1", "L Thigh", "R Thigh") > .6), "true_coal_belt", gap=.012, wrinkle=.001, seed=23, name="belt")
    finish("true_coal_man", o, J, [belt, helmet, ridge, lamp, wrap, dangle])

# ------------------------------------------------------------------ Listener: the eyes went first
def listener():
    o, J, src = load("Sports_Male_01", {**THIN, "Neck": (1.5, .66), "handL": (1.22, .82), "handR": (1.22, .82), **{f"{q} Finger{f}{e}": (1.6, .7) for q in "LR" for f in "1234" for e in ("", "1", "2")}}, cut=("opacity",))
    sculpt(o, J, gaunt(.8, 1.4))
    # the lids are sealed and the sockets have filled in
    push(o, ("REyeBlinkTop", "LEyeBlinkTop"), (0, 0, -.009)); push(o, ("REyeBlinkBottom", "LEyeBlinkBottom"), (0, 0, .003))
    for x in (-1, 1): relax(o, J, (x * .033, .10, .098), (.026, .05, .020), 60)
    for x in (-1, 1):
        P = verts(o); Q = P - at(J, "head"); g = np.exp(-(((Q - V(x * .088, .008, .083)) / V(.022, .034, .038)) ** 4).sum(1)) * smooth(.064, .074, Q[:, 0] * x); root = at(J, "head") + V(x * .072, .022, .078)
        put(o, root + (P - root) * (1 + g[:, None] * V(1.1, .65, .85)))
    push(o, "jaw", (0, 0, -.006))
    trim(o, J, "body", lambda q: q[2] > -.02)   # the collar of the top he no longer wears
    H = Paint(o, J, src, "head", ["head"]); H.dead((.93, .90, .88), 402, warm=.12, vein=.35, mottle=.22, contrast=1.15); H.bald(401)
    face_ = H.blob((0, .11, .15), (.045, .04, .025)); tone_ = (H.c * face_[..., None]).sum((0, 1)) / face_.sum()
    stubble = smooth(.075, .05, H.Q[..., 2]) * smooth(.01, .04, H.Q[..., 1]) * (1 - np.clip(H.blob((head(J, "MUpperLip") + head(J, "MBottomLip")) / 2, (.026, .03, .009)) * 1.4, 0, 1)) * (1 - H.eyeball()) * (H.X > .16)
    grainy = tone_ * (1 + (H.noise(430, 405, 2) - .5)[..., None] * .14); H.c = H.c * (1 - stubble[..., None] * .85) + grainy * (stubble[..., None] * .85); H.mix((.22, .27, .42), H.veins(34, 406) * .28)
    skin = (H.c * H.blob((0, .11, .15), (.04, .03, .02))[..., None]).sum((0, 1)) / H.blob((0, .11, .15), (.04, .03, .02)).sum()
    for x in (-1, 1):   # no seam, no lashes: only a shallow shadow where an eye should be, and a puckered line
        e = (x * .032, .096, .098); H.mix(skin, H.blob(e, (.021, .05, .015)) * 1.5); H.mul((.70, .52, .55), H.blob((x * .033, .10, .094), (.019, .05, .010)) * .75)
        line = np.exp(-((H.Q[..., 2] - .096 - .004 * np.cos((H.Q[..., 0] - x * .032) * 120)) / .0012) ** 2) * H.blob(e, (.017, .05, .03)); H.mix((.22, .09, .10), line * .8); H.h -= line * .0009
        H.mul((.62, .40, .42), H.blob((x * .085, .02, .085), (.016, .02, .024)) * .7)
    H.mix(skin, H.eyeball() * .97); H.lips((.22, .09, .10), .7); H.hollow(1.2); H.save("true_listener_head", up=2, mask=True)
    B = Paint(o, J, src, "body", ["body"], hands=HANDS); B.dead((.93, .90, .88), 403, warm=.12, vein=1.2, mottle=.6); B.mix((.10, .06, .055), B.w["hands"] * smooth(.45, .65, B.noise(26, 404)) * .8); B.save("true_listener_body", smooth_=.38)
    dress(o, {"head": "true_listener_head", "body": "true_listener_body"})
    grain("true_listener_rag", (.16, .14, .12), 31, kind="linen")
    hip = at(J, "hips")[2]
    trousers = shell(o, J, lambda P, W: (W("hips", *LEGS, "Spine") > .6) & (P[:, 2] < hip + .07) & (P[:, 2] > at(J, "L Foot")[2] + .11), "true_listener_rag", gap=.007, wrinkle=.011, tear=.14, seed=32, name="trousers", ragged=.3)
    finish("true_listener", o, J, [trousers])

# ------------------------------------------------------------------ Drowned: three weeks in the millpond
def drowned():
    o, J, src = load("Sports_Female_01", {"Neck": (.9, 1.28), "Spine": (1, 1.28), "Spine1": (1, 1.22), "Spine2": (1, 1.15), "hips": (1, 1.14), **both("UpperArm", (1, 1.2)), **both("Forearm", (1, 1.2)), "handL": (1.04, 1.24), "handR": (1.04, 1.24), **both("Thigh", (1, 1.08)), **both("Calf", (1, 1.14)), **both("Foot", (1, 1.18))})
    for x in (-1, 1): dent(o, J, (x * .042, .09, .048), (.03, .04, .032), swell=.0085); dent(o, J, (x * .031, .100, .100), (.018, .02, .009), swell=.003); dent(o, J, (x * .031, .100, .076), (.018, .02, .008), swell=.003)
    dent(o, J, (0, .07, .0), (.05, .05, .03), swell=.011); push(o, ("MUpperLip", "LUpperlip", "RUpperlip"), (0, .005, .001)); push(o, ("MBottomLip", "LMouthBottom", "RMouthBottom"), (0, .006, -.003)); push(o, "jaw", (0, 0, -.011))
    H = Paint(o, J, src, "head", ["head"]); photo = H.c.copy(); H.dead((.98, 1.03, 1.0), 501, warm=.05, vein=.4, mottle=.55, contrast=.95)
    H.c = np.clip(H.c * 1.12 + .03, 0, 1)                                             # the water has taken the colour out of her
    H.mul((.66, .74, .72), smooth(.56, .74, H.noise(18, 502)) * .6)
    H.sockets(.6, (.10, .05, .11)); H.lips((.22, .12, .28), .95); H.eyes("milk", (.40, .44, .46))
    H.mix((.07, .10, .03), smooth(.72, .8, H.noise(150, 504, 3)) * smooth(.52, .66, H.noise(20, 505)) * .8)
    t = teeth_of(H, photo); H.mix((.55, .52, .40), t * .8)
    for x0, z0, L in ((-.046, .13, .11), (.052, .15, .14), (.016, .03, .05), (-.012, .028, .04)): H.run(x0, z0, L, .0021, (.06, .085, .04), .55, int(abs(x0) * 900))
    H.mix((.05, .045, .035), H.scalp() * .88)
    beads = smooth(.80, .86, H.noise(260, 507, 2)); H.h += beads * .0007; H.r = np.where(H.eyeball() > .5, .06, np.where(beads > .4, .08, .34 + .18 * smooth(.45, .75, H.noise(50, 506)))); H.save("true_drowned_head", up=2, mask=True)
    B = Paint(o, J, src, "body", ["body"]); B.dead((.98, 1.03, 1.0), 508, warm=.05, vein=1.1, mottle=.8, contrast=.95); B.c = np.clip(B.c * 1.1 + .02, 0, 1)
    low = smooth(.55, .05, B.P[..., 2]); B.mix((.085, .08, .045), np.clip(low * .8 + smooth(.62, .76, B.noise(11, 509)) * .5, 0, 1) * B.noise(70, 510, 2) * 1.2); B.save("true_drowned_body", smooth_=.45)
    # what she went in wearing: a plain long-sleeved dress, heavy with pond water, darkest and muddy toward the hem
    grain("true_drowned_dress", (.20, .235, .215), 51, kind="linen", var=.55, meters=.3, smooth_=.3); grain("true_drowned_hem", (.105, .10, .065), 52, kind="linen", var=.6, meters=.3, smooth_=.35)
    dress(o, {"head": "true_drowned_head", "body": "true_drowned_body"}); opacity(o, J, src, "true_drowned_lash_hair", (.06, .055, .04)); dress(o, {"opacity": "true_drowned_lash_hair"})
    hip = at(J, "hips")[2]; neck = at(J, "Neck")[2]; elbow_ = lambda P, W: (W(*TORSO, "L UpperArm", "R UpperArm", "L Forearm", "R Forearm") > .55) & (P[:, 2] > hip - .04) & (P[:, 2] < neck - .035 - .05 * np.exp(-(P[:, 0] / .05) ** 2) * (P[:, 1] > 0))
    bodice = shell(o, J, elbow_, "true_drowned_dress", gap=.006, wrinkle=.005, tear=.05, seed=53, name="bodice", ragged=.16)
    calf = at(J, "L Calf")[2]
    upper = skirt(J, o, "true_drowned_dress", hip + .07, calf * .82, (.176, .140), (.196, .172), 54, depth=.022, folds=13, ragged=.04)
    hem = skirt(J, o, "true_drowned_hem", calf * .90, .13, (.194, .170), (.202, .178), 55, depth=.022, folds=13, ragged=.35, tear=.14)
    drape_weights([upper, hem], o, J)
    wet = hair(o, J, "true_drowned_hair", (.15, .135, .085), 511, n=120, length=.42, curtain=0, wet=.5, width=.8)
    # pond weed in ropes and rags over her shoulders, and water still running off her
    flat("true_weed", (.14, .20, .055), .62, two=True); flat("true_water", (.42, .50, .52), .96)
    r = random.Random(512); p = Part("weed"); sf = surface(o); c = at(J, "Spine2"); h = at(J, "head")
    def frond(q, out, L, w, i):
        """A slick ribbon of weed: lies out over what it caught on, then hangs, twisting as it goes."""
        side = V(-out[1], out[0], 0); side /= max(np.linalg.norm(side), 1e-6); flat_ = V(out[0], out[1], 0); flat_ /= max(np.linalg.norm(flat_), 1e-6); prev = q; ps = side * w
        for k in range(1, 17):
            t = k / 16; nxt = q + flat_ * (.020 * min(t * 5, 1)) + side * (.012 * math.sin(t * 9 + i) + .006 * math.sin(t * 23 + i * 2)) + V(0, 0, -L * t)
            ns = (side * math.cos(t * 5 + i) + flat_ * math.sin(t * 5 + i) * .8) * w * (1 - .75 * t)
            p.quad("true_weed", prev - ps, prev + ps, nxt + ns, nxt - ns); prev, ps = nxt, ns
    for i in range(34):
        a = r.uniform(0, 2 * math.pi); d = V(math.cos(a), math.sin(a), r.uniform(.15, .6)); q = hit(sf, (c[0], c[1], c[2] + r.uniform(-.02, .10)), d, .016, far=.24)
        frond(q, d, r.uniform(.16, .55) * (.6 if d[1] > .5 else 1), r.uniform(.004, .010), i)
    for i in range(6):
        a = r.uniform(-.2, 1.0) * (1 if i % 2 else -1) + math.pi / 2 + (1.4 if i % 2 else -1.4); d = V(math.cos(a), math.sin(a), .8); q = hit(sf, tuple(h + V(0, .04, .11)), d, .012, far=.16); frond(q, d, r.uniform(.18, .34), r.uniform(.003, .006), i + 40)
    weed = p.obj(); drape_weights([weed], o, J, upper=True)
    drops = []
    def drop(q, bone, k=1.0):   # a bead about to fall; round, so it reads right however the part it hangs from is turned
        p_ = Part("drop"); p_.ball("true_water", tuple(q), .0026 * k, n=8); drops.append(rigid(p_.obj(), bone))
    for s_, q_ in (("L", "handL"), ("R", "handR")):
        for f in "123": drop(at(J, f"{s_} Finger{f}2") + V(0, 0, -.014), f"{s_} Finger{f}2", r.uniform(.8, 1.3))
    hair_weights(wet, J)
    finish("true_drowned", o, J, [bodice, upper, hem, wet, weed, *drops])

def teeth_of(H, photo):
    """The mouth's inside in the atlas: where the teeth are."""
    return smooth(.15, .13, H.X) * smooth(.735, .75, H.Y) * smooth(.905, .89, H.Y) * smooth(.4, .6, photo @ LUM)

# ------------------------------------------------------------------ Mourner: the black she never put off
def lace(name, seed):
    n = 1024; Y, X = np.mgrid[0:n, 0:n]; rng = np.random.default_rng(seed)
    wob = lambda s: np.asarray(Image.fromarray((rng.random((s, s)) * 255).astype('uint8')).resize((n, n), Image.BICUBIC), float) / 255
    x = X + (wob(32) - .5) * 9; y = Y + (wob(32) - .5) * 9; net = (np.abs(((x + y) % 14) - 7) > 5.4) | (np.abs(((x - y) % 14) - 7) > 5.4)
    cx, cy = (x % 128) - 64, (y % 128) - 64; cx2, cy2 = ((x + 64) % 128) - 64, ((y + 64) % 128) - 64
    flower = np.zeros((n, n), bool)
    for ax, ay in ((cx, cy), (cx2, cy2)):
        r = np.hypot(ax, ay); a = np.arctan2(ay, ax); flower |= (r < 20 * (.65 + .35 * np.abs(np.cos(3 * a)))) & (r > 5) | (np.abs(r - 27) < 2.2)
    rgba = np.zeros((n, n, 4)); rgba[..., :3] = (.028, .022, .026); rgba[..., 3] = np.where(net | flower, 1.0, 0.0)
    return leafmat(name, rgba, .25)

def mourner():
    o, J, src = load("Sports_Female_01", {**THIN, "Neck": (1.2, .74)})
    sculpt(o, J, gaunt(1.0, .9))
    # the face of somebody in the middle of a sob that has not ended: mouth square and dragged down, brows drawn up
    push(o, "jaw", (0, .001, -.020)); push(o, "LMouthCorner", (-.003, -.002, -.024)); push(o, "RMouthCorner", (.003, -.002, -.024)); push(o, ("MBottomLip", "LMouthBottom", "RMouthBottom"), (0, .003, -.004))
    push(o, ("LInnerEyebrow", "RInnerEyebrow"), (0, 0, .011)); push(o, "MMiddleEyebrow", (0, 0, .004)); push(o, ("LOuterEyebrow", "ROuterEyebrow"), (0, 0, -.006)); push(o, ("REyeBlinkTop", "LEyeBlinkTop"), (0, 0, -.001))
    H = Paint(o, J, src, "head", ["head"]); photo = H.c.copy(); H.dead((.98, .95, .93), 601, warm=.08, vein=.9, mottle=.35)
    H.c = np.clip(H.c * 1.22 + .07, 0, 1)
    H.sockets(1.0, (.075, .006, .008), 1.15); H.hollow(1.0); H.creases(.6, 72, 605); H.mul((.80, .40, .40), sum(H.blob((x * .032, .10, .090), (.028, .04, .022)) for x in (-1, 1)) * .8); H.lips((.13, .025, .035), .9)
    m = (head(J, "MUpperLip") + head(J, "MBottomLip")) / 2 + V(0, -.006, -.004); H.mix((.02, .002, .003), np.clip(H.blob(m, (.021, .04, .010)) * 1.8, 0, 1) * (1 - H.eyeball()))
    t = teeth_of(H, photo); H.mix((.48, .40, .27), t * .85)
    for side in (-1, 1):   # the black of the dye, run with it: a broad track from each eye to under the jaw
        e = head(J, "REye" if side > 0 else "LEye"); H.run(e[0], e[2] - .006, .135, .0062, (.006, .004, .006), .96, 620 + (side > 0)); H.run(e[0] + side * .010, e[2] - .008, .09, .0028, (.006, .004, .006), .9, 630 + (side > 0)); H.run(e[0] - side * .009, e[2] - .008, .06, .0022, (.006, .004, .006), .85, 640 + (side > 0))
    H.eyes("pale"); H.mix((.26, .012, .016), H.eyeball() * smooth(.007, .024, np.hypot(H.X - .263, H.Y - .931)) * .72); comb = noise3(H.Q * V(9, 1, 1), 110, 606); sc_ = H.scalp()[..., None]; H.c = H.c * (1 - sc_) + (np.array((.022, .018, .020)) * (.3 + 1.9 * comb[..., None])) * sc_; H.h += sc_[..., 0] * (comb - .5) * .0012   # parted and drawn back
    H.mix((.30, .26, .25), np.exp(-(H.Q[..., 0] / .0018) ** 2) * sc_[..., 0] * smooth(.02, .06, H.Q[..., 1]) * .8)
    H.r = np.where(H.eyeball() > .5, H.r, np.maximum(H.r, .30)); H.save("true_mourner_head", up=2, mask=True)
    B = Paint(o, J, src, "body", ["body"], hands=HANDS); B.dead((.96, .92, .90), 603, warm=.1, vein=1.0, mottle=.6)
    tips = B.w["hands"] * smooth(.55, .68, B.noise(60, 604)); B.mix((.05, .02, .03), tips * .8); B.save("true_mourner_body", smooth_=.35)
    grain("true_mourner_dress", (.075, .066, .078), 41, kind="linen", var=.6, meters=0, two=False); grain("true_mourner_crepe", (.066, .058, .070), 42, kind="cloth", meters=.18, var=.6); grain("true_mourner_trim", (.16, .15, .16), 47, kind="knit", meters=.06)
    flat("true_jet", (.01, .01, .012), .9); flat("true_silver", (.62, .62, .60), .78, .95)
    lace("true_mourner_lace_hair", 43)
    dress(o, {"head": "true_mourner_head", "body": "true_mourner_body"}); opacity(o, J, src, "true_mourner_lash_hair", (.04, .035, .04)); dress(o, {"opacity": "true_mourner_lash_hair"})
    bodice = shell(o, J, lambda P, W: (W(*TORSO, *ARMS) + W("Neck") * (P[:, 2] < at(J, "Neck")[2] + .03) > .55) & (P[:, 2] > at(J, "hips")[2] - .03), "true_mourner_crepe", gap=.007, wrinkle=.006, seed=44, name="bodice")
    G = shroud(o, J, 45, .012, cols=96, rows=72, flare=.25, mat="true_mourner_dress", tear=.22)
    rig_extras([(G, 0)], o, J)
    P_ = verts(G); P_[:, 2] = np.maximum(P_[:, 2], .004); put(G, P_)
    # a high collar, a row of jet buttons and the brooch with his hair in it
    sf = surface(o); neck = at(J, "Neck"); h = at(J, "head")
    p = Part("collar")
    for z_ in (h[2] - .058, h[2] - .047): p.tube("true_mourner_trim", [tuple(hit(sf, (neck[0], neck[1] + .012, z_), (math.cos(a), math.sin(a), 0), .008, far=.10)) for a in np.linspace(0, 2 * math.pi, 40)], .0058, 7)
    br = hit(sf, (0, neck[1], neck[2] - .065), (0, 1, 0), .014, far=.22); p.ball("true_silver", tuple(br), .018, (.82, .32, 1.15), n=24); p.ball("true_jet", tuple(br + V(0, .0045, 0)), .0135, (.82, .34, 1.15), n=24)
    brooch = rigid(p.obj(), "Spine2")
    buttons = []
    for i in range(9):
        z_ = neck[2] - .105 - i * .036; p = Part("button"); p.ball("true_jet", tuple(hit(sf, (0, at(J, "Spine1")[1] * .6, z_), (0, 1, 0), .017, far=.24)), .0085, (1, .6, 1), n=14); buttons.append(rigid(p.obj(), "Spine2" if z_ > at(J, "Spine2")[2] else "Spine1" if z_ > at(J, "Spine")[2] + .03 else "hips"))
    cuffs = []
    for q_, bone in (("R", "R Forearm"), ("L", "L Forearm")):
        a_, b_ = at(J, bone), at(J, "hand" + q_); ax = (b_ - a_) / np.linalg.norm(b_ - a_); u_ = np.cross(ax, (0, 1, 0)); u_ /= np.linalg.norm(u_); v_ = np.cross(ax, u_); p = Part("cuff")
        for k_, rr in ((.90, .030), (.945, .032)):
            c_ = a_ + (b_ - a_) * k_; p.tube("true_mourner_trim", [tuple(hit(sf, tuple(c_), u_ * math.cos(a) + v_ * math.sin(a), .010, far=.06)) for a in np.linspace(0, 2 * math.pi, 28)], .0052, 6)
        cuffs.append(rigid(p.obj(), bone))
    # the veil: from the crown to her breast, longer down her back
    top = crown(o, J)[2]; h = at(J, "head"); r = random.Random(46)
    def veil(u, v):
        a = u * 2 * math.pi; front = math.sin(a); k = min(1.0, v * 3.2); k = math.sqrt(max(0, 1 - (1 - k) ** 2))
        fold = 1 + .09 * math.sin(a * 11 + 1.3) * v + .06 * math.sin(a * 23) * v
        x = math.cos(a) * (.006 + (.112 + .10 * v * v) * k) * fold; y = .022 + front * (.006 + (.128 + (.015 if front > 0 else .10) * v * v) * k) * fold
        low = (.245 if front > 0 else .40) + .02 * math.sin(a * 5)
        open_ = float(smooth(.28, .74, front)); end = h[2] - low + .10; end += (h[2] + .168 + .007 * math.sin(a * 31) - end) * open_
        x *= 1 + .12 * v * (1 - open_); return (h[0] + x, h[1] + y - .012 * open_ * v, top + .016 - (top + .016 - end) * v ** 1.25)
    p = Part("veil"); p.sheet("true_mourner_lace_hair", veil, 64, 22, two=False); V_ = p.obj()
    p = Part("hem"); p.tube("true_mourner_trim", [veil(i / 96, 1.0) for i in range(97)], .0036, 6); hem_ = p.obj()
    for q_ in (V_, hem_): blend_weights(q_, lambda q: (lambda t: {"head": 1 - t, "Neck": .35 * t, "Spine2": .65 * t})(float(np.clip((h[2] + .03 - q[2]) / .2, 0, 1))))
    finish("true_mourner", o, J, [bodice, G, V_, hem_, brooch, *buttons, *cuffs])

# ------------------------------------------------------------------ Crooked Man: too tall for the doorways
def crooked_man():
    fingers = {f"{q} Finger{f}{e}": (1.75 if f != "0" else 1.35, .72) for q in "LR" for f in "01234" for e in ("", "1", "2")}
    o, J, src = load("Male_Adult_05", {**both("UpperArm", (1.30, .72)), **both("Forearm", (1.48, .66)), "Neck": (1.9, .68), **both("Thigh", (1.20, .74)), **both("Calf", (1.24, .70)), "Spine": (1.08, .78), "Spine1": (1.1, .76), "Spine2": (1.05, .84), "handL": (1.28, .86), "handR": (1.28, .86), **fingers}, cut=("opacity",))
    sculpt(o, J, gaunt(1.25, 1.35))
    # a grin that goes back nearly to the ears, and does not move
    for side, x in (("L", -1), ("R", 1)):
        push(o, side + "MouthCorner", (x * .017, -.012, .013)); push(o, side + "Caninus", (x * .004, 0, .007)); push(o, side + "Upperlip", (x * .003, 0, .004))
        push(o, side + "Masseter", (x * .004, 0, .004)); push(o, side + "MouthBottom", (x * .005, -.002, -.002)); push(o, side + "Cheek", (x * .004, .002, .006))
        push(o, (side + "EyeBlinkTop",), (0, 0, .004)); push(o, side + "EyeBlinkBottom", (0, 0, -.002))
    push(o, "jaw", (0, .004, -.005)); dent(o, J, (0, .112, -.002), (.022, .02, .014), (0, .005, -.004))
    H = Paint(o, J, src, "head", ["head"]); photo = H.c.copy(); H.bald(701); H.dead((.93, .89, .74), 702, warm=.08, vein=1.0, mottle=.9, contrast=1.45)
    H.sockets(1.0, (.05, .012, .008), 1.15); H.hollow(1.3)
    face_ = H.blob((0, .10, .14), (.045, .04, .025)); tone_ = (H.c * face_[..., None]).sum((0, 1)) / face_.sum()   # no beard: on a stretched jaw it reads as straw
    beard = (smooth(.072, .050, H.Q[..., 2]) * smooth(.01, .04, H.Q[..., 1]) * (1 - H.eyeball()) * (H.X > .16))[..., None]
    H.c = H.c * (1 - beard * .93) + tone_ * (.86 + .24 * H.noise(380, 707, 2)[..., None]) * beard * .93; H.nor = H.nor * (1 - beard * .8) + np.array((.5, .5, 1)) * beard * .8; H.creases(.6, 80, 708)
    m = (head(J, "LMouthCorner") + head(J, "RMouthCorner")) / 2
    grin = np.exp(-((H.Q[..., 2] - m[2] - 6.5 * (H.Q[..., 0]) ** 2) / .0075) ** 4) * smooth(.056, .040, np.abs(H.Q[..., 0])) * smooth(.06, .08, H.Q[..., 1]) * (1 - H.eyeball())
    rows = np.clip(grin, 0, 1); gaps = smooth(.55, .9, np.abs(np.sin(H.Q[..., 0] * math.pi / .0062))); bite = np.exp(-((H.Q[..., 2] - m[2] - 6.5 * H.Q[..., 0] ** 2) / .0011) ** 2)
    H.mix((.62, .54, .30), rows * .96); H.mix((.07, .02, .012), rows * (1 - gaps) * .9); H.mix((.05, .008, .006), rows * bite * .95)
    edge = np.clip(np.exp(-((np.abs(H.Q[..., 2] - m[2] - 6.5 * H.Q[..., 0] ** 2) - .0085) / .0026) ** 2) * smooth(.058, .044, np.abs(H.Q[..., 0])) * smooth(.06, .08, H.Q[..., 1]), 0, 1); H.mix((.13, .025, .022), edge * .9)
    H.h += rows * (gaps - .5) * .0008
    t = teeth_of(H, photo); H.mix((.62, .53, .30), t * .9); H.r = H.r * (1 - rows) + .25 * rows
    H.eyes("pale"); H.mix((.02, .01, .01), smooth(.0045, .0075, np.hypot(H.X - .263, H.Y - .931)) * smooth(.020, .012, np.hypot(H.X - .263, H.Y - .931)) * H.eyeball() * .25); H.save("true_crooked_head", up=2, mask=True)
    B = Paint(o, J, src, "body", ["body"], skin=HANDS + NECK); cloth = (B.c @ LUM)[..., None] * .26 * np.array((1.1, .95, .8)); B.dead((.92, .88, .74), 703, warm=.08, vein=1.2); k = smooth(.4, .6, B.w["skin"])[..., None]
    B.c = cloth * (1 - k) + B.c * k; B.mix((.06, .035, .02), B.w["skin"] * smooth(.5, .7, B.noise(30, 704)) * .6); B.save("true_crooked_body", smooth_=.3)
    grain("true_crooked_coat", (.135, .098, .062), 51, kind="wool", var=.5); grain("true_crooked_felt", (.085, .066, .048), 52, kind="wool", meters=.2); grain("true_crooked_shirt", (.44, .39, .29), 55, kind="linen", var=.45, meters=.35)
    grain("true_crooked_tooth", (.66, .55, .29), 56, kind="linen", var=.55, meters=.02, two=False, smooth_=.55); flat("true_brass", (.52, .38, .13), .55, .9); flat("true_black", (.012, .01, .01), .2)
    dress(o, {"head": "true_crooked_head", "body": "true_crooked_body"}); locks = hair(o, J, "true_crooked_hair", (.115, .095, .065), 705, n=46, length=.24, curtain=0, rad=(.072, .092, .105), crown=.188, y=.014, wet=.25, width=.35); hair_weights(locks, J)
    hip = at(J, "hips")[2]; knee = at(J, "L Calf")[2]
    coat = shell(o, J, lambda P, W: (W(*TORSO, "L UpperArm", "R UpperArm") + .9 * W("L Forearm", "R Forearm") > .55) & (P[:, 2] > hip - .06), "true_crooked_coat", gap=.014, wrinkle=.01, tear=.12, seed=53, name="coat", ragged=.24)
    tails = skirt(J, o, "true_crooked_coat", hip + .08, knee * .45, (.15, .12), (.25, .21), 54, depth=.03, folds=11, ragged=.28, tear=.30, trail=.10, arc_=(math.pi / 2 + .42, math.pi * 2.5 - .42))
    drape_weights([tails], o, J)
    # real teeth in the grin, long and crowded, that stay put whatever the jaw does
    sf = surface(o); h = at(J, "head"); p = Part("teeth"); r = random.Random(706)
    def face_(x, z):
        q = sf.ray_cast(Vector((h[0] + x, h[1] + .4, h[2] + z)), Vector((0, -1, 0)), .6)[0]
        return None if q is None or q.y - h[1] < .055 else np.array(q)
    for row in (1, -1):
        x = -.041 + (.003 if row < 0 else 0)
        while x < .042:
            w = r.uniform(.0048, .0068); mid = x + w / 2; line = m[2] + 6.5 * mid ** 2; L = r.uniform(.0065, .0105) * (1 - .45 * (mid / .045) ** 2)
            root, tip = face_(mid, line + row * (L + .001)), face_(mid, line + row * .0012)
            if root is not None and tip is not None:
                root = root + V(0, -.001, 0); tip = tip + V(r.uniform(-.0008, .0008), .0042, 0); p.tube("true_crooked_tooth", [tuple(root), tuple((root + tip) / 2 + V(0, .002, 0)), tuple(tip)], w * .50, 8, w * .28)
            x += w + r.uniform(.0002, .0011)
    teeth = rigid(p.obj(), "head")
    # a starched front gone yellow, a wing collar, a bootlace tie and brass buttons
    neck = at(J, "Neck"); chest = at(J, "Spine")[2]
    front = shell(o, J, lambda P, W: (W("Spine", "Spine1", "Spine2", "L Clavicle", "R Clavicle") > .5) & (P[:, 1] > at(J, "Spine2")[1] + .02) & (np.abs(P[:, 0]) < .006 + .075 * smooth(chest - .02, neck[2] - .03, P[:, 2])) & (P[:, 2] < neck[2] - .01) & (P[:, 2] > chest - .02), "true_crooked_shirt", gap=.021, wrinkle=.003, seed=57, name="front", ragged=.12)
    nz = neck[2] + .012; p = Part("collar")
    for k_ in range(3): p.tube("true_crooked_shirt", [tuple(hit(sf, (neck[0], neck[1] + .012, nz - k_ * .009), (math.sin(a), math.cos(a), 0), .007, far=.10)) for a in np.linspace(.22, 2 * math.pi - .22, 40)], .0062, 7)
    collar = rigid(p.obj(), "Neck")
    p = Part("tie"); knot = hit(sf, (0, neck[1], neck[2] - .022), (0, 1, 0), .030, far=.2); p.ball("true_black", tuple(knot), .009, n=10)
    for s_, L in ((-1, .15), (1, .21)): p.tube("true_black", [tuple(knot), tuple(knot + V(s_ * .018, .012, -L * .45)), tuple(knot + V(s_ * .030, .008, -L))], .0036, 6)
    tie = rigid(p.obj(), "Spine2")
    buttons = []
    for s_ in (-1, 1):
        for i in range(4):
            z_ = neck[2] - .10 - i * .065; q = hit(sf, (s_ * .055, at(J, "Spine1")[1] * .6, z_), (s_ * .25, 1, 0), .022, far=.24)
            p = Part("b"); p.ball("true_brass", tuple(q), .0095, (1, .5, 1), n=14); buttons.append(rigid(p.obj(), "Spine2" if z_ > at(J, "Spine2")[2] else "Spine1" if z_ > at(J, "Spine")[2] + .03 else "hips"))
    # a tall hat that has been sat on, pushed to the back of the head so nothing hides the face
    seat = at(J, "head") + V(0, .004, .190); p = Part("hat"); tilt = (24, 9, 0)
    p.lathe("true_crooked_felt", tuple(seat), [(.120, -.010), (.118, -.002), (.086, .003), (.080, .010), (.071, .075), (.075, .135), (.069, .200), (.054, .208), (.002, .196)], n=32, rot=tilt)
    hat = p.obj(); P = verts(hat); q = P - seat; up = np.array(Euler([math.radians(a) for a in tilt]).to_matrix()) @ V(0, 0, 1); hi = smooth(.02, .20, q @ up)
    P[:, 0] += hi ** 2 * .055 + np.sin(hi * 10) * .010; P[:, 1] -= hi * .012; P -= up * (smooth(.06, .14, np.linalg.norm(q - np.outer(q @ up, up), axis=1)) * (.012 + .016 * np.sin(np.arctan2(q[:, 1], q[:, 0]) * 3)))[:, None]; put(hat, P); rigid(hat, "head")
    p = Part("hatband"); M_ = np.array(Euler([math.radians(a) for a in tilt]).to_matrix())
    p.tube("true_black", [tuple(seat + M_ @ V(math.cos(a) * .080, math.sin(a) * .080, .022)) for a in np.linspace(0, 2 * math.pi, 41)], .0075, 6); hatband = rigid(p.obj(), "head")
    finish("true_crooked_man", o, J, [coat, tails, hat, hatband, locks, teeth, front, collar, tie, *buttons])

# ------------------------------------------------------------------ Hollow Child: ready or not
def hollow_child():
    o, J, src = load("Sports_Female_01", cut=("opacity",))
    face = set(); 
    for b in J:
        q = b
        while q and q != "head": q = J[q][0]
        if q: face.add(b)
    J = reshape(o, J, {b: ((.86, .86) if b in face else (.66, .68) if any(k in b for k in ("Thigh", "Calf", "Arm", "arm")) else (.70, .72)) for b in J})
    sculpt(o, J, gaunt(.7, .35))
    push(o, "jaw", (0, 0, -.007)); push(o, "LMouthCorner", (-.008, -.004, .009)); push(o, "RMouthCorner", (.008, -.004, .009)); push(o, ("MUpperLip", "LUpperlip", "RUpperlip"), (0, 0, .002))   # pleased to have been found
    push(o, ("REyeBlinkTop", "LEyeBlinkTop"), (0, 0, .004)); push(o, ("REyeBlinkBottom", "LEyeBlinkBottom"), (0, 0, -.003)); push(o, ("LInnerEyebrow", "RInnerEyebrow"), (0, 0, .005))
    for x in (-1, 1): dent(o, J, (x * .027, .095, .078), (.015, .03, .012), (0, -.012, 0))
    def scale(v): return np.array(v) * .86
    H = Paint(o, J, src, "head", ["head"]); photo = H.c.copy(); H.dead((.98, .97, .98), 801, warm=.07, vein=.8, mottle=.3); H.c = np.clip(H.c * 1.22 + .07, 0, 1)
    for x in (-1, 1):   # where the eyes were there is only a hole, and the bruise of it
        e = head(J, "REye" if x > 0 else "LEye") + V(0, .012, .000); d_ = H.Q - e; ring = np.sqrt((d_[..., 0] / .0158) ** 2 + (d_[..., 2] / .0128) ** 2) + .5 * (H.noise(210, 811 + x) - .5)
        front = smooth(.04, .06, H.Q[..., 1]); H.mul((.52, .36, .44), smooth(2.0, 1.0, ring) * front); H.mix((.002, .001, .001), smooth(1.22, .92, ring) * front)
        H.run(e[0], e[2] - .010, .05, .0016, (.02, .012, .012), .8, 820 + (x > 0))
    H.eyes("black"); H.mix((0, 0, 0), H.eyeball()); H.r = np.where(H.eyeball() > .5, 1.0, np.maximum(H.r, .45))
    m = (head(J, "MUpperLip") + head(J, "MBottomLip")) / 2; gape = np.exp(-((H.Q[..., 0] / .019) ** 4 + ((H.Q[..., 2] - m[2] - 12 * H.Q[..., 0] ** 2) / .0048) ** 4)) * smooth(.05, .07, H.Q[..., 1]) * (1 - H.eyeball())
    H.mix((.006, .002, .002), np.clip(gape * 1.5, 0, 1))
    H.mix((.03, .022, .018), H.scalp() * .92); H.save("true_child_head", up=2, mask=True)
    B = Paint(o, J, src, "body", ["body"], hands=HANDS, feet=FEET); B.dead((.94, .93, .95), 802, warm=.1, vein=.9, mottle=.7)
    B.mix((.07, .052, .036), np.clip(B.w["feet"] + B.w["hands"], 0, 1) * smooth(.42, .68, B.noise(25, 803)) * .85); B.save("true_child_body", smooth_=.3)
    grain("true_child_sack", (.68, .66, .60), 61, kind="burlap", meters=0, two=False, var=.28); grain("true_child_tooth", (.70, .66, .52), 63, kind="linen", meters=.02, two=False, smooth_=.5, var=.3); grain("true_child_doll", (.34, .27, .20), 62, kind="linen", meters=.15); flat("true_black", (.012, .01, .01), .2)
    dress(o, {"head": "true_child_head", "body": "true_child_body"}); 
    top = crown(o, J, centre=(0, .035, .08))[2] - at(J, "head")[2]
    locks = hair(o, J, "true_child_hair", (.105, .072, .045), 804, n=260, length=.24, curtain=0, rad=(.071, .087, .097), crown=top + .008, y=.006, wet=.28, width=1.0, fine=True); unveil(locks, J, .036, .16)
    # a row of little teeth
    sf = surface(o); h = at(J, "head"); r = random.Random(812); p = Part("teeth")
    for row in (1, -1):
        for i in range(8):
            x = -.0135 + i * .0039 + (.0015 if row < 0 else 0); z = m[2] + 12 * x * x + row * .0042
            q = sf.ray_cast(Vector((h[0] + x, h[1] + .4, h[2] + z)), Vector((0, -1, 0)), .6)[0]
            if q is None or q.y - h[1] < .04 or r.random() < .12: continue
            root = np.array(q) + V(0, -.0015, 0); cone(p, "true_child_tooth", root, root + V(0, .0025, -row * r.uniform(.0028, .0046)), .0017, 6, .0009)
    teeth = rigid(p.obj(), "head")
    sack = shroud(o, J, 805, at(J, "L Calf")[2] + .02, cols=80, rows=48, flare=.055, mat="true_child_sack", tear=.35, settle=36)
    shoulder = at(J, "L UpperArm")[2] + .018; P_ = verts(sack); P_[:, 2] = np.minimum(P_[:, 2], shoulder + .022 * smooth(.05, .0, np.abs(P_[:, 0]))); put(sack, P_)   # no corners standing up by the ears
    rig_extras([(locks, 1), (sack, 0)], o, J)
    # the rag doll, held by one arm
    g = at(J, "handL") + (at(J, "L Finger2") - at(J, "handL")) * .9; p = Part("doll")
    p.tube("true_child_doll", [tuple(g), tuple(g + V(0, 0, -.05))], .011, 7); p.ball("true_child_doll", tuple(g + V(0, .004, -.15)), .040, (1, .9, 1.05), n=14)
    p.tube("true_child_doll", [tuple(g + V(0, 0, -.05)), tuple(g + V(.008, 0, -.115))], .017, 8); p.tube("true_child_doll", [tuple(g + V(.006, 0, -.08)), tuple(g + V(.065, .005, -.14))], .010, 7, .007)
    neck = g + V(0, .004, -.185); p.tube("true_child_doll", [tuple(neck), tuple(neck + V(-.004, 0, -.10))], .030, 10, .036)
    for x in (-1, 1): p.tube("true_child_doll", [tuple(neck + V(x * .018, 0, -.09)), tuple(neck + V(x * .035, .005, -.19))], .013, 7, .009)
    for x in (-1, 1): p.ball("true_black", tuple(g + V(x * .015, .040, -.145)), .0065, n=8)
    doll = rigid(p.obj(), "handL")
    finish("true_hollow_child", o, J, [locks, sack, doll, teeth])

# ------------------------------------------------------------------ Hurler (poltergeist): a sack, and everything that was ever thrown at it
def shard(p, mat, q, out, size, seed):
    """A broken piece of a plate standing out of something."""
    r = random.Random(seed); out = np.array(out) / np.linalg.norm(out); u = np.cross(out, (0, 0, 1) if abs(out[2]) < .9 else (1, 0, 0)); u /= np.linalg.norm(u); v = np.cross(out, u); a = r.uniform(0, 6.3); u, v = u * math.cos(a) + v * math.sin(a), v * math.cos(a) - u * math.sin(a)
    b = q - out * size * .25; pts = [b - u * size * .45, b + u * size * .5, q + out * size * r.uniform(.5, 1.0) + u * size * r.uniform(-.25, .25), q + out * size * .35 - u * size * r.uniform(.2, .5)]
    for off in (v * .0018, -v * .0018): p.quad(mat, *[x + off for x in (pts if off @ v > 0 else pts[::-1])])
    for i in range(4): p.quad(mat, pts[i] + v * .0018, pts[i] - v * .0018, pts[(i + 1) % 4] - v * .0018, pts[(i + 1) % 4] + v * .0018)
def cutlery(p, mat, q, out, kind, L=.11):
    out = np.array(out) / np.linalg.norm(out); u = np.cross(out, (0, 0, 1) if abs(out[2]) < .9 else (1, 0, 0)); u /= np.linalg.norm(u)
    a = q - out * .01; b = q + out * L; p.tube(mat, [tuple(a), tuple((a + b) / 2), tuple(b)], .0042, 7, .0030)
    if kind == "fork":
        p.tube(mat, [tuple(b - u * .011), tuple(b + u * .011)], .0030, 6)
        for k in (-.011, -.0037, .0037, .011): p.tube(mat, [tuple(b + u * k), tuple(b + u * k + out * .032)], .0017, 5, .0006)
    else:   # a spoon's bowl: a shallow dish, long and thin, not a bead
        v = np.cross(out, u); ring = [b + out * (.019 - .019 * math.cos(a)) + u * (.0115 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 17)]
        mid = b + out * .019 - v * .0045
        for i in range(16):
            p.quad(mat, mid, ring[i], ring[i + 1], mid); p.quad(mat, mid - v * .0012, ring[i + 1] - v * .0012, ring[i] - v * .0012, mid - v * .0012)
        p.tube(mat, [tuple(x) for x in ring], .0013, 5)

def sack_head(o, J, eyes, mouth):
    """A flour sack pulled over the head and roped at the neck: its own loose shape with gathered folds and two sewn
    corners, never closer to the skin than a finger, with the eyes and mouth torn out of it."""
    h = at(J, "head"); axis_y = .030; sf = surface(o); cols, rows = 168, 126
    Z = np.array((-.100, -.058, -.030, .020, .075, .140, .190, .215, .238))
    RX = np.array((.112, .064, .080, .100, .104, .106, .100, .100, .106))
    RY = np.array((.112, .068, .098, .116, .120, .118, .100, .062, .004))
    zs = np.linspace(Z[0], Z[-1], rows + 1); ang = np.linspace(0, 2 * math.pi, cols, endpoint=False)
    def skin(a, z):
        d = Vector((math.sin(a), math.cos(a), 0)); o_ = Vector(h.tolist()) + Vector((0, axis_y, float(z))); p = o_.copy(); best = 0.0
        for _ in range(6):
            q = sf.ray_cast(p, d, .17 - (p - o_).length)[0]
            if q is None: break
            best = (q - o_).length; p = q + d * .0008
        return best
    least = np.array([[skin(a, z) for a in ang] for z in zs])
    R = np.empty((rows + 1, cols))
    for j, z in enumerate(zs):
        rx = np.interp(z, Z, RX); ry = np.interp(z, Z, RY)
        gather = math.exp(-((z + .056) / .034) ** 2); slack = smooth(-.03, .05, z) * smooth(.22, .17, z)
        fold = 1 + gather * .13 * np.sin(ang * 17 + 2.0 * np.sin(ang * 3)) + .045 * slack * np.sin(ang * 7 + z * 38 + 1.7 * np.sin(ang * 2 + 1)) + .030 * np.sin(ang * 13 - z * 70) * slack
        R[j] = 1 / np.sqrt((np.sin(ang) / rx) ** 2 + (np.cos(ang) / max(ry, .004)) ** 2) * fold
    R = np.maximum(R, least + .006)
    for _ in range(10): R[1:-1] = (R[:-2] + R[2:] + 2 * R[1:-1] + np.roll(R[1:-1], 1, 1) + np.roll(R[1:-1], -1, 1)) / 6
    R = np.maximum(R, least + .004)
    P = np.empty((rows + 1, cols, 3))
    for j, z in enumerate(zs):
        X = np.sin(ang) * R[j]; Y = axis_y + np.cos(ang) * R[j]; Zz = np.full(cols, z)
        ear = smooth(.17, .238, z) * np.abs(np.sin(ang)) ** 7; X = X * (1 + .24 * ear); Zz = Zz + np.where(np.sin(ang) > 0, .020, -.012) * ear - .020 * smooth(.19, .238, z) * (1 - np.abs(np.sin(ang)))
        P[j] = np.stack([X, Y, Zz], -1)
    P += ((noise3(P, 34, 915) - .5) * .010 + (noise3(P, 90, 916) - .5) * .004)[..., None] * np.stack([np.sin(ang), np.cos(ang), 0 * ang], -1)[None]
    P[0, :, 2] += (noise3(P[0], 60, 917) - .5) * .05                      # the raw edge round the shoulders
    front = lambda y: y > axis_y + .04
    def field(x, z, y, Pn):
        """Below 1 is torn away: two eyes and a wide mouth."""
        out = np.full(np.shape(x), 9.0)
        for i, e in enumerate(eyes):
            d = ((x - e[0] * 1.08) / (.021 + .004 * i)) ** 2 + ((z - e[2] + .003 * i) / (.0165 - .002 * i)) ** 2 + .9 * (noise3(Pn, 150, 905 + i) - .5)
            out = np.minimum(out, d)
        d = np.abs(z - mouth[2] - 5.0 * x * x - .007 * (noise3(Pn, 110, 907) - .5)) / (.0135 * np.maximum(.25, 1 - (x / .054) ** 2) ** .5)
        out = np.minimum(out, np.maximum(d, (x / .052) ** 2))
        return np.where(front(y), out, 9.0)
    F = field(P[..., 0], P[..., 2], P[..., 1], P)
    keep = [[field(*[(P[j, i] + P[j + 1, (i + 1) % cols])[k] / 2 for k in (0, 2, 1)], (P[j, i] + P[j + 1, (i + 1) % cols]) / 2) >= 1 for i in range(cols)] for j in range(rows)]
    n = 1024; m = n / 1.0
    U, Vt = np.meshgrid((np.arange(n) + .5) / n * cols, (1 - (np.arange(n) + .5) / n) * rows)
    i0 = np.floor(U).astype(int) % cols; j0 = np.clip(np.floor(Vt).astype(int), 0, rows - 1); fu = (U - np.floor(U))[..., None]; fv = np.clip(Vt - j0, 0, 1)[..., None]
    Q = (P[j0, i0] * (1 - fu) + P[j0, (i0 + 1) % cols] * fu) * (1 - fv) + (P[j0 + 1, i0] * (1 - fu) + P[j0 + 1, (i0 + 1) % cols] * fu) * fv
    d = field(Q[..., 0], Q[..., 2], Q[..., 1], Q)
    u = U / cols * .70; v = Q[..., 2]; w = (noise3(Q, 260, 921) - .5) * .9
    warp = np.sin(2 * math.pi * (u / .0052 + w)); weft = np.sin(2 * math.pi * (v / .0052 + (noise3(Q, 230, 922) - .5) * .9))
    weave = np.where((np.floor(u / .0052 + w) + np.floor(v / .0052)) % 2 > 0, np.abs(warp), np.abs(weft))
    slub = noise3(Q * V(1, 1, 7), 120, 923) * .5 + noise3(Q * V(7, 7, 1), 120, 924) * .5
    col = np.array((.46, .375, .245)) * (.50 + .50 * weave + .50 * (slub - .5))[..., None]
    mix = lambda c, k: col + (np.array(c) - col) * np.clip(k, 0, 1)[..., None]
    col = col * (1 - .55 * smooth(.48, .72, fbm3(Q, 17, 925)))[..., None]                       # old wet, dried in rings
    col = mix((.10, .045, .025), smooth(.56, .70, fbm3(Q, 24, 926)) * .8)
    col = mix((.025, .012, .008), smooth(3.6, 1.0, d + 1.8 * (fbm3(Q, 70, 927) - .5)) * .93)     # black round what was torn
    drip = smooth(.52, .66, noise3(Q * V(1, 1, .09), 85, 928)) * smooth(mouth[2] + .004, mouth[2] - .02, Q[..., 2]) * smooth(mouth[2] - .11, mouth[2] - .03, Q[..., 2]) * smooth(.06, .03, np.abs(Q[..., 0])) * front(Q[..., 1])
    col = mix((.07, .012, .008), drip * .85)
    col = col * (1 - .5 * smooth(-.035, -.075, Q[..., 2]) * noise3(Q, 45, 929))[..., None]
    height = weave * 1.0 + slub * .6
    gx = ndi.sobel(height, 1) * .16; gy = ndi.sobel(height, 0) * .16
    tex("true_hurler_sack", col, np.dstack([.5 - gx, .5 + gy, np.ones((n, n))])); MATS["true_hurler_sack"].update(smooth=.05, two=1); ADD["true_hurler_sack"].update(smooth=.05, two=1)
    bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap"); V_ = [[bm.verts.new(tuple(h + P[j, i])) for i in range(cols)] for j in range(rows + 1)]
    edge = set()
    for j in range(rows):
        for i in range(cols):
            if not keep[j][i]:
                edge.update([(j, i), (j, (i + 1) % cols), (j + 1, i), (j + 1, (i + 1) % cols)]); continue
            f = bm.faces.new((V_[j][i], V_[j][(i + 1) % cols], V_[j + 1][(i + 1) % cols], V_[j + 1][i])[::-1]); f.smooth = True
            for l in f.loops:
                jj = j if l.vert in (V_[j][i], V_[j][(i + 1) % cols]) else j + 1; ii = i if l.vert in (V_[j][i], V_[j + 1][i]) else i + 1
                l[uv].uv = (ii / cols, jj / rows)
    for j, i in edge:   # draw the torn edge in to the line of the tear, so it is ragged and not stepped
        v = V_[j][i]
        if not v.link_faces: continue
        c = np.array(v.co) - h
        for _ in range(4):
            e = .0015; Pn = c[None]
            f0 = field(c[None, 0], c[None, 2], c[None, 1], Pn)[0]; fx = field(c[None, 0] + e, c[None, 2], c[None, 1], Pn + V(e, 0, 0))[0]; fz = field(c[None, 0], c[None, 2] + e, c[None, 1], Pn + V(0, 0, e))[0]
            g = V((fx - f0) / e, 0, (fz - f0) / e); gg = g @ g
            if gg < 1e-6 or f0 > 2.5: break
            c = c + np.clip((1.05 - f0) * g / gg, -.003, .003)
        v.co = tuple(h + c)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    me = bpy.data.meshes.new("sack"); bm.to_mesh(me); bm.free(); q = bpy.data.objects.new("sack", me); bpy.context.collection.objects.link(q)
    me.materials.append(material("true_hurler_sack"))
    blend_weights(q, lambda v: (lambda t: {"head": 1 - t, "Neck": .4 * t, "Spine2": .6 * t})(float(np.clip((h[2] - .035 - v[2]) / .05, 0, 1))))
    def ring(z, k=1.0): return [tuple(h + P[int(np.argmin(np.abs(zs - z))), i] * V(k, 1, 1) + V(math.sin(a) * .006, math.cos(a) * .006, 0)) for i, a in list(enumerate(ang))[::4]]
    return q, ring

def plate(p, q, out, up, R, seed):
    """Half a dinner plate driven edge first into something: white china, a blue line round the rim, a broken edge."""
    r = random.Random(seed); out = V(*out) / np.linalg.norm(out); side = np.cross(out, up); side /= max(np.linalg.norm(side), 1e-6); n = np.cross(side, out)
    c = V(*q) + out * R * .45
    def pt(a, k): return c + (out * math.cos(a) + side * math.sin(a)) * R * k + n * (.012 * k * k)
    A = np.linspace(-1.9, 1.9, 22); jag = [r.uniform(.0, .16) for _ in range(23)]
    for i in range(21):
        a0, a1 = A[i], A[i + 1]
        for k0, k1, mat in ((0, .66, "true_china"), (.66, .80, "true_china"), (.80, .88, "true_blue"), (.88, 1.0, "true_china")):
            for off, flip in ((n * .002, False), (-n * .002, True)):
                quad = [pt(a0, k0) + off, pt(a0, k1) + off, pt(a1, k1) + off, pt(a1, k0) + off]; p.quad(mat, *(quad[::-1] if flip else quad))
        p.quad("true_china", pt(a0, 1) + n * .002, pt(a0, 1) - n * .002, pt(a1, 1) - n * .002, pt(a1, 1) + n * .002)
    for end in (A[0], A[-1]):   # where it snapped
        mid = c - out * R * (.25 + jag[int(end > 0)])
        for off in (n * .002, -n * .002): p.quad("true_china", c + off, pt(end, 1) + off, mid + off, c + off)
    for off, k in ((n * .002, 1), (-n * .002, -1)):
        tri = [pt(A[0], 1) + off, c + off, pt(A[-1], 1) + off, c - out * R * .3 + off]; p.quad("true_china", *(tri[::k]))

def knife(p, q, out, up, L=.16):
    """A kitchen knife, in to half its blade: the handle stands out."""
    out = V(*out) / np.linalg.norm(out); side = np.cross(out, up); side /= max(np.linalg.norm(side), 1e-6); n = np.cross(side, out)
    a = V(*q) - out * .01; b = a + out * L * .45; c = b + out * L * .55
    for off in (n * .0012, -n * .0012):
        quad = [a - side * .010 + off, b - side * .014 + off, b + side * .014 + off, a + side * .002 + off]; p.quad("true_tin", *(quad if off @ n > 0 else quad[::-1]))
    p.tube("true_tin", [tuple(b - out * .004), tuple(b + out * .008)], .016, 8)
    p.tube("true_wood", [tuple(b + out * .006), tuple((b + c) / 2), tuple(c)], .012, 10, .0135)
    for k in (.35, .7): p.ball("true_tin", tuple(b + (c - b) * k + n * .0115), .0032, n=8)

def hurler():
    fingers = {f"{q} Finger{f}{e}": (1.35 if f != "0" else 1.15, 1.0) for q in "LR" for f in "01234" for e in ("", "1", "2")}
    o, J, src = load("Sports_Male_01", {**THIN, "Neck": (1.05, .95), **both("Clavicle", (1.12, 1)), **both("UpperArm", (1.28, .9)), **both("Forearm", (1.40, .95)), "handL": (1.30, 1.15), "handR": (1.30, 1.15), "Spine1": (1.02, .86), "Spine2": (1.04, .98), **fingers}, cut=("opacity",))
    sculpt(o, J, gaunt(.8, .8))
    eyes = [head(J, "REye"), head(J, "LEye")]; mouth = (head(J, "MUpperLip") + head(J, "MBottomLip")) / 2
    H = Paint(o, J, src, "head", ["head"]); H.dead((.80, .78, .74), 901, warm=.1, vein=.5)
    inside = smooth(-.03, .0, H.Q[..., 2]) * (1 - H.eyeball()); H.mix((.006, .004, .004), inside * .985)   # under the sack there is only dark
    H.eyes("pale"); H.save("true_hurler_head", mask=True)
    B = Paint(o, J, src, "body", ["body"], hands=HANDS); B.dead((.76, .74, .70), 902, warm=.1, vein=1.1, mottle=.45)
    B.mix((.09, .07, .05), np.clip(smooth(.5, .75, B.noise(20, 904)) * .5 + B.w["hands"] * .45, 0, 1)); B.save("true_hurler_body", smooth_=.24)
    grain("true_hurler_rag", (.085, .072, .06), 72, kind="cloth"); grain("true_wood", (.17, .095, .045), 78, kind="linen", meters=.08, two=False, smooth_=.35)
    flat("true_rope", (.30, .24, .14), .15); flat("true_twine", (.035, .025, .018), .1); flat("true_china", (.72, .70, .62), .8); flat("true_tin", (.38, .37, .34), .6, .9); flat("true_blue", (.05, .09, .28), .8)
    dress(o, {"head": "true_hurler_head", "body": "true_hurler_body"})
    h = at(J, "head"); sack, ring = sack_head(o, J, eyes, mouth); sb = surface(sack)
    def onsack(x, z, lift=.0): 
        q = sb.ray_cast(Vector((h[0] + x, h[1] + .4, h[2] + z)), Vector((0, -1, 0)), .6)[0]
        return None if q is None else np.array(q) + V(0, lift, 0)
    r = random.Random(906); p = Part("rope")
    for dz, k in ((-.052, 1.05), (-.064, 1.03)):
        loop_ = ring(dz, k); p.tube("true_rope", loop_ + loop_[:1], .0060, 7)
    knot = V(*ring(-.058)[2]) + V(0, .004, 0); p.ball("true_rope", tuple(knot), .013, n=10)
    for dx, L in ((.012, .22), (-.008, .16)): p.tube("true_rope", [tuple(knot), tuple(knot + V(dx, .030, -.06)), tuple(knot + V(dx * 1.6, .026, -L))], .0056, 7, .0035)
    rope = p.obj(); blend_weights(rope, lambda q: {"Neck": 1} if q[2] > h[2] - .10 else {"Spine2": 1})
    # the mouth: broken china for teeth, and what is left of the stitching that once held it shut
    p = Part("mouth")
    for k, x in enumerate(np.linspace(-.042, .042, 13)):
        mz = mouth[2] + 5.0 * x * x; half = .0135 * max(.25, 1 - (x / .054) ** 2) ** .5
        for s_ in (1, -1):
            if r.random() < .16: continue
            root = onsack(x, mz + s_ * (half + .006))
            if root is None: continue
            root = root + V(0, -.006, 0); tip = root + V(r.uniform(-.003, .003), r.uniform(0, .003), -s_ * (half + .006) * r.uniform(.75, 1.45))
            cone(p, "true_china", root, tip, r.uniform(.0030, .0048), 5)
    for x in (-.030, -.004, .027):
        mz = mouth[2] + 5.0 * x * x; a_, b_ = onsack(x - .006, mz + .021, .003), onsack(x + .006, mz - .021, .003)
        if a_ is None or b_ is None: continue
        mid = (a_ + b_) / 2 + V(0, .010, 0)
        if x == -.004: p.tube("true_twine", [tuple(a_), tuple(a_ + V(.002, .012, -.014)), tuple(a_ + V(.007, .008, -.034))], .0016, 5); p.tube("true_twine", [tuple(b_), tuple(b_ + V(-.003, .008, -.018))], .0016, 5)
        else: p.tube("true_twine", [tuple(a_), tuple(mid), tuple(b_)], .0017, 5)
    for i in range(9):   # the seam down one side of the face
        z = .185 - i * .024; a_, b_ = onsack(.066, z + .006, .002), onsack(.082, z - .004, .002)
        if a_ is not None and b_ is not None: p.tube("true_twine", [tuple(a_), tuple(b_)], .0015, 5)
    maw = rigid(p.obj(), "head")
    sf = surface(o); p = Part("stuck")
    plate(p, h + V(.055, .02, .195), (.5, -.05, .85), (0, 1, .1), .070, 909)
    shard(p, "true_china", h + V(-.085, .05, .17), V(-.8, .4, .45), .055, 911); cutlery(p, "true_tin", h + V(-.05, 0, .21), (-.4, .1, .9), "fork", .085)
    stuck = rigid(p.obj(), "head")
    more = []
    def limb(bone, nxt, t, d, far=.085):
        a_, b_ = at(J, bone), at(J, nxt); c = a_ + (b_ - a_) * t; d = V(*d) / np.linalg.norm(d); return hit(sf, tuple(c), d, -.004, far=far), d
    p = Part("knife"); q, d = limb("R UpperArm", "R Forearm", .10, (.55, .35, .75)); knife(p, q, d, V(0, 1, 0), .19); more.append(rigid(p.obj(), "R UpperArm"))
    p = Part("plate"); q, d = limb("L UpperArm", "L Forearm", .18, (-.8, .25, .55)); plate(p, q, d, V(0, 1, 0), .078, 912); more.append(rigid(p.obj(), "L UpperArm"))
    p = Part("chest"); q = hit(sf, tuple(at(J, "Spine2") + V(.06, 0, .02)), (.15, 1, .15), -.004, far=.24); knife(p, q, (.25, 1, .25), V(0, 0, 1), .15)
    q = hit(sf, tuple(at(J, "Spine1") + V(-.07, 0, .04)), (-.3, 1, .05), -.004, far=.24); plate(p, q, (-.35, 1, .1), V(0, 0, 1), .055, 913); more.append(rigid(p.obj(), "Spine2"))
    for bone, n_ in (("R UpperArm", 4), ("L UpperArm", 3), ("Spine2", 7), ("R Forearm", 3), ("L Forearm", 3)):
        p = Part("more")
        nxt = {"R UpperArm": "R Forearm", "L UpperArm": "L Forearm", "Spine2": "Neck", "R Forearm": "handR", "L Forearm": "handL"}[bone]; a_, b_ = at(J, bone), at(J, nxt)
        for i in range(n_):
            c = a_ + (b_ - a_) * r.uniform(.15, .85); axis = (b_ - a_) / np.linalg.norm(b_ - a_)
            d = V(r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-.2, 1)); d = d - axis * (d @ axis) if bone != "Spine2" else V(r.uniform(-1, 1), r.choice((-1, 1)) * r.uniform(.4, 1), r.uniform(0, .8))
            d = d / max(np.linalg.norm(d), 1e-6); q = hit(sf, tuple(c), d, -.002, far=.2 if bone == "Spine2" else .085)
            if i % 2: cutlery(p, "true_tin", q, d, "fork", r.uniform(.06, .11))
            else: shard(p, "true_china" if i % 4 else "true_blue", q, d, r.uniform(.035, .065), 930 + i + n_ * 11)
        more.append(rigid(p.obj(), bone))
    hip = at(J, "hips")[2]
    trousers = shell(o, J, lambda P, W: (W("hips", *LEGS, "Spine") > .6) & (P[:, 2] < hip + .08) & (P[:, 2] > at(J, "L Foot")[2] + .07), "true_hurler_rag", gap=.009, wrinkle=.012, tear=.08, seed=74, name="trousers", ragged=.26)
    grain("true_hurler_shirt", (.235, .215, .185), 75, kind="linen", var=.4)
    shirt = shell(o, J, lambda P, W: (W("Spine", "Spine1", "Spine2", "hips", "R Clavicle", "L Clavicle", "R UpperArm", "L UpperArm") > .55) & (P[:, 2] > hip - .02), "true_hurler_shirt", gap=.012, wrinkle=.011, tear=.04, seed=76, name="shirt", ragged=.22)
    finish("true_hurler", o, J, [trousers, shirt, sack, rope, maw, stuck, *more])

# ------------------------------------------------------------------ Magpie (poltergeist): everything that shines comes home with it
def feather_tex(name):
    n = 512; Y, X = np.mgrid[0:n, 0:n] / n; rgba = np.zeros((n, n, 4)); r = np.random.default_rng(5)
    for col, (white, sheen) in enumerate(((0, (.03, .04, .07)), (0, (.02, .05, .05)), (1, (.03, .03, .04)), (0, (.015, .015, .02)))):
        x = (X * 4 - col) - .5; inside = (X * 4 >= col) & (X * 4 < col + 1); w = .40 * np.sin(np.pi * np.clip(Y * .93 + .05, 0, 1)) ** .75 * (1 - .45 * Y)
        barb = ((Y * 60 + np.abs(x) * 34) % 1); split = ((Y * 7.3 + col * .37 + (x > 0) * .5) % 1 < .035) & (np.abs(x) > w * .45)
        a = inside & (np.abs(x) < w * (1 - .1 * (barb > .8))) & ~split; c = np.array(sheen) * (1.0 + 1.6 * barb[..., None]) + r.random((n, n, 1)) * .02
        if white: c = np.where(((Y > .42) & (np.abs(x) > .02))[..., None], np.array((.62, .63, .60)) * (.75 + .3 * barb[..., None]), c)
        shaft = inside & (np.abs(x) < .018 * (1 - .6 * Y))
        rgba[..., :3] = np.where(a[..., None], c, rgba[..., :3]); rgba[..., :3] = np.where(shaft[..., None], np.array((.10, .09, .09)), rgba[..., :3]); rgba[..., 3] = np.maximum(rgba[..., 3], (a | shaft).astype(float))
    return leafmat(name, rgba, .55)

def mandible(p, mat, pts, w, up, down, n=26, ridge=.0):
    """One half of a beak: a hooked horn lofted along a curve, w wide at the root, coming to a point."""
    pts = [V(*q) for q in pts]; rings = []
    def along(t):   # a Bezier through the four points
        a, b, c, d = pts; u = 1 - t; return a * u ** 3 + b * 3 * u * u * t + c * 3 * u * t * t + d * t ** 3
    for i in range(n + 1):
        t = i / n; c = along(t); d = along(min(1, t + .02)) - along(max(0, t - .02)); d /= np.linalg.norm(d)
        side = V(1, 0, 0); top = np.cross(side, d); top /= np.linalg.norm(top)
        if top[2] < 0: top = -top
        k = ((1 - t) ** .75 + .012) * (1 + .030 * math.sin(t * 74) * (1 - t))
        ring = []
        for j in range(20):
            a = 2 * math.pi * j / 20; ca, sa = math.cos(a), math.sin(a)
            ring.append(c + side * ca * w * k * (1 + .1 * (1 - abs(sa))) + top * (sa * (up if sa > 0 else down) * k + ridge * k * max(0, sa) ** 8))
        rings.append(ring)
    for i in range(n):
        for j in range(20): p.quad(mat if i < n * .80 else "true_magpie_tip", rings[i][j], rings[i][(j + 1) % 20], rings[i + 1][(j + 1) % 20], rings[i + 1][j])
    p.quad(mat, *[rings[0][j] for j in (0, 5, 10, 15)][::-1])

def magpie():
    fingers = {f"{q} Finger{f}{e}": (1.6 if f != "0" else 1.3, .66) for q in "LR" for f in "01234" for e in ("", "1", "2")}
    o, J, src = load("Sports_Female_01", {**THIN, "Neck": (1.35, .66), "handL": (1.2, .8), "handR": (1.2, .8), **fingers})
    sculpt(o, J, gaunt(1.2, 1.3))
    nose = head(J, "MNose")
    dent(o, J, tuple(nose + V(0, -.004, .004)), (.018, .022, .026), (0, .030, -.012)); dent(o, J, tuple(nose + V(0, .002, -.012)), (.010, .02, .012), (0, .016, -.018))
    push(o, "jaw", (0, .004, -.004)); push(o, ("REyeBlinkTop", "LEyeBlinkTop"), (0, 0, .0045)); push(o, ("REyeBlinkBottom", "LEyeBlinkBottom"), (0, 0, -.002))
    H = Paint(o, J, src, "head", ["head"]); H.bald(1006); H.dead((.98, .98, .96), 1001, warm=.05, vein=.5, contrast=1.15, mottle=.35)
    H.c = np.clip(H.c * 1.3 + .08, 0, 1); H.sockets(1.0, (.012, .008, .016), 1.35); H.hollow(1.0); H.creases(.5, 75, 1002)
    # the black hood of the bird: over the brow and back, and running down from each eye
    z = H.Q[..., 2]; x = H.Q[..., 0]; brow = head(J, "MMiddleEyebrow")[2]
    edge = brow + .006 - .020 * np.exp(-(x / .012) ** 2) + .012 * (H.noise(120, 1007, 3) - .5)
    hood = np.clip(smooth(edge - .004, edge + .006, z) + smooth(.056, .068, np.abs(x) + .008 * (H.noise(140, 1008) - .5)) + smooth(.05, .02, H.Q[..., 1]) * smooth(.0, .03, z), 0, 1) * (1 - H.eyeball())
    streak = noise3(H.Q * V(6, 1, 1), 90, 1009); H.mix((.010, .012, .022), hood * .98); H.mix((.03, .075, .095), hood * smooth(.62, .8, streak) * .8); H.h += hood * (streak - .5) * .0012
    for s_ in (-1, 1):
        e = head(J, "REye" if s_ > 0 else "LEye"); H.run(e[0] + s_ * .004, e[2] - .008, .075, .0034, (.012, .008, .014), .9, 1010 + (s_ > 0), True)
    H.mix((.03, .008, .01), np.clip(H.blob((head(J, "MUpperLip") + head(J, "MBottomLip")) / 2, (.026, .04, .016)) * 1.6, 0, 1))
    H.eyes("black"); H.save("true_magpie_head", up=2, mask=True)
    B = Paint(o, J, src, "body", ["body"], hands=HANDS); B.dead((.84, .84, .86), 1003, warm=.1, vein=1.1); B.mix((.035, .03, .035), B.w["hands"] * smooth(.40, .68, B.noise(22, 1004)) * .9); B.save("true_magpie_body", smooth_=.4)
    grain("true_magpie_coat", (.040, .042, .058), 81, kind="wool"); grain("true_magpie_skirt", (.060, .054, .052), 82, kind="linen"); grain("true_magpie_bib", (.62, .61, .56), 87, kind="linen", var=.4); grain("true_magpie_horn", (.068, .058, .050), 88, kind="linen", meters=.05, var=.9, two=False, smooth_=.46); grain("true_magpie_tip", (.24, .20, .14), 90, kind="linen", meters=.05, var=.8, two=False, smooth_=.5); flat("true_glass", (.004, .004, .006), .93)
    flat("true_silver", (.74, .74, .72), .8, .95); flat("true_coin", (.80, .80, .78), .86, .9, glow=(.10, .10, .095)); flat("true_brass", (.52, .38, .13), .55, .9); flat("true_twine", (.16, .12, .08), .1); flat("true_black", (.012, .01, .01), .2); flat("true_nail", (.035, .03, .03), .75); flat("true_face_", (.80, .78, .66), .9)
    feather_tex("true_magpie_feather_hair")
    dress(o, {"head": "true_magpie_head", "body": "true_magpie_body"}); opacity(o, J, src, "true_magpie_lash_hair", (.03, .03, .035)); dress(o, {"opacity": "true_magpie_lash_hair"})
    hip = at(J, "hips")[2]; knee = at(J, "L Calf")[2]
    coat = shell(o, J, lambda P, W: (W(*TORSO, *ARMS) > .55) & (P[:, 2] > hip - .05), "true_magpie_coat", gap=.018, wrinkle=.012, tear=.08, seed=83, name="coat", ragged=.2)
    back = skirt(J, o, "true_magpie_coat", hip + .08, knee * .55, (.15, .12), (.24, .22), 84, depth=.03, folds=10, ragged=.3, tear=.25, trail=.12, arc_=(math.pi / 2 + .75, math.pi * 2.5 - .75))
    under = skirt(J, o, "true_magpie_skirt", hip + .06, knee * .70, (.138, .108), (.18, .15), 85, depth=.028, folds=12, ragged=.28, tear=.2)
    drape_weights([back, under], o, J)
    r = random.Random(1005); sf = surface(o); feathers = []
    def feather(p, q, along, out, L, w, col):
        along = np.array(along) / np.linalg.norm(along); out = np.array(out) / np.linalg.norm(out); side = np.cross(along, out); side /= max(np.linalg.norm(side), 1e-6)
        a = np.array(q); b = a + along * L + out * .012
        p.quad("true_magpie_feather_hair", a - side * w, a + side * w, b + side * w, b - side * w)
        p.bm.faces.ensure_lookup_table(); f = p.bm.faces[-1]
        for l, uv_ in zip(f.loops, ((col / 4, 1), ((col + 1) / 4, 1), ((col + 1) / 4, 0), (col / 4, 0))): l[p.uv].uv = uv_
    for bone, nxt, n_, rad in (("R UpperArm", "R Forearm", 26, .09), ("L UpperArm", "L Forearm", 26, .09), ("R Forearm", "handR", 12, .07), ("L Forearm", "handL", 12, .07), ("Spine2", "Neck", 60, .22), ("Spine1", "Spine2", 30, .22)):
        p = Part("f"); a_, b_ = at(J, bone), at(J, nxt); axis = (b_ - a_) / np.linalg.norm(b_ - a_)
        for i in range(n_):
            c = a_ + (b_ - a_) * r.uniform(0, 1)
            if bone.startswith("Spine"):
                ang = r.uniform(math.pi * .95, math.pi * 2.05) if r.random() < .8 else r.uniform(.15, .75) * r.choice((1, -1)) + math.pi / 2 + r.choice((-.9, .9)); d = V(math.cos(ang), math.sin(ang), r.uniform(0, .5)); q = hit(sf, tuple(c), d, .022, far=.24); along = V(d[0] * .35, d[1] * .35, -1)
            else:
                d = V(r.uniform(-1, 1), r.uniform(-1, .4), r.uniform(-.2, 1)); d = d - axis * (d @ axis); d /= max(np.linalg.norm(d), 1e-6); q = hit(sf, tuple(c), d, .020, far=rad); along = axis * .6 + d * .45 + V(0, -.3, -.2)
            feather(p, q, along, d, r.uniform(.07, .17), r.uniform(.013, .024), r.choice((0, 0, 1, 1, 2, 3, 3)))
        feathers.append(rigid(p.obj(), bone))
    # the white of her: a bib down the front and the bars across her shoulders
    bib = shell(o, J, lambda P, W: (W("Spine", "Spine1", "Spine2", "hips") > .5) & (P[:, 1] > at(J, "Spine2")[1] + .02) & (np.abs(P[:, 0]) < .012 + .085 * smooth(at(J, "Spine")[2] - .06, at(J, "Neck")[2] - .03, P[:, 2])) & (P[:, 2] < at(J, "Neck")[2] - .02) & (P[:, 2] > hip + .06), "true_magpie_bib", gap=.024, wrinkle=.008, seed=89, name="bib", ragged=.2)
    for bone, nxt in (("R UpperArm", "R Forearm"), ("L UpperArm", "L Forearm")):
        p = Part("w"); a_, b_ = at(J, bone), at(J, nxt); axis = (b_ - a_) / np.linalg.norm(b_ - a_)
        for i in range(34):
            c = a_ + (b_ - a_) * r.uniform(-.05, .6); out_ = V(1 if bone[0] == "R" else -1, 0, 0) * (1 if a_[0] * (1 if bone[0] == "R" else -1) > 0 else -1)
            d = out_ * r.uniform(.2, 1) + V(0, r.uniform(-.7, .9), r.uniform(.2, 1)); d = d - axis * (d @ axis); d /= max(np.linalg.norm(d), 1e-6)
            feather(p, hit(sf, tuple(c), d, .030, far=.09), axis + d * .16, d, r.uniform(.09, .15), r.uniform(.016, .024), 2)
        feathers.append(rigid(p.obj(), bone))
    # the head: a crest and a ruff of feathers, a great hooked beak, and two new silver coins for eyes
    head_ = []; h = at(J, "head"); skull = surface(o); mid = h + V(0, .035, .095)
    p = Part("crest")
    for i in range(190):
        a = r.uniform(0, 2 * math.pi); el = r.uniform(-.15, 1.45); d = V(math.cos(el) * math.sin(a), math.cos(el) * math.cos(a), math.sin(el))
        if d[1] > .35 and d[2] < .80: continue
        q = hit(skull, tuple(mid), d, .002, far=.16); back_ = V(d[0] * .35, -1, .25 * d[2] + .10)
        back_ = back_ - d * min(0, back_ @ d); feather(p, q, back_, d, r.uniform(.05, .10) + .07 * max(0, d[2]) * r.random(), r.uniform(.009, .015), r.choice((0, 1, 3, 3)))
    head_.append(rigid(p.obj(), "head"))
    p = Part("down"); brow_ = head(J, "MMiddleEyebrow")[2]
    for i in range(620):
        a = r.uniform(0, 2 * math.pi); el = r.uniform(-.55, 1.5); d = V(math.cos(el) * math.sin(a), math.cos(el) * math.cos(a), math.sin(el))
        q = hit(skull, tuple(mid), d, .0025, far=.16); c_ = q - h
        if c_[1] > .045 and c_[2] < brow_ + .012: continue
        back_ = V(d[0] * .3, -1, -.35); back_ = back_ - d * (back_ @ d); back_ /= max(np.linalg.norm(back_), 1e-6)
        feather(p, q, back_ + d * .10, d, r.uniform(.028, .048), r.uniform(.0065, .0095), r.choice((0, 0, 1, 3)))
    head_.append(rigid(p.obj(), "head"))
    p = Part("ruff"); neck = at(J, "Neck")
    for i in range(110):
        a = r.uniform(0, 2 * math.pi); d = V(math.sin(a), math.cos(a), 0); z_ = neck[2] + r.uniform(-.03, .03) - .025 * max(0, d[1])
        q = hit(sf, (neck[0], neck[1] + .012, z_), d, .012, far=.12); feather(p, q, d * .55 + V(0, 0, -1), d, r.uniform(.07, .13), r.uniform(.012, .018), r.choice((0, 1, 3)))
    head_.append(rigid(p.obj(), "Spine2"))
    e = (head(J, "REye") + head(J, "LEye")) / 2
    p = Part("beak"); mandible(p, "true_magpie_horn", [h + V(0, .100, e[2] - .012), h + V(0, .165, e[2] - .012), h + V(0, .215, e[2] - .038), h + V(0, .212, e[2] - .110)], .025, .022, .012, ridge=.004)
    for s_ in (-1, 1): p.ball("true_black", tuple(h + V(s_ * .0125, .140, e[2] - .012)), .0036, (.6, 1.8, .6), n=10)
    head_.append(rigid(p.obj(), "head"))
    mz = ((head(J, "MUpperLip") + head(J, "MBottomLip")) / 2)[2]
    p = Part("underbeak"); mandible(p, "true_magpie_horn", [h + V(0, .092, mz - .008), h + V(0, .135, mz - .020), h + V(0, .165, mz - .030), h + V(0, .188, mz - .030)], .018, .006, .014); head_.append(rigid(p.obj(), "jaw"))
    p = Part("coins")
    for bone in ("REye", "LEye"):
        c = at(J, bone) + V(0, .0085, 0); out_ = V((c - h)[0] * 2.2, 1, 0); out_ /= np.linalg.norm(out_)
        p.ball("true_glass", tuple(c - V(0, .001, 0)), .0126, n=28)
        u_ = np.cross(out_, (0, 0, 1)); u_ /= np.linalg.norm(u_); v_ = np.cross(u_, out_)
        p.tube("true_coin", [tuple(c - V(0, .001, 0) + out_ * .0112 + (u_ * math.cos(a) + v_ * math.sin(a)) * .0068) for a in np.linspace(0, 2 * math.pi, 29)], .00105, 6)
        p.ball("true_coin", tuple(c + out_ * .0113 + u_ * .0022 + v_ * .0030), .0011, n=8)
    head_.append(rigid(p.obj(), "head"))
    # what it has taken, hung where it can hear it
    bits = []
    def key(p, at_, mat):
        p.tube(mat, [tuple(at_ + V(math.cos(a) * .012, 0, math.sin(a) * .012 - .012)) for a in np.linspace(0, 2 * math.pi, 14)], .0022, 6); p.tube(mat, [tuple(at_ + V(0, 0, -.024)), tuple(at_ + V(0, 0, -.068))], .0030, 7)
        for z in (-.058, -.068): p.tube(mat, [tuple(at_ + V(0, 0, z)), tuple(at_ + V(.014, 0, z))], .0027, 5)
    def watch(p, at_):
        p.cyl("true_brass", tuple(at_ + V(0, 0, -.025)), .024, .010, rot=(90, 0, 0), n=32, bevel=.002); p.cyl("true_face_", tuple(at_ + V(0, .0052, -.025)), .019, .001, rot=(90, 0, 0), n=32, bevel=0)
        p.tube("true_black", [tuple(at_ + V(0, .007, -.025)), tuple(at_ + V(.011, .007, -.018))], .0009, 4); p.tube("true_black", [tuple(at_ + V(0, .007, -.025)), tuple(at_ + V(-.004, .007, -.040))], .0007, 4)
    front = [(x, z) for x, z in ((-.10, .30), (-.065, .18), (-.028, .33), (.02, .22), (.06, .31), (.095, .19), (-.11, .04), (.11, .05), (-.05, .01), (.05, .02), (.005, .10))]
    for i, (x, z) in enumerate(front):
        zz = hip + z; q = hit(sf, (x, 0, zz), (0, 1, 0), .030, far=.25); drop_ = r.uniform(.02, .10); end = q + V(0, .006, -drop_); bone = "Spine2" if z > .24 else "Spine1" if z > .12 else "hips"
        p = Part("bit"); p.tube("true_twine", [tuple(q + V(0, -.012, .004)), tuple(end)], .0013, 4)
        if i % 4 == 0: key(p, end, "true_silver" if i % 8 else "true_brass")
        elif i % 4 == 1: cutlery(p, "true_silver", end + V(0, 0, .008), (0, .04, -1), "spoon", .085)
        elif i % 4 == 2: watch(p, end)
        else: key(p, end, "true_brass"); key(p, end + V(.012, .004, -.004), "true_silver")
        bits.append(rigid(p.obj(), bone))
    for k, (z0, sag) in enumerate(((.33, .07), (.22, .085), (.08, .06))):
        p = Part("garland"); n_ = 19
        for i in range(n_):
            t = i / (n_ - 1); x = -.12 + .24 * t; z = hip + z0 - sag * math.sin(math.pi * t) + (.02 * k) * (t - .5)
            q = hit(sf, (x, 0, z), (x * .5, 1, 0), .040, far=.25)
            if i: p.tube("true_twine", [tuple(prev), tuple(q)], .0012, 4)
            p.cyl("true_coin" if i % 3 else "true_brass", tuple(q + V(0, .003, -.011)), r.uniform(.0085, .0125), .0022, rot=(90, r.uniform(-25, 25), r.uniform(-30, 30)), n=18, bevel=.0004); prev = q
        bits.append(rigid(p.obj(), "Spine2" if z0 > .24 else "Spine1" if z0 > .12 else "hips"))
    finish("true_magpie", o, J, [coat, back, under, bib, *head_, *feathers, *bits, *claws(J, "true_nail", .030, .0046)])

# ------------------------------------------------------------------ Landlady (poltergeist): it is still her house, and the chairs go where she puts them
def landlady():
    o, J, src = load("Female_Adult_04", {"Neck": (1.55, .72), "Spine": (1.06, .86), "Spine1": (1.08, .84), "Spine2": (1.04, .9), **both("UpperArm", (1.04, .84)), **both("Forearm", (1.08, .8)), **both("Thigh", (1.08, .86)), **both("Calf", (1.08, .86)), "handL": (1.12, .84), "handR": (1.12, .84)}, cut=("opacity",))
    sculpt(o, J, gaunt(1.1, 1.15))
    # a mouth that has not approved of anything in seventy years
    push(o, ("MUpperLip", "LUpperlip", "RUpperlip", "MBottomLip", "LMouthBottom", "RMouthBottom"), (0, -.0045, 0)); push(o, "LMouthCorner", (.001, -.003, -.008)); push(o, "RMouthCorner", (-.001, -.003, -.008)); push(o, ("LOuterEyebrow", "ROuterEyebrow"), (0, 0, .004)); push(o, "MMiddleEyebrow", (0, 0, -.004))
    push(o, ("REyeBlinkTop", "LEyeBlinkTop"), (0, 0, .0028))
    H = Paint(o, J, src, "head", ["head"]); photo = H.c.copy(); H.dead((.93, .88, .82), 1101, warm=.14, vein=.7, mottle=.55, contrast=1.35)
    H.sockets(.75, (.09, .03, .035)); H.hollow(1.35); H.creases(1.0, 62, 1102)
    for x in (-1, 1):   # the two deep lines from nose to mouth
        a_ = head(J, "MNose") + V(x * .018, -.018, -.004); b_ = head(J, "LMouthCorner" if x < 0 else "RMouthCorner") + V(x * .006, -.004, -.008)
        t_ = np.clip(((H.Q - a_) @ (b_ - a_)) / ((b_ - a_) @ (b_ - a_)), 0, 1); d_ = np.linalg.norm(H.Q - a_ - t_[..., None] * (b_ - a_), axis=-1); line = np.exp(-(d_ / .0028) ** 2); H.mul((.55, .40, .40), line * .8); H.h -= line * .0014
    H.lips((.20, .09, .09), .8); H.eyes("white")
    scalp = H.scalp(); comb = noise3(H.Q * np.array((9.0, 1.0, 1.0)), 110, 1103); H.c = H.c * (1 - scalp[..., None]) + (np.array((.15, .145, .14)) * (.45 + 1.1 * comb[..., None])) * scalp[..., None]
    part_ = np.exp(-(H.Q[..., 0] / .0022) ** 2) * scalp * smooth(.02, .06, H.Q[..., 1]); H.mix((.46, .40, .36), part_ * .8); H.h += scalp * (comb - .5) * .0009; H.save("true_landlady_head", up=2, mask=True)
    B = Paint(o, J, src, "body", ["body"], skin=HANDS + NECK); suit = B.c.copy(); B.dead((.93, .88, .82), 1104, warm=.14, vein=.9, mottle=.6); k = smooth(.4, .6, B.w["skin"])[..., None]
    B.c = np.clip((suit @ LUM) * .16 + .012, 0, 1)[..., None] * (1 - k) + B.c * k; B.save("true_landlady_body", smooth_=.3)
    grain("true_landlady_dress", (.062, .040, .050), 91, kind="linen", var=.3, meters=.3, two=False); grain("true_landlady_skirt", (.062, .040, .050), 92, kind="linen", var=.35, meters=.3); grain("true_landlady_apron", (.56, .53, .45), 93, kind="linen", var=.22, meters=.3)
    flat("true_silver", (.62, .62, .60), .78, .95); flat("true_brass", (.52, .38, .13), .55, .9); grain("true_landlady_bun", (.16, .155, .15), 94, kind="linen", var=.9, meters=.05, two=False, smooth_=.35)
    dress(o, {"head": "true_landlady_head", "body": "true_landlady_body"})
    hip = at(J, "hips")[2]; neck = at(J, "Neck"); h = at(J, "head"); waist = at(J, "Spine")[2] + .02
    bodice = shell(o, J, lambda P, W: (W(*TORSO, *ARMS) + W("Neck") > .55) & (P[:, 2] > hip - .06) & (P[:, 2] < h[2] - .040), "true_landlady_dress", gap=.008, wrinkle=.003, seed=95, name="bodice")
    sk = skirt(J, o, "true_landlady_skirt", waist, .018, (.135, .108), (.275, .265), 96, rows=40, depth=.045, folds=16, ragged=.015, trail=.07)
    apron = skirt(J, o, "true_landlady_apron", waist - .012, hip * .36, (.142, .116), (.238, .232), 97, cols=72, rows=30, depth=.012, folds=16, ragged=.02, arc_=(math.pi / 2 - .78, math.pi / 2 + .78))
    drape_weights([sk, apron], o, J)
    p = Part("band"); cy = at(J, "Spine")[1] * .6
    for z_, rr in ((waist, 1.07), (waist - .018, 1.09)): p.tube("true_landlady_apron", [(math.cos(a) * .136 * rr, cy + math.sin(a) * .109 * rr, z_) for a in np.linspace(0, 2 * math.pi, 48)], .008, 8)
    p.tube("true_brass", [(math.cos(a) * .132 , cy + math.sin(a) * .106 , 0) for a in (0, .01)], .001, 4) if False else None
    ring = V(.125, cy + .075, waist - .07); p.tube("true_brass", [tuple(ring + V(math.cos(a) * .026, .004, math.sin(a) * .026)) for a in np.linspace(0, 2 * math.pi, 28)], .0028, 7); p.tube("true_brass", [tuple(ring + V(0, 0, .026)), (ring[0] - .02, ring[1] - .02, waist)], .0022, 5)
    r = random.Random(1105)
    for i in range(6):
        a = -1.9 + i * .22 + r.uniform(-.05, .05); q = ring + V(math.cos(a) * .026, .006 + i * .002, math.sin(a) * .026); tip = q + V(math.cos(a) * .035, .004, math.sin(a) * .075 - .01)
        p.tube("true_silver" if i % 2 else "true_brass", [tuple(q), tuple(tip)], .0028, 6); p.tube("true_silver" if i % 2 else "true_brass", [tuple(tip), tuple(tip + V(.012, 0, .002))], .0035, 5)
    band = p.obj(); rigid(band, "hips")
    p = Part("collar"); sf = surface(o)
    for z_ in (h[2] - .042, h[2] - .030): p.tube("true_landlady_apron", [tuple(hit(sf, (neck[0], neck[1] + .012, z_), (math.cos(a), math.sin(a), 0), .006, far=.10)) for a in np.linspace(0, 2 * math.pi, 40)], .0046, 7)
    p.ball("true_silver", tuple(hit(sf, (neck[0], neck[1] + .012, h[2] - .036), (0, 1, 0), .014, far=.10)), .0085, (1, .6, 1.15), n=16)
    collar = rigid(p.obj(), "Neck")
    back = crown(o, J, (0, -1, .55), gap=.0); p = Part("bun"); p.ball("true_landlady_bun", tuple(back + V(0, -.018, .008)), .040, (1.05, .8, 1), n=24)
    p.tube("true_landlady_bun", [tuple(back + V(math.cos(a) * .030, -.040, .008 + math.sin(a) * .030)) for a in np.linspace(0, 2 * math.pi * 1.6, 40)], .0075, 8, .003)
    p.tube("true_silver", [tuple(back + V(-.06, -.03, .045)), tuple(back + V(.055, -.035, -.012))], .0022, 6)
    bun = rigid(p.obj(), "head")
    finish("true_landlady", o, J, [bodice, sk, apron, band, collar, bun])

# ------------------------------------------------------------------ Night Hag (demon): sits on sleepers
def night_hag():
    fingers = {f"{q} Finger{f}{e}": (1.55 if f != "0" else 1.25, .7) for q in "LR" for f in "01234" for e in ("", "1", "2")}
    o, J, src = load("Sports_Female_01", {**THIN, **both("UpperArm", (1.22, .58)), **both("Forearm", (1.34, .55)), **both("Thigh", (1.04, .58)), **both("Calf", (1.06, .54)), "Spine1": (1, .68), "Spine2": (1, .76), "Neck": (1.3, .6), "handL": (1.25, .8), "handR": (1.25, .8), **fingers}, cut=("opacity",))
    sculpt(o, J, gaunt(1.8, 1.9))
    # delighted to find you lying there: a mouth far too wide, the corners drawn up, eyes stretched open
    push(o, "jaw", (0, .012, -.018)); push(o, "LMouthCorner", (-.017, -.010, .010)); push(o, "RMouthCorner", (.017, -.010, .010)); push(o, ("MUpperLip", "LUpperlip", "RUpperlip"), (0, -.004, .006)); push(o, ("MBottomLip", "LMouthBottom", "RMouthBottom"), (0, -.003, -.003))
    push(o, ("REyeBlinkTop", "LEyeBlinkTop"), (0, 0, .0055)); push(o, ("REyeBlinkBottom", "LEyeBlinkBottom"), (0, 0, -.003)); push(o, ("LOuterEyebrow", "ROuterEyebrow"), (0, 0, .008)); push(o, "MMiddleEyebrow", (0, .004, -.006))
    nose = head(J, "MNose"); dent(o, J, tuple(nose), (.014, .02, .022), (0, .022, -.017)); dent(o, J, tuple(nose + V(0, 0, .018)), (.010, .02, .010), (0, .008, 0)); dent(o, J, (0, .112, -.012), (.018, .022, .016), (0, .022, -.012))
    mc = (head(J, "LMouthCorner") + head(J, "RMouthCorner")) / 2; mid = (head(J, "MUpperLip") + head(J, "MBottomLip")) / 2
    H = Paint(o, J, src, "head", ["head"]); photo = H.c.copy(); H.bald(1206); H.dead((.78, .74, .60), 1201, warm=.07, vein=1.1, mottle=1.0, contrast=1.4)
    H.sockets(1.0, (.035, .012, .008), 1.35); H.hollow(1.5); H.creases(.55, 95, 1202)
    for i, (x0, y0, z0, rad) in enumerate(((.030, .112, .045, .0045), (-.012, .140, .024, .0036), (-.046, .09, .10, .0036), (.018, .10, .155, .005), (-.035, .095, .15, .0028))):
        w_ = H.blob((x0, y0, z0), (rad, rad, rad)); H.mix((.09, .05, .03), np.clip(w_ * 2, 0, 1)); H.h += w_ * .0025
    m = mid + V(0, -.012, -.006); gape = np.exp(-((H.Q[..., 0] / .036) ** 4 + ((H.Q[..., 2] - m[2] - 5.0 * H.Q[..., 0] ** 2) / .0095) ** 4)) * smooth(.055, .075, H.Q[..., 1]) * (1 - H.eyeball())
    H.mix((.045, .004, .006), np.clip(gape * 1.4, 0, 1))
    H.eyes("pale"); H.mix((.66, .50, .14), H.eyeball() * smooth(.0055, .0085, np.hypot(H.X - .263, H.Y - .931)) * .62); H.mix((.30, .03, .01), H.eyeball() * smooth(.022, .040, np.hypot(H.X - .263, H.Y - .931)) * .7)
    H.mix((.20, .19, .17), H.scalp() * .6); H.r = np.where(H.eyeball() > .5, H.r, np.maximum(H.r, .42)); H.save("true_hag_head", up=2, mask=True)
    B = Paint(o, J, src, "body", ["body"], hands=HANDS, feet=FEET); B.dead((.74, .71, .58), 1203, warm=.07, vein=1.2, mottle=1.0, contrast=1.35); B.creases(.4, 70, 1204)
    B.mix((.07, .05, .025), np.clip(B.w["hands"] + B.w["feet"], 0, 1) * smooth(.35, .68, B.noise(24, 1205)) * .85); B.save("true_hag_body", smooth_=.3)
    grain("true_hag_shift", (.25, .215, .155), 101, kind="linen", var=.7, meters=.3); flat("true_hag_nail", (.13, .095, .05), .55); grain("true_hag_tooth", (.60, .47, .22), 106, kind="linen", var=.6, meters=.02, two=False, smooth_=.55)
    dress(o, {"head": "true_hag_head", "body": "true_hag_body"})
    # long crooked teeth, top and bottom, that do not meet
    sf = surface(o); h = at(J, "head"); r = random.Random(1207); p = Part("teeth")
    def face_(x, z):
        q = sf.ray_cast(Vector((h[0] + x, h[1] + .4, h[2] + z)), Vector((0, -1, 0)), .6)[0]
        return None if q is None or q.y - h[1] < .05 else np.array(q)
    for row in (1, -1):
        x = -.031 + (.002 if row < 0 else 0)
        while x < .032:
            line = m[2] + 5.0 * x * x; half = .0095 * max(.2, 1 - (x / .040) ** 4); root = face_(x, line + row * (half + .0015))
            if root is not None and r.random() > .12:
                L = half * r.uniform(.8, 1.7) + (.007 if r.random() < .22 else 0); root = root + V(0, -.002, 0)
                tip = root + V(r.uniform(-.0025, .0025), r.uniform(.002, .006), -row * L); cone(p, "true_hag_tooth", root, tip, r.uniform(.0018, .0031), 7)
            x += r.uniform(.0048, .0072)
    teeth = rigid(p.obj(), "head")
    hip = at(J, "hips")[2]; neck = at(J, "Neck")[2]; knee = at(J, "L Calf")[2]
    bodice = shell(o, J, lambda P, W: (W(*TORSO, "L UpperArm", "R UpperArm") > .55) & (P[:, 2] > hip - .03) & (P[:, 2] < neck - .05 - .06 * np.exp(-((P[:, 0] - .04) / .07) ** 2)), "true_hag_shift", gap=.010, wrinkle=.012, tear=.13, seed=103, name="bodice", ragged=.26, hang=.03)
    low = skirt(J, o, "true_hag_shift", hip + .07, knee * .9, (.128, .100), (.165, .140), 104, depth=.03, folds=12, ragged=.34, tear=.3)
    drape_weights([low], o, J)
    # thin grey hair, matted at the back and hanging in strings, none of it hiding the face
    locks = hair(o, J, "true_hag_hair", (.52, .51, .46), 105, n=330, length=.58, curtain=0, rad=(.073, .092, .104), crown=.192, y=.006, wet=.22, width=.75, fine=True); unveil(locks, J, .040, .165); hair_weights(locks, J)
    flat("true_hag_wire", (.30, .29, .26), .25); p = Part("wire"); mid_ = h + V(0, .035, .095)
    for i in range(70):   # the few wiry hairs left on the dome
        a = r.uniform(0, 2 * math.pi); el = r.uniform(.55, 1.5); d = V(math.cos(el) * math.sin(a), math.cos(el) * math.cos(a), math.sin(el))
        q = hit(sf, tuple(mid_), d, -.001, far=.16); back_ = V(d[0] * .6 + r.uniform(-.3, .3), -.9, r.uniform(-.1, .5)); back_ = back_ - d * min(0, back_ @ d); L = r.uniform(.018, .048)
        k1 = q + d * L * .35 + back_ * L * .25; k2 = k1 + back_ * L * .5 + V(r.uniform(-.015, .015), 0, -L * .15); k3 = k2 + back_ * L * .25 + V(r.uniform(-.02, .02), 0, -L * .45)
        p.tube("true_hag_wire", [tuple(q), tuple(k1), tuple(k2), tuple(k3)], .00028, 3, .00006)
    wire = rigid(p.obj(), "head")
    finish("true_night_hag", o, J, [bodice, low, locks, teeth, wire, *claws(J, "true_hag_nail", .056, .0062, .55)])

FORMS = dict(hurler=hurler, magpie=magpie, landlady=landlady, night_hag=night_hag, mourner=mourner, crooked_man=crooked_man, hollow_child=hollow_child, haint=haint, wailer=wailer, coal_man=coal_man, listener=listener, drowned=drowned)
if __name__ == "__main__":
    for key in sys.argv[1:] or list(FORMS): reset(); ADD.clear(); MATS.clear(); MATS.update(json.load(open(RES + "/materials.json"))); FORMS[key]()
