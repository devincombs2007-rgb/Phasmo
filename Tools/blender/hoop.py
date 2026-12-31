# The hideout's basketball goal: padded pole, bracket, backboard (hoop.bytes) and the breakaway rim (hoop_rim.bytes,
# separate so it can give when it's struck). Origin is the middle of the rim; +X points at the wall behind the board.
# The numbers match Core/HideoutLayout.cs. The net is not a model: Core/HideoutNet.cs moves it.
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

FACE, LOW, HIGH, HALF, RIM, TUBE, FLOOR, POLE = .40, -.15, .90, .90, .24, .016, -3.05, .68

def goal():
    p = Part("hoop"); mid, tall = (LOW + HIGH) / 2, HIGH - LOW
    p.box("white_paint", (FACE + .03, 0, mid), (.045, HALF * 2, tall), bevel=.004)
    for z in (LOW, HIGH): p.box("black_metal", (FACE + .03, 0, z), (.07, HALF * 2 + .05, .05), bevel=.012)
    for y in (-HALF, HALF): p.box("black_metal", (FACE + .03, y, mid), (.07, .05, tall + .05), bevel=.012)
    p.box("black_plastic", (FACE + .02, 0, LOW - .035), (.09, HALF * 2 + .06, .06), bevel=.02)          # bottom padding
    # the square you bank off
    for z in (.045, .46): p.box("red_plastic", (FACE + .004, 0, z), (.006, .59, .035), bevel=0)
    for y in (-.28, .28): p.box("red_plastic", (FACE + .004, y, .2525), (.006, .035, .45), bevel=0)
    # pole with its pad, base plate and bolts
    p.cyl("black_metal", (POLE, 0, (FLOOR + .42) / 2), .062, .42 - FLOOR, n=16)
    p.cyl("black_plastic", (POLE, 0, FLOOR + .98), .105, 1.86, n=16, bevel=.02)
    p.box("black_metal", (POLE, 0, FLOOR + .015), (.34, .34, .03))
    for x in (-.13, .13):
        for y in (-.13, .13): p.cyl("metal", (POLE + x, y, FLOOR + .04), .018, .03, n=8)
    # bracket: a gooseneck and two braces to the back of the board
    p.tube("black_metal", [(POLE, 0, .36), (POLE - .02, 0, .46), (POLE - .09, 0, .50), (FACE + .07, 0, .42)], .045, n=10)
    for y in (-.3, .3):
        p.tube("black_metal", [(POLE, 0, .30), (FACE + .06, y, .72)], .022, n=8)
        p.tube("black_metal", [(POLE, 0, -.14), (FACE + .06, y, .02)], .022, n=8)
        p.box("black_metal", (FACE + .062, y, .72), (.018, .12, .12)); p.box("black_metal", (FACE + .062, y, .02), (.018, .12, .12))
    # where the rim bolts on
    p.box("black_metal", (FACE - .006, 0, -.03), (.012, .20, .14), bevel=.003)
    return p.obj()

def rim():
    p = Part("hoop_rim"); n = 48
    ring = [(math.cos(a) * RIM, math.sin(a) * RIM, 0) for a in [2 * math.pi * i / n for i in range(n + 1)]]
    p.tube("red_plastic", ring, TUBE, n=10)
    for i in range(12):                                             # the hooks the net hangs from
        a = 2 * math.pi * i / 12; c, s = math.cos(a), math.sin(a)
        p.tube("red_plastic", [(c * (RIM - .006), s * (RIM - .006), -.004), (c * (RIM - .008), s * (RIM - .008), -.026)], .0045, n=6)
    # neck, plate and the two braces under it
    p.box("red_plastic", ((RIM + FACE) / 2, 0, -.012), (FACE - RIM + .01, .13, .016), bevel=.004)
    p.box("red_plastic", (FACE - .018, 0, -.045), (.016, .16, .11), bevel=.004)
    for y in (-.07, .07): p.tube("red_plastic", [(RIM * .93, y * 2.3, -.012), (FACE - .024, y, -.09)], .009, n=8)
    return p.obj()

if __name__ == "__main__":
    reset()
    for make, name in ((goal, "hoop"), (rim, "hoop_rim")):
        print("OUT", name, export(RES + f"/Models/{name}.bytes", make()))
