# The farmhouse shell, porch, yard, fence, trees and the van. Coordinates are the same metres Unity uses.
from kit import *; import random
H=HOUSE; C=H["ceiling"]; W=H["wall"]; DH=H["doorHeight"]; S0=H["windowSill"]; S1=H["windowTop"]
def openings(axis,line):
    o=[]
    for d in H["doors"]:
        if d["axis"]==axis and abs((d["z"] if axis=="x" else d["x"])-line)<.01: o.append((d["x"] if axis=="x" else d["z"],d["width"],0,DH if not d["arch"] else 2.3,"arch" if d["arch"] else "door"))
    for w in H["windows"]:
        if w["axis"]==axis and abs((w["z"] if axis=="x" else w["x"])-line)<.01: o.append((w["x"] if axis=="x" else w["z"],w["width"],S0,S1,"win"))
    return sorted(o)
def side(p,mat,axis,line,a,b,face,z0=0,z1=C,base=True):
    """One face of a wall with its holes. face=+1/-1: which way it looks."""
    y=line+face*W/2; P=lambda u,z,d=0:(u,y+face*d,z) if axis=="x" else (y+face*d,u,z); flip=(face>0)==(axis=="x")
    def q(m,u0,u1,v0,v1):
        if u1-u0<.002 or v1-v0<.002: return
        c=[P(u0,v0),P(u1,v0),P(u1,v1),P(u0,v1)]; p.quad(m,*(c[::-1] if flip else c))
    def trim(m,u0,u1,zc,h,d):
        if u1-u0>.02: s=(u1-u0,d,h) if axis=="x" else (d,u1-u0,h); p.box(m,P((u0+u1)/2,zc,d/2),s,bevel=.006,uv=None)
    x=a; ops=[o for o in openings(axis,line) if a<o[0]<b]
    for u,w,lo,hi,k in ops:
        q(mat,x,u-w/2,z0,z1); q(mat,u-w/2,u+w/2,hi,z1)
        if lo>0: q(mat,u-w/2,u+w/2,z0,lo)
        x=u+w/2
    q(mat,x,b,z0,z1)
    if base:
        x=a
        for u,w,lo,hi,k in [o for o in ops if o[4]!="win"]+[(b+9,18,0,0,"end")]:
            e=min(b,u-w/2-(.09 if k!="end" else 0)); trim("dark_wood",x,e,.09,.18,.022); trim("dark_wood",x,e,.19,.02,.03); 
            if mat.startswith("wallpaper"): trim("dark_wood",x,e,.92,.045,.026)
            x=u+w/2+.09
        trim("dark_wood",a,b,C-.05,.1,.05)
    for u,w,lo,hi,k in ops:
        for s in(-1,1): uu=u+s*(w/2+.045); trim("dark_wood",uu-.045,uu+.045,(lo+hi)/2,hi-lo+.02,.03)
        trim("dark_wood",u-w/2-.11,u+w/2+.11,hi+.05,.1,.036)
        if k=="win": trim("dark_wood",u-w/2-.12,u+w/2+.12,lo-.02,.04,.07)
def reveals(p,axis,line):
    for u,w,lo,hi,k in openings(axis,line):
        P=lambda uu,z:(uu,line,z) if axis=="x" else (line,uu,z); T=W+.004
        for s in(-1,1): p.box("dark_wood",P(u+s*(w/2-.012),(lo+hi)/2),(.024,T,hi-lo) if axis=="x" else (T,.024,hi-lo),bevel=.002)
        for z in((hi-.012,)+((lo+.012,) if lo>0 else ())): p.box("dark_wood",P(u,z),(w,T,.024) if axis=="x" else (T,w,.024),bevel=.002)
        if k=="win":
            for t,h in((0,lo),(0,hi)): pass
            n=3
            for i in range(1,n): p.box("white_paint",P(u-w/2+w*i/n,(lo+hi)/2),(.028,.035,hi-lo) if axis=="x" else (.035,.028,hi-lo),bevel=.004)
            for z in((lo+hi)/2,): p.box("white_paint",P(u,z),(w,.04,.045) if axis=="x" else (.04,w,.045),bevel=.004)
            p.box("glass",P(u,(lo+hi)/2),(w,.006,hi-lo) if axis=="x" else (.006,w,hi-lo),bevel=0)
def shell():
    p=Part("shell"); X=max(r["x1"] for r in H["rooms"]); Z=max(r["z1"] for r in H["rooms"]); h=W/2
    for r in H["rooms"]:
        a,b,c,d=r["x0"]+h,r["x1"]-h,r["z0"]+h,r["z1"]-h; w=r["wall"]; p.quad(r["floor"],(r["x0"],r["z0"],0),(r["x1"],r["z0"],0),(r["x1"],r["z1"],0),(r["x0"],r["z1"],0)); p.quad("plaster",(r["x0"],r["z0"],C),(r["x0"],r["z1"],C),(r["x1"],r["z1"],C),(r["x1"],r["z0"],C))
        side(p,w,"x",r["z0"],a,b,1); side(p,w,"x",r["z1"],a,b,-1); side(p,w,"z",r["x0"],c,d,1); side(p,w,"z",r["x1"],c,d,-1)
    side(p,"siding","x",0,-h,X+h,-1,-.4,C+.2,False); side(p,"siding","x",Z,-h,X+h,1,-.4,C+.2,False); side(p,"siding","z",0,-h,Z+h,-1,-.4,C+.2,False); side(p,"siding","z",X,-h,Z+h,1,-.4,C+.2,False)
    for l in(0,5,Z,4.5,7): reveals(p,"x",l)
    for l in(0,6,8,X,11): reveals(p,"z",l)
    # curtains
    r=random.Random(4)
    for w in H["windows"]:
        ins=1 if (w["z"] if w["axis"]=="x" else w["x"])<1 else -1; ax=w["axis"]; ln=(w["z"] if ax=="x" else w["x"])+ins*(W/2+.07); u0=w["x"] if ax=="x" else w["z"]; Q=lambda u,d,z:(u,ln+ins*d,z) if ax=="x" else (ln+ins*d,u,z); p.tube("brass",[Q(u0-w["width"]/2-.2,0,2.28),Q(u0+w["width"]/2+.2,0,2.28)],.011)
        for s in(-1,1):
            wd=w["width"]*r.uniform(.24,.42); p.sheet("fabric_cream",lambda u,v:Q(u0+s*(w["width"]/2+.16)-s*u*wd*(1-.15*math.sin(v*3)),.03*math.sin(u*34)*(.5+.5*v),2.27-v*(1.62+.05*math.sin(u*7))),34,8)
    # picture frames
    for x,z,ax,f,w,h2,m in ((6.09,1.1,"z",1,.34,.44,"paper"),(7.91,4.0,"z",-1,.4,.5,"paper"),(7.91,7.4,"z",-1,.3,.38,"leather"),(6.09,6.7,"z",1,.46,.36,"paper"),(3,.0,"x",0,0,0,""),(9.6,7.09,"x",1,.4,.3,"paper"),(13.91,3.6,"z",-1,.4,.52,"leather")):
        if not w: continue
        if ax=="z": p.box("dark_wood",(x+f*.012,z,1.6),(.024,w+.07,h2+.07),(4*f if x==7.91 and z<5 else 0,0,0)); p.box(m,(x+f*.026,z,1.6),(.002,w,h2),(4*f if x==7.91 and z<5 else 0,0,0),bevel=0)
        else: p.box("dark_wood",(x,z+f*.012,1.6),(w+.07,.024,h2+.07)); p.box(m,(x,z+f*.026,1.6),(w,.002,h2),bevel=0)
    for l in H["lights"]: p.lathe("brass",(l["x"],l["z"],C-.10),[(.02,0),(.02,.06),(.09,.085),(.09,.1)],16)
    for l in H["lights"]: p.lathe("enamel",(l["x"],l["z"],C-.33),[(.02,.24),(.11,.17),(.145,.06),(.13,.01),(.12,.01),(.13,.06),(.10,.15)],24)
    return p
def outside():
    p=Part("outside"); X,Z=14,11; h=W/2; r=random.Random(12); ridge=C+2.6
    for s in(-1,1): e=(0-1.0 if s<0 else Z+1.0); a=[(-.6,e,C-.35),(X+.6,e,C-.35),(X+.6,Z/2,ridge),(-.6,Z/2,ridge)]; p.quad("roof",*(a if s<0 else a[::-1])); b=[(x,y,z-.06) for x,y,z in a]; p.quad("old_wood",*(b[::-1] if s<0 else b)); p.box("white_paint",(X/2,e,C-.38),(X+1.2,.04,.18))
    for x,s in((-h,-1),(X+h,1)):
        t=[(x,-h,C+.19),(x,Z+h,C+.19),(x,Z/2,ridge-.08)]; p.quad("siding",*((t[1],t[0],t[2],t[2]) if False else ((t[1],t[0],(x,Z/2-.01,ridge-.1),(x,Z/2+.01,ridge-.1)) if s<0 else (t[0],t[1],(x,Z/2+.01,ridge-.1),(x,Z/2-.01,ridge-.1)))))
    p.box("brick",(-.35,4.05,3),(.6,1.0,7),bevel=.01)
    for i in range(14): p.box("old_wood",(3.55+i*.5+.0,-1.35,-.03),(.488,2.45,.05),bevel=.004,uv="swap")
    for x in(3.5,5.7,8.3,10.4): p.lathe("white_paint",(x,-2.45,0),[(.07,0),(.07,.12),(.045,.18),(.05,1.1),(.045,2.0),(.07,2.1),(.07,2.45)],14)
    a=[(3,-2.95,2.35),(11,-2.95,2.35),(11,0,2.95),(3,0,2.95)]; p.quad("roof",*a); p.quad("blue_paint",*[(x,y,z-.05) for x,y,z in a][::-1]); p.box("white_paint",(7,-2.5,2.5),(7.6,.08,.16))
    for x0,x1 in((3.5,5.7),(8.3,10.4)): [p.box("white_paint",((x0+x1)/2,-2.45,z),(x1-x0,.05,.05)) for z in(.85,.18)]; [p.box("white_paint",(x0+.2+.16*i,-2.45,.5),(.03,.03,.66),bevel=.003) for i in range(int((x1-x0-.2)/.16))]
    for i in range(3): p.box("old_wood",(7,-2.75-.3*i,-.12-.13*i),(1.6,.32,.05))
    n=26; gx=lambda u:-22+u*58; gy=lambda v:-26+v*56; hg=lambda x,y:-.42 if (-4<x<18 and -12<y<14) else -.42+.35*math.sin(x*.21)*math.cos(y*.17)+.012*max(0,abs(x-7)-14)**1.6
    p.sheet("grass",lambda u,v:(gx(u),gy(v),hg(gx(u),gy(v))),44,44,two=False); p.sheet("gravel",lambda u,v:(7+(u-.5)*(2.0+v*4)+math.sin(v*4)*.4,-3.1-v*22,-.40+.0*u),6,24,two=False)
    spots=[]; k=0
    while len(spots)<34 and k<900:
        k+=1; x,y=r.uniform(-20,34),r.uniform(-24,28)
        if -3.5<x<17.5 and -11<y<14 or abs(x-7)<4.5 and y<0 or any((x-a)**2+(y-b)**2<7 for a,b in spots): continue
        spots.append((x,y))
    def branch(q,d,l,rad,dep):
        pts=[q]; 
        for i in range(4): d=(d+Vector((r.uniform(-.28,.28),r.uniform(-.28,.28),r.uniform(-.1,.16)))).normalized(); pts.append(pts[-1]+d*l/4)
        p.tube("bark",pts,rad,7 if dep>1 else 4,rad*.5)
        if dep>0:
            for i in range(3 if dep>1 else 2): branch(pts[r.choice((2,3,4))],(d*.7+Vector((r.uniform(-1,1),r.uniform(-1,1),r.uniform(-.1,.7)))).normalized(),l*r.uniform(.5,.72),rad*.48,dep-1)
    for x,y in spots: branch(Vector((x,y,hg(x,y)-.1)),Vector((r.uniform(-.1,.1),r.uniform(-.1,.1),1)),r.uniform(3.2,5),r.uniform(.12,.24),3)
    for s in(-1,1):
        for i in range(9): x=7+s*(3.2+1.6*i); p.box("old_wood",(x,-11.5,.05),(.09,.09,1.1),(r.uniform(-5,5),r.uniform(-4,4),0)); i<8 and [p.box("old_wood",(x+s*.8,-11.5,z),(1.62,.03,.1),(0,r.uniform(-3,3),0)) for z in(.15,.45)]
    return p
def van():
    p=Part("van"); p.box("white_paint",(0,-.3,1.15),(1.95,3.6,1.7),bevel=.09); p.box("white_paint",(0,1.95,.75),(1.9,1.1,.85),bevel=.12); p.box("screen",(0,1.52,1.55),(1.66,.06,.62),(24,0,0)); [p.box("screen",(s*.978,.95,1.45),(.02,.75,.5)) for s in(-1,1)]; p.box("black_plastic",(0,2.5,.42),(1.9,.12,.2)); p.box("black_metal",(0,.6,.3),(1.6,4.4,.16))
    for sx in(-1,1):
        for y in(1.75,-1.35): p.cyl("black_plastic",(sx*.88,y,.34),.34,.22,(0,90,0),n=28,bevel=.04); p.cyl("metal",(sx*.995,y,.34),.19,.02,(0,90,0))
        p.cyl("lens",(sx*.68,2.5,.8),.1,.03,(90,0,0)); p.box("led_red",(sx*.85,-2.105,.95),(.1,.01,.2))
        p.box("white_paint",(sx*1.38,-2.32,1.12),(.86,.05,1.55),(0,0,-sx*28),bevel=.02)
    p.box("black_metal",(0,-2.09,1.12),(1.7,.02,1.5)); p.box("lens",(0,-2.04,1.86),(.8,.12,.02))
    for x,m in((-.55,"lcd"),(0,"lcd")): p.box("black_plastic",(x,-2.12,1.45),(.48,.04,.34)); p.box(m,(x,-2.143,1.45),(.42,.004,.28),bevel=0)
    p.box("paper",(.55,-2.12,1.4),(.42,.02,.55)); p.box("metal",(0,-2.2,.98),(1.6,.3,.03)); return p
def door(): # hinge at x=0, opens along +x
    p=Part("door"); w=.93; h=DH-.03; p.box("dark_wood",(w/2,0,h/2),(w,.042,h),bevel=.004)
    for s in(-1,1):
        for x,z,a,b in((.27,.5,.27,.7),(.66,.5,.27,.7),(.27,1.45,.27,.85),(.66,1.45,.27,.85)): p.box("dark_wood",(x,s*.022,z),(a,.016,b),bevel=.007)
        p.lathe("brass",(w-.07,s*.02,1.0),[(.028,0),(.028,.006),(.01,.012),(.01,.035),(.028,.045),(.03,.06),(.0,.072)],16,(-90*s,0,0))
    return p
