# Looks out of every window of both maps, and out from the fence all round, and counts the ways of seeing nothing:
# a ray that goes below eye level and never lands, and a step in the ground where the yard meets what is past it.
#   python3 window_check.py
import os,sys,json,math,struct
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
RES=os.path.join(os.path.dirname(os.path.abspath(__file__)),"../../Assets/Resources")
def dam(name):
    """Vertices and triangles in Unity's axes turned to Blender's (z up)."""
    b=open(f"{RES}/Models/{name}.bytes","rb").read(); n,subs=struct.unpack_from("<ii",b,4); o=12
    P=[(b_[0],b_[2],b_[1]) for b_ in struct.iter_unpack("<3f",b[o:o+n*12])]; o+=n*32; T=[]
    for i in range(subs):
        L,=struct.unpack_from("<H",b,o); o+=2+L; c,=struct.unpack_from("<i",b,o); o+=4; I=struct.unpack_from(f"<{c}i",b,o); o+=c*4; T+=[I[k:k+3] for k in range(0,c,3)]
    return P,T
def tree(names):
    P,T=[],[]
    for n in names:
        p,t=dam(n); base=len(P); P+=p; T+=[tuple(i+base for i in q) for q in t]
    return BVHTree.FromPolygons(P,T)
MAPS=(("farm","house.json",("shell","outside","farm","dressing","cellar","cellarsteps","farm_horizon","farm_fence"),("outside",),("farm_horizon",),(-22,-26,36,30)),
      ("ward","Maps/ward.json",("ward_shell","ward_outside","ward_dressing","ward_horizon","ward_fence"),("ward_outside",),("ward_horizon",),(-34,-44,58,48)))
bad=0
for name,layout,everything,yard,beyond,edge in MAPS:
    H=json.load(open(f"{RES}/{layout}")); world=tree(everything); rays=void=low_open=low=0
    def look(eye,at):
        global rays,void,low_open,low
        d=(at-eye).normalized(); hit=world.ray_cast(eye,d,260); rays+=1
        if d.z<-.004 and hit[0] is None: void+=1
        elif -.004<=d.z<.035:
            low+=1
            if hit[0] is None: low_open+=1
    # from inside, through each window: a step back from it, and from either side of it
    seen=0
    for w in H["windows"]:
        along=Vector((1,0,0)) if w["axis"]=="x" else Vector((0,1,0)); out=Vector((0,-1,0)) if w["axis"]=="x" else Vector((-1,0,0))
        line=w["z"] if w["axis"]=="x" else w["x"]
        if line>1: out=-out
        c=Vector((w["x"],w["z"],0)); seen+=1
        for back,side in((.5,0),(1.4,0),(.5,-.9),(.5,.9),(.25,0)):
            eye=c-out*back+along*side+Vector((0,0,1.62))
            for i in range(41):
                for k in range(31):
                    at=c+along*((i/40-.5)*(w["width"]-.04))+Vector((0,0,H["windowSill"]+.02+(H["windowTop"]-H["windowSill"]-.04)*k/30)); look(eye,at)
    inside=(rays,void)
    # and from just inside the fence, all round
    b=H["bounds"]; x0,y0,x1,y1=b["x0"]+.4,b["z0"]+.4,b["x1"]-.4,b["z1"]-.4; spots=[]
    for i in range(9): t=i/8; spots+=[(x0+(x1-x0)*t,y0),(x0+(x1-x0)*t,y1),(x0,y0+(y1-y0)*t),(x1,y0+(y1-y0)*t)]
    for x,y in spots:
        down=world.ray_cast(Vector((x,y,6)),Vector((0,0,-1)),20); ground=down[0].z if down[0] else -.4
        eye=Vector((x,y,ground+1.62))
        for a in range(0,360,3):
            for pitch in(-30,-12,-5,-2,-.8,.6,1.6):
                d=Vector((math.cos(math.radians(a))*math.cos(math.radians(pitch)),math.sin(math.radians(a))*math.cos(math.radians(pitch)),math.sin(math.radians(pitch)))); look(eye,eye+d)
    # the seam: either side of the yard's edge the ground should be at one height
    near=tree(yard); far=tree(beyond); worst=0; X0,Y0,X1,Y1=edge; H_=Vector((0,0,-1))
    for i in range(400):
        t=i/399
        for (x,y,dx,dy) in((X0+(X1-X0)*t,Y0,0,-1),(X0+(X1-X0)*t,Y1,0,1),(X0,Y0+(Y1-Y0)*t,-1,0),(X1,Y0+(Y1-Y0)*t,1,0)):
            x=min(X1-.003,max(X0+.003,x)); y=min(Y1-.003,max(Y0+.003,y))
            def top(bvh,px,py):
                z,last=30,None
                while True:                      # the lowest sheet under this spot is the ground; things stand above it
                    h=bvh.ray_cast(Vector((px,py,z)),H_,60)
                    if h[0] is None: return last
                    if abs(h[1].z)>.5: last=h[0].z
                    z=h[0].z-.002
            a=top(near,x if dx==0 else (X0+.003 if dx<0 else X1-.003),y if dy==0 else (Y0+.003 if dy<0 else Y1-.003)); c=top(far,x if dx==0 else (X0-.003 if dx<0 else X1+.003),y if dy==0 else (Y0-.003 if dy<0 else Y1+.003))
            if a is None or c is None: worst=max(worst,9); continue
            worst=max(worst,abs(a-c))
    print(f"{name}: {seen} windows, {inside[0]} rays out of them, {inside[1]} into nothing; {rays} rays in all, {void} into nothing; "
          f"just above the skyline {100*(1-low_open/max(1,low)):.0f}% meet something; biggest step at the yard's edge {worst*100:.1f} cm")
    bad+=void+(worst>.08)
print("ok" if not bad else "PROBLEMS")
sys.exit(1 if bad else 0)
