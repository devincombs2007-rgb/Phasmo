"""Posing a .dam skeleton in body space: +x the character's right, +y forward, +z up, metres.
A pose is one rotation per bone (in body space, not local) and where the hips are; turning a bone carries its children."""
import math, numpy as np
from dam import matq
import mocap

C = np.array([[1.0, 0, 0], [0, 0, 1], [0, 1, 0]])          # body space <-> Unity (y and z swapped); its own inverse

def V(*a): return np.array(a, float)
def unit(v): n = np.linalg.norm(v); return v/n if n > 1e-9 else v

def axis_angle(axis, a):
    x, y, z = unit(axis); c, s = math.cos(a), math.sin(a); t = 1-c
    return np.array([[t*x*x+c, t*x*y-s*z, t*x*z+s*y], [t*x*y+s*z, t*y*y+c, t*y*z-s*x], [t*x*z-s*y, t*y*z+s*x, t*z*z+c]])

def euler(x=0, y=0, z=0):
    """Degrees, x then y then z. +x leans backwards (forward tips up)."""
    return axis_angle((0, 0, 1), math.radians(z)) @ axis_angle((0, 1, 0), math.radians(y)) @ axis_angle((1, 0, 0), math.radians(x))

def arc(a, b, k=1.0):
    """The shortest turn taking direction a to direction b, k of the way."""
    a, b = unit(a), unit(b); d = float(np.clip(a @ b, -1, 1)); ax = np.cross(a, b)
    if np.linalg.norm(ax) < 1e-7: ax = np.cross(a, (0, 0, 1) if abs(a[2]) < .9 else (1, 0, 0))
    return axis_angle(ax, math.acos(d)*k)

def slerp(A, B, t):
    """Between two rotation matrices."""
    D = B @ A.T; c = float(np.clip((np.trace(D)-1)/2, -1, 1)); a = math.acos(c)
    if a < 1e-6: return B.copy() if t > .5 else A.copy()
    ax = np.array([D[2, 1]-D[1, 2], D[0, 2]-D[2, 0], D[1, 0]-D[0, 1]])
    if np.linalg.norm(ax) < 1e-6:
        w, v = np.linalg.eigh((D+D.T)/2); ax = v[:, -1]
    return axis_angle(ax, a*t) @ A

class Rig:
    def __init__(s, dam):
        s.d = dam; s.names = dam.names; s.parent = {n: (dam.names[p] if p >= 0 else None) for n, p in zip(dam.names, dam.parent)}
        s.kids = {}
        for b, p in s.parent.items(): s.kids.setdefault(p, []).append(b)
        s.rest = {}; s.head = {}
        for i, n in enumerate(dam.names):
            R = dam.rest[i][:3, :3]; R = R/np.linalg.norm(R, axis=0); s.rest[n] = C @ R @ C; s.head[n] = C @ dam.rest[i][:3, 3]
        s.off = {b: (s.rest[p].T @ (s.head[b]-s.head[p]) if p else s.head[b]) for b, p in s.parent.items()}
        s.under = {}
        def walk(b):
            out = [b]
            for c in s.kids.get(b, ()): out += walk(c)
            s.under[b] = out; return out
        walk(s.parent and next(b for b, p in s.parent.items() if p is None))

class Pose:
    def __init__(s, rig): s.g = rig; s.start()
    def start(s): s.R = dict(s.g.rest); s.at = s.g.head["hips"].copy(); return s
    def copy(s): q = Pose(s.g); q.R = dict(s.R); q.at = s.at.copy(); return q

    def take(s, clip, t, loop=True, amt=1.0, drift=0.0):
        """A moment (0..1) of a motion capture clip. The hips keep their height and sway; travel is taken out."""
        s.start(); names, rot, hips = mocap.load(clip); n = len(rot)-(1 if loop else 0); x = t*n; i = int(math.floor(x)) % len(rot); j = (i+1) % len(rot) if loop else min(len(rot)-1, i+1); f = x-math.floor(x)
        h0 = hips.mean(0); k = s.g.head["hips"][2]/h0[2]; ix = {m: a for a, m in enumerate(names)}
        for b in s.R:
            if b in ix:
                A, B = rot[i][ix[b]].astype(float), rot[j][ix[b]].astype(float); q = slerp(A, B, f)
                s.R[b] = slerp(s.g.rest[b], q, amt) if amt < 1 else q
        p = hips[i]*(1-f)+hips[j]*f; s.at = V((p[0]-h0[0])*k, (p[1]-h0[1])*k*drift, p[2]*k); return s

    def turn(s, b, q=None, x=0, y=0, z=0):
        if q is None: q = euler(x, y, z)
        for n in s.g.under[b]: s.R[n] = q @ s.R[n]
        return s
    def neck(s, x=0, y=0, z=0):
        """Turns the neck and head only. (In these skeletons the shoulders hang off the neck and would swing with it.)"""
        q = euler(x, y, z); s.turn("Neck", q)
        for c in ("L Clavicle", "R Clavicle"): s.turn(c, q.T)
        return s
    def face_front(s, k=1.0, bones=("Spine1", "Spine2", "Neck", "head")):
        """Takes the captured glance out of the chest and head, so they look dead ahead; k blends."""
        for b in bones:
            q = slerp(np.eye(3), s.g.rest[b] @ s.R[b].T, k)
            if b == "Neck":
                s.turn(b, q)
                for c in ("L Clavicle", "R Clavicle"): s.turn(c, q.T)
            else: s.turn(b, q)
        return s
    def aim(s, b, d, k=1.0):
        """Points a bone along a direction (its own +x is its length); k blends."""
        return s.turn(b, arc(s.R[b][:, 0], V(*d), k))
    def roll(s, b, up, k=1.0):
        """Twists a bone about its length until its knuckles (hand) or elbow crease lines up with a direction."""
        ax = unit(s.R[b][:, 0]); f = lambda v: unit(v-ax*(v @ ax)); P = s.positions()
        side = b[0] if b[0] in "LR" else ("R" if b.endswith("R") else "L")
        a, c = f(P[side+" Finger1"]-P[side+" Finger4"]), f(V(*up))
        return s.turn(b, axis_angle(ax, math.atan2(float(ax @ np.cross(a, c)), float(a @ c))*k))
    def curl(s, side, deg, thumb=0):
        sg = 1
        for f in "1234":
            for e, m in (("", .8), ("1", 1.1), ("2", .8)):
                b = f"{side} Finger{f}{e}"; s.turn(b, axis_angle(s.R[b][:, 2], math.radians(deg*m*sg)))
        if thumb:
            for e in ("01", "02"):
                b = f"{side} Finger{e}"; s.turn(b, axis_angle(s.R[b][:, 2], math.radians(thumb*sg)))
        return s

    def positions(s):
        P = {}
        for b in s.g.names:
            p = s.g.parent[b]; P[b] = s.at if p is None else P[p] + s.R[p] @ s.g.off[b]
        return P
    def pos(s, b):
        chain = []
        while b: chain.append(b); b = s.g.parent[b]
        at = s.at.copy()
        for c, p in zip(chain[::-1][1:], chain[::-1]): at = at + s.R[p] @ s.g.off[c]
        return at

    def reach(s, upper, lower, end, target, pole, k=1.0):
        """Two-bone IK: put the end bone's head (wrist, ankle) on the target, the elbow or knee bending toward pole."""
        S = s.pos(upper); E = s.pos(lower); W = s.pos(end); a, b = np.linalg.norm(E-S), np.linalg.norm(W-E)
        T = V(*target); T = W + (T-W)*k; d = T-S; L = float(np.clip(np.linalg.norm(d), abs(a-b)+1e-4, (a+b)*.9995)); u = unit(d)
        side = V(*pole); side = unit(side - u*(side @ u)); x = (a*a-b*b+L*L)/(2*L); h = math.sqrt(max(0, a*a-x*x)); K = S + u*x + side*h
        s.turn(upper, arc(s.pos(lower)-S, K-S)); s.turn(lower, arc(s.pos(end)-s.pos(lower), S+u*L-s.pos(lower))); return s

    def hold_foot(s, side, world):
        """Keeps a foot bone turned a given way, whatever the leg did."""
        b = side+" Foot"; return s.turn(b, world @ s.R[b].T)

    def legs(s, targets, pole=(0, 1, 0)):
        """Ankles to targets {"L": (pos, foot pitch in degrees)}."""
        for side, (t, pitch) in targets.items():
            s.reach(side+" Thigh", side+" Calf", side+" Foot", t, pole); s.hold_foot(side, euler(x=pitch) @ s.g.rest[side+" Foot"]); s.hold_toe(side, pitch)
        return s
    def hold_toe(s, side, pitch):
        b = side+" Toe0"; want = euler(x=max(0, pitch) if pitch > 0 else 0) @ s.g.rest[b]; return s.turn(b, want @ s.R[b].T)
    def ankle(s, side): return s.pos(side+" Foot")

    def lowest(s, radius):
        P = s.positions(); return min(P[b][2]-r for b, r in radius.items())
    def ground(s, lift=None):
        """Feet on the floor: this frame, or by a fixed amount for a whole clip."""
        if lift is not None: s.at = s.at + V(0, 0, lift); return s
        rest = min(s.g.head[b][2] for b in ("L Toe0", "R Toe0")); s.at = s.at + V(0, 0, rest-min(s.pos(b)[2] for b in ("L Toe0", "R Toe0"))); return s

    def keys(s):
        """This pose as the .dam file stores it: parent-relative position and rotation per bone, in Unity axes."""
        P = s.positions(); out = np.zeros((len(s.g.names), 7), "f4")
        for i, b in enumerate(s.g.names):
            p = s.g.parent[b]
            if p is None: R, t = s.R[b], P[b]
            else: R, t = s.R[p].T @ s.R[b], s.R[p].T @ (P[b]-P[p])
            out[i, :3] = C @ t; out[i, 3:] = matq(C @ R @ C)
        return out

def blend(a, b, t):
    q = a.copy(); q.at = a.at + (b.at-a.at)*t; q.R = {k: slerp(a.R[k], b.R[k], t) for k in a.R}; return q
