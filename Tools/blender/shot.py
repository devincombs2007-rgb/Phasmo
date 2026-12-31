# The hideout jumper. Retargets body poses measured from the owner's own jump-shot clips onto the Rocketbox investigator
# skeleton (same rig as hunter.bytes) and writes Assets/Resources/Anim/baller.bytes. The clips and the pose files
# are not in the repository: PHASMO_SHOT=<folder of pose/*.npz> (MediaPipe landmarks, see the notes in LICENSES.txt).
# Add --preview=<folder> to write stick figures and small renders next to it for checking by eye.
import sys, os, math, struct, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from mathutils import Vector, Matrix, Quaternion
import people

SRC = os.environ.get("PHASMO_SHOT", "/home/claude/mocap/pose")
FPS, BEFORE, AFTER, R_BALL = 30, .6, 1.6, .12
LEAVES = 2 / 30          # the ball leaves at full reach, two frames after the set point the takes are lined up on
# clip -> (pose file, release frame, facing, weights for (sideways, forward, up)). facing "right" = the clean side view
# (shooter facing image right): it is read straight off the picture and leads the shot. The views from behind say what
# the side view can't: how far in or out each limb is, and the turn of the hips and shoulders.
SIDE = ("new", 31, "right")
REPS = {
    "shoot":  [("5806", 58, None, (.8, .12, .12)), SIDE + ((0, 1, 1),)],
    "pullup": [("ac43", 35, None, (.5, .12, .12)), ("b26f", 62, None, (.5, .12, .12)), SIDE + ((0, .8, .8),)],
}
UNSEEN_SIDE_ON = ("hipline", "shoulders", "palmL", "palmR", "handL", "handR")     # end-on or too small to read
SEG = dict(thighL=(23, 25), thighR=(24, 26), calfL=(25, 27), calfR=(26, 28), footL=(29, 31), footR=(30, 32),
           upperL=(11, 13), upperR=(12, 14), foreL=(13, 15), foreR=(14, 16), handL=(15, (17, 19)), handR=(16, (18, 20)),
           palmL=(17, 19), palmR=(18, 20), torso=((23, 24), (11, 12)), shoulders=(11, 12), hipline=(23, 24))

def rep(name, release, facing):
    """Segment directions of one take in the shooter's own frame (x right, y forward, z up), by time from release."""
    d = np.load(f"{SRC}/{name}.npz"); w = d["world"][:, :, :3]; fps = float(d["fps"])
    P = np.stack([w[:, :, 0], w[:, :, 2], -w[:, :, 1]], -1)          # camera frame -> z up
    if facing == "right":
        im = d["image"][:, :, :2]; P = np.stack([np.zeros_like(im[:, :, 0]), im[:, :, 0], -im[:, :, 1]], -1)
    at = lambda i: P[:, list(i)].mean(1) if isinstance(i, tuple) else P[:, i]
    if facing == "right": f = np.array([0, 1., 0])
    else:
        a, b = max(0, release - 8), release + 6
        side = np.nanmean(at(24)[a:b] - at(23)[a:b], 0) + np.nanmean(at(12)[a:b] - at(11)[a:b], 0); side[2] = 0
        f = np.cross([0, 0, 1.], side / np.linalg.norm(side))
    right = np.cross(f, [0, 0, 1.]); M = np.stack([right, f, [0, 0, 1.]])
    out = {}
    for k, (a, b) in SEG.items():
        v = (at(b) - at(a)) @ M.T
        out[k] = v / (np.linalg.norm(v, axis=1, keepdims=True) + 1e-9)
    t = (np.arange(len(w)) - release) / fps
    ok = np.isfinite(out["torso"][:, 0])
    return t[ok], {k: v[ok] for k, v in out.items()}

def timeline(reps):
    T = np.arange(int(round((BEFORE + AFTER) * FPS)) + 1) / FPS - BEFORE
    sums = {k: np.zeros((len(T), 3)) for k in SEG}; wsum = {k: np.zeros((len(T), 3)) for k in SEG}
    for name, release, facing, weight in reps:
        t, segs = rep(name, release, facing)
        for k, v in segs.items():
            if facing == "right" and k in UNSEEN_SIDE_ON: continue
            r = np.stack([np.interp(T, t, v[:, i]) for i in range(3)], 1)     # a take that ends early holds its last pose
            sums[k] += r * weight; wsum[k] += weight
    out = {}
    for k in SEG:
        v = sums[k] / np.maximum(wsum[k], 1e-6)
        # light smoothing, less of it around the release so the wrist snap survives
        s = v.copy()
        for i in range(len(T)):
            sig = .6 if abs(T[i]) < .12 else 1.3 if T[i] < .5 else 2.2
            g = np.exp(-.5 * ((np.arange(len(T)) - i) / sig) ** 2); s[i] = (g[:, None] * v).sum(0) / g.sum()
        out[k] = s / (np.linalg.norm(s, axis=1, keepdims=True) + 1e-9)
    return T, out

V = lambda a: Vector((float(a[0]), float(a[1]), float(a[2])))
def signed(a, b, axis): return math.atan2(axis.dot(a.cross(b)), a.dot(b))

class Body:
    def __init__(s):
        reset(); o, J, d = people.body("Male_Adult_05")
        s.mesh, s.J = o, J; s.arm = people.attach(o, J); s.X = people.Pose(J, s.arm)
        s.t = lambda b: J[b][1].to_translation()
        s.rest_torso = ((s.t("R UpperArm") + s.t("L UpperArm")) / 2 - (s.t("R Thigh") + s.t("L Thigh")) / 2).normalized()
        s.feet = ("R Foot", "L Foot", "R Toe0", "L Toe0")

    def legs(s, t, g=None, i=0):
        """Feet flat and still while they're on the floor, knees solved to the hip height measured in the footage."""
        X = s.X; clear, pitch, dip = air(t), toes(t), drop(t)
        heel = max(0., (s.t("R Foot") - s.t("R Toe0")).length * math.sin(math.radians(pitch)) * .8)
        X.at = X.hip + Vector((0, .35 * min(0, dip), min(0, dip) + max(0, dip) + clear + (heel if pitch else 0)))
        X.put()
        feet = {}
        for n, sgn in (("R", 1), ("L", -1)):
            fwd = (s.t(f"{n} Toe0") - s.t(f"{n} Foot")); yaw = Quaternion((0, 0, 1), -sgn * math.radians(9))     # toes a little out
            turn = yaw @ Quaternion((1, 0, 0), -math.radians(pitch))
            stance = Vector((sgn * .035, .055 if n == "R" else -.03, 0))                                           # shooting foot forward
            toe = s.t(f"{n} Toe0") + stance + Vector((0, 0, clear))
            feet[n] = (toe - turn @ fwd, turn, yaw)
        # never ask a leg to be longer than it is
        short = 0.
        for n, (ankle, _, _) in feet.items():
            reach = (s.t(f"{n} Calf") - s.t(f"{n} Thigh")).length + (s.t(f"{n} Foot") - s.t(f"{n} Calf")).length - .006
            d = X.P[f"{n} Thigh"] - ankle
            if d.length > reach: short = max(short, d.z - math.sqrt(max(0, reach * reach - d.x * d.x - d.y * d.y)))
        X.at.z -= short; X.put()
        for n, (ankle, turn, yaw) in feet.items():
            hip = X.P[f"{n} Thigh"]; a = (s.t(f"{n} Calf") - s.t(f"{n} Thigh")).length; b = (s.t(f"{n} Foot") - s.t(f"{n} Calf")).length
            to = ankle - hip; d = max(abs(a - b) + .01, min(a + b - .002, to.length)); u = to.normalized()
            pole = Vector((0, 1, 0)); side = (pole - u * u.dot(pole)).normalized()
            c = max(-1, min(1, (a * a + d * d - b * b) / (2 * a * d))); thigh = u * c + side * math.sqrt(1 - c * c)
            X.aim(f"{n} Thigh", thigh); X.aim(f"{n} Calf", ankle - (hip + thigh * a))
            for bone, q in ((f"{n} Foot", turn @ X.rest[f"{n} Foot"]), (f"{n} Toe0", (yaw if clear <= 0 else turn) @ X.rest[f"{n} Toe0"])):
                X.turn(bone, q=q @ X.R[bone].inverted())
        X.put()

    def follow(s, side, g, i, t):
        """After the ball leaves, the arms are the ones in the side view: shooting arm held out with the wrist snapped
        over, guide hand staying up beside it for most of a second and then dropping to the hip."""
        X = s.X; k = smooth((t - LEAVES + .03) / .13)
        if k <= 0: return
        flat = lambda key, x: Vector((x, float(side[key][i][1]), float(side[key][i][2]))).normalized()
        up = V(g["upperR"][i]).lerp(flat("upperR", .12), k).normalized()
        fore = V(g["foreR"][i]).lerp(flat("foreR", .0), k).normalized()
        down = Vector((0, .25, -.97)); axis = fore.cross(down).normalized()
        hand = V(g["handR"][i]).lerp(Quaternion(axis, math.radians(68)) @ fore, k).normalized()
        X.aim("R UpperArm", up).aim("R Forearm", fore).aim("handR", hand); s.hand_roll("R", Vector((-1, 0, 0)))
        low = smooth((-float(side["upperL"][i][2]) - .1) / .7)              # 0 up beside the ball, 1 hanging
        upl = V(g["upperL"][i]).lerp(flat("upperL", -.22), k).normalized()
        forel = V(g["foreL"][i]).lerp(flat("foreL", .14 - .22 * low), k).normalized()
        X.aim("L UpperArm", upl).aim("L Forearm", forel).aim("handL", forel.lerp(Vector((0, .5, -.3 if low > .5 else .8)).normalized(), .2).normalized()); s.hand_roll("L", Vector((1 - low, 0, 0)) + Vector((low, 0, 0)))

    def hand_roll(s, side, target):
        X = s.X; hand = "hand" + side; fore = f"{side} Forearm"
        v0 = s.t(f"{side} Finger1") - s.t(f"{side} Finger4")
        for bone, share in ((fore, .5), (hand, 1.0)):
            axis = X.R[hand] @ Vector((1, 0, 0)); cur = X.R[hand] @ X.rest[hand].inverted() @ v0
            a = cur - axis * cur.dot(axis); b = target - axis * target.dot(axis)
            if a.length < .01 or b.length < .2: return
            ang = max(-1.6, min(1.6, signed(a.normalized(), b.normalized(), axis))) * share
            about = X.R[bone] @ Vector((1, 0, 0)) if bone == fore else axis
            if bone == fore:                    # roll the forearm about itself, the hand comes along
                X.turn(bone, q=Quaternion(about, ang))
            else: X.turn(hand, q=Quaternion(about, ang))

    def pose(s, g, i, t, curl=(22, 14), follow=None):
        X = s.X; X.start(); v = lambda k: V(g[k][i])
        hl = v("hipline"); sl = v("shoulders")
        hip_yaw = math.atan2(hl.y, hl.x); sh_yaw = math.atan2(sl.y, sl.x)
        hip_yaw = max(-.7, min(.7, hip_yaw)); sh_yaw = max(-.8, min(.8, sh_yaw))
        X.turn("hips", q=Quaternion((0, 0, 1), hip_yaw))
        lean = s.rest_torso.rotation_difference(v("torso"))
        X.turn("hips", q=Quaternion().slerp(lean, .3))
        cur = ((X.R["hips"] @ X.rest["hips"].inverted()) @ s.rest_torso).normalized()
        q = cur.rotation_difference(v("torso"))
        for b in ("Spine", "Spine1", "Spine2"): X.turn(b, q=Quaternion().slerp(q, 1 / 3))
        X.turn("Spine1", q=Quaternion((0, 0, 1), max(-.5, min(.5, sh_yaw - hip_yaw))))
        for n, sgn in (("R", 1), ("L", -1)):
            up = v("upper" + n)
            if up.z > -.3:                       # shrug with the arm so the shoulder does not collapse
                X.turn(f"{n} Clavicle", q=Quaternion((0, 1, 0), -sgn * math.radians(22) * min(1, up.z + .3)))
            X.aim(f"{n} UpperArm", up).aim(f"{n} Forearm", v("fore" + n)).aim("hand" + n, v("hand" + n))
            s.hand_roll(n, v("palm" + n))
        X.sgn = 1
        if follow: s.follow(follow, g, i, t)
        for n, c in zip("RL", curl): X.curl(n, c)
        # head stays level and looks a little up at the rim
        level = X.rest["head"] @ X.R["head"].inverted()
        X.turn("head", q=level); X.turn("head", x=9)
        s.legs(t)

    def ball(s, spread=True):
        """Where the ball sits against the right palm, pushed clear of the head."""
        P = s.X.P; palm = (P["handR"] + P["R Finger2"]) / 2; other = (P["handL"] + P["L Finger2"]) / 2
        fingers = (P["R Finger2"] - P["handR"]).normalized(); across = (P["R Finger1"] - P["R Finger4"]).normalized()
        n = fingers.cross(across).normalized(); guess = Vector((-.02, .07, .09))
        if n.dot(guess) < 0: n = -n
        c = palm + n * (R_BALL + .015)
        if spread and (other - palm).length < .34: c = c.lerp((palm + other) / 2 + Vector((0, .03, .03)), .5)
        head = P["head"] + Vector((0, .02, .08)); away = c - head
        if away.length < .24: c = head + away.normalized() * .24
        return c

def smooth(x): x = max(0., min(1., x)); return x * x * (3 - 2 * x)
def curve(t, keys):
    if t <= keys[0][0]: return keys[0][1]
    for (a, u), (b, v) in zip(keys, keys[1:]):
        if t <= b: return u + (v - u) * smooth((t - a) / (b - a))
    return keys[-1][1]
# Measured off the side view, in seconds from the set point. Hips against standing straight: a deep 22 cm load, up
# through the toes, about 10 cm clear of the floor, toes pointed on the way, a soft landing, then tall and still.
def drop(t): return curve(t, [(-.6, -.06), (-.43, -.07), (-.33, -.15), (-.23, -.22), (-.13, -.205), (-.03, -.09), (.07, 0), (.39, 0), (.48, -.045), (.66, -.008)])
def air(t): return .10 * math.sin(math.pi * (t - .05) / .35) if .05 < t < .40 else 0.
def toes(t): return curve(t, [(-.1, 0), (.06, 30), (.22, 34), (.33, 22), (.42, 0)])

CM = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
def keys(s):
    bpy.context.view_layer.update(); out = bytearray()
    for b in s.arm.data.bones:
        pb = s.arm.pose.bones[b.name]; M = (pb.parent.matrix.inverted() @ pb.matrix) if pb.parent else pb.matrix
        M = CM @ M @ CM; q = M.to_quaternion(); p = M.to_translation()
        out += struct.pack("<7f", p.x, p.y, p.z, q.x, q.y, q.z, q.w)
    return out

# ---------------------------------------------------------------- dribbling: the arm is animated by hand, the legs are stance or walk mocap
def dribble_ball(phase, hand_top):
    """phase 0..1: in the hand, pushed to the floor, back up."""
    top = hand_top.copy()
    if phase < .22: return top
    k = (phase - .22) / .78
    z = top.z + (R_BALL - top.z) * (1 - (2 * k - 1) ** 2) ** .85
    return Vector((top.x, top.y + .05 * math.sin(math.pi * k), z))

def pump(s, phase):
    push = math.sin(math.pi * min(1, phase / .45)) if phase < .45 else 0.
    X = s.X
    X.aim("R UpperArm", (.20, .14 + .10 * push, -.97)).aim("R Forearm", (.10, .93, -.02 - .52 * push)).aim("handR", (.02, .90, -.18 - .55 * push))
    s.hand_roll("R", Vector((-1, .1, 0)))
    X.curl("R", 8 + 14 * push)

def under_hand(s):
    P = s.X.P; palm = (P["handR"] + P["R Finger2"]) / 2
    return palm + Vector((0, .02, -(R_BALL + .02)))

def build():
    s = Body(); clips = []      # (name, loop, release seconds or -1, [(keys, ball)])
    stance = None
    for name, reps in REPS.items():
        T, g = timeline(reps); frames = []
        t0, segs = rep(*SIDE); side = {k: np.stack([np.interp(T, t0, v[:, j]) for j in range(3)], 1) for k, v in segs.items()}
        for k in side:                                  # a little smoothing over the long hold
            g2 = np.exp(-.5 * (np.arange(-4, 5) / 1.4) ** 2); g2 /= g2.sum(); pad = np.pad(side[k], ((4, 4), (0, 0)), "edge")
            soft = np.stack([np.convolve(pad[:, j], g2, "valid") for j in range(3)], 1); side[k] = np.where((T < .3)[:, None], side[k], soft)
        gone = None
        for i, t in enumerate(T):
            after = smooth((t - LEAVES) / .1)
            s.pose(g, i, float(t), curl=(20 - 12 * after, 14 - 4 * after), follow=side)
            if t < LEAVES + .001: ball = s.ball(); left = ball; gone = float(t)
            else:   # out of the hand and on its way: an ordinary free-throw arc
                u = float(t) - gone; ball = left + Vector((0, 4.3 * u, 5.2 * u - 4.9 * u * u)); ball.z = max(R_BALL, ball.z)
            frames.append((keys(s), ball))
        clips.append((name, False, BEFORE + LEAVES, frames))
        if name == "shoot":
            stance = g
            s.pose(g, 0, -.6); clips.append(("hold", True, -1, [(keys(s), s.ball())] * 2))

    X = s.X; n = 18; top = None
    def ready():
        s.pose(stance, 0, -.5, curl=(8, 10))
        X.aim("L UpperArm", (-.28, .22, -.93)).aim("L Forearm", (-.12, .72, -.68))
    out = []
    for f in range(n):
        ready(); pump(s, f / n); X.put()
        if top is None: top = under_hand(s)
        out.append((keys(s), dribble_ball(f / n, top)))
    clips.append(("dribble", True, -1, out))

    walk = "m_walk_neutral_01"; X.level(dict(walk=walk)); n = len(people.mocap(walk)) - 1; per = max(1, round(n / FPS / .55)); out = []; tops = []
    for f in range(n):
        X.take(walk, f / n); X.ground("walk"); phase = (f * per / n) % 1
        pump(s, phase); X.put()
        hand = under_hand(s)
        if phase < .22 or not tops: tops.append(hand)
        out.append((keys(s), dribble_ball(phase, tops[-1])))
    clips.append(("walkball", True, -1, out))
    return s, clips

def write(s, clips, path):
    S = lambda t: struct.pack("<H", len(t.encode())) + t.encode()
    bones = list(s.arm.data.bones); out = bytearray(b"HAN1") + struct.pack("<i", len(bones))
    for b in bones: out += S(b.name)
    out += struct.pack("<i", len(clips))
    for name, loop, release, frames in clips:
        out += S(name) + struct.pack("<iif", len(frames), int(loop), release)
        for k, _ in frames: out += k
        for _, c in frames: out += struct.pack("<3f", c.x, c.z, c.y)       # Unity axes
    os.makedirs(os.path.dirname(path), exist_ok=True); open(path, "wb").write(out)
    return len(out)

# ---------------------------------------------------------------- checking by eye (never written into the repository)
LINES = [("hips", "Spine2"), ("Spine2", "head"), ("Spine2", "R UpperArm"), ("Spine2", "L UpperArm"), ("R UpperArm", "R Forearm"), ("R Forearm", "handR"), ("handR", "R Finger21"),
         ("L UpperArm", "L Forearm"), ("L Forearm", "handL"), ("handL", "L Finger21"), ("hips", "R Thigh"), ("hips", "L Thigh"), ("R Thigh", "R Calf"), ("R Calf", "R Foot"), ("R Foot", "R Toe0"),
         ("L Thigh", "L Calf"), ("L Calf", "L Foot"), ("L Foot", "L Toe0")]
def preview(s, clips, folder):
    from PIL import Image, ImageDraw
    os.makedirs(folder, exist_ok=True)
    g = {n: f for n, _, _, f in clips}
    for name in ("shoot", "pullup", "dribble"):
        frames = g[name]; picks = list(range(0, len(frames), 3))[:14]
        img = Image.new("RGB", (220 * len(picks), 920), "white"); d = ImageDraw.Draw(img)
        for c, f in enumerate(picks):
            # pose the rig from the keys again so the drawing shows exactly what the file holds
            k, ball = frames[f]; bones = list(s.arm.data.bones); world = {}
            for i, b in enumerate(bones):
                px, py, pz, qx, qy, qz, qw = struct.unpack_from("<7f", k, i * 28)
                M = CM @ Matrix.LocRotScale(Vector((px, py, pz)), Quaternion((qw, qx, qy, qz)), None) @ CM
                world[b.name] = world[b.parent.name] @ M if b.parent else M
            for row, view in enumerate((lambda p: (p.y, p.z), lambda p: (p.x, p.z))):   # side view, then from behind
                to = lambda p: (c * 220 + 110 + view(p)[0] * 170 * (-1 if row == 0 else 1), row * 460 + 440 - view(p)[1] * 170)
                for a, b in LINES:
                    colour = (200, 40, 40) if a.startswith("R") or b.startswith("R") or a == "handR" else (40, 60, 180) if a.startswith("L") or a == "handL" else (30, 30, 30)
                    d.line([to(world[a].to_translation()), to(world[b].to_translation())], fill=colour, width=4)
                h = to(world["head"].to_translation() + Vector((0, .02, .09))); d.ellipse([h[0] - 17, h[1] - 19, h[0] + 17, h[1] + 19], outline=(30, 30, 30), width=3)
                bc = to(ball); d.ellipse([bc[0] - 20, bc[1] - 20, bc[0] + 20, bc[1] + 20], outline=(220, 110, 20), width=4)
                d.line([(c * 220, row * 460 + 440), (c * 220 + 220, row * 460 + 440)], fill=(170, 170, 170))
            d.text((c * 220 + 8, 8), f"{name} {f / FPS - (BEFORE if name != 'dribble' else 0):+.2f}s", fill=(0, 0, 0))
        img.save(f"{folder}/{name}_stick.png")

if __name__ == "__main__":
    s, clips = build()
    size = write(s, clips, RES + "/Anim/baller.bytes")
    for name, loop, release, frames in clips:
        print(name, len(frames), "frames", "release ball at (right, forward, up)" if release >= 0 else "", tuple(round(x, 2) for x in frames[int(round(release * FPS))][1]) if release >= 0 else "")
    print("OUT baller_anim", size, "bytes", len(s.arm.data.bones), "bones")
    for a in sys.argv:
        if a.startswith("--preview="): preview(s, clips, a.split("=", 1)[1])
