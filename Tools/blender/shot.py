# The hideout jumper. A motion-captured jump shot (Carnegie Mellon University mocap database, subject 124, take 03, free
# to use: see LICENSES.txt) retargeted onto the Rocketbox investigator skeleton (same rig as hunter.bytes), with both
# arms then solved onto the ball so the hands stay on the leather until it leaves. The dribble, standing and walking, is
# subject 06, take 02 (a captured forward dribble). Writes Assets/Resources/Anim/baller.bytes.
# Add --preview=<folder> to write stick figures next to it for checking by eye.
import sys, os, math, struct, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from mathutils import Vector, Matrix, Quaternion
import people, bvh

MOCAP = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../mocap/cmu_124_03.bvh")
FPS, BEFORE, AFTER, R_BALL = 30, .6, 1.6, .12
LEAVES = 2 / 30          # the ball leaves at full reach
GATHER, RELEASE = 3.68, 4.20     # seconds into the take: ball coming off the dribble, ball leaving the hand
SEG = dict(thighL=("LeftUpLeg", "LeftLeg"), thighR=("RightUpLeg", "RightLeg"), calfL=("LeftLeg", "LeftFoot"), calfR=("RightLeg", "RightFoot"),
           upperL=("LeftArm", "LeftForeArm"), upperR=("RightArm", "RightForeArm"), foreL=("LeftForeArm", "LeftHand"), foreR=("RightForeArm", "RightHand"),
           torso=("Hips", "Neck"), shoulders=("LeftArm", "RightArm"), hipline=("LeftUpLeg", "RightUpLeg"))

def timeline():
    """Segment directions in the shooter's own frame (x right, y forward, z up) and the hip height, for every clip frame."""
    J, dt = bvh.load(MOCAP); n = len(J["Hips"])
    T = np.arange(int(round((BEFORE + AFTER) * FPS)) + 1) / FPS - BEFORE
    when = np.where(T < LEAVES, RELEASE + (T - LEAVES) * (RELEASE - GATHER) / (BEFORE + LEAVES), RELEASE + T - LEAVES)
    take = np.arange(n) * dt
    at = lambda k: np.stack([np.interp(when, take, J[k][:, i]) for i in range(3)], 1)
    f0, f1 = int((RELEASE - .2) / dt), int((RELEASE + .2) / dt)
    side = (J["RightUpLeg"] - J["LeftUpLeg"] + J["RightArm"] - J["LeftArm"])[f0:f1].mean(0); side[2] = 0; side /= np.linalg.norm(side)
    M = np.stack([side, np.cross([0, 0, 1.], side), [0, 0, 1.]])                 # one fixed facing: square to the rim at release
    out = {}
    for k, (a, b) in SEG.items():
        v = (at(b) - at(a)) @ M.T
        out[k] = v / np.linalg.norm(v, axis=1, keepdims=True)
    stand = float(np.percentile(J["Hips"][:, 2], 75))
    return T, out, at("Hips")[:, 2] - stand

V = lambda a: Vector((float(a[0]), float(a[1]), float(a[2])))
def signed(a, b, axis): return math.atan2(axis.dot(a.cross(b)), a.dot(b))

class Body:
    def __init__(s):
        reset(); o, J, d = people.body("Male_Adult_05")
        s.mesh, s.J = o, J; s.arm = people.attach(o, J); s.X = people.Pose(J, s.arm)
        s.t = lambda b: J[b][1].to_translation()
        s.rest_torso = ((s.t("R UpperArm") + s.t("L UpperArm")) / 2 - (s.t("R Thigh") + s.t("L Thigh")) / 2).normalized()
        s.feet = ("R Foot", "L Foot", "R Toe0", "L Toe0")

    def legs(s, t, i=0, lift=None):
        """Feet flat and still while they're on the floor, knees solved to the hip height measured in the footage."""
        X = s.X; clear, pitch, dip = air(t), toes(t), drop(t) if lift is None else float(lift[i])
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

    def pose(s, g, i, t, curl=(22, 14), lift=None):
        X = s.X; X.start(); v = lambda k: V(g[k][i])
        hl = v("hipline"); sl = v("shoulders")
        hip_yaw = max(-.5, min(.5, math.atan2(hl.y, hl.x))); sh_yaw = max(-.6, min(.6, math.atan2(sl.y, sl.x)))
        X.turn("hips", q=Quaternion((0, 0, 1), hip_yaw))
        X.turn("hips", q=Quaternion().slerp(s.rest_torso.rotation_difference(v("torso")), .3))
        q = ((X.R["hips"] @ X.rest["hips"].inverted()) @ s.rest_torso).normalized().rotation_difference(v("torso"))
        for b in ("Spine", "Spine1", "Spine2"): X.turn(b, q=Quaternion().slerp(q, 1 / 3))
        X.turn("Spine1", q=Quaternion((0, 0, 1), max(-.4, min(.4, sh_yaw - hip_yaw))))
        for n, sgn in (("R", 1), ("L", -1)):
            up = v("upper" + n)
            if up.z > -.3:                       # shrug with the arm so the shoulder does not collapse
                X.turn(f"{n} Clavicle", q=Quaternion((0, 1, 0), -sgn * math.radians(22) * min(1, up.z + .3)))
            X.aim(f"{n} UpperArm", up).aim(f"{n} Forearm", v("fore" + n)).aim("hand" + n, v("fore" + n))
        X.sgn = 1
        # head stays level and looks a little up at the rim
        X.turn("head", q=X.rest["head"] @ X.R["head"].inverted()); X.turn("head", x=9)
        s.legs(t, i=i, lift=lift)

    def reach(s, side, wrist, pole):
        """Two-bone solve: put this wrist here, elbow bent towards the pole."""
        X = s.X; up, fore, hand = f"{side} UpperArm", f"{side} Forearm", "hand" + side
        a = (s.t(fore) - s.t(up)).length; b = (s.t(hand) - s.t(fore)).length
        sh = X.P[up]; to = wrist - sh; d = max(abs(a - b) + .01, min(a + b - .003, to.length)); u = to.normalized()
        bend = (pole - u * u.dot(pole)).normalized(); c = max(-1, min(1, (a * a + d * d - b * b) / (2 * a * d)))
        elbow = u * c + bend * math.sqrt(1 - c * c)
        X.aim(up, elbow); X.aim(fore, (sh + u * d) - (sh + elbow * a))

    def grip(s, side, fingers, palm):
        """Turns a hand so its fingers point one way and its palm faces another."""
        X = s.X; hand = "hand" + side; sg = 1 if side == "R" else -1
        f0 = (s.t(f"{side} Finger2") - s.t(hand)).normalized(); c0 = s.t(f"{side} Finger1") - s.t(f"{side} Finger4")
        c0 = (c0 - f0 * f0.dot(c0)).normalized()
        f = Vector(fingers).normalized(); n = Vector(palm); n = (n - f * f.dot(n)).normalized(); c = f.cross(n) * sg
        rest = Matrix((f0, c0, f0.cross(c0))).transposed(); want = Matrix((f, c, f.cross(c))).transposed()
        world = (want @ rest.inverted()).to_quaternion() @ X.rest[hand]
        s.hand_roll(side, c)                               # let the forearm take half the twist so the wrist doesn't pinch
        X.turn(hand, q=world @ X.R[hand].inverted())

    def ball_path(s, t):
        """Where the ball is carried, measured from the shooting shoulder: waist, dip, past the face, set, release."""
        keys = [(-.6, (-.13, .30, -.30)), (-.37, (-.13, .31, -.34)), (-.17, (-.09, .33, .02)), (-.05, (-.05, .27, .31)), (LEAVES, (-.04, .34, .50))]
        o = Vector([curve(t, [(k, p[j]) for k, p in keys]) for j in range(3)])
        return s.X.P["R UpperArm"] + o

    def hands(s, t, ball):
        """Both arms onto the ball, then after it leaves: shooting wrist snapped over and held, guide hand held up and apart."""
        gap = R_BALL + .022; palm_len = .075
        def put(side, n, f, pole, at):
            n = Vector(n).normalized(); f = Vector(f); f = (f - n * n.dot(f)).normalized()
            wrist = at - n * gap - f * palm_len
            s.reach(side, wrist, Vector(pole)); s.X.put(); s.grip(side, f, n); s.X.put()
        def mix(t, keys): return [curve(t, [(k, p[j]) for k, p in keys]) for j in range(3)]
        # palm (which way it faces) and fingers, for the shooting hand
        rn = [(-.6, (-.45, .85, .25)), (-.37, (-.45, .85, .25)), (-.17, (-.2, .75, .65)), (-.05, (-.05, .62, .78)), (LEAVES, (0, .9, .45))]
        rf = [(-.6, (0, .1, 1)), (-.37, (0, .15, 1)), (-.17, (0, -.5, .85)), (-.05, (0, -.78, .62)), (LEAVES, (0, -.3, .95))]
        ln = [(-.6, (.95, .1, .1)), (-.17, (.96, .2, .1)), (-.05, (.97, .05, .22)), (LEAVES, (.98, 0, .2))]
        lf = [(-.6, (.1, .75, .65)), (-.17, (0, .25, 1)), (-.05, (0, -.1, 1)), (LEAVES, (0, .05, 1))]
        u = max(0., t - LEAVES)
        if u <= 0:
            put("R", mix(t, rn), mix(t, rf), (.45, .2, -1), ball)
            put("L", mix(t, ln), mix(t, lf), (-.8, .1, -.6), ball)
            return
        # follow-through, built from where the ball left so nothing jumps
        sh = s.X.P["R UpperArm"]; left = s.ball_path(LEAVES)
        k = smooth(u / .12); down = smooth((u - 1.0) / .5)
        n = Vector((0, .9, .45)).lerp(Vector((0, -.35, -.94)), k); f = Vector((0, -.3, .95)).lerp(Vector((0, .93, -.36)), k)
        at = (left + Vector((0, .05, .03)) * k).lerp(sh + Vector((0, .42, .0)), down)
        put("R", n, f, (.45, .2, -1), at)
        lk = smooth((u - .35) / .6)
        lat = (left + Vector((-.07, -.05, -.04)) * smooth(u / .2)).lerp(s.X.P["L UpperArm"] + Vector((-.05, .2, -.42)), lk)
        put("L", (.98, 0, .2), Vector((0, .05, 1)).lerp(Vector((0, .6, -.1)), lk), (-.8, .1, -.6), lat)

    def ball(s):
        """Between the two hands of a standing hold."""
        return s.ball_path(-BEFORE)

def smooth(x): x = max(0., min(1., x)); return x * x * (3 - 2 * x)
def curve(t, keys):
    if t <= keys[0][0]: return keys[0][1]
    for (a, u), (b, v) in zip(keys, keys[1:]):
        if t <= b: return u + (v - u) * smooth((t - a) / (b - a))
    return keys[-1][1]
# Measured off the side view, in seconds from the set point. Hips against standing straight: a deep 22 cm load, up
# through the toes, about 10 cm clear of the floor, toes pointed on the way, a soft landing, then tall and still.
def drop(t): return curve(t, [(-.6, -.06), (-.43, -.07), (-.33, -.15), (-.23, -.22), (-.13, -.205), (-.03, -.09), (.07, 0), (.39, 0), (.48, -.045), (.66, -.008)])
def air(t): return .08 * math.sin(math.pi * (t - .05) / .35) if .05 < t < .40 else 0.
def toes(t): return curve(t, [(-.1, 0), (.06, 30), (.22, 34), (.33, 22), (.42, 0)])

CM = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
def keys(s):
    bpy.context.view_layer.update(); out = bytearray()
    for b in s.arm.data.bones:
        pb = s.arm.pose.bones[b.name]; M = (pb.parent.matrix.inverted() @ pb.matrix) if pb.parent else pb.matrix
        M = CM @ M @ CM; q = M.to_quaternion(); p = M.to_translation()
        out += struct.pack("<7f", p.x, p.y, p.z, q.x, q.y, q.z, q.w)
    return out

# ---------------------------------------------------------------- dribbling: walking with a ball, captured (CMU subject 06, take 02)
DRIBBLE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../mocap/cmu_06_02.bvh")
CYCLE = (3.175, 4.192)          # one stride and one dribble, the closest the take comes to meeting itself
LEGS = dict(footL=("LeftFoot", "LeftToeBase"), footR=("RightFoot", "RightToeBase"))

def cycle(n):
    """The loop as segment directions (x right, y forward, z up), its end eased into its own start."""
    J, dt = bvh.load(DRIBBLE); take = np.arange(len(J["Hips"])) * dt; t0, t1 = CYCLE
    when = t0 + (t1 - t0) * np.arange(n) / n
    w = np.clip((np.arange(n) - (n - n // 4)) / (n // 4), 0, 1); w = (w * w * (3 - 2 * w))[:, None]
    at = lambda k, t: np.stack([np.interp(t, take, J[k][:, i]) for i in range(3)], 1)
    span = (take >= t0) & (take < t1)
    side = (J["RightUpLeg"] - J["LeftUpLeg"] + J["RightArm"] - J["LeftArm"])[span].mean(0); side[2] = 0; side /= np.linalg.norm(side)
    M = np.stack([side, np.cross([0, 0, 1.], side), [0, 0, 1.]])
    out = {}
    for k, (a, b) in list(SEG.items()) + list(LEGS.items()):
        v = ((at(b, when) - at(a, when)) * (1 - w) + (at(b, when - (t1 - t0)) - at(a, when - (t1 - t0))) * w) @ M.T
        out[k] = v / np.linalg.norm(v, axis=1, keepdims=True)
    # how far each foot is tipped from where it sat flat, standing still at the start of the take
    for k, (a, b) in LEGS.items():
        flat = (at(b, take[24:96]) - at(a, take[24:96])).mean(0)
        out["tip" + k[-1]] = np.arcsin(out[k][:, 2]) - math.asin(flat[2] / np.linalg.norm(flat))
    wrist = (at("RightHand", when)[:, 2] - at("Hips", when)[:, 2]) * (1 - w[:, 0]) + (at("RightHand", when - (t1 - t0))[:, 2] - at("Hips", when - (t1 - t0))[:, 2]) * w[:, 0]
    return out, wrist

def handling(wrist):
    """Where the ball is in the hand, frame by frame: caught on the way up, carried over the top, pushed off on the way down."""
    n = len(wrist); lo, hi = wrist.min(), wrist.max(); h = (wrist - lo) / (hi - lo); top = int(np.argmax(h))
    catch = top
    while h[(catch - 1) % n] > .45 and (top - catch) % n < n - 1: catch = (catch - 1) % n
    release = top
    while h[(release + 1) % n] > .3 and (release - top) % n < n - 1: release = (release + 1) % n
    return catch, release

def dribble_frame(s, g, i, walking, push):
    """One frame: the captured stride (or a ready stance), the captured arm, the hand turned flat on top of the ball."""
    X = s.X; v = lambda k: V(g[k][i])
    if walking:
        X.start(); hl = v("hipline"); sl = v("shoulders")
        hip_yaw = max(-.25, min(.25, math.atan2(hl.y, hl.x))); sh_yaw = max(-.35, min(.35, math.atan2(sl.y, sl.x)))
        X.turn("hips", q=Quaternion((0, 0, 1), hip_yaw))
        torso = v("torso")
        q = ((X.R["hips"] @ X.rest["hips"].inverted()) @ s.rest_torso).normalized().rotation_difference(torso)
        for b in ("Spine", "Spine1", "Spine2"): X.turn(b, q=Quaternion().slerp(q, 1 / 3))
        X.turn("Spine1", q=Quaternion((0, 0, 1), sh_yaw - hip_yaw))
        for n in ("R", "L"):
            X.aim(f"{n} Thigh", v("thigh" + n)).aim(f"{n} Calf", v("calf" + n))
            foot = f"{n} Foot"; own = s.t(f"{n} Toe0") - s.t(foot)          # our own foot, tipped as much as theirs was
            now = X.R[foot] @ X.rest[foot].inverted() @ own; d = v("foot" + n); flat = Vector((d.x, d.y, 0)).normalized()
            pitch = math.atan2(own.z, Vector((own.x, own.y)).length) + float(g["tip" + n][i])
            X.turn(foot, q=now.rotation_difference(flat * math.cos(pitch) + Vector((0, 0, math.sin(pitch)))))
    else:
        X.start(); torso = Vector((0, .2, .98)).normalized()
        q = s.rest_torso.rotation_difference(torso)
        for b in ("Spine", "Spine1", "Spine2"): X.turn(b, q=Quaternion().slerp(q, 1 / 3))
    X.aim("R UpperArm", v("upperR")).aim("R Forearm", v("foreR")).aim("handR", v("foreR"))
    if walking: X.aim("L UpperArm", v("upperL")).aim("L Forearm", v("foreL")).aim("handL", v("foreL"))
    else: X.aim("L UpperArm", (-.30, .16, -.94)).aim("L Forearm", (-.16, .74, -.65)).aim("handL", (-.1, .86, -.5))
    X.turn("head", q=X.rest["head"] @ X.R["head"].inverted()); X.turn("head", x=2)
    if walking:
        X.put(); rest = min(s.t("R Toe0").z, s.t("L Toe0").z); X.at.z += rest - min(X.P["R Toe0"].z, X.P["L Toe0"].z); X.put()
    else:
        s.legs(-BEFORE, lift=np.array([-.075 - .012 * push]), i=0)
    # a comfortable place for the dribbling hand: out past the hip, never through the leg
    wrist = X.P["handR"].copy(); sh = X.P["R UpperArm"]
    wrist.x = max(wrist.x, sh.x + .08); wrist.y = max(wrist.y, sh.y + .24)
    s.reach("R", wrist, Vector((.6, -.5, -.5))); X.put()
    pitch = math.radians(8 - 42 * push)
    f = Vector((-.12, math.cos(pitch), math.sin(pitch))).normalized(); n = Vector((0, math.sin(pitch), -math.cos(pitch)))
    n = (n - f * f.dot(n)).normalized()
    s.grip("R", f, n); X.put()
    X.curl("R", 4 + 9 * push); X.curl("L", 14); X.put()
    return X.P["handR"] + f * .08 + n * (R_BALL + .02)

def bounce(held, catch, release, n, period):
    """Fills in the frames the ball is out of the hand: down to the floor at the speed it was pushed, back up into the palm."""
    ball = [None] * n; k = catch
    while True:
        ball[k] = held[k]
        if k == release: break
        k = (k + 1) % n
    dt = period / n; away = (catch - release) % n; T = away * dt
    a, b = held[release], held[catch]
    v0 = max(.5, (held[(release - 1) % n].z - a.z) / dt); vc = max(0., min(1.6, (held[(catch + 1) % n].z - b.z) / dt))
    down = T * .46; up = T - down
    accel = 2 * (a.z - R_BALL - v0 * down) / down ** 2
    if accel < 0: v0 = (a.z - R_BALL) / down; accel = 0.
    vb = 2 * (b.z - R_BALL) / up - vc; slow = (vb - vc) / up
    for j in range(1, away):
        t = j * dt; k = (release + j) % n
        z = a.z - v0 * t - .5 * accel * t * t if t < down else R_BALL + vb * (t - down) - .5 * slow * (t - down) ** 2
        ball[k] = Vector((a.x + (b.x - a.x) * j / away, a.y + (b.y - a.y) * j / away, max(R_BALL, z)))
    return ball

def dribble(s, n, walking):
    g, wrist = cycle(n); catch, release = handling(wrist); frames = []; held = []; period = n / FPS
    for i in range(n):
        span = (release - catch) % n; at = (i - catch) % n
        push = smooth(at / span) if at <= span else 1 - smooth((at - span) / (n - span))
        held.append(dribble_frame(s, g, i, walking, push)); frames.append(keys(s))
    return list(zip(frames, bounce(held, catch, release, n, period)))

def build():
    s = Body(); clips = []      # (name, loop, release seconds or -1, [(keys, ball)])
    T, g, lift = timeline(); frames = []; left = None; gone = 0.
    for i, t in enumerate(T):
        t = float(t); after = smooth((t - LEAVES) / .1)
        s.pose(g, i, t, lift=lift); ball = s.ball_path(min(t, LEAVES)); s.hands(t, ball)
        s.X.curl("R", 20 - 12 * after); s.X.curl("L", 14 - 4 * after); s.X.put()
        if t < LEAVES + .001: ball = s.ball_path(t); left = ball; gone = t
        else:   # out of the hand and on its way: an ordinary free-throw arc
            u = t - gone; ball = left + Vector((0, 4.3 * u, 5.2 * u - 4.9 * u * u)); ball.z = max(R_BALL, ball.z)
        frames.append((keys(s), ball))
    for name in ("shoot", "pullup"): clips.append((name, False, BEFORE + LEAVES, frames))
    # standing with it: the set-up of the shot, breathing
    out = []
    for f in range(60):
        breath = math.sin(2 * math.pi * f / 60)
        s.pose(g, 0, -BEFORE, lift=lift + .006 * breath); held = s.ball() + Vector((0, .004 * breath, 0)); s.hands(-BEFORE, held); s.X.curl("R", 20); s.X.curl("L", 14); s.X.put()
        out.append((keys(s), held))
    clips.append(("hold", True, -1, out))
    clips.append(("dribble", True, -1, dribble(s, 22, False)))
    clips.append(("walkball", True, -1, dribble(s, 31, True)))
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
    for name in ("shoot", "pullup", "dribble", "walkball"):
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
            d.text((c * 220 + 8, 8), f"{name} {f / FPS - (BEFORE if name in ("shoot", "pullup") else 0):+.2f}s", fill=(0, 0, 0))
        img.save(f"{folder}/{name}_stick.png")

if __name__ == "__main__":
    s, clips = build()
    size = write(s, clips, RES + "/Anim/baller.bytes")
    for name, loop, release, frames in clips:
        print(name, len(frames), "frames", "release ball at (right, forward, up)" if release >= 0 else "", tuple(round(x, 2) for x in frames[int(round(release * FPS))][1]) if release >= 0 else "")
    print("OUT baller_anim", size, "bytes", len(s.arm.data.bones), "bones")
    for a in sys.argv:
        if a.startswith("--preview="): preview(s, clips, a.split("=", 1)[1])
