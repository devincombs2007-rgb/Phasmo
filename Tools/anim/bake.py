"""Authors every character animation and writes it into the .dam models (meshes and weights are left alone).
    python3 Tools/anim/bake.py [hunter ghost ghostm ghostt]
This is the only place clips are made: spirit.py and people.py call it after they rebuild a body.
Locomotion clips are retimed so the planted foot moves at one steady speed (the game plays them at actual speed / that
speed, so feet don't slide) and all start as the left foot takes the weight (so the game can blend one gait into another)."""
import math, os, sys, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from dam import Dam
from pose import *
import mocap
import quirks

MODELS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Resources/Models")
TOES = ("L Toe0", "R Toe0"); PAWS = ("L Toe0", "R Toe0", "L Finger2", "R Finger2")

def wave(t, k=1, q=0): return math.sin(2*math.pi*(t*k+q))
def smooth(a): a = max(0.0, min(1.0, a)); return a*a*(3-2*a)
def ramp(t, a, b): return smooth((t-a)/(b-a))
def tick(t, at, w=.010): return math.exp(-((t-at)/w)**2)                      # a short jolt round one moment
def frames(clip): return len(mocap.load(clip)[1])-1

# ---------------------------------------------------------------- gait tools
def ground_speed(poses, points=TOES):
    """How fast the planted foot goes backwards (m/s), per frame. The game measures the same way (Core/Gaits.cs)."""
    P = np.array([[p.pos(b) for b in points] for p in poses]); n = len(poses)
    out = []
    for i in range(n):
        j = (i+1) % n; k = int(np.argmin(P[i, :, 2]+P[j, :, 2])); out.append((P[i, k, 1]-P[j, k, 1])*30)
    return np.array(out)

def left_contact(poses):
    """The frame on which the left foot takes over from the right."""
    low = [p.pos("L Toe0")[2] < p.pos("R Toe0")[2] for p in poses]; n = len(low)
    for i in range(n):
        if low[i] and not low[i-1] and low[(i+1) % n]: return i
    return 0

def gait(fn, n, points=TOES, fine=96):
    """A looping walk from fn(t): retimed to a steady ground speed and started at the left foot's contact."""
    poses = [fn(i/fine) for i in range(fine)]; v = ground_speed(poses, points)*fine/30.0       # metres per whole cycle per frame
    med = float(np.median(v)); v = np.clip(v, .55*med, 1.6*med); v = (np.roll(v, 2)+np.roll(v, 1)+v+np.roll(v, -1)+np.roll(v, -2))/5
    D = np.concatenate([[0], np.cumsum(v)/fine]); t0 = left_contact(poses)/fine
    d0 = np.interp(t0, np.linspace(0, 1, fine+1), D)
    out = []
    for j in range(n):
        d = (d0+D[-1]*j/n) % D[-1]; out.append(fn(float(np.interp(d, D, np.linspace(0, 1, fine+1)))))
    return out

def step_cycle(p, stance, length, lift):
    """Where a planted-then-swung foot is at phase p (0..1): (forward offset, height, swinging 0..1)."""
    p %= 1.0
    if p < stance: return length*(.5-p/stance), 0.0, 0.0
    q = (p-stance)/(1-stance); m = smooth(q)
    # leaves and lands moving with the ground, so there is no snap at either end
    s = (1-stance)/stance*length
    y = -length*.5 + length*m - s*q*(1-q)*(1-q) + s*q*q*(1-q)
    return y, lift*math.sin(math.pi*q)**1.3, math.sin(math.pi*q)

def stills(fn, n, loop=True):
    return [fn(i/n if loop else i/max(1, n-1)) for i in range(n)]

# ---------------------------------------------------------------- the investigator
def investigator(rig):
    CLIPS = {}
    def mc(clip, t, loop=True, amt=1.0): return Pose(rig).take(clip, t, loop, amt)
    lift = {}
    def level(clip):
        rest = min(rig.head[b][2] for b in TOES)
        lift[clip] = rest-min(min(mc(clip, i/24).pos(b)[2] for b in TOES) for i in range(24))
        return lift[clip]
    for c in ("m_walk_neutral_01", "m_run_neutral_01"): level(c)
    def relax(X):
        """Arms hang easy, hands half open."""
        X.curl("R", 14); X.curl("L", 14); return X

    def idle(t):
        X = mc("m_idle_breathe_01", t); relax(X); return X.ground()
    def look(t):
        X = mc("m_idle_look_around_02", t); relax(X); return X.ground()
    def stride(X, k):
        """Lengthens the captured step a little: these people are walking somewhere, not strolling."""
        for side in "LR":
            b = side+" Thigh"; d = X.R[b][:, 0]; a = math.atan2(d[1], -d[2]); X.turn(b, euler(x=math.degrees(a*(k-1))))
        return X
    def walk(t):
        X = mc("m_walk_neutral_01", t); stride(X, 1.16); X.turn("Spine1", x=-3); X.neck(x=2); return X.ground(lift["m_walk_neutral_01"])
    def run(t):
        X = mc("m_run_neutral_01", t); X.turn("Spine1", x=-5); X.neck(x=4); X.curl("R", 18); X.curl("L", 18); return X.ground(lift["m_run_neutral_01"])
    def crouch(t):
        X = mc("m_crouch_idle", t); return X.ground()

    hips_z = rig.head["hips"][2]; ankle_z = rig.head["L Foot"][2]; ankle_y = rig.head["L Foot"][1]; wide = abs(rig.head["L Foot"][0])
    # creeping: low over bent knees, feet placed one at a time
    def sneak(t):
        X = Pose(rig).take("m_walk_neutral_01", t, True, .55)
        X.at = V(.022*wave(t, 1, .25), -.04, hips_z-.27+.018*wave(t, 2, .15))
        X.turn("hips", x=-12, z=6*wave(t, 1, 0)); X.turn("Spine", x=-10); X.turn("Spine1", x=-9, z=-7*wave(t, 1, 0)); X.turn("Spine2", x=-6)
        X.neck(x=17); X.turn("head", x=12)
        for side, k, o in (("L", -1, 0.0), ("R", 1, .5)):
            y, z, sw = step_cycle(t+o, .64, .60, .10)
            X.legs({side: (V(k*wide*1.25, ankle_y+y+.02, ankle_z+z), -14*sw)}, (k*.18, 1, 0))
            a = wave(t, 1, o+.5)
            X.aim(side+" UpperArm", (k*.22, .14+.16*a, -1)); X.aim(side+" Forearm", (k*.02, .62+.12*a, -.62))
            X.aim("hand"+side, (-k*.05, .8, -.55)); X.curl(side, 22)
        return X

    base = idle(0)
    def shuffle(t):
        """Stepping round on the spot, for turning."""
        X = base.copy(); X.at = X.at+V(.016*wave(t, 1, .5), 0, -.025+.008*wave(t, 2))
        for side, k, o in (("L", -1, 0.0), ("R", 1, .5)):
            h = max(0.0, wave(t, 1, o))**1.5; a = base.ankle(side); X.legs({side: (a+V(0, .03*h*k, .075*h), -16*h)}, (k*.12, 1, 0))
        X.turn("Spine1", y=1.6*wave(t, 1, .1))
        return X

    # ----- dying: hit, the knees go, down, one bounce, still
    def planted(X, src):
        for side in "LR":
            foot = src.R[side+" Foot"]; X.reach(side+" Thigh", side+" Calf", side+" Foot", src.ankle(side), (0, 1, 0)); X.hold_foot(side, foot)
        return X
    stand = base
    def hit():
        X = stand.copy(); X.at = X.at+V(0, -.10, -.02)
        X.turn("hips", x=8); X.turn("Spine1", x=11); X.turn("Spine2", x=9); X.neck(x=12); X.turn("head", x=16, z=14)
        for side, k in (("R", 1), ("L", -1)):
            X.aim(side+" UpperArm", (k*.75, .42, -.18 if k > 0 else .02)); X.aim(side+" Forearm", (k*.05, .55, .75)); X.curl(side, -10)
        return planted(X, stand)
    def fall_back():
        K = [stand, hit()]
        X = hit(); X.at = V(.03, -.20, hips_z-.34); X.turn("hips", x=4); X.turn("Spine1", x=-18, z=7); X.turn("head", x=-22)
        for side, k in (("R", 1), ("L", -1)): X.aim(side+" UpperArm", (k*.6, .15, -.75)); X.aim(side+" Forearm", (k*.2, .5, -.4))
        K.append(planted(X, stand))
        X = stand.copy(); X.at = V(.05, -.42, .30); X.turn("hips", x=38, z=6); X.turn("Spine1", x=-6); X.turn("head", x=-30)
        for side, k in (("R", 1), ("L", -1)):
            X.reach(side+" Thigh", side+" Calf", side+" Foot", V(k*.17, .06, .09), (k*.3, .2, 1)); X.aim(side+" UpperArm", (k*.55, -.5, -.45)); X.aim(side+" Forearm", (k*.25, -.15, -.9))
        K.append(X)
        def flat(bounce, slide):
            X = stand.copy(); X.at = V(.05, -.66, .13+bounce*.03); X.turn("hips", x=86, z=5); X.turn("Spine1", z=4)
            X.aim("R UpperArm", (.86, .28-slide*.1, -.02+bounce*.3)).aim("R Forearm", (.55, -.80+slide*.2, bounce*.4)).aim("L UpperArm", (-.82, .42, -.04+bounce*.3)).aim("L Forearm", (-.55, .62-slide*.2, -.02+bounce*.3))
            X.aim("R Thigh", (.26, .95, .06+bounce*.28)).aim("R Calf", (-.12+slide*.1, .99, -.14)).aim("L Thigh", (-.17, .90, .42-slide*.34)).aim("L Calf", (-.06, .80-slide*.1+.2*slide, -.58+slide*.5))
            for side in "LR": X.hold_foot(side, euler(x=55) @ rig.rest[side+" Foot"])
            X.neck(x=-18*bounce); X.turn("head", z=12+26*slide, y=-8*slide, x=-10*bounce); X.curl("R", 26); X.curl("L", 30); return X
        K += [flat(0, 0), flat(1, .5), flat(0, 1)]
        return K
    def fall_front():
        K = [stand, hit()]
        X = hit(); X.at = V(-.02, -.04, hips_z-.34); X.turn("hips", x=-10); X.turn("Spine1", x=-22); X.turn("head", x=-30)
        for side, k in (("R", 1), ("L", -1)): X.aim(side+" UpperArm", (k*.35, .3, -.88)); X.aim(side+" Forearm", (-k*.1, .7, -.6))
        K.append(planted(X, stand))
        X = stand.copy(); X.at = V(0, .06, .48); X.turn("hips", x=-24); X.turn("Spine1", x=-12); X.turn("head", x=-18)
        for side, k in (("R", 1), ("L", -1)):
            X.reach(side+" Thigh", side+" Calf", side+" Foot", V(k*.13, -.34, .09), (k*.1, 1, -.4)); X.aim(side+" UpperArm", (k*.3, .5, -.8)); X.aim(side+" Forearm", (-k*.1, .85, -.45)); X.hold_foot(side, euler(x=-70) @ rig.rest[side+" Foot"])
        K.append(X)
        def flat(bounce, slide):
            X = stand.copy(); X.at = V(0, .36, .13+bounce*.03); X.turn("hips", x=-86, z=-5); X.turn("Spine1", z=-4)
            X.aim("R UpperArm", (.70, .68, -.06+bounce*.2)).aim("R Forearm", (-.45, .88-slide*.1, -.06+bounce*.25)).aim("L UpperArm", (-.45, -.86, -.08)).aim("L Forearm", (.05+slide*.1, -1, -.05))
            X.aim("R Thigh", (.22, -.97, .02)).aim("R Calf", (.02, -.98, .10+bounce*.35)).aim("L Thigh", (-.34+slide*.1, -.93, .02)).aim("L Calf", (.20, -.97, .06+bounce*.2))
            for side in "LR": X.hold_foot(side, euler(x=-85) @ rig.rest[side+" Foot"])
            X.neck(x=12+14*bounce); X.turn("head", z=58, y=10, x=8+10*bounce); X.curl("R", 30); X.curl("L", 22); return X
        K += [flat(0, 0), flat(1, .5), flat(0, 1)]
        return K
    times = [0, .14, .44, .76, 1.02, 1.17, 1.50]
    eases = [lambda u: 1-(1-u)**2, lambda u: u*u*.6+u*.4, lambda u: u**1.7, lambda u: u**2, lambda u: 1-(1-u)**2, smooth]
    def falling(K):
        radius = {"head": .09, "Spine2": .12, "hips": .12, "handR": .03, "handL": .03, "L Foot": .06, "R Foot": .06, "L Toe0": .015, "R Toe0": .015, "L Calf": .06, "R Calf": .06, "L Forearm": .045, "R Forearm": .045}
        def fn(t):
            s = t*times[-1]; i = 0
            while i < len(times)-2 and s > times[i+1]: i += 1
            u = eases[i](max(0, min(1, (s-times[i])/(times[i+1]-times[i])))); X = blend(K[i], K[i+1], u)
            low = X.lowest(radius)
            if low < 0: X.at = X.at+V(0, 0, -low)
            return X
        return stills(fn, int(times[-1]*30)+1, False)

    # ----- holding things (only the arms of these are used, laid over whatever the body is doing)
    def hold(right, left=None, curl=(50, 20)):
        X = base.copy()
        for side, spec, k in (("R", right, 1), ("L", left, -1)):
            if spec is None: continue
            up, fore, hand, palm = spec
            X.aim(side+" UpperArm", (k*up[0], up[1], up[2])); X.aim(side+" Forearm", (k*fore[0], fore[1], fore[2]))
            X.aim("hand"+side, (k*hand[0], hand[1], hand[2])); X.roll("hand"+side, (k*palm[0], palm[1], palm[2])); X.curl(side, curl[0], curl[1])
        return X
    holds = {
        "hold": hold(((.20, .26, -.94), (-.16, .97, .10), (-.14, .99, .06), (.1, 0, 1))),                      # a meter held out at the waist
        "holdhigh": hold(((.24, .62, -.75), (-.20, .72, .66), (-.10, .80, .58), (.1, -.5, .85))),              # a candle or ward held up
        "holdside": hold(((.16, .10, -.98), (.05, .26, -.96), (.0, .5, -.86), (.1, 1, .5)), curl=(62, 30)),    # carried by the handle
        "holdcam": hold(((.34, .44, -.83), (-.55, .66, .52), (-.6, .75, .28), (.1, 0, 1)), ((.34, .44, -.83), (-.55, .66, .52), (-.6, .75, .28), (.1, 0, 1)), curl=(42, 26)),
        "holdbook": hold(((.20, .30, -.93), (-.34, .93, .06), (-.3, .95, .0), (1, 0, .25)), ((.20, .30, -.93), (-.34, .93, .06), (-.3, .95, .0), (1, 0, .25)), curl=(18, 4)),
    }

    CLIPS.update(idle=(True, stills(idle, min(240, frames("m_idle_breathe_01")))), walk=(True, gait(walk, 34)), run=(True, gait(run, 22)),
                 crouch=(True, stills(crouch, min(150, frames("m_crouch_idle")))), look=(False, stills(look, min(135, frames("m_idle_look_around_02")), False)),
                 sneak=(True, stills(sneak, 30)), turn=(True, stills(shuffle, 24)), die=(False, falling(fall_back())), diefront=(False, falling(fall_front())))
    for k, X in holds.items(): CLIPS[k] = (True, [X, X])
    return CLIPS

# ---------------------------------------------------------------- the dead
def spirit(rig, tall):
    CLIPS = {}
    lift = {}
    def level(clip):
        rest = min(rig.head[b][2] for b in TOES)
        lift[clip] = rest-min(min(Pose(rig).take(clip, i/24).pos(b)[2] for b in TOES) for i in range(24))
    for c in ("f_walk_injured", "f_run_injured"): level(c)
    def mc(clip, t, amt=1.0): return Pose(rig).take(clip, t, True, amt)
    def claw(X, a=26): X.curl("R", a, a*.4); X.curl("L", a, a*.4)
    def planted(X, src):
        for side in "LR":
            foot = src.R[side+" Foot"]; X.reach(side+" Thigh", side+" Calf", side+" Foot", src.ankle(side), (0, 1, 0)); X.hold_foot(side, foot)
        return X

    def hang(t, amt=.75):   # arms dead at its sides, too still
        X = mc("f_idle_drunk_01", t, amt); X.turn("Spine1", x=-9); X.turn("Spine2", x=-10+1.5*wave(t, 3))
        for side, k in (("R", 1), ("L", -1)):
            X.aim(side+" UpperArm", (k*.17, .05+.02*wave(t, 2, .2*k), -1), .85); X.aim(side+" Forearm", (k*.05, .16, -1), .8)
        return X.ground()
    def stand(t):
        X = hang(t); feet = X.copy()
        # the weight goes slowly from one foot to the other while the feet stay where they are
        X.at = X.at+V(.022*wave(t, 1, .1), .012*wave(t, 2, .3), -.008*abs(wave(t, 1, .1))); X.turn("hips", y=2.4*wave(t, 1, .1)); X.turn("Spine", y=-2.4*wave(t, 1, .1))
        planted(X, feet)
        X.neck(x=-14, y=9)
        X.turn("head", x=6+2*wave(t), y=24+5*wave(t, 1, .4)+30*tick(t, .62)-44*tick(t, .655)+20*tick(t, .69), z=14*tick(t, .3)-16*tick(t, .33))
        X.turn("jaw", x=-9-6*wave(t, 3)); X.turn("R Clavicle", y=-7*tick(t, .31)+4*tick(t, .34)); claw(X, 20+9*wave(t, 2)); return X

    def walk(t):
        X = mc("f_walk_injured", t); X.turn("Spine1", x=-8); X.turn("Spine2", x=-9)
        for side, k in (("R", 1), ("L", -1)): X.aim(side+" UpperArm", (k*.2, .10, -1), .6)
        X.neck(x=-8); X.turn("head", x=8, y=22+8*wave(t, 2)+26*tick(t, .7, .03), z=-8); X.turn("jaw", x=-12); claw(X, 24); return X.ground(lift["f_walk_injured"])

    def run(t):
        # a broken sprint: one arm already reaching for you, the other flailing to keep up
        X = mc("f_run_injured", t); X.turn("hips", x=-9); X.turn("Spine1", x=-9, z=5*wave(t)); X.turn("Spine2", x=-9, z=5*wave(t))
        # the reaching arm pumps with the stride, elbow giving, fingers snatching: a straight pole looked like a mannequin's
        X.aim("R UpperArm", (.24+.08*wave(t, 1, .3), .90, -.30+.20*wave(t)), .9); X.aim("R Forearm", (-.16, .90, .34+.24*wave(t, 1, .18)), .9); X.aim("handR", (-.08, .88, -.30-.30*max(0, wave(t, 2, .1))), .8)
        a = wave(t, 1, .5)
        X.aim("L UpperArm", (-.55+.15*a, .10+.75*a, -.62+.20*abs(a)), .9); X.aim("L Forearm", (-.20, .55+.45*a, -.45+.55*max(0, a)), .85); X.aim("handL", (.0, .6+.3*a, -.62), .7)
        X.neck(x=20); X.turn("head", x=14, y=9*wave(t, 2)+14*tick(t, .4, .05), z=13*wave(t, 1, .2)); X.turn("jaw", x=-34-6*wave(t, 4))
        X.curl("R", 10+26*max(0, wave(t, 2, .25)), 10); X.curl("L", 12, 5); return X.ground(lift["f_run_injured"])

    # ----- on all fours, placing one hand and the opposite foot at a time
    shoulder_w = abs(rig.head["L UpperArm"][0])
    def crawl(t):
        X = Pose(rig).take("m_crouch_idle", .1)
        X.at = V(.035*wave(t, 1, .1), 0, .52*tall+.028*wave(t, 2, .2)); X.turn("hips", x=-72, z=7*wave(t, 1), y=8*wave(t, 1, .25))
        X.turn("Spine1", x=-7, z=-9*wave(t)); X.turn("Spine2", x=-3, z=-7*wave(t))
        sh = {side: X.pos(side+" UpperArm") for side in "LR"}; hp = {side: X.pos(side+" Thigh") for side in "LR"}
        for side, k, o in (("R", 1, 0.0), ("L", -1, .5)):
            y, z, sw = step_cycle(t+o, .60, .62, .22)
            hand = V(k*(shoulder_w+.23+.05*sw), sh[side][1]+.20+y, .055+z)
            X.reach(side+" UpperArm", side+" Forearm", "hand"+side, hand, (k*1, -.35, .55))
            X.aim("hand"+side, (k*.22, .95, -.10-.55*sw))
            X.roll("hand"+side, (k*1, 0, 0)); claw(X, 0) if False else X.curl(side, 6+26*sw)
            y, z, sw = step_cycle(t+o+.5, .60, .62, .17)
            foot = V(k*(.15+.04*sw), hp[side][1]-.30+y, .10+z)
            X.reach(side+" Thigh", side+" Calf", side+" Foot", foot, (k*.20, .65, .75)); X.hold_foot(side, euler(x=-48-22*sw) @ rig.rest[side+" Foot"])
        X.neck(x=46); X.turn("head", x=40, y=30+18*wave(t, 1, .3)+22*tick(t, .55, .04), z=16*tick(t, .5, .05)); X.turn("jaw", x=-30); return X

    # ----- the grab: coils, strikes, holds you there, closes, shakes. The death camera's lunge is at 0.9 s.
    def kill(t):
        s = t*1.4
        coil = ramp(s, 0, .09)*(1-ramp(s, .10, .20)); strike = ramp(s, .10, .27); close = ramp(s, .30, .88)*.55+ramp(s, .90, .99)*.45; shake = ramp(s, .28, .9)*.35+ramp(s, .92, 1.02)*.65
        jit = wave(s, 13.0)*shake
        X = mc("f_idle_nervous_02", t*.2, .45).face_front(.9)          # it never takes its eyes off you
        for side, k in (("R", 1), ("L", -1)): X.aim(side+" UpperArm", (k*.18, .04, -1), .9); X.aim(side+" Forearm", (k*.05, .14, -1), .8)
        X.ground(); feet = X.copy()
        X.at = X.at+V(.008*jit, -.07*coil+.14*strike+.05*ramp(s, .9, .98), -.03*coil-.07*strike)
        X.turn("Spine1", x=9*coil-13*strike-4*close, z=2.5*jit); X.turn("Spine2", x=7*coil-12*strike+2.0*jit, y=3*jit)
        planted(X, feet)
        for side, k in (("R", 1), ("L", -1)):
            u0 = (k*.62, -.45, -.66); u1 = (k*(.52-.22*close), .83, .10+.04*jit); f0 = (k*.30, .10, -.6); f1 = (-k*(.10+.52*close), .97-.25*close, .20+.06*jit)
            if coil > 0: X.aim(side+" UpperArm", u0, coil*(1-strike)); X.aim(side+" Forearm", f0, coil*(1-strike))
            X.aim(side+" UpperArm", u1, strike); X.aim(side+" Forearm", f1, strike); X.aim("hand"+side, (-k*(.12+.3*close), .90, .28-.35*close), strike)
            X.curl(side, 18-22*strike+40*close+6*jit, 10*close)
        X.neck(x=-14*coil+17*strike); X.turn("head", x=-16*coil+9*strike+3*jit, y=22*strike-34*ramp(s, .86, .94)+jit*7, z=10*ramp(s, .4, .85)-16*ramp(s, .88, .95)+jit*6)
        X.turn("jaw", x=-8-22*strike-20*ramp(s, .9, .98)+3*wave(s, 9)*shake)
        return X

    def point(t):
        e = smooth((t-.18)*1.7); turn = smooth(t*2.6)
        X = mc("f_idle_drunk_01", t*.3, .7).face_front(.8*e); X.turn("Spine2", x=-10)
        X.aim("L UpperArm", (-.17, .05, -1), .85); X.aim("L Forearm", (-.05, .16, -1), .8); X.aim("R UpperArm", (.16, .05+.95*e, -1+.98*e), .9); X.aim("R Forearm", (.02, .2+.8*e, -1+1.03*e), .9); X.aim("handR", (0, 1, .02), e)
        for f in "234":
            for k in ("", "1"): X.turn(f"R Finger{f}{k}", axis_angle(X.R[f"R Finger{f}{k}"][:, 2], math.radians(58*e)))
        X.neck(x=-6*turn); X.turn("head", y=34*turn-20*e, x=4*turn, z=-9*tick(t, .72, .05)); X.turn("jaw", x=-8-34*ramp(t, .6, .95)); return X.ground()

    # ----- bent to the crack of a hiding place, listening for you breathing
    def peer(t):
        X = hang(t*.4, .45); feet = X.copy(); X.at = X.at+V(.012*wave(t), -.06, -.10-.006*wave(t, 2))
        X.turn("hips", x=-12); X.turn("Spine1", x=-17); X.turn("Spine2", x=-13+1.2*wave(t, 2))
        planted(X, feet)
        X.aim("R UpperArm", (.26, .94, -.20)); X.aim("R Forearm", (-.08, .95, .28)); X.aim("handR", (-.06, .82, .56)); X.roll("handR", (1, 0, .2)); X.curl("R", 8+14*ramp(t, .5, .62)-14*ramp(t, .8, .9))
        X.neck(x=22); X.turn("head", x=14, y=38*ramp(t, .06, .3)-52*tick(t, .7, .09)-9*ramp(t, .85, 1.0)-29*ramp(t, .9, 1.0), z=8*wave(t))
        X.turn("jaw", x=-6-10*ramp(t, .55, .7)); return X

    CLIPS.update(stand=(True, stills(stand, 150)), walk=(True, gait(walk, frames("f_walk_injured"))), run=(True, gait(run, frames("f_run_injured"))),
                 crawl=(True, stills(crawl, 30)), kill=(False, stills(kill, 42, False)), point=(False, stills(point, 75, False)), peer=(True, stills(peer, 120)))
    return CLIPS

TALL = {"ghost": 1.08, "ghostm": 1.1, "ghostt": 1.25}

def bake(model, say=print):
    path = f"{MODELS}/{model}.bytes"; d = Dam(path); rig = Rig(d)
    # the true bodies (true_*) take the crawl height from their own hips, and move in their own ways
    made = investigator(rig) if model.startswith("hunter") else spirit(rig, TALL.get(model) or float(rig.head["hips"][2])*1.08)
    if model.startswith("true_"): quirks.apply(model[5:], made)
    d.clips = {}
    for name, (loop, poses) in made.items():
        d.clips[name] = (len(poses), loop, np.array([p.keys() for p in poses], "f4"))
    d.write(path)
    for name in ("walk", "run", "sneak", "crawl"):
        if name in made:
            v = ground_speed(made[name][1], PAWS if name == "crawl" else TOES); say(f"  {model} {name}: {len(made[name][1])} frames, ground speed median {np.median(v):.2f} m/s (10-90% {np.percentile(v, 10):.2f}-{np.percentile(v, 90):.2f})")
    say(f"{model}: " + ", ".join(f"{k} {len(v[1])}" for k, v in made.items()))

if __name__ == "__main__":
    for m in (sys.argv[1:] or ["hunter", "hunter2", "hunter3", "hunter4", "ghost", "ghostm", "ghostt"]): bake(m)
