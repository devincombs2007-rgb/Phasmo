# Ashmaw, the demon: a hunched, charred thing with long clawed arms, goat legs, swept horns and a furnace in its chest.
# Sculpted from distance fields, painted and lit cracks baked to textures, rigged, and animated with its feet and claws
# placed by hand (two-bone solving), so that it plants on the floor and grips the rim of the hole it climbs out of.
#   python3 demon.py            builds Models/demon.bytes and bakes Textures/demon_skin*.jpg
#   python3 demon.py nobake     model and animation only
#   python3 demon.py shots DIR  also renders a few poses there to look at
import sys, random; from figure import *
from mathutils import Quaternion

HOLE_BACK = 1.55   # the hole's middle is this far behind where it finishes climbing out (Core: Rite.GapOut)
HOLE_R = 1.2

def joints():
    J = {"hips": (None, (0, -.10, 1.10), (0, -.09, 1.24)), "spine": ("hips", (0, -.09, 1.24), (0, -.07, 1.42)), "chest": ("spine", (0, -.07, 1.42), (0, .00, 1.70)),
         "neck": ("chest", (0, .00, 1.70), (0, .15, 1.80)), "head": ("neck", (0, .15, 1.80), (0, .20, 2.00)), "jaw": ("head", (0, .17, 1.80), (0, .34, 1.70))}
    for s, n in ((1, "R"), (-1, "L")):
        sh, el, wr = (s * .29, -.02, 1.62), (s * .50, -.09, 1.20), (s * .62, .02, .74)
        J["arm" + n] = ("chest", sh, el); J["fore" + n] = ("arm" + n, el, wr); J["hand" + n] = ("fore" + n, wr, (s * .645, .055, .63))
        for i in range(3):
            y = .11 - .06 * i; b = (s * (.655 + .006 * i), y, .625 + .008 * i); k = (s * (.70 + .004 * i), y + .012, .50 + .012 * i); e = (s * .71, y + .02, .385 + .02 * i)
            J[f"{n} Finger{i}"] = ("hand" + n, b, k); J[f"{n} Finger{i}1"] = (f"{n} Finger{i}", k, e)
        J[f"{n} Finger3"] = ("hand" + n, (s * .60, .09, .68), (s * .585, .17, .60)); J[f"{n} Finger31"] = (f"{n} Finger3", (s * .585, .17, .60), (s * .59, .21, .50))
        hip, knee, hock, ball = (s * .13, -.09, 1.08), (s * .19, .17, .66), (s * .18, -.19, .33), (s * .19, -.01, .065)
        J["thigh" + n] = ("hips", hip, knee); J["shin" + n] = ("thigh" + n, knee, hock); J["foot" + n] = ("shin" + n, hock, ball); J[f"{n} Toe0"] = ("foot" + n, ball, (s * .20, .17, .035))
    tail = [(0, -.17, 1.10), (0, -.44, .96), (0, -.70, .74), (0, -.93, .52), (0, -1.13, .36), (0, -1.33, .30)]
    for i in range(5): J[f"tail{i}"] = ("hips" if i == 0 else f"tail{i-1}", tail[i], tail[i + 1])
    return J

# ---------- the body ----------
def body(J):
    s = Sculpt((-.72, -1.40, -.0), (.72, .30, 1.86), .0086); c = s.cap; P = lambda b, i: J[b][i]
    s.d = s.ell((0, -.09, 1.12), (.17, .125, .13))
    s.add(c((0, -.09, 1.16), (0, -.055, 1.40), .085, .10, (1.15, .85, 1)), .05)                 # a starved waist
    s.add(s.ell((0, -.03, 1.53), (.245, .17, .20)), .07)                                        # the cage
    s.add(s.ell((0, -.115, 1.65), (.20, .13, .13)), .07)                                        # humped back
    s.add(c((-.25, -.04, 1.63), (.25, -.04, 1.63), .072), .06)
    for q in (1, -1):
        s.add(s.ell((q * .095, .095, 1.57), (.105, .055, .085)), .035)                          # chest plates
        s.add(c((q * .10, -.07, 1.72), (q * .27, -.04, 1.655), .055, .04), .05)                 # trapezius
        for i in range(6): z = 1.47 - .045 * i; s.add(c((q * .03, .11 - .006 * i, z + .01), (q * (.185 - .010 * i), .01, z - .045), .013), .016)   # ribs
        s.add(c((q * .02, .14, 1.655), (q * .22, .06, 1.665), .016), .02)                       # collar bones
        s.add(c((q * .06, -.17, 1.55), (q * .17, -.14, 1.66), .045), .045)                      # shoulder blades
    for i in range(13): z = 1.12 + i * .047; y = -.20 - .055 * math.sin(max(0, i - 3) / 10 * math.pi) + (.06 if i < 5 else 0); s.add(s.ell((0, y, z), (.022, .026, .019)), .016)
    s.add(c((0, .00, 1.66), (0, .13, 1.80), .085, .065), .05)
    for q in (1, -1): s.add(c((q * .045, .06, 1.68), (q * .04, .15, 1.79), .018), .02)
    for q, n in ((1, "R"), (-1, "L")):
        for b, r0, r1, k in (("arm", .078, .048, .045), ("fore", .058, .030, .02), ("thigh", .105, .058, .055), ("shin", .056, .031, .025), ("foot", .033, .030, .02)):
            s.add(c(P(b + n, 1), P(b + n, 2), r0, r1), k)
        a, e = V(*P("arm" + n, 1)), V(*P("arm" + n, 2)); s.add(c(a + (e - a) * .2 + V(0, .015, 0), a + (e - a) * .65, .072, .05), .03)        # biceps
        a, e = V(*P("fore" + n, 1)), V(*P("fore" + n, 2)); s.add(c(a + (e - a) * .05, a + (e - a) * .45, .068, .046), .025)                  # forearm meat
        s.add(s.ell((q * .285, -.025, 1.625), (.095, .085, .085)), .05)
        s.add(s.ell(P("fore" + n, 1), (.046, .055, .050)), .014); s.add(s.ell(P("shin" + n, 1), (.062, .072, .068)), .022)
        s.add(s.ell(P("foot" + n, 1), (.038, .048, .045)), .014)
        s.add(c((q * .19, -.14, .93), (q * .17, -.05, .75), .055, .03), .035)                                                                  # hamstring cord
    for i, (r0, r1) in enumerate(((.075, .055), (.055, .042), (.042, .032), (.032, .024), (.024, .015))): s.add(c(J[f"tail{i}"][1], J[f"tail{i}"][2], r0, r1), .02)
    # the furnace: a split down the breastbone
    s.cut(c((0, .19, 1.64), (0, .15, 1.44), .016, .008, (1, 2.2, 1)), .012)
    for q in (1, -1): s.cut(c((0, .17, 1.54), (q * .085, .15, 1.50), .007, .003), .008)
    return s.mesh(22000)

def hand(J, n):
    q = 1 if n == "R" else -1; lo, hi = sorted((q * .54, q * .76)); s = Sculpt((lo, -.08, .34), (hi, .25, .79), .0046); c = s.cap; w = J["hand" + n][1]
    s.d = c(J["fore" + n][1], w, .045, .031); s.add(c(w, (q * .652, .05, .63), .034, .042, (.62, 1.5, 1)), .025)
    for i in range(3):
        a, b = J[f"{n} Finger{i}"], J[f"{n} Finger{i}1"]
        s.add(c((q * .645, .08 - .04 * i, .66), a[1], .019), .014); s.add(c(a[1], a[2], .022, .017), .01); s.add(s.ell(a[2], (.022,) * 3), .008); s.add(c(b[1], b[2], .017, .008), .008)
    a, b = J[f"{n} Finger3"], J[f"{n} Finger31"]; s.add(c((q * .625, .06, .71), a[1], .025), .02); s.add(c(a[1], a[2], .024, .018), .012); s.add(c(b[1], b[2], .018, .008), .008)
    return s.mesh(3600)

def skull(J):
    s = Sculpt((-.15, .02, 1.70), (.15, .46, 2.04), .0042); c = s.cap; e = s.ell
    s.d = e((0, .15, 1.865), (.088, .098, .088))
    s.add(c((0, .19, 1.86), (0, .345, 1.815), .062, .036, (1.25, 1, .8)), .03)                              # the long upper jaw
    s.add(c((0, .10, 1.79), (0, .16, 1.83), .058), .03)
    for q in (1, -1):
        s.add(c((q * .012, .265, 1.905), (q * .088, .185, 1.915), .021, .014), .022)                        # the brow, drawn down to the middle
        s.add(c((q * .074, .20, 1.845), (q * .040, .31, 1.805), .018, .010), .016)                          # cheek ridge
        s.add(c((q * .066, .115, 1.86), (q * .072, .15, 1.795), .022), .02)
    s.add(c((0, .20, 1.935), (0, .33, 1.845), .014, .009), .022)                                            # bridge of the nose
    for q in (1, -1):
        s.cut(e((q * .045, .258, 1.872), (.024, .045, .017)), .008)                                         # eye pits
        s.cut(c((q * .014, .40, 1.83), (q * .02, .34, 1.825), .007, .009), .005)                            # slit nostrils
        s.cut(e((q * .093, .21, 1.815), (.018, .06, .022)), .02)                                            # hollow cheeks
    s.cut(e((0, .30, 1.755), (.052, .16, .042)), .008)                                                      # the roof of the maw
    return s.mesh(7000)

def jawbone(J):
    s = Sculpt((-.11, .10, 1.62), (.11, .42, 1.82), .0040); c = s.cap
    s.d = c((-.062, .17, 1.765), (-.028, .335, 1.722), .028, .019)
    s.add(c((.062, .17, 1.765), (.028, .335, 1.722), .028, .019), .008)
    s.add(c((-.028, .335, 1.722), (.028, .335, 1.722), .018), .01)
    s.add(c((0, .19, 1.715), (0, .31, 1.715), .028, .016, (1.8, 1, .55)), .025)                                 # floor of the mouth
    for q in (1, -1): s.add(c((q * .066, .16, 1.775), (q * .072, .15, 1.815), .018, .012), .015)
    s.add(c((0, .335, 1.715), (0, .36, 1.665), .012, .004), .012)                                           # a spur of chin
    return s.mesh(2600)

def horns_claws(J):
    """Horns, spines, teeth and claws: hard parts, each tied to one bone."""
    r = random.Random(11); parts = []
    V = lambda *a: Vector(a)
    def tube(bone, mat, pts, r0, r1=0.0012, n=8, steps=5):
        # a smooth curve through the points
        q = [V(*p) for p in pts]; out = []
        for i in range(len(q) - 1):
            a, b, c, d = q[max(0, i - 1)], q[i], q[i + 1], q[min(len(q) - 1, i + 2)]
            for k in range(steps):
                g = k / steps; out.append(.5 * (2 * b + (c - a) * g + (2 * a - 5 * b + 4 * c - d) * g * g + (3 * b - a - 3 * c + d) * g ** 3))
        out.append(q[-1]); p = Part("h"); p.tube(mat, [tuple(x) for x in out], r0, n, r1); parts.append((bone, p.obj()))
    for q, n in ((1, "R"), (-1, "L")):
        tube("head", "demon_horn", [(q * .062, .17, 1.935), (q * .15, .12, 2.03), (q * .235, .02, 2.07), (q * .275, -.10, 2.045), (q * .255, -.19, 1.955), (q * .22, -.175, 1.87)], .037, .003, 10, 6)
        for k in (.2, .35, .5): a = V(q * .062, .17, 1.935).lerp(V(q * .235, .02, 2.07), k); tube("head", "demon_horn", [a, a + V(q * .012, .006, .02)], .022 - .012 * k, .018 - .012 * k, 10, 1)
        tube("head", "demon_horn", [(q * .030, .23, 1.935), (q * .048, .25, 1.99), (q * .052, .235, 2.035)], .014, .001)
        tube("head", "demon_horn", [(q * .085, .13, 1.80), (q * .14, .14, 1.775), (q * .17, .18, 1.79)], .014, .001)
        tube("jaw", "demon_horn", [(q * .058, .23, 1.735), (q * .085, .25, 1.70), (q * .082, .28, 1.685)], .010, .001)
        # eyes: two small coals deep in the pits
        p = Part("eye"); p.ball("demon_glow", (q * .045, .249, 1.871), .0095, (1.35, .8, .62), n=10); parts.append(("head", p.obj()))
        for i in range(3):
            e = V(*J[f"{n} Finger{i}1"][2]); tube(f"{n} Finger{i}1", "demon_horn", [e, e + V(q * .004, .045, -.05), e + V(q * .002, .095, -.062)], .010, .0006, 6, 4)
        e = V(*J[f"{n} Finger31"][2]); tube(f"{n} Finger31", "demon_horn", [e, e + V(q * .01, .04, -.05), e + V(q * .01, .085, -.062)], .010, .0006, 6, 4)
        ball = V(*J[f"{n} Toe0"][1]); end = V(*J[f"{n} Toe0"][2])
        for i, dx in enumerate((-.045, 0, .045)):
            tip = end + V(q * dx, .012 if i == 1 else -.01, -.005); tube(f"{n} Toe0", "demon_skin", [ball + V(q * dx * .25, 0, 0), ball.lerp(tip, .55) + V(0, 0, .012), tip], .028, .014, 8, 3)
            tube(f"{n} Toe0", "demon_horn", [tip, tip + V(q * dx * .15, .045, -.006), tip + V(q * dx * .2, .072, -.028)], .012, .0008, 6, 3)
        sp = V(*J["foot" + n][1]); tube("foot" + n, "demon_horn", [sp, sp + V(0, -.07, -.015), sp + V(0, -.12, .02)], .018, .001)
        el = V(*J["fore" + n][1]); tube("fore" + n, "demon_horn", [el, el + V(q * .05, -.085, .01), el + V(q * .075, -.15, .07)], .022, .001)
        sh = V(q * .30, -.05, 1.70); tube("chest", "demon_horn", [sh, sh + V(q * .055, -.05, .075), sh + V(q * .06, -.13, .10)], .027, .001)
        tube("chest", "demon_horn", [sh + V(-q * .09, -.01, .02), sh + V(-q * .07, -.07, .075), sh + V(-q * .065, -.13, .085)], .018, .001)
    for i in range(12):
        z = 1.14 + i * .052; y = -.215 - .065 * math.sin(max(0, i - 3) / 9 * math.pi) + (.06 if i < 4 else 0); L = .05 + .075 * math.sin(i / 11 * math.pi)
        tube("hips" if z < 1.24 else "spine" if z < 1.42 else "chest", "demon_horn", [(0, y + .02, z), (0, y - L * .7, z + L * .35), (0, y - L, z + L * .9)], .016, .001, 6, 3)
    for i in range(5):
        a, b = V(*J[f"tail{i}"][1]), V(*J[f"tail{i}"][2]); m = a + (b - a) * .5
        tube(f"tail{i}", "demon_horn", [m + V(0, 0, .02), m + V(0, -.025, .075 - .008 * i), m + V(0, -.07, .09 - .009 * i)], .012 - .0015 * i, .001, 6, 2)
    t = V(*J["tail4"][2]); tube("tail4", "demon_horn", [t, t + V(0, -.07, .01), t + V(0, -.16, .075)], .02, .0008, 6, 4)
    # teeth: long, uneven needles
    for up in (1, 0):
        for i in range(17):
            u = (i - 8) / 8; x = u * (.052 if up else .040); y = (.385 if up else .345) - .14 * u * u; z = (1.80 - .004 * (1 - abs(u))) if up else 1.728 + .022 * u * u
            L = r.uniform(.016, .030) * (1.7 if abs(i - 8) in (3,) else 1); p = Part("t")
            p.cyl("teeth", (x, y - .012, z + (-L / 2 if up else L / 2)), .0052, L, (r.uniform(-10, 10) + (180 if up else 0), r.uniform(-12, 12), 0), r2=.0006, n=6, bevel=0); parts.append(("head" if up else "jaw", p.obj()))
    # the inside of its mouth and the coal in its chest
    p = Part("maw"); p.ball("demon_maw", (0, .17, 1.765), .044, (1.1, .9, .8), n=12); p.ball("demon_maw", (0, .255, 1.733), .018, (1.3, 3.2, .45), n=10); parts.append(("jaw", p.obj()))
    p = Part("gullet"); p.ball("demon_glow", (0, .150, 1.770), .012, n=10); parts.append(("head", p.obj()))
    p = Part("coal"); p.ball("demon_glow", (0, .112, 1.545), .040, (.45, .55, 2.0), n=12); parts.append(("chest", p.obj()))
    return parts

# ---------- paint ----------
def paint(o, slot, size=2048):
    """Charred hide. Colour and a glow map from cracks worked out in the shader, plus a normal map of the same cracks."""
    me = o.data; m = me.materials[slot]; m.node_tree.nodes.clear(); t = m.node_tree; L = t.links.new; N = t.nodes.new
    P = np.empty(len(me.vertices) * 3, 'f4'); me.vertices.foreach_get("co", P); P = P.reshape(-1, 3); x, y, z = P.T
    bl = lambda c, r: np.exp(-(((P - np.array(c)) / np.array(r)) ** 2).sum(1))
    # where the fire shows through: chest split, joints, throat, spine
    hot = np.clip(bl((0, .17, 1.54), (.16, .14, .17)) * 1.6 + bl((0, .06, 1.70), (.08, .12, .07)) + bl((0, -.22, 1.45), (.07, .10, .30)) * .9
                  + sum(bl((q * .50, -.09, 1.20), (.09, .09, .11)) * .8 + bl((q * .19, .17, .66), (.09, .09, .11)) * .7 + bl((q * .30, -.02, 1.60), (.11, .11, .11)) * .6 + bl((q * .64, .04, .68), (.07, .1, .09)) * .7 for q in (1, -1))
                  + bl((0, .14, 1.15), (.12, .12, .14)) * .5, 0, 1)
    g = np.random.default_rng(4); n = sum(np.sin(P @ (g.normal(size=3) * f) + g.uniform(0, 6)) / k for k, f in enumerate((5, 8, 13, 21, 34, 55), 1))
    base = np.array([.060, .036, .030]) * (1 + .35 * n[:, None]); red = np.clip(n * .5 - .1, 0, .75) ; base = base * (1 - red[:, None]) + np.array([.17, .028, .018]) * red[:, None]
    ash = np.clip((.55 - z) / .5, 0, .8); base = base * (1 - ash[:, None]) + np.array([.018, .014, .012]) * ash[:, None]
    pale = np.clip(bl((0, .28, 1.87), (.10, .12, .08)), 0, .8); base = base * (1 - pale[:, None]) + np.array([.23, .17, .13]) * pale[:, None]
    dark = np.clip(bl((.045, .27, 1.872), (.030, .045, .022)) + bl((-.045, .27, 1.872), (.030, .045, .022)), 0, .97); base = base * (1 - dark[:, None]) + np.array([.008, .004, .004]) * dark[:, None]
    for name, data in (("c", base), ("h", np.repeat(hot[:, None], 3, 1))):
        at = me.color_attributes.new(name, "FLOAT_COLOR", "POINT"); at.data.foreach_set("color", np.hstack([np.clip(data, 0, 1), np.ones((len(me.vertices), 1))]).astype('f4').ravel())
    def math_(op, a, b=None):
        nd = N("ShaderNodeMath"); nd.operation = op
        for i, v in enumerate((a, b)):
            if v is None: continue
            if isinstance(v, (int, float)): nd.inputs[i].default_value = v
            else: L(v, nd.inputs[i])
        return nd.outputs[0]
    def range_(v, f0, f1, t0, t1):
        nd = N("ShaderNodeMapRange"); nd.clamp = True; L(v, nd.inputs["Value"])
        for k, q in (("From Min", f0), ("From Max", f1), ("To Min", t0), ("To Max", t1)): nd.inputs[k].default_value = q
        return nd.outputs["Result"]
    tc = N("ShaderNodeTexCoord"); vc = N("ShaderNodeVertexColor"); vc.layer_name = "c"; vh = N("ShaderNodeVertexColor"); vh.layer_name = "h"
    warp = N("ShaderNodeTexNoise"); warp.inputs["Scale"].default_value = 11; L(tc.outputs["Object"], warp.inputs["Vector"])
    sc = N("ShaderNodeVectorMath"); sc.operation = "SCALE"; sc.inputs["Scale"].default_value = .075; L(warp.outputs["Color"], sc.inputs[0])
    wp = N("ShaderNodeVectorMath"); wp.operation = "ADD"; L(tc.outputs["Object"], wp.inputs[0]); L(sc.outputs[0], wp.inputs[1])
    def cells(scale):
        vo = N("ShaderNodeTexVoronoi"); vo.feature = "DISTANCE_TO_EDGE"; vo.inputs["Scale"].default_value = scale; L(wp.outputs[0], vo.inputs["Vector"]); return vo.outputs["Distance"]
    big, small = cells(15), cells(46)
    fine = N("ShaderNodeTexNoise"); fine.inputs["Scale"].default_value = 85; fine.inputs["Detail"].default_value = 8; L(tc.outputs["Object"], fine.inputs["Vector"])
    crack = math_("MAXIMUM", range_(big, .0, .055, 1, 0), math_("MULTIPLY", range_(small, .0, .07, 1, 0), .45))
    height = math_("ADD", math_("ADD", range_(big, .0, .12, 0, 1), math_("MULTIPLY", range_(small, .0, .1, 0, 1), .35)), math_("MULTIPLY", fine.outputs["Fac"], .5))
    tone = math_("MULTIPLY", range_(fine.outputs["Fac"], .3, .7, .65, 1.35), range_(crack, 0, 1, 1, .25))
    col = N("ShaderNodeVectorMath"); col.operation = "SCALE"; L(vc.outputs["Color"], col.inputs[0]); L(tone, col.inputs["Scale"])
    sep = N("ShaderNodeSeparateColor"); L(vh.outputs["Color"], sep.inputs[0])
    glow = math_("MULTIPLY", math_("POWER", range_(big, .0, .045, 1, 0), 1.6), math_("POWER", sep.outputs[0], 1.3))
    glow = math_("ADD", glow, math_("MULTIPLY", math_("POWER", range_(big, .0, .018, 1, 0), 2), .05))        # a few dim lines everywhere
    ramp = N("ShaderNodeValToRGB"); L(glow, ramp.inputs["Fac"]); cr = ramp.color_ramp; cr.elements[0].position = 0; cr.elements[0].color = (0, 0, 0, 1); cr.elements[1].position = .35; cr.elements[1].color = (.45, .035, .004, 1)
    for pos, c in ((.7, (1, .22, .01, 1)), (1.0, (1, .62, .12, 1))): cr.elements.new(pos).color = c
    em = N("ShaderNodeEmission"); ou = N("ShaderNodeOutputMaterial"); L(em.outputs[0], ou.inputs["Surface"]); ti = N("ShaderNodeTexImage")
    S = bpy.context.scene; S.render.engine = "CYCLES"; S.cycles.samples = 1; S.render.bake.margin = 12
    others = []
    for i, q in enumerate(me.materials):
        if i != slot:
            w = bpy.data.materials.new("x"); w.use_nodes = True; zz = w.node_tree.nodes.new("ShaderNodeTexImage"); zz.image = bpy.data.images.new("junk", 8, 8); w.node_tree.nodes.active = zz; others.append((i, q)); me.materials[i] = w
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    from PIL import Image
    def bake(name, source, kind, side, data=False):
        im = bpy.data.images.new(name, side, side, alpha=False, float_buffer=False)
        if data: im.colorspace_settings.name = "Non-Color"
        ti.image = im; t.nodes.active = ti
        if source: L(source, em.inputs["Color"])
        bpy.ops.object.bake(type=kind); px = np.empty(side * side * 4, 'f4'); im.pixels.foreach_get(px); return np.clip(px.reshape(side, side, 4)[::-1, :, :3], 0, 1)
    save = lambda a, f: Image.fromarray((a * 255 + .5).astype('uint8')).save(f"{RES}/Textures/{f}", quality=92)
    save(bake("bc", col.outputs[0], "EMIT", size), "demon_skin.jpg")
    save(bake("be", ramp.outputs["Color"], "EMIT", size // 2), "demon_skin_e.jpg")
    pb = N("ShaderNodeBsdfPrincipled"); bu = N("ShaderNodeBump"); bu.inputs["Strength"].default_value = 1; bu.inputs["Distance"].default_value = .012
    L(height, bu.inputs["Height"]); L(bu.outputs[0], pb.inputs["Normal"]); L(pb.outputs[0], ou.inputs["Surface"])
    save(bake("bn", None, "NORMAL", size, True), "demon_skin_n.jpg")
    for i, q in others: me.materials[i] = q
    bpy.data.materials.remove(m); me.materials[slot] = material("demon_skin")

# ---------- movement ----------
CLIPS = {}
def clips(A, J):
    P = Pose(A); rest = {n: V(*v[1]) for n, v in J.items()}; length = {n: float(np.linalg.norm(V(*v[2]) - V(*v[1]))) for n, v in J.items()}
    up = lambda: bpy.context.view_layer.update()
    def aim(n, d, roll=0):
        up(); pb = A.pose.bones[n]; M = pb.matrix.copy(); now = M.to_3x3().col[1].normalized(); want = Vector(d).normalized()
        R = now.rotation_difference(want).to_matrix().to_4x4(); T = Matrix.Translation(M.translation); pb.matrix = T @ R @ T.inverted() @ M
    def solve(a, b, target, pole):
        up(); root = A.pose.bones[a].head.copy(); l1, l2 = length[a], length[b]; d = Vector(target) - root; dist = max(abs(l1 - l2) * 1.02, min(d.length, (l1 + l2) * .995)); d.normalize()
        k = (l1 * l1 - l2 * l2 + dist * dist) / (2 * dist); h = math.sqrt(max(0, l1 * l1 - k * k)); p = Vector(pole); p = (p - d * p.dot(d)).normalized(); mid = root + d * k + p * h
        aim(a, mid - root); aim(b, root + d * dist - mid)
    s = lambda t, k=1, o=0: math.sin(2 * math.pi * (t * k + o))
    sm = lambda x: (lambda v: v * v * (3 - 2 * v))(max(0, min(1, x)))
    ramp = lambda t, a, b: sm((t - a) / (b - a))
    def keys(t, pts):
        """A value passing through (time, value) points with eased segments. Values may be tuples."""
        if t <= pts[0][0]: v = pts[0][1]
        elif t >= pts[-1][0]: v = pts[-1][1]
        else:
            i = next(i for i in range(len(pts) - 1) if pts[i + 1][0] >= t); (a, x), (b, y) = pts[i], pts[i + 1]; g = sm((t - a) / (b - a))
            v = tuple(p + (q - p) * g for p, q in zip(x, y)) if isinstance(x, tuple) else x + (y - x) * g
        return Vector(v) if isinstance(v, tuple) else v

    def pose(hips=(0, -.10, 1.02), tip=0, twist=0, roll=0, back=-14, neck=-4, head=18, turn=0, cock=0, jaw=-10,
             footR=(.22, .06, .065), footL=(-.22, -.06, .065), handR=(.55, .16, .72), handL=(-.55, .16, .72),
             palmR=(.05, .25, -1), palmL=(-.05, .25, -1), kneeR=(.25, 1, 0), kneeL=(-.25, 1, 0), elbowR=(.8, -1, .1), elbowL=(-.8, -1, .1),
             curlR=22, curlL=22, hockR=(0, -.55, .83), hockL=(0, -.55, .83), toeR=(0, 1, -.15), toeL=(0, 1, -.15), tail=0, sway=0):
        P.begin(); P.r("hips", x=tip, y=roll, z=twist); P.m("hips", *(Vector(hips) - Vector(rest["hips"])))
        P.r("spine", x=back * .45, z=-twist * .5).r("chest", x=back * .55, z=-twist * .4, y=-roll * .5)
        P.r("neck", x=neck).r("head", x=head, z=turn, y=cock).r("jaw", x=jaw)
        P.r("tail0", x=-6 + tail * .4, z=sway * .6).r("tail1", x=tail, z=sway).r("tail2", x=tail, z=sway * 1.2).r("tail3", x=-tail * .6, z=sway * 1.3).r("tail4", x=-tail, z=sway * 1.4)
        for n, q, curl in (("R", 1, curlR), ("L", -1, curlL)):
            for i in range(4): P.r(f"{n} Finger{i}", y=q * curl * (.7 if i < 3 else .4), x=(i - 1) * 3 if i < 3 else 0).r(f"{n} Finger{i}1", y=q * curl, x=0)
        for n, foot, knee, hock, toe in (("R", footR, kneeR, hockR, toeR), ("L", footL, kneeL, hockL, toeL)):
            ball = Vector(foot); hk = ball + Vector(hock).normalized() * length["foot" + n]
            solve("thigh" + n, "shin" + n, hk, knee); aim("foot" + n, ball - hk); aim(f"{n} Toe0", toe)
        for n, wrist, palm, elbow in (("R", handR, palmR, elbowR), ("L", handL, palmL, elbowL)):
            solve("arm" + n, "fore" + n, wrist, elbow); aim("hand" + n, palm)

    def idle(t):
        b = s(t); twitch = math.exp(-((t - .62) / .018) ** 2)
        pose(hips=(.02 * s(t, 1, .25), -.10, 1.0 + .012 * s(t, 2)), back=-17 + 2.5 * s(t, 2), head=16 + 5 * s(t, 2, .1), turn=22 * s(t) + 30 * twitch, cock=8 * s(t, 1, .3) - 26 * twitch,
             jaw=-14 - 7 * s(t, 2) - 14 * twitch, handR=(.55, .18 + .03 * b, .72 + .02 * s(t, 2)), handL=(-.55, .16 - .03 * b, .72 + .02 * s(t, 2, .5)), curlR=24 + 16 * s(t, 2), curlL=24 + 16 * s(t, 2, .4), tail=6 * s(t, 1, .2), sway=16 * s(t))

    WALK_T, WALK_V, DUTY = 36, 1.7, .62
    def gait(ph, reach, lift, y0, x, z):
        """One foot's place at phase ph of its own cycle: flat on the floor going back, then lifted and brought forward."""
        ph %= 1
        if ph < DUTY: return (x, y0 + reach / 2 - reach * ph / DUTY, z)
        g = (ph - DUTY) / (1 - DUTY); return (x, y0 - reach / 2 + reach * sm(g), z + lift * math.sin(math.pi * g))
    def walk(t):
        reach = WALK_V * DUTY * WALK_T / 30
        pose(hips=(.035 * s(t), -.08, .95 + .035 * s(t, 2, .15)), twist=9 * s(t, 1, .25), roll=4 * s(t), back=-22 + 3 * s(t, 2), neck=-8, head=24 - 5 * s(t, 2), turn=10 * s(t), jaw=-16 - 6 * s(t, 2),
             footR=gait(t, reach, .20, -.04, .21, .065), footL=gait(t + .5, reach, .20, -.04, -.21, .065),
             handR=(.47, .16 - .22 * s(t, 1, .25), .74 + .06 * max(0, s(t, 1, .5))), handL=(-.47, .16 + .22 * s(t, 1, .25), .74 + .06 * max(0, s(t))), curlR=30, curlL=30, tail=5 * s(t, 2), sway=20 * s(t, 1, .1))

    RUN_T, RUN_V = 22, 2.9
    def chase(t):
        """On all fours, head low and forward, coming at you."""
        duty = .52; reach = RUN_V * duty * RUN_T / 30
        def step(ph, y0, x, z, lift):
            ph %= 1
            if ph < duty: return (x, y0 + reach / 2 - reach * ph / duty, z)
            g = (ph - duty) / (1 - duty); return (x, y0 - reach / 2 + reach * sm(g), z + lift * math.sin(math.pi * g))
        pose(hips=(.03 * s(t), -.34, .80 + .06 * s(t, 2)), tip=-36 + 5 * s(t, 2, .2), twist=7 * s(t), back=-30 + 8 * s(t, 2), neck=22, head=42 - 6 * s(t, 2), jaw=-26 - 10 * s(t, 2), turn=6 * s(t),
             footR=step(t, -.28, .24, .065, .22), footL=step(t + .5, -.28, -.24, .065, .22), kneeR=(.6, 1, .2), kneeL=(-.6, 1, .2),
             handR=step(t + .5, .70, .40, .20, .30), handL=step(t, .70, -.40, .20, .30), palmR=(.05, .8, -.6), palmL=(-.05, .8, -.6), elbowR=(1, -.5, .5), elbowL=(-1, -.5, .5), curlR=8, curlL=8, tail=-8 + 8 * s(t, 2), sway=14 * s(t))

    def roar(t):
        e = ramp(t, 0, .22) * (1 - ramp(t, .82, 1)); tr = s(t, 26) * e
        pose(hips=(0, -.12 - .08 * e, 1.0 + .04 * e), back=-16 + 10 * e, neck=-4 + 14 * e, head=16 - 4 * e + 2 * tr, turn=3 * tr, jaw=-12 - 48 * e - 3 * tr,
             handR=Vector((.55, .16, .72)).lerp(Vector((.86, .05, 1.28)), e), handL=Vector((-.55, .16, .72)).lerp(Vector((-.86, .05, 1.28)), e),
             palmR=Vector((.05, .25, -1)).lerp(Vector((.6, .5, .1)), e), palmL=Vector((-.05, .25, -1)).lerp(Vector((-.6, .5, .1)), e), curlR=22 - 20 * e, curlL=22 - 20 * e, footR=(.28, .14, .065), footL=(-.28, -.12, .065), tail=14 * e, sway=10 * s(t, 3) * e)

    def kill(t):
        g = ramp(t, 0, .18); bite = ramp(t, .22, .34); sh = s(t, 9) * ramp(t, .34, .5) * (1 - ramp(t, .85, 1))
        pose(hips=(.02 * sh, -.10 + .30 * g, 1.0 - .12 * g), tip=-16 * g, back=-18 - 16 * g, neck=-6 + 12 * g, head=16 + 14 * bite + 6 * sh, cock=24 * sh, jaw=-14 - 46 * g + 50 * bite,
             handR=Vector((.55, .16, .72)).lerp(Vector((.20, .78, 1.32 + .05 * sh)), g), handL=Vector((-.55, .16, .72)).lerp(Vector((-.20, .78, 1.28 - .05 * sh)), g),
             palmR=(-.3 * g, .25 + g, -1 + g), palmL=(.3 * g, .25 + g, -1 + g), curlR=8 + 40 * bite, curlL=8 + 40 * bite, footR=(.24, .36 * g, .065), footL=(-.24, -.18, .065), tail=10 * g)

    def stagger(t):
        e = ramp(t, 0, .12) * (1 - ramp(t, .78, 1)); sh = s(t, 14) * e
        pose(hips=(.04 * sh, -.10 - .22 * e, 1.0 - .16 * e), tip=10 * e, twist=14 * sh, back=-16 + 30 * e, neck=-4 + 10 * e, head=16 + 14 * e, turn=34 * s(t, 5) * e, cock=12 * sh, jaw=-12 - 40 * e,
             handR=Vector((.55, .16, .72)).lerp(Vector((.14, .45, 1.72)), e), handL=Vector((-.55, .16, .72)).lerp(Vector((-.30, .38, 1.35 + .2 * sh)), e),
             palmR=(0, .2, .6), palmL=(-.2, .3, .4), elbowR=(1, -.2, -.4), elbowL=(-1, -.2, -.4), footR=(.30, -.18 * e, .065), footL=(-.30, -.34 * e, .065), tail=-10 * e, sway=28 * s(t, 3) * e)

    def held(t):
        tr = s(t, 11) * .6 + s(t, 17) * .4
        pose(hips=(.012 * tr, -.22, .78 + .012 * s(t, 7)), tip=6, back=-26 + 3 * tr, neck=8, head=30 + 4 * tr, turn=16 * s(t) + 4 * tr, jaw=-30 - 12 * s(t, 3),
             footR=(.34, .02, .065), footL=(-.34, -.26, .065), kneeR=(.6, 1, 0), kneeL=(-.6, 1, 0),
             handR=(.20 + .02 * tr, .56, 1.38 + .03 * s(t, 2)), palmR=(-.4, .4, .7), elbowR=(1, -.3, -.5), handL=(-.50, .34, .17), palmL=(0, 1, -.35), curlR=10 + 14 * s(t, 4), curlL=6, tail=-6, sway=24 * s(t, 2))

    def smash(t):
        wind = ramp(t, 0, .42); hit = ramp(t, .55, .68); rest_ = ramp(t, .82, 1)
        r = Vector((.55, .16, .72)).lerp(Vector((.70, -.45, 1.75)), wind).lerp(Vector((-.05, .82, 1.0)), hit).lerp(Vector((.55, .16, .72)), rest_)
        pose(hips=(0, -.10 + .18 * hit * (1 - rest_), .98), twist=-26 * wind + 54 * hit - 28 * rest_, back=-18 - 10 * hit * (1 - rest_), head=20, jaw=-16 - 30 * hit * (1 - rest_),
             handR=r, palmR=(.2, .5 + hit, .3 - hit), handL=(-.58, .22, .84), footR=(.24, -.14, .065), footL=(-.24, .22, .065), curlR=4, curlL=30)

    def check(t):
        peer = s(t); sn = max(0, s(t, 7)) * max(0, s(t, 1, .25))
        pose(hips=(.05 * peer, -.20, .74 + .02 * s(t, 2)), tip=-14, back=-24, neck=-2 + 6 * sn, head=30 + 5 * sn, turn=20 * peer, cock=30 * s(t, 1, .15), jaw=-6 - 10 * sn,
             footR=(.30, .12, .065), footL=(-.30, -.20, .065), handR=(.38, .50, .74 + .05 * s(t, 2)), palmR=(-.1, 1, -.1), handL=(-.52, .28, .20), palmL=(0, 1, -.4), curlR=30 + 20 * s(t, 3), curlL=8, tail=4, sway=10 * s(t, 2))

    Y0 = -HOLE_BACK            # the middle of the hole
    rim = Y0 + HOLE_R          # the near edge of it
    def climb(t):
        """13 s. Claws over the edge, the head comes up into view, one heave, a knee, and it stands up into the room."""
        T = t * 13
        hips = keys(T, [(0, (0, Y0, -2.6)), (2.6, (0, Y0 + .55, -1.20)), (4.6, (0, Y0 + .75, -.70)), (5.6, (0, Y0 + .68, -.86)), (7.4, (0, rim - .26, -.22)), (8.6, (0, rim - .18, .10)), (9.8, (0, -.38, .66)), (11.0, (0, -.10, 1.0))])
        hr = keys(T, [(0, (.30, Y0 + .4, -1.9)), (1.6, (.34, rim - .25, -.45)), (2.3, (.42, rim + .14, .13)), (7.6, (.44, rim + .16, .10)), (8.4, (.52, rim + .55, .14)), (10.2, (.55, .10, .35)), (11.0, (.55, .16, .72))])
        hl = keys(T, [(0, (-.30, Y0 + .4, -2.0)), (3.0, (-.28, rim - .30, -.55)), (3.7, (-.36, rim + .10, .13)), (5.4, (-.40, rim + .18, .10)), (6.2, (-.44, rim + .40, .26)), (6.8, (-.46, rim + .52, .12)), (9.2, (-.46, rim + .52, .12)), (10.2, (-.55, .08, .40)), (11.0, (-.55, .16, .72))])
        fr = keys(T, [(0, (.22, Y0 + .1, -3.5)), (5.6, (.24, rim - .45, -1.9)), (7.6, (.30, rim - .22, -.75)), (8.5, (.40, rim - .05, .22)), (9.2, (.34, rim + .30, .065)), (11.0, (.22, .06, .065))])
        fl = keys(T, [(0, (-.22, Y0 - .1, -3.5)), (7.0, (-.24, rim - .50, -1.6)), (9.0, (-.28, rim - .25, -.55)), (9.9, (-.32, rim - .02, .24)), (10.6, (-.26, -.06, .065)), (11.0, (-.22, -.06, .065))])
        tip = keys(T, [(0, 12), (2.4, 6), (5.0, -14), (7.4, -46), (8.8, -58), (10.0, -24), (11.0, 0)])
        back = keys(T, [(0, -6), (4.6, -4), (7.4, -30), (9.8, -34), (11.0, -16)])
        head = keys(T, [(0, -30), (3.4, -22), (4.6, 22), (5.6, 30), (7.4, 44), (9.0, 48), (11.0, 16)])
        turn = keys(T, [(0, 0), (4.4, 0), (5.0, -34), (5.8, 30), (6.4, 0), (9.6, 0)])
        jaw = keys(T, [(0, -4), (4.4, -8), (5.2, -40), (6.0, -8), (8.4, -34), (9.4, -14), (11.0, -12)])
        strain = math.exp(-((T - 7.0) / .7) ** 2) + math.exp(-((T - 2.4) / .25) ** 2); sh = s(t, 120) * strain * .012
        low = 1 - ramp(T, 9.4, 10.8)
        args = dict(hips=(hips.x + sh, hips.y, hips.z), tip=tip, back=back, head=head, turn=turn, jaw=jaw, footR=tuple(fr), footL=tuple(fl), handR=tuple(hr), handL=tuple(hl),
                    palmR=tuple(Vector((.15, .8, -.45)).lerp(Vector((.05, .25, -1)), 1 - low)), palmL=tuple(Vector((-.15, .8, -.45)).lerp(Vector((-.05, .25, -1)), 1 - low)),
                    elbowR=(1, -.5, .3 * low), elbowL=(-1, -.5, .3 * low), kneeR=(.9, 1, 0) if T < 9.4 else (.25, 1, 0), kneeL=(-.9, 1, 0) if T < 10.4 else (-.25, 1, 0),
                    curlR=30 * low + 22 * (1 - low), curlL=30 * low + 22 * (1 - low), tail=-9 * low, sway=22 * s(t, 5) * ramp(T, 7, 9))
        pose(**args)
        if T > 11.0:                                   # standing in the room: it roars
            u = (T - 11.0) / 2.0
            if u > 0: roar(min(1, u))

    def dragged(t):
        """6 s. The circle closes: something below takes hold of it and hauls it back over the edge."""
        T = t * 6
        hips = keys(T, [(0, (0, -.10, 1.0)), (.5, (0, -.24, .86)), (1.2, (0, -.55, .45)), (2.6, (0, rim - .25, .26)), (3.4, (0, rim - .55, -.05)), (4.2, (0, Y0 + .3, -.7)), (6, (0, Y0, -3.0))])
        tip = keys(T, [(0, 0), (.5, 12), (1.2, -62), (2.6, -70), (4.2, -20), (6, 30)])
        hr = keys(T, [(0, (.55, .16, .72)), (.5, (.70, .30, 1.35)), (1.2, (.48, .42, .13)), (2.2, (.46, -.02, .10)), (2.5, (.50, .16, .18)), (3.0, (.44, rim + .12, .10)), (4.6, (.42, rim + .06, .10)), (5.1, (.36, rim - .35, -.5)), (6, (.30, Y0 + .3, -2.4))])
        hl = keys(T, [(0, (-.55, .16, .72)), (.6, (-.70, .20, 1.45)), (1.4, (-.46, .34, .13)), (1.9, (-.46, .38, .17)), (2.5, (-.44, -.16, .10)), (3.4, (-.40, rim + .10, .10)), (4.1, (-.34, rim - .2, -.3)), (6, (-.30, Y0 + .3, -2.6))])
        fr = keys(T, [(0, (.22, .06, .065)), (.9, (.30, -.20, .08)), (2.4, (.34, rim - .15, .10)), (3.4, (.30, rim - .5, -.5)), (6, (.22, Y0 - .1, -3.9))])
        fl = keys(T, [(0, (-.22, -.06, .065)), (.9, (-.28, -.42, .08)), (2.4, (-.30, rim - .35, -.05)), (3.4, (-.28, rim - .6, -.8)), (6, (-.22, Y0 - .3, -3.9))])
        th = s(t, 19) * (1 - ramp(T, 5, 6))
        pose(hips=(hips.x + .04 * th, hips.y, hips.z), tip=tip, twist=22 * th, back=keys(T, [(0, -16), (.5, 18), (1.4, 4), (6, 10)]), neck=keys(T, [(0, -4), (1.2, 24)]),
             head=keys(T, [(0, 16), (.5, 30), (1.4, 46), (4.4, 52), (6, -20)]), turn=30 * s(t, 7), jaw=-46 - 12 * s(t, 13), footR=tuple(fr), footL=tuple(fl), handR=tuple(hr), handL=tuple(hl),
             palmR=(.1, .9, -.35), palmL=(-.1, .9, -.35), elbowR=(1, -.4, .6), elbowL=(-1, -.4, .6), kneeR=(.8, 1, 0), kneeL=(-.8, 1, 0), curlR=34, curlL=34, tail=20 * s(t, 5), sway=30 * s(t, 7))

    CLIPS.update(idle=(150, True, idle), walk=(WALK_T, True, walk), chase=(RUN_T, True, chase), roar=(75, False, roar), kill=(75, False, kill), stagger=(75, False, stagger),
                 held=(90, True, held), smash=(40, False, smash), check=(110, True, check), climb=(390, False, climb), dragged=(180, False, dragged))

def build(bake=True):
    J = joints(); B = body(J); hs = [hand(J, n) for n in "RL"]; H = skull(J); W = jawbone(J)
    fingers = lambda b: "Finger" in b
    for o in [B] + hs + [H, W]: o.data.materials.append(material("eye"))
    weigh(B, J, lambda b: not fingers(b) and b != "jaw")
    for h, n in zip(hs, "RL"): weigh(h, J, lambda b, n=n: b.startswith(n + " Finger") or b in ("hand" + n, "fore" + n), 6)
    weigh(H, J, lambda b: b == "head", override=lambda p: {"head": 1.})
    weigh(W, J, lambda b: b == "jaw", override=lambda p: {"jaw": 1.})
    S = join([B] + hs + [H, W]); S.name = "demon"; bpy.context.view_layer.objects.active = S
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=.003); bpy.ops.object.mode_set(mode="OBJECT"); S.data.uv_layers[0].name = "UVMap"
    if bake:
        S.data.materials[0] = bpy.data.materials.new("tmp"); S.data.materials[0].use_nodes = True; paint(S, 0)
    else: S.data.materials[0] = material("demon_skin")
    extra = []
    for bone, o in horns_claws(J):
        o.vertex_groups.new(name=bone).add(list(range(len(o.data.vertices))), 1.0, "REPLACE")
        if "demon_skin" in [m.name for m in o.data.materials]:          # toes wear the hide: a dark patch of it
            for loop in o.data.uv_layers.active.data: loop.uv = (.004, .004)
        extra.append(o)
    o = join([S] + extra); o.name = "demon"; o.data.uv_layers.active.name = "UVMap"; A = rig(J); bind(o, A); clips(A, J); return o, A

def shots(o, A, out):
    """A few poses rendered with a warm light from below, to look at before it goes in the game."""
    S = bpy.context.scene; S.render.engine = "CYCLES"; S.cycles.samples = 24; S.cycles.use_denoising = True; S.render.resolution_x, S.render.resolution_y = 900, 900
    w = bpy.data.worlds.new("w"); S.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.012, .012, .016, 1)
    def light(kind, loc, power, colour, size=.2):
        l = bpy.data.lights.new("l", kind); l.energy = power; l.color = colour; l.shadow_soft_size = size; q = bpy.data.objects.new("l", l); q.location = loc; S.collection.objects.link(q)
    light("POINT", (.3, -1.5, .15), 70, (1, .32, .06)); light("POINT", (1.5, 1.6, 2.4), 60, (.75, .82, 1)); light("POINT", (-1.8, .5, 1.2), 25, (1, .45, .15))
    sk = bpy.data.materials.get("demon_skin")
    if sk:
        t = sk.node_tree; bsdf = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED"); im = t.nodes.new("ShaderNodeTexImage"); im.image = bpy.data.images.load(RES + "/Textures/demon_skin_e.jpg", check_existing=True)
        t.links.new(im.outputs["Color"], bsdf.inputs["Emission Color"]); bsdf.inputs["Emission Strength"].default_value = 3
    me = bpy.data.meshes.new("f"); me.from_pydata([(-3, -.35, -.002), (3, -.35, -.002), (3, 3, -.002), (-3, 3, -.002)], [], [(0, 1, 2, 3)]); f = bpy.data.objects.new("f", me); S.collection.objects.link(f)
    fm = bpy.data.materials.new("floor"); fm.use_nodes = True; fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.06, .045, .035, 1); me.materials.append(fm)
    cam = bpy.data.cameras.new("c"); cam.lens = 50; c = bpy.data.objects.new("c", cam); S.collection.objects.link(c); S.camera = c
    def view(pos, at):
        c.location = pos; c.rotation_euler = (Vector(at) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    for name, clip, t, pos, at in (("front", "idle", .1, (.9, 3.4, 1.5), (0, 0, 1.05)), ("side", "walk", .15, (3.8, .3, 1.3), (0, -.2, 1.0)), ("face", "roar", .45, (.45, 1.35, 1.75), (0, .15, 1.78)),
                                   ("chase", "chase", .2, (1.9, 2.6, .9), (0, .1, .7)), ("climb", "climb", .45, (1.9, 1.9, 1.7), (0, -.6, .1)), ("climb2", "climb", .68, (2.6, 1.4, 1.5), (0, -.5, .4))):
        CLIPS[clip][2](t); bpy.context.view_layer.update(); view(pos, at); S.render.filepath = os.path.join(out, name + ".png"); bpy.ops.render.render(write_still=True)

if __name__ == "__main__":
    reset(); o, A = build("nobake" not in sys.argv)
    mod = o.modifiers["arm"]; mod.show_viewport = False
    print("demon", export(RES + "/Models/demon.bytes", o, A, CLIPS), len(A.data.bones), "bones")
    import demon_root; demon_root.lift(RES + "/Models/demon.bytes", os.path.join(HERE, "../../Assets/Scripts/Core/DemonDepth.cs"))
    if "shots" in sys.argv:
        mod.show_viewport = True; shots(o, A, sys.argv[sys.argv.index("shots") + 1])
