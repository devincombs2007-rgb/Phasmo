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
