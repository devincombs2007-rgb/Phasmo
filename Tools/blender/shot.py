# The hideout jumper. Retargets body poses measured from the owner's own jump-shot clips onto the Rocketbox investigator
# skeleton (same rig as hunter.bytes) and writes Assets/Resources/Models/baller_anim.bytes. The clips and the pose files
# are not in the repository: PHASMO_SHOT=<folder of pose/*.npz> (MediaPipe landmarks, see the notes in LICENSES.txt).
# Add --preview=<folder> to write stick figures and small renders next to it for checking by eye.
import sys, os, math, struct, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from mathutils import Vector, Matrix, Quaternion
import people

SRC = os.environ.get("PHASMO_SHOT", "/home/claude/mocap/pose")
FPS, BEFORE, AFTER, R_BALL = 30, .6, .75, .12
# clip -> (pose file, release frame, facing, weights for (sideways, forward, up)); facing "left" = filmed side-on, facing image left
REPS = {
    "shoot":  [("5806", 58, None, (.8, .2, .5)), ("side", 17, "left", (.2, .8, .5))],
    "pullup": [("ac43", 35, None, (.5, .25, .35)), ("b26f", 62, None, (.5, .25, .35)), ("side", 17, "left", (0, .5, .3))],
}
SEG = dict(thighL=(23, 25), thighR=(24, 26), calfL=(25, 27), calfR=(26, 28), footL=(29, 31), footR=(30, 32),
           upperL=(11, 13), upperR=(12, 14), foreL=(13, 15), foreR=(14, 16), handL=(15, (17, 19)), handR=(16, (18, 20)),
           palmL=(17, 19), palmR=(18, 20), torso=((23, 24), (11, 12)), shoulders=(11, 12), hipline=(23, 24))

def rep(name, release, facing):
    """Segment directions of one take in the shooter's own frame (x right, y forward, z up), by time from release."""
    d = np.load(f"{SRC}/{name}.npz"); w = d["world"][:, :, :3]; fps = float(d["fps"])
    P = np.stack([w[:, :, 0], w[:, :, 2], -w[:, :, 1]], -1)          # camera frame -> z up
    at = lambda i: P[:, list(i)].mean(1) if isinstance(i, tuple) else P[:, i]
    if facing == "left": f = np.array([-1., 0, 0])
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
        t, segs = rep(name, release, facing); inside = (T >= t[0] - .02) & (T <= t[-1] + .02)
        for k, v in segs.items():
            r = np.stack([np.interp(T, t, v[:, i]) for i in range(3)], 1)
            sums[k][inside] += r[inside] * weight; wsum[k][inside] += weight
    out = {}
    for k in SEG:
        v = sums[k] / np.maximum(wsum[k], 1e-6)
        # light smoothing, less of it around the release so the wrist snap survives
        s = v.copy()
        for i in range(len(T)):
            sig = .6 if abs(T[i]) < .12 else 1.3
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

    def plant(s, jump=0):
        """Feet stay under the body and on the floor; the hips do the moving. Then the hop."""
        X = s.X; X.at = X.hip.copy(); X.put()
        rest = sum((s.t(b) for b in s.feet), Vector()) / 4; now = sum((X.P[b] for b in s.feet), Vector()) / 4
        low = min(X.P[b].z for b in ("R Toe0", "L Toe0")); floor = min(s.t(b).z for b in ("R Toe0", "L Toe0"))
        X.at += Vector((rest.x - now.x, rest.y - now.y, floor - low + jump)); X.put()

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

    def pose(s, g, i, jump, curl=(22, 14)):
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
            X.aim(f"{n} Thigh", v("thigh" + n)).aim(f"{n} Calf", v("calf" + n))
            foot = v("foot" + n)
            if jump < .02: foot.z = (s.t(f"{n} Toe0") - s.t(f"{n} Foot")).normalized().z; foot.normalize()
            X.aim(f"{n} Foot", foot)
        X.sgn = 1
        for n, c in zip("RL", curl): X.curl(n, c)
        # head stays level and looks a little up at the rim
        level = X.rest["head"] @ X.R["head"].inverted()
        X.turn("head", q=level); X.turn("head", x=9)
        s.plant(jump)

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

def jump_at(t):
    a, b = -.1, .38
    return .22 * math.sin(math.pi * (t - a) / (b - a)) if a < t < b else 0.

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
        for i, t in enumerate(T):
            after = max(0, min(1, t / .1))
            s.pose(g, i, jump_at(t), curl=(20 + 18 * after, 14))
            frames.append((keys(s), s.ball()))
        clips.append((name, False, BEFORE + 2 / FPS, frames))   # the ball leaves at full reach, two frames after t=0
        if name == "shoot":
            stance = g
            s.pose(g, 0, 0); clips.append(("hold", True, -1, [(keys(s), s.ball())] * 2))

    X = s.X; n = 18; top = None
    def legs():
        s.pose(stance, 0, 0, curl=(8, 10))
        X.aim("L UpperArm", (-.28, .22, -.93)).aim("L Forearm", (-.12, .72, -.68))
    out = []
    for f in range(n):
        legs(); pump(s, f / n); s.plant()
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
    open(path, "wb").write(out)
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
    size = write(s, clips, RES + "/Models/baller_anim.bytes")
    for name, loop, release, frames in clips:
        print(name, len(frames), "frames", "release ball at (right, forward, up)" if release >= 0 else "", tuple(round(x, 2) for x in frames[int(round(release * FPS))][1]) if release >= 0 else "")
    print("OUT baller_anim", size, "bytes", len(s.arm.data.bones), "bones")
    for a in sys.argv:
        if a.startswith("--preview="): preview(s, clips, a.split("=", 1)[1])
