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

FORMS = dict(haint=haint, wailer=wailer)
if __name__ == "__main__":
    for key in sys.argv[1:] or list(FORMS): reset(); ADD.clear(); MATS.clear(); MATS.update(json.load(open(RES + "/materials.json"))); FORMS[key]()
