"""How each true body moves differently from the next: changes to the upper body laid over the shared clips.
Legs and hips are left alone, so the walking speeds the game measures do not change."""
import math
from pose import V

def wave(t, k=1, q=0): return math.sin(2*math.pi*(t*k+q))
def tick(t, at, w=.012): return math.exp(-((t-at)/w)**2)
def apply(key, clips):
    """clips: name -> (loop, [Pose]). The crawl and the grab keep their own hands."""
    fn = QUIRKS.get(key)
    if not fn: return
    for name, (loop, poses) in clips.items():
        n = len(poses)
        for i, X in enumerate(poses): fn(X, name, i/n if loop else i/max(1, n-1))

QUIRKS = {}
def quirk(f): QUIRKS[f.__name__] = f; return f

def arms(X, upper, fore, k=.9, hand=None, curl=None):
    """The same pose for both arms; x in the directions is outward."""
    for side, s in (("R", 1), ("L", -1)):
        X.aim(side+" UpperArm", (s*upper[0], upper[1], upper[2]), k); X.aim(side+" Forearm", (s*fore[0], fore[1], fore[2]), k)
        if hand: X.aim("hand"+side, (s*hand[0], hand[1], hand[2]), k)
        if curl is not None: X.curl(side, curl, curl*.5)
def busy(name): return name in ("kill", "crawl")   # clips whose arms are doing something already

@quirk
def haint(X, clip, t):
    """Stiff as a laid-out corpse that got up: no sway in the spine, the jaw held shut, one fist knocking at nothing."""
    X.turn("jaw", x=11 if clip != "kill" else 4)
    if busy(clip): return
    X.turn("Spine1", x=7); X.turn("Spine2", x=6); X.neck(x=10); X.turn("head", y=-18, z=5*tick(t, .5, .03))
    if clip in ("stand", "walk"):
        X.aim("L UpperArm", (-.12, .02, -1), 1); X.aim("L Forearm", (-.04, .05, -1), 1); X.aim("handL", (0, .02, -1), 1)
    if clip == "stand":
        knock = tick(t, .22, .025)+tick(t, .36, .025)+tick(t, .50, .025)
        up = min(1, max(0, (t-.08)*9))*min(1, max(0, (.64-t)*9))
        X.aim("R UpperArm", (.20, .55, -.75), up); X.aim("R Forearm", (-.25, .40+.35*knock, .82-.25*knock), up); X.aim("handR", (-.15, .35+.5*knock, .9-.5*knock), up); X.curl("R", 45*up, 20*up)

def hands_to_face(X, up=-.05, spread=.085, forward=.055, k=1.0, curl=22):
    """Both hands to the sides of the face, elbows low."""
    h = X.pos("head")
    for side, s in (("R", 1), ("L", -1)):
        was = X.copy(); X.reach(side+" UpperArm", side+" Forearm", "hand"+side, (h[0]+s*spread, h[1]+forward, h[2]+up), (s*.6, .1, -1), k)
        X.aim("hand"+side, (-s*.22, -.12, 1), k); X.curl(side, curl*k, curl*.4*k)

@quirk
def wailer(X, clip, t):
    """Head thrown back and shaking with the scream, hands clawing down her own cheeks."""
    shake = wave(t, 23)*(.35+.65*max(0, wave(t, 2, .1)))
    X.turn("jaw", x=-6-5*max(0, wave(t, 2, .1)))
    if clip == "crawl": return
    if clip == "kill": X.turn("head", y=3*shake, z=2*shake); return
    if clip in ("stand", "point"): X.turn("Spine2", x=5+2*wave(t, 2)); X.neck(x=13); X.turn("head", x=9+2*shake, y=-14+3*shake, z=2.5*shake)
    else: X.turn("head", x=4, y=-10+3*shake, z=2*shake)
    if clip == "stand":
        drag = .5-.5*math.cos(2*math.pi*t)   # the nails go slowly down and come back up
        hands_to_face(X, -.035-.085*drag, .066, .082, 1.0, 34)
    elif clip == "walk": hands_to_face(X, -.08+.012*wave(t, 2), .075, .085, 1.0, 30)
    elif clip == "peer": X.turn("head", y=2*shake)

def hang_arm(X, side, out=.17, fwd=.03, k=1.0):
    s = 1 if side == "R" else -1
    X.aim(side+" UpperArm", (s*out, fwd, -1), k); X.aim(side+" Forearm", (s*out*.25, fwd*2+.04, -1), k)

@quirk
def coal_man(X, clip, t):
    """Stooped from the low seam, shoulders heaving for air, dragging one side."""
    if clip == "crawl": X.turn("jaw", x=-6); return
    heave = wave(t, 3)
    X.turn("Spine1", x=-7+2.2*heave); X.turn("Spine2", x=-6+2.5*heave); X.neck(x=-6); X.turn("head", x=30, y=-20)
    X.turn("R Clavicle", y=5+2*heave); X.turn("L Clavicle", y=-2-2*heave)
    if clip in ("walk", "run"):
        lurch = max(0, wave(t, 1, .1)); X.turn("Spine", y=8*lurch-2); X.turn("head", y=-6*lurch, z=4*wave(t))
        hang_arm(X, "R", .22, .06)
    elif clip in ("stand", "point", "peer"):
        if clip != "point": hang_arm(X, "R", .22, .02)
        X.turn("head", z=10*math.sin(2*math.pi*t))

@quirk
def listener(X, clip, t):
    """No eyes: the whole head is an ear. Cocked hard over, sweeping, one hand cupped to it, the other feeling ahead."""
    X.turn("jaw", x=-5)
    if clip in ("crawl", "kill"): X.turn("head", y=14); return
    sweep = math.sin(2*math.pi*t)
    if clip == "stand":
        X.neck(y=6); X.turn("head", x=4, y=12+4*tick(t, .3, .02), z=22*sweep)
        h = X.pos("head"); ear = (h[0]+.115, h[1]+.035, h[2]-.035)
        X.reach("R UpperArm", "R Forearm", "handR", ear, (.9, -.1, -.7)); X.aim("handR", (-.12, .12, 1)); X.curl("R", 20, 8)
        X.aim("L UpperArm", (-.28, .45, -.8), .9); X.aim("L Forearm", (-.12, .93, -.14+.06*wave(t, 2)), .9); X.curl("L", 6+12*max(0, wave(t, 4)))
    elif clip in ("walk", "run"):
        X.turn("head", y=10, z=22*wave(t))
        for side, s in (("R", 1), ("L", -1)):
            reachy = wave(t, 1, 0 if s > 0 else .5)
            X.aim(side+" UpperArm", (s*.34, .68+.12*reachy, -.55), .92); X.aim(side+" Forearm", (s*-.02, .95, .02+.18*reachy), .92); X.curl(side, 4+14*max(0, reachy))
    else: X.turn("head", y=18, z=20*sweep)

@quirk
def drowned(X, clip, t):
    """Heavy with water: the head lolls, the arms hang and swing late, the whole trunk sways as if the floor moved."""
    X.turn("jaw", x=-7-2*wave(t, 2))
    if clip == "crawl": return
    sway = math.sin(2*math.pi*t)
    X.turn("Spine1", y=5*sway); X.turn("head", x=-9, y=19*math.sin(2*math.pi*(t-.18)), z=5*sway)
    if busy(clip) or clip == "point": return
    for side, s in (("R", 1), ("L", -1)):
        X.aim(side+" UpperArm", (s*.20+.10*wave(t, 1, -.12), .03, -1), .9); X.aim(side+" Forearm", (s*.10+.16*wave(t, 1, -.24), .04, -1), .9); X.curl(side, 12)

@quirk
def mourner(X, clip, t):
    """Bent with her grief, shoulders jerking with each sob, hands wringing at her breast, and the wet face lifted to you."""
    sob = max(0, wave(t, 5))**3*(.4+.6*max(0, wave(t, 1, .2)))
    if clip in ("crawl", "kill"): return
    X.turn("Spine1", x=-5-3*sob); X.turn("Spine2", x=-6-4*sob); X.neck(x=-2-3*sob); X.turn("head", x=7-6*sob, y=-22, z=3*wave(t, 2))
    X.turn("R Clavicle", y=7*sob); X.turn("L Clavicle", y=-7*sob)
    if clip not in ("stand", "walk"): return
    h = X.pos("Spine2"); wring = .012*wave(t, 3)
    for side, s in (("R", 1), ("L", -1)):
        X.reach(side+" UpperArm", side+" Forearm", "hand"+side, (h[0]+s*.042+wring, h[1]+.185+.006*s*wave(t, 3, .25), h[2]+.005-.01*s*wring/.012), (s*.9, -.2, -.5))
        X.aim("hand"+side, (-s*.8, .25, .55)); X.curl(side, 34+8*sob, 18)

@quirk
def crooked_man(X, clip, t):
    """A spine with two bends in it and a head that hangs sideways, because there is never a ceiling high enough."""
    X.turn("jaw", x=7)
    if clip == "crawl": X.turn("head", y=25); return
    X.turn("Spine", y=12); X.turn("Spine1", y=-9, x=-9); X.turn("Spine2", y=-16, x=-9); X.neck(y=18, x=-10)
    flick = tick(t, .55, .012)-tick(t, .60, .012)+tick(t, .66, .01)
    X.turn("head", y=31+22*flick, x=20, z=7*wave(t)); 
    if clip in ("stand", "walk"):
        for side, s in (("R", 1), ("L", -1)):
            X.aim(side+" UpperArm", (s*.16, .16, -1), .9); X.aim(side+" Forearm", (s*.02, .30+.05*wave(t, 2, .25*s), -1), .9)
            X.curl(side, 10+22*max(0, wave(t, 6, .17*s)))

@quirk
def hollow_child(X, clip, t):
    """Counting with one hand over one eye, the doll trailing from the other; then the hand comes down."""
    if clip in ("crawl", "kill"): X.turn("head", y=12); return
    if clip in ("stand", "walk"):
        X.aim("L UpperArm", (-.50, .06, -1), .95); X.aim("L Forearm", (-.40, .28, -1), .95); X.aim("handL", (-.15, .25, -1), .9); X.curl("L", 45, 15)
    if clip == "stand":
        peek = min(1, max(0, (t-.55)*9))*min(1, max(0, (.93-t)*9))
        X.neck(x=-5*(1-peek)); X.turn("head", x=-3*(1-peek), y=6+16*peek, z=-5*peek)
        h = X.pos("head")
        X.reach("R UpperArm", "R Forearm", "handR", (h[0]+.080+.04*peek, h[1]+.105-.01*peek, h[2]-.055-.15*peek), (.7, .2, -1))
        X.aim("handR", (-.12, -.20, 1)); X.curl("R", 6+30*peek)
    elif clip == "walk":
        X.turn("head", y=17*math.sin(2*math.pi*t), z=6*wave(t, 2))
    else: X.turn("head", y=14*wave(t, 2))

@quirk
def hurler(X, clip, t):
    """Never still: winding up and letting fly, head snapping after whatever it threw."""
    if clip in ("crawl", "kill"): X.turn("head", z=12*wave(t, 3)); return
    X.turn("Spine2", x=-7); X.neck(x=-6); X.turn("head", x=10, y=-16)
    if clip == "stand":
        wind = min(1, max(0, (t-.40)*6))*min(1, max(0, (.66-t)*30)); loose = min(1, max(0, (t-.64)*28))*min(1, max(0, (.90-t)*6))
        rest = (1-wind)*(1-loose)
        X.turn("Spine1", x=5*wind-9*loose, z=-16*wind+20*loose)
        X.aim("R UpperArm", (.55, -.62, .55), wind); X.aim("R Forearm", (.10, -.35, .93), wind)
        X.aim("R UpperArm", (.10, .92, -.22), loose); X.aim("R Forearm", (-.22, .95, -.18), loose)
        X.aim("L UpperArm", (-.42, .5, -.6), wind); X.aim("L Forearm", (-.15, .95, -.1), wind)
        X.curl("R", 30*wind-8*loose); X.curl("L", 10+18*max(0, wave(t, 7)))
        X.turn("head", z=15*tick(t, .66, .03)-18*tick(t, .16, .02)+13*tick(t, .21, .02))
    elif clip in ("walk", "run"):
        for side, s in (("R", 1), ("L", -1)):
            swing = wave(t, 1, 0 if s > 0 else .5)
            X.aim(side+" UpperArm", (s*(.75+.2*swing), .10+.35*swing, -.55+.35*max(0, swing)), .9); X.aim(side+" Forearm", (s*.25, .55+.3*swing, -.35+.6*max(0, swing)), .9); X.curl(side, 22)
    else: X.turn("head", z=14*tick(t, .5, .04))

@quirk
def magpie(X, clip, t):
    """A bird's neck: the head is in one place, and then it is in another. The fingers never stop sorting."""
    at = [(0, 0, 0), (22, 14, 8), (22, 14, 8), (-18, -8, -6), (-26, 16, 4), (6, -12, 12), (6, -12, 12), (28, 6, -10)]
    i = int(t*len(at)) % len(at); f = min(1.0, (t*len(at) % 1)*7); a, b = at[i-1], at[i]; z, y, roll = [a[k]+(b[k]-a[k])*f for k in range(3)]
    if clip == "crawl": X.turn("head", z=z, y=roll); return
    X.turn("Spine1", x=-10); X.turn("Spine2", x=-12); X.neck(x=-8); X.turn("head", x=20, y=roll-14, z=z*.8)
    if clip in ("kill", "point"): return
    if clip == "run": return
    h = X.pos("Spine2")
    for side, s in (("R", 1), ("L", -1)):
        X.reach(side+" UpperArm", side+" Forearm", "hand"+side, (h[0]+s*.065+.008*wave(t, 5, .2*s), h[1]+.27+.01*wave(t, 7, .3*s), h[2]-.08+.015*wave(t, 6, .25*s)), (s*.8, -.3, -.6))
        X.aim("hand"+side, (-s*.35, .8, -.25))
        for fi in "1234":
            b_ = f"{side} Finger{fi}1"; X.turn(b_, x=0) if False else None
        X.curl(side, 18+16*max(0, wave(t, 9, .21*s)))

@quirk
def landlady(X, clip, t):
    """Perfectly upright, hands folded, and only the head turns, slowly, looking for what has been moved."""
    if clip in ("crawl", "kill"): return
    X.turn("Spine1", x=5); X.turn("Spine2", x=6); X.neck(x=9)
    look = math.sin(2*math.pi*t); held = math.copysign(min(1, abs(look)*1.7), look)
    X.turn("head", x=-9, y=-19, z=(46 if clip == "stand" else 10)*held)
    if clip == "point": return
    h = X.pos("Spine")
    for side, s in (("R", 1), ("L", -1)):
        X.reach(side+" UpperArm", side+" Forearm", "hand"+side, (h[0]+s*.028, h[1]+.17, h[2]-.035+(.012 if s > 0 else -.004)), (s, -.5, -.2))
        X.aim("hand"+side, (-s*.82, .3, -.35)); X.curl(side, 28)

@quirk
def night_hag(X, clip, t):
    """Bent nearly double with the face turned up at you, arms hanging to the knees, breathing like a bellows."""
    breathe = wave(t, 3)
    if clip == "crawl": X.turn("jaw", x=-10-6*breathe); X.turn("head", y=25); return
    X.turn("jaw", x=-6-7*max(0, breathe))
    if clip == "kill": return
    X.turn("Spine", x=-11); X.turn("Spine1", x=-15+1.5*breathe); X.turn("Spine2", x=-15+2.0*breathe); X.neck(x=8); X.turn("head", x=30, y=-8+15*wave(t, 1), z=7*tick(t, .4, .02)-9*tick(t, .45, .02))
    if clip == "point": return
    for side, s in (("R", 1), ("L", -1)):
        swing = wave(t, 1, 0 if s > 0 else .5) if clip in ("walk", "run") else .25*wave(t, 2, .3*s)
        X.aim(side+" UpperArm", (s*.28, .22+.18*swing, -1), .95); X.aim(side+" Forearm", (s*.10, .30+.25*swing, -1), .95); X.aim("hand"+side, (s*.02, .35+.2*swing, -.9), .8)
        X.curl(side, 16+20*max(0, wave(t, 4, .22*s)))
    if clip == "stand":
        up = min(1, max(0, (t-.55)*6))*min(1, max(0, (.95-t)*6))
        X.aim("R UpperArm", (.22, .85, -.35), up); X.aim("R Forearm", (-.15, .78, .50), up); X.aim("handR", (-.1, .95, .1), up); X.curl("R", 16*up)

def reach_hand(X, side, target, pole, k=1.0, aim=None, curl=None):
    """One hand put at a point in the body's own space."""
    X.reach(side+" UpperArm", side+" Forearm", "hand"+side, (target[0], target[1], target[2]), pole, k)
    if aim: X.aim("hand"+side, aim, k)
    if curl is not None: X.curl(side, curl*k, curl*.4*k)

@quirk
def winter_widow(X, clip, t):
    """Never stops shivering. Holds the shawl shut at her throat and lifts the dead lamp to look out for him."""
    shiver = wave(t, 29)*(.35+.65*max(0.0, wave(t, 3, .2)))
    X.turn("jaw", x=-2-2.5*max(0.0, wave(t, 29, .25)))   # teeth chattering
    if clip == "crawl": X.turn("head", y=1.5*shiver); return
    X.turn("Spine2", z=.9*shiver); X.turn("head", y=1.3*shiver, z=.8*shiver)
    if clip == "kill":   # the lamp hangs from that hand: it must not swing up across her face
        X.aim("R UpperArm", (.55, .10, -1)); X.aim("R Forearm", (.40, .45, -.85)); X.aim("handR", (.15, .50, -.85)); X.curl("R", 58, 23); return
    X.turn("Spine1", x=-5); X.neck(x=5)
    c = X.pos("Spine2")
    reach_hand(X, "L", (c[0]-.035+.004*shiver, c[1]+.17, c[2]+.085), (-.5, -.1, -1), 1.0, (.85, -.25, .45), 62)
    lift = .5-.5*math.cos(2*math.pi*t) if clip == "stand" else .25
    if clip == "stand": X.turn("head", z=17*wave(t, 1), x=-3)
    s = X.pos("R UpperArm")
    reach_hand(X, "R", (s[0]+.07, s[1]+.27+.08*lift, s[2]-.27+.24*lift+.003*shiver), (.6, -.3, -1), 1.0, (-.1, .22, -1), 58)

@quirk
def echo(X, clip, t):
    """Cocks its head to catch a voice, then says it back: the jaw works through words it does not understand."""
    say = max(0.0, wave(t, 11))*max(0.0, wave(t, 3, .15))+.6*max(0.0, wave(t, 7, .4))*max(0.0, wave(t, 2))
    X.turn("jaw", x=-5-17*min(1.0, say))
    if clip == "crawl": X.turn("head", y=12*wave(t, 1)); return
    if clip == "kill": X.turn("head", y=7*wave(t, 9)); return
    # the head snaps over and holds, then snaps back
    snap = max(0.0, min(1.0, (t-.18)*22))-max(0.0, min(1.0, (t-.62)*22)) if clip in ("stand", "peer") else .55
    X.turn("head", y=-6+30*snap, z=10*snap); X.neck(x=-3); X.turn("Spine2", x=-4, y=4*snap)
    if clip == "point": return
    twitch = wave(t, 17)*max(0.0, wave(t, 2, .6))
    call = min(1.0, max(0.0, (t-.64)*9))*min(1.0, max(0.0, (.96-t)*9)) if clip == "stand" else 0.0
    for side, s in (("R", 1), ("L", -1)):
        X.aim(side+" UpperArm", (s*.20, .06, -1), .8); X.aim(side+" Forearm", (s*.08, .20, -1), .8); X.curl(side, 12+22*twitch*(s > 0))
    if call:
        h = X.pos("head")
        reach_hand(X, "R", (h[0]+.055, h[1]+.125, h[2]-.015), (.9, .1, -1), call, (-.65, .25, .65), 20)

@quirk
def burned(X, clip, t):
    """Holds itself the way the burnt do, arms out from the body; the skin pulls, and it flinches as if still alight."""
    jerk = tick(t, .18, .016)-tick(t, .21, .016)+tick(t, .57, .02)-.7*tick(t, .61, .02)
    X.turn("jaw", x=-6-5*max(0.0, wave(t, 5)))
    if clip == "crawl": X.turn("head", y=9*jerk); return
    X.turn("Spine2", z=7*jerk, x=-3); X.turn("head", y=-9+16*jerk, z=11*jerk)
    if clip == "kill": return
    X.turn("Spine1", x=-7); X.neck(x=4)
    if clip == "point": return
    for side, s in (("R", 1), ("L", -1)):
        X.aim(side+" UpperArm", (s*.42, .14+.06*jerk, -1), .92); X.aim(side+" Forearm", (s*.06, .62+.08*wave(t, 2, .25*s), -.75), .9)
        X.aim("hand"+side, (-s*.22, .80, -.40), .9); X.curl(side, 22+14*max(0.0, wave(t, 7, .21*s)), 12)

@quirk
def visitor(X, clip, t):
    """Wearing a person badly: it stands too still, and then the head turns much further than a head goes."""
    turn = max(0.0, min(1.0, (t-.30)*30))-max(0.0, min(1.0, (t-.72)*5))
    if clip == "crawl": X.turn("head", y=58); return
    if clip == "kill": X.turn("head", y=34*tick(t, .5, .2)); return
    X.turn("head", y=8+(74*turn if clip in ("stand", "peer") else 30), x=3)
    if clip == "point": return
    if clip in ("stand", "walk"):   # the arms hang dead straight and a little away, fingers open, and do not swing
        for side, s in (("R", 1), ("L", -1)):
            X.aim(side+" UpperArm", (s*.13, -.02, -1), 1.0); X.aim(side+" Forearm", (s*.11, 0, -1), 1.0); X.aim("hand"+side, (s*.16, .02, -1), 1.0)
            X.curl(side, -6+10*tick(t, .30, .02), 0)
