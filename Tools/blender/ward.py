# The East Ward: a closed county infirmary. Its furniture, its building, its grounds and its years of neglect.
# Plan and positions come from ../make_ward.py; coordinates are the same metres Unity uses. Run build_ward.py.
import os,sys,json,math,random
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE); sys.path.insert(0,os.path.dirname(HERE))
from kit import *; import assets, house, make_ward
from assets import load as A
H=make_ward.out; house.H=H; house.C=C=H["ceiling"]; house.W=W=H["wall"]; house.DH=DH=H["doorHeight"]; house.S0=H["windowSill"]; house.S1=H["windowTop"]
openings,stick,floor_,roof_=house.openings,house.stick,house.floor_,house.roof_
FONTS=os.path.join(RES,"Fonts"); OWN=os.path.join(RES,"materials_maps.json")
if os.path.exists(OWN): MATS.update(json.load(open(OWN)))
GROUND=-.42

def materials():
    """The few surfaces the farmhouse doesn't have. Scanned CC0 textures, tinted like an institution."""
    S=assets.surface
    S("ward_paint","painted_plaster_wall",2.4,1024,(.90,.87,.74)); S("ward_green","worn_plaster_wall",2.2,1024,(.46,.64,.55))
    S("ward_tile","worn_tile_floor",1.8,1024,(.86,.88,.80)); S("ward_white_tile","long_white_tiles",1.6,1024,(.80,.84,.76))
    S("ward_brick","red_brick",2.0,1024,(.62,.52,.48)); S("ward_padding","hessian_230",.7,1024,(.74,.72,.62)); S("ward_locker","green_metal_rust",1.2,1024,(.78,.86,.80))

def commit():
    """This map's own materials go in their own list, so two people adding maps and rooms never fight over one line."""
    base=json.load(open(RES+"/materials.json")); old=json.load(open(OWN)) if os.path.exists(OWN) else {}
    old.update({k:v for k,v in assets.ADDED.items() if k not in base})
    open(OWN,"w").write("{\n"+",\n".join(f'"{k}":{json.dumps(v,separators=(",",":"))}' for k,v in sorted(old.items()))+"\n}\n")

def text(p,mat,s,size,at,normal,font="type.ttf",roll=0):
    """Lettering as a flat mesh, facing `normal` (a level direction) in Blender axes."""
    cu=bpy.data.curves.new("t","FONT"); cu.body=s; cu.font=bpy.data.fonts.load(os.path.join(FONTS,font),check_existing=True); cu.size=size; cu.align_x="CENTER"; cu.align_y="CENTER"; cu.resolution_u=1
    o=bpy.data.objects.new("t",cu); bpy.context.collection.objects.link(o); me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); bpy.data.curves.remove(cu)
    bm=bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    for l in list(bm.loops.layers.uv.values()): bm.loops.layers.uv.remove(l)
    p._add(bm,mat,Matrix.Translation(at)@Matrix.Rotation(math.atan2(normal[0],-normal[1]),4,"Z")@Matrix.Rotation(math.radians(roll),4,"Y")@Matrix.Rotation(math.radians(90),4,"X"))

# ---------------------------------------------------------------- furniture: front faces +y, feet on z=0
class Done:
    def __init__(s,o): s.o=o
    def obj(s,loc=(0,0,0),rz=0): s.o.location=loc; s.o.rotation_euler[2]=math.radians(rz); return s.o
def M(name,*t): return Done(assets.merge(name,*t))

def bedding(p,W_=.80,L=1.86,top=.60,seed=1):
    """A thin stained mattress, a flat pillow and a blanket somebody got out of in a hurry. The head is at -y."""
    r=random.Random(seed); p.box("sheet_cloth",(0,0,top-.07),(W_,L,.13),bevel=.05)
    p.ball("sheet_cloth",(0,-L/2+.22,top+.03),.16,(1.65,1.0,.38))
    def f(u,v):
        x=(u-.5)*(W_+.16); y=-.16+v*(L/2+.14); edge=max(0,abs(x)-W_/2+.02)
        ridge=.022*math.sin(x*13+y*5+seed)*math.sin(y*9-x*4)+.05*math.exp(-((y-.05-x*.25)**2)*60)
        return (x,y,top+.008+max(0,ridge)-edge*2.6)
    p.sheet("canvas",f,22,26,two=False)
def ironbed():
    frame=A("old_bed_frame",tris=14000,size=1024); p=Part("bed"); bedding(p)
    for y in(-.28,.5):                                                      # restraint straps, still buckled to nothing
        p.box("leather",(0,y,.628),(.84,.06,.008),bevel=.002); p.box("brass",(.12,y,.636),(.055,.07,.008),bevel=.002)
        for s in(-1,1): p.box("leather",(s*.428,y,.50),(.008,.055,.26),bevel=.002)
    return M("ironbed",frame,p)
def locker():
    p=Part("locker"); w,d,h=.96,.6,2.1
    p.box("ward_locker",(0,-d/2+.012,h/2),(w,.024,h),bevel=.004)
    for s in(-1,1): p.box("ward_locker",(s*(w/2-.012),0,h/2),(.024,d,h),bevel=.004)
    p.box("ward_locker",(0,0,h-.012),(w,d,.03),bevel=.006); p.box("black_metal",(0,0,.045),(w,d,.09),bevel=.006)
    p.tube("black_metal",[(-w/2+.03,-.1,1.82),(w/2-.03,-.1,1.82)],.012,8)
    for i,x in enumerate((-.3,-.18,.31)):
        p.tube("metal",[(x,-.1,1.82),(x,-.08,1.74),(x-.14,-.09,1.66),(x+.14,-.09,1.66),(x,-.08,1.74)],.005,5)
    p.sheet("canvas",lambda u,v:((u-.5)*.26-.28+.01*math.sin(v*17),-.14+.035*math.sin(u*14)*(1-v*.6),.62+v*1.04),8,12)
    return p
def locker_door():
    p=Part("locker_door"); w,h=.48,2.0
    p.box("ward_locker",(w/2,0,h/2),(w-.008,.022,h),bevel=.005)
    for z0 in(1.62,1.74,.22):
        for i in range(3): p.box("black_metal",(w*.5,.0125,z0+i*.028),(w*.56,.004,.011),bevel=.001)
    p.box("metal",(w-.06,.022,1.05),(.022,.022,.14),bevel=.004); p.box("paper",(w/2,.0125,1.5),(.12,.003,.06),bevel=0)
    return p
def castors(p,xs,ys,r=.075):
    for x in xs:
        for y in ys:
            p.cyl("black_plastic",(x,y,r),r,.045,(0,90,0),n=16,bevel=.01); p.cyl("metal",(x,y,r),r*.35,.06,(0,90,0),n=10); p.box("black_metal",(x,y,r*2+.02),(.035,.05,.07),bevel=.004)
def gurney():
    p=Part("gurney"); X,Y=.29,.88
    castors(p,(-X,X),(-Y,Y))
    for x in(-X,X):
        for y in(-Y,Y): p.tube("metal",[(x,y,.16),(x,y,.76)],.018,8)
        p.tube("metal",[(x,-Y-.06,.76),(x,Y+.06,.76)],.022,8); p.tube("metal",[(x,-Y,.30),(x,Y,.30)],.014,6)
        p.tube("metal",[(x*1.18,-.45,.80),(x*1.18,-.45,.93),(x*1.18,.45,.93),(x*1.18,.45,.80)],.012,6)
    for y in(-Y,Y): p.tube("metal",[(-X,y,.76),(X,y,.76)],.018,8); p.tube("metal",[(-X,y,.30),(X,y,.30)],.012,6)
    p.box("black_metal",(0,0,.775),(.6,1.84,.025),bevel=.004); p.box("sheet_cloth",(0,0,.825),(.58,1.82,.075),bevel=.036); p.ball("sheet_cloth",(0,-.66,.872),.15,(1.5,1.0,.34))
    for y in(-.2,.45): p.box("leather",(0,y,.868),(.64,.085,.01),bevel=.002); p.box("brass",(-.14,y,.876),(.055,.095,.012),bevel=.002); [p.box("leather",(s*.322,y,.73),(.008,.07,.27),bevel=.002) for s in(-1,1)]
    p.sheet("canvas",lambda u,v:(.305+.014*math.sin(v*31)*u,.1+v*.72,.866-u*(.34+.08*math.sin(v*7))),6,18)            # a blanket half dragged off
    return p
def bench():
    p=Part("bench")
    for i in range(3): p.box("old_wood",(0,-.08+.135*i,.44),(1.78,.12,.035),bevel=.008,uv="swap")
    for i in range(3): p.box("old_wood",(0,-.185-.018*i,.60+.125*i),(1.78,.03,.095),(8,0,0),bevel=.008,uv="swap")
    for x in(-.82,0,.82):
        p.tube("black_metal",[(x,.2,0),(x,.18,.42),(x,-.12,.42),(x,-.2,0)],.018,8); p.tube("black_metal",[(x,-.14,.40),(x,-.235,.92)],.018,8)
    return p
def bottle(p,x,y,z,r,h,mat):
    p.lathe(mat,(x,y,z),[(r*.9,0),(r,.01),(r,h*.68),(r*.42,h*.8),(r*.42,h*.93),(r*.52,h*.95),(r*.52,h),(0,h)],10)
def medcab():
    p=Part("medcab"); w,d,h=1.0,.45,1.85; r=random.Random(5)
    p.box("enamel",(0,-d/2+.012,h/2+.04),(w,.024,h-.08),bevel=.006)
    for s in(-1,1): p.box("enamel",(s*(w/2-.015),0,h/2+.04),(.03,d,h-.08),bevel=.006); p.box("black_metal",(s*(w/2-.06),0,.05),(.05,d-.06,.1))
    p.box("enamel",(0,0,h-.02),(w+.04,d+.03,.045),bevel=.012); p.box("enamel",(0,0,.43),(w-.04,d-.02,.70),bevel=.012)
    for s in(-1,1): p.box("enamel",(s*.24,d/2-.004,.43),(.44,.014,.62),bevel=.008); p.ball("brass",(s*.05,d/2+.012,.55),.018)
    for z in(.80,1.15,1.50):
        p.box("white_paint",(0,0,z),(w-.05,d-.06,.022),bevel=.003); x=-.4
        while x<.4:
            rr=r.uniform(.022,.045)
            if r.random()<.72: bottle(p,x+rr,r.uniform(-.1,.08),z+.012,rr,r.uniform(.09,.23),r.choice(("glass","dark_wood","rust","enamel","brass")))
            x+=rr*2+r.uniform(.01,.07)
    for s in(-1,1):
        for x in(s*.035,s*(w/2-.045)): p.box("white_paint",(x,d/2-.005,1.29),(.04,.022,1.0),bevel=.004)
        for z in(.80,1.79): p.box("white_paint",(s*.255,d/2-.005,z),(.44,.022,.04),bevel=.004)
    p.box("glass",(-.255,d/2-.008,1.29),(.41,.004,.96),bevel=0)                 # the other pane is long gone
    return p
def morguedrawers():
    p=Part("drawers"); w,d,h=2.4,.85,1.9
    p.box("metal",(0,-.02,h/2),(w,d-.04,h),bevel=.012); p.box("black_metal",(0,0,.05),(w+.01,d-.02,.1),bevel=.004)
    for i in range(3):
        for j in range(3):
            x=-.8+.8*i; z=.38+.56*j; open_=(i==2 and j==1)
            if open_:
                p.box("black_metal",(x,d/2-.04,z),(.70,.012,.48),bevel=0)
                p.box("metal",(x,d/2+.012,z-.20),(.66,.14,.035),bevel=.006); p.box("rust",(x,d/2+.01,z-.178),(.58,.10,.008),bevel=0)
                p.ball("sheet_cloth",(x-.08,d/2+.0,z-.08),.11,(1.5,.8,.75)); p.ball("sheet_cloth",(x+.15,d/2+.02,z-.12),.07,(1.2,1.1,.65))
            else:
                p.box("metal",(x,d/2-.022,z),(.74,.035,.52),bevel=.014); p.box("black_metal",(x+.22,d/2+.006,z),(.2,.022,.04),bevel=.006)
                p.box("paper",(x-.16,d/2-.002,z+.12),(.16,.004,.07),bevel=0)
    return p
def slab():
    p=Part("slab")                                                           # long along y
    p.lathe("concrete",(0,0,0),[(.24,0),(.2,.05),(.13,.2),(.12,.7),(.17,.8)],20)
    p.box("metal",(0,0,.825),(.76,2.06,.045),bevel=.016)
    for s in(-1,1): p.box("metal",(s*.365,0,.868),(.035,2.06,.05),bevel=.012); p.box("metal",(0,s*1.012,.868),(.70,.035,.05),bevel=.012)
    p.cyl("black_metal",(0,.86,.852),.045,.008); p.box("concrete",(0,-.82,.885),(.26,.13,.075),bevel=.04)
    p.tube("black_plastic",[(.36,.7,.86),(.5,.8,.8),(.46,.9,.35),(.3,.95,.04),(.05,.8,.012)],.016,8)
    return p
def desk():
    p=Part("desk")
    p.box("old_wood",(0,0,.76),(1.4,.75,.04),bevel=.012,uv="swap")
    p.box("dark_wood",(.47,0,.37),(.4,.68,.74),bevel=.012); p.box("dark_wood",(-.66,0,.37),(.05,.68,.74),bevel=.008); p.box("dark_wood",(-.15,-.32,.5),(1.0,.025,.46),bevel=.006)
    for i,z in enumerate((.15,.39,.63)):
        open_=.14 if i==1 else 0; p.box("dark_wood",(.47,.345+open_,z),(.35,.022,.21),bevel=.006); p.box("brass",(.47,.364+open_,z),(.11,.018,.022),bevel=.005)
        if open_: p.box("old_wood",(.47,.27+open_/2,z-.08),(.32,.16,.012)); p.box("paper",(.47,.30+open_/2,z-.05),(.24,.12,.03),(0,0,7))
    return M("desk",p,A("binder_notebook",drop=["closed"],loc=(-.42,.02,.78),rot=14,tris=2500,size=512),A("desk_lamp_arm_01",loc=(.52,-.2,.78),rot=-35,tris=6000,size=512,tint=("dull",(.32,.40,.34))))
def filing():
    p=Part("filing"); p.box("ward_locker",(0,-.01,.675),(.5,.53,1.35),bevel=.012)
    for i in range(4):
        z=.20+.32*i; o=.16 if i==2 else 0
        p.box("ward_locker",(0,.262+o,z),(.45,.022,.28),bevel=.006); p.box("metal",(0,.282+o,z+.05),(.14,.022,.028),bevel=.006); p.box("paper",(0,.275+o,z-.02),(.11,.004,.05),bevel=0)
        if o:
            p.box("black_metal",(0,.25+o/2,z-.11),(.42,.18,.012))
            for k in range(6): p.box("paper",(0,.20+.03*k,z+.02),(.36,.006,.2+.015*(k%3)),(9-k*3,0,0),bevel=0)
    return p
def screenfold():
    p=Part("screen")
    for k,(x,y,a) in enumerate(((-.44,.0,14),(0,.03,-12),(.44,.0,14))):
        c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); P=lambda u,z:(x+u*c,y+u*s,z)
        for u in(-.215,.215): p.tube("white_paint",[P(u,0),P(u,1.70)],.014,8)
        for z in(.16,1.66): p.tube("white_paint",[P(-.215,z),P(.215,z)],.012,8)
        torn=(k==1)
        p.sheet("canvas",lambda u,v:P((u-.5)*.41,.18+(.34*torn*max(0,1-abs(u-.7)*3)+v*(1.47-.34*torn*max(0,1-abs(u-.7)*3)))),10,10)
        for face in(1,-1):                                                    # years of hands
            n=(-s*.004*face,c*.004*face); Q=lambda u,z:(x+u*c+n[0],y+u*s+n[1],z); q=[Q(-.2,.2),Q(.2,.2),Q(.2,.85),Q(-.2,.85)]; p.quad("dc_grime",*(q if face<0 else q[::-1]),uv=1)
            if k!=1: q=[Q(-.17,.9),Q(.17,.9),Q(.17,1.35),Q(-.17,1.35)]; p.quad("dc_damp",*(q if face<0 else q[::-1]),uv=1)
    return p
def reception():
    """The admissions desk: a panelled front to the room, the clerk's worktop behind, nobody on duty. Front is +y."""
    p=Part("reception")
    p.box("dark_wood",(0,.27,.54),(2.2,.06,1.08),bevel=.01)
    for i in range(4): p.box("dark_wood",(-.825+.55*i,.306,.55),(.42,.016,.76),bevel=.012)
    p.box("old_wood",(0,.27,1.10),(2.28,.22,.045),bevel=.014,uv="swap"); p.box("black_metal",(0,.31,.035),(2.2,.02,.07))
    p.box("old_wood",(0,-.04,.915),(2.2,.6,.035),bevel=.008,uv="swap")
    for x in(-1.08,.25,1.08): p.box("dark_wood",(x,-.04,.45),(.045,.58,.9),bevel=.008)
    for z in(.3,.6): p.box("dark_wood",(.66,-.04,z),(.8,.56,.022),bevel=.004)
    for i in range(9): p.box("paper" if i%3 else "canvas",(.34+i*.082,-.06,.44),(.05,.3,.23+.03*(i%2)),(0,(-9 if i==8 else 0),0),bevel=.004)
    p.lathe("brass",(-.62,.28,1.125),[(.055,0),(.058,.012),(.045,.04),(.016,.058),(.008,.062),(.008,.075),(0,.078)],16)            # the bell
    p.box("leather",(.5,.27,1.135),(.42,.18,.025),(0,0,4),bevel=.006); p.box("paper",(.5,.27,1.151),(.38,.16,.006),(0,0,4),bevel=0)  # visitors' book
    return p
def linenshelf():
    p=Part("linenshelf"); r=random.Random(9)
    for x in(-.455,.455):
        for y in(-.2,.2): p.box("black_metal",(x,y,.93),(.03,.03,1.86),bevel=.004)
    for z in(.14,.62,1.10,1.58):
        p.box("old_wood",(0,0,z),(.94,.44,.028),bevel=.004,uv="swap"); x=-.42
        while x<.2:
            w=r.uniform(.22,.34); hh=0
            if r.random()<.72:
                for i in range(r.randint(1,4)): t=r.uniform(.05,.075); p.box(r.choice(("sheet_cloth","sheet_cloth","canvas","fabric_cream")),(x+w/2+r.uniform(-.012,.012),r.uniform(-.02,.02),z+.014+hh+t/2),(w,.36,t),(0,0,r.uniform(-4,4)),bevel=t*.4); hh+=t
            x+=w+r.uniform(.03,.14)
    p.sheet("sheet_cloth",lambda u,v:(.06+u*.34,.215+.04*v+.02*math.sin(u*19)*v,1.11-v*(.5+.09*math.sin(u*8))),10,12)       # one pulled half out
    return p
def wheelchair(): return M("wheelchair",A("wheelchair_01",size=1024,tris=12000))
FURN={f.__name__:f for f in(ironbed,locker,locker_door,gurney,bench,medcab,morguedrawers,slab,desk,filing,screenfold,reception,linenshelf,wheelchair)}

# ---------------------------------------------------------------- the building
def bands(wall):
    if wall=="ward_padding": return (("ward_padding",0,C),)
    if wall=="ward_white_tile": return (("ward_white_tile",0,1.92),("ward_paint",1.92,C))
    return (("ward_green",0,1.34),("ward_paint",1.34,C))
def pane(p,m,axis,line,face,u0,u1,z0,z1):
    if u1-u0<.002 or z1-z0<.002: return
    y=line+face*W/2; P=lambda u,z:(u,y,z) if axis=="x" else (y,u,z); q=[P(u0,z0),P(u1,z0),P(u1,z1),P(u0,z1)]
    p.quad(m,*(q[::-1] if (face>0)==(axis=="x") else q))
def pierced(p,m,axis,line,face,a,b,z0,z1,ops):
    """One band of one face of a wall, with whatever doors and windows go through it."""
    x=a
    for u,w,lo,hi,k in ops:
        pane(p,m,axis,line,face,x,u-w/2,z0,z1); pane(p,m,axis,line,face,u-w/2,u+w/2,max(z0,hi),z1); pane(p,m,axis,line,face,u-w/2,u+w/2,z0,min(z1,lo)); x=u+w/2
    pane(p,m,axis,line,face,x,b,z0,z1)
def trim(p,m,axis,line,face,u0,u1,z,h,d):
    if u1-u0<.03: return
    y=line+face*(W/2+d/2); c=((u0+u1)/2,y,z) if axis=="x" else (y,(u0+u1)/2,z); p.box(m,c,(u1-u0,d,h) if axis=="x" else (d,u1-u0,h),bevel=.005)
def between(ops,a,b,z,margin=.09):
    """The stretches of a wall with no opening at height z."""
    x=a
    for u,w,lo,hi,k in [o for o in ops if o[2]-.02<z<o[3]+.02]+[(b+9,18+margin*2,0,C,"end")]:
        e=min(b,u-w/2-margin)
        if e>x: yield x,e
        x=max(x,u+w/2+margin)
def frames(p,axis,line,face,a,b):
    ops=[o for o in openings(axis,line) if a<o[0]<b]
    for u,w,lo,hi,k in ops:
        for s in(-1,1): uu=u+s*(w/2+.045); trim(p,"dark_wood",axis,line,face,uu-.045,uu+.045,(lo+hi)/2,hi-lo+.02,.032)
        trim(p,"dark_wood",axis,line,face,u-w/2-.11,u+w/2+.11,hi+.05,.1,.04)
        if k=="win": trim(p,"white_paint",axis,line,face,u-w/2-.12,u+w/2+.12,lo-.02,.045,.09)
def reveals(p,axis,line):
    for u,w,lo,hi,k in openings(axis,line):
        P=lambda uu,z:(uu,line,z) if axis=="x" else (line,uu,z); T=W+.004; S=lambda a,b,c:(a,b,c) if axis=="x" else (b,a,c)
        for s in(-1,1): p.box("dark_wood",P(u+s*(w/2-.012),(lo+hi)/2),S(.024,T,hi-lo),bevel=.002)
        for z in((hi-.012,)+((lo+.012,) if lo>0 else ())): p.box("dark_wood",P(u,z),S(w,T,.024),bevel=.002)
        if k!="win": continue
        n=max(2,round(w/.42))
        for i in range(1,n): p.box("white_paint",P(u-w/2+w*i/n,(lo+hi)/2),S(.028,.035,hi-lo),bevel=.004)
        for z in((lo+hi)/2+.22,(lo+hi)/2-.28): p.box("white_paint",P(u,z),S(w,.038,.035),bevel=.004)
        p.box("glass",P(u,(lo+hi)/2),S(w,.006,hi-lo),bevel=0)
def bars(p,X,Z):
    """Every window is barred from outside."""
    for w in H["windows"]:
        ax=w["axis"]; ln=w["z"] if ax=="x" else w["x"]; out=-1 if ln<1 else 1; y=ln+out*(W/2+.05); u=w["x"] if ax=="x" else w["z"]; wd=w["width"]; P=lambda uu,z:(uu,y,z) if ax=="x" else (y,uu,z)
        n=int(wd/.13)
        for i in range(n+1): uu=u-wd/2+wd*i/n; p.tube("black_metal",[P(uu,house.S0-.06),P(uu,house.S1+.06)],.011,6)
        for z in(house.S0+.05,(house.S0+house.S1)/2,house.S1-.05): p.tube("black_metal",[P(u-wd/2-.06,z),P(u+wd/2+.06,z)],.013,6)
def shell():
    p=Part("ward_shell"); X=max(r["x1"] for r in H["rooms"]); Z=max(r["z1"] for r in H["rooms"]); h=W/2
    for R in H["rooms"]:
        a,b,c,d=R["x0"]+h,R["x1"]-h,R["z0"]+h,R["z1"]-h
        p.quad(R["floor"],(R["x0"],R["z0"],0),(R["x1"],R["z0"],0),(R["x1"],R["z1"],0),(R["x0"],R["z1"],0)); p.quad("ceiling",(R["x0"],R["z0"],C),(R["x0"],R["z1"],C),(R["x1"],R["z1"],C),(R["x1"],R["z0"],C))
        for ax,ln,s0,s1,f in(("x",R["z0"],a,b,1),("x",R["z1"],a,b,-1),("z",R["x0"],c,d,1),("z",R["x1"],c,d,-1)):
            ops=[o for o in openings(ax,ln) if s0<o[0]<s1]
            for m,z0,z1 in bands(R["wall"]): pierced(p,m,ax,ln,f,s0,s1,z0,z1,ops)
            frames(p,ax,ln,f,s0,s1)
            if R["wall"]=="ward_padding":
                for u0,u1 in between(ops,s0,s1,.9):
                    n=max(1,round((u1-u0)/.5)); q=(u1-u0)/n
                    for i in range(n):
                        for j in range(4):
                            y=ln+f*(h+.018); cu=u0+q*(i+.5); cz=.05+.52*j+.26
                            p.box("ward_padding",(cu,y,cz) if ax=="x" else (y,cu,cz),(q-.015,.05,.505) if ax=="x" else (.05,q-.015,.505),bevel=.022)
                continue
            for u0,u1 in between(ops,s0,s1,.05): trim(p,"dark_wood",ax,ln,f,u0,u1,.075,.15,.022)
            rail=1.92 if R["wall"]=="ward_white_tile" else 1.34
            for u0,u1 in between(ops,s0,s1,rail): trim(p,"green_paint",ax,ln,f,u0,u1,rail,.055,.022)
            trim(p,"white_paint",ax,ln,f,s0,s1,C-.045,.09,.04)
    for ax,ln,f,L in(("x",0,-1,X),("x",Z,1,X),("z",0,-1,Z),("z",X,1,Z)):
        ops=openings(ax,ln); pierced(p,"ward_brick",ax,ln,f,-h,L+h,GROUND,C+.55,ops); frames(p,ax,ln,f,0,L)
        trim(p,"concrete",ax,ln,f,-h,L+h,C+.58,.08,.09)
        for u0,u1 in between(ops,-h,L+h,-.1,.02): trim(p,"concrete",ax,ln,f,u0,u1,-.24,.36,.05)
        trim(p,"concrete",ax,ln,f,-h,L+h,house.S1+.24,.09,.05)
    for ax in("x","z"):
        for ln in sorted({R[k] for R in H["rooms"] for k in(("z0","z1") if ax=="x" else ("x0","x1"))}): reveals(p,ax,ln)
    bars(p,X,Z)
    for w in H["windows"]:                                                    # curtain rods where the game hangs curtains
        if w["bare"]: continue
        ax=w["axis"]; ln=w["z"] if ax=="x" else w["x"]; ins=1 if ln<1 else -1; y=ln+ins*(h+.07); u=w["x"] if ax=="x" else w["z"]; P=lambda uu:(uu,y,2.28) if ax=="x" else (y,uu,2.28)
        p.tube("brass",[P(u-w["width"]/2-.2),P(u+w["width"]/2+.2)],.011)
    for l in H["lights"]:
        x,y=l["x"],l["z"]; p.cyl("black_metal",(x,y,C-.012),.06,.022); p.tube("black_metal",[(x,y,C),(x,y,C-.14)],.009,6)
        p.lathe("enamel",(x,y,C-.34),[(.19,.02),(.2,.035),(.11,.11),(.04,.15),(.035,.22),(.015,.22)],24); p.lathe("black_metal",(x,y,C-.33),[(.186,.022),(.105,.098),(.03,.135)],24)
    # the roof: flat, tarred, behind the parapet
    p.box("roof",(X/2,Z/2,C+.2),(X+.1,Z+.1,.1),bevel=0)
    for x,y in((5,11),(13,4),(20,12)): p.box("ward_brick",(x,y,C+.9),(.7,.7,1.4),bevel=.01); p.box("concrete",(x,y,C+1.65),(.86,.86,.1),bevel=.02)
    return p

def tree(p,r,q,d,l,rad,dep):
    pts=[q]
    for i in range(4): d=(d+Vector((r.uniform(-.28,.28),r.uniform(-.28,.28),r.uniform(-.1,.16)))).normalized(); pts.append(pts[-1]+d*l/4)
    p.tube("bark",pts,rad,7 if dep>1 else 4,rad*.5)
    if dep>0:
        for i in range(3 if dep>1 else 2): tree(p,r,pts[r.choice((2,3,4))],(d*.7+Vector((r.uniform(-1,1),r.uniform(-1,1),r.uniform(-.1,.7)))).normalized(),l*r.uniform(.5,.72),rad*.48,dep-1)
def outside():
    p=Part("ward_outside"); X,Z=24,15; r=random.Random(44); house.weather(p,X,Z)
    p.sheet("grass",lambda u,v:(-34+u*92,-44+v*92,GROUND-.004+max(0,math.hypot(-34+u*92-12,-44+v*92-7)-30)*.018*(1+math.sin(u*23)*math.cos(v*19))),40,40,two=False)
    p.sheet("gravel",lambda u,v:(12+(u-.5)*3+math.sin(v*5)*.25,-31+v*27.5,GROUND+.012),6,28,two=False)
    p.sheet("gravel",lambda u,v:(10.2+u*8.4,-11.5+v*7.9,GROUND+.016),8,8,two=False)          # where the ambulances turned
    p.sheet("gravel",lambda u,v:(-9+u*42,-31.5+v*4.3,GROUND+.02),42,4,two=False)
    # front steps, porch and canopy
    p.box("concrete",(12,-1.29,GROUND/2),(7,2.58,-GROUND),bevel=.02)
    for i in range(3): top=-.105*(i+1); p.box("concrete",(12,-2.58-.157-.314*i,(top+GROUND)/2),(1.9,.314,top-GROUND),bevel=.012)
    p.box("roof",(12,-1.36,2.86),(5.2,2.72,.1),bevel=.012); p.box("old_wood",(12,-1.36,2.80),(5.1,2.66,.022),bevel=0,uv="swap"); p.box("white_paint",(12,-2.72,2.80),(5.26,.06,.26),bevel=.012)
    for x in(9.6,14.4): p.lathe("black_metal",(x,-2.45,0),[(.09,0),(.09,.1),(.052,.16),(.048,2.6),(.08,2.7),(.08,2.81)],14)
    for s in(-1,1):
        for x in(s*2.4,s*1.25): p.tube("black_metal",[(12+x,-2.5,0),(12+x,-2.5,.9)],.018,8)
        p.tube("black_metal",[(12+s*2.4,-2.5,.9),(12+s*1.25,-2.5,.9)],.022,8)
        for i in range(1,8): x=12+s*(1.25+i*1.15/8); p.tube("black_metal",[(x,-2.5,0),(x,-2.5,.9)],.009,5)
    p.tube("black_metal",[(12,-.4,2.81),(12,-.4,2.62)],.012,6); p.lathe("black_metal",(12,-.4,2.5),[(.02,.13),(.13,.09),(.14,.06)],16)
    for a in range(6): q=a*math.pi/3; p.tube("black_metal",[(12+.11*math.cos(q),-.4+.11*math.sin(q),2.56),(12+.09*math.cos(q),-.4+.09*math.sin(q),2.34),(12,-.4,2.30)],.005,4)
    p.box("dark_wood",(12,-2.775,2.80),(3.3,.03,.22),bevel=.006); text(p,"white_paint","COUNTY INFIRMARY",.2,(12,-2.80,2.80),(0,-1))
    p.box("dark_wood",(13.15,-W/2-.03,1.62),(.62,.025,.3),bevel=.006); text(p,"white_paint","EAST WARD\nCLOSED BY ORDER",.062,(13.15,-W/2-.046,1.62),(0,-1))
    # railings round the yard, the gate left open
    def rail(x0,y0,x1,y1):
        L=math.hypot(x1-x0,y1-y0); n=int(L/.19); post=max(1,int(L/2.4))
        P=lambda t,z:(x0+(x1-x0)*t,y0+(y1-y0)*t,GROUND+z)
        for z in(.22,1.55): p.tube("black_metal",[P(0,z),P(1,z)],.022,5)
        for i in range(n+1): p.tube("black_metal",[P(i/n,.08),P(i/n,1.78+.02*math.sin(i*2.7))],.012,4,.004)
        for i in range(post+1): p.box("black_metal",P(i/post,.9),(.07,.07,1.85),bevel=.008)
    rail(-7,-12.5,9.6,-12.5); rail(14.8,-12.5,31,-12.5); rail(-7,-12.5,-7,22); rail(31,-12.5,31,22); rail(-7,22,31,22)
    for x in(9.65,14.75):
        p.box("ward_brick",(x,-12.5,GROUND+1.05),(.55,.55,2.1),bevel=.012); p.box("concrete",(x,-12.5,GROUND+2.15),(.68,.68,.12),bevel=.03); p.ball("concrete",(x,-12.5,GROUND+2.33),.14)
    for hx,a in((9.93,78),(14.47,104)):                                      # the leaves swung in
        c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); P=lambda u,z:(hx+c*u,-12.22+s*u,GROUND+z)
        for z in(.25,.95,1.75): p.tube("black_metal",[P(0,z),P(2.2,z)],.022,5)
        for i in range(13): u=2.2*i/12; p.tube("black_metal",[P(u,.14),P(u,1.95+.16*math.sin(math.pi*i/12))],.012,4,.004)
    # a signboard by the road
    for x in(15.6,17.4): p.box("grey_wood",(x,-13.4,GROUND+.7),(.09,.09,1.4),bevel=.008)
    p.box("dark_wood",(16.5,-13.4,GROUND+1.25),(2.0,.05,.66),bevel=.008); text(p,"white_paint","TALLOW COUNTY\nINFIRMARY\nNo admittance",.12,(16.5,-13.43,GROUND+1.25),(0,-1))
    # the water tower the callers steer by
    tx,ty=36,34
    for sx in(-1,1):
        for sy in(-1,1): p.tube("black_metal",[(tx+sx*3.4,ty+sy*3.4,GROUND),(tx+sx*1.9,ty+sy*1.9,11)],.16,6)
    for z,k in((3.5,2.9),(7.5,2.35)):
        c=[(tx-k,ty-k),(tx+k,ty-k),(tx+k,ty+k),(tx-k,ty+k)]
        for i in range(4): p.tube("black_metal",[(*c[i],z),(*c[(i+1)%4],z+.0)],.06,5); p.tube("black_metal",[(*c[i],z),(*c[(i+1)%4],z+3.4)],.035,4)
    p.cyl("rust",(tx,ty,12.9),3.0,3.8,n=28,bevel=.1); p.cyl("rust",(tx,ty,15.4),3.15,1.3,r2=.25,n=28)
    spots=[]; k=0
    while len(spots)<40 and k<1500:
        k+=1; x,y=r.uniform(-26,48),r.uniform(-36,40)
        if -5<x<29 and -12<y<20 or 7<x<19 and y<0 or -32.5<y<-26 or abs(x-36)<6 and abs(y-34)<6 or any((x-a)**2+(y-b)**2<9 for a,b in spots): continue
        spots.append((x,y))
    spots+=[(-3.5,17.5),(27.5,-6.5),(-3,-7)]
    for x,y in spots: tree(p,r,Vector((x,y,GROUND-.1)),Vector((r.uniform(-.1,.1),r.uniform(-.1,.1),1)),r.uniform(3.2,5.2),r.uniform(.12,.25),3)
    return p
def grass():
    p=Part("ward_grass"); r=random.Random(13); t={"grass_blade":bmesh.new(),"grass_dry":bmesh.new()}; n=0
    while n<12000:
        x,y=r.gauss(12,11),r.gauss(-4,10)
        if -.7<x<24.7 and -.7<y<15.7 or 8.3<x<15.7 and -4<y<0 or abs(x-12)<1.9 and -31<y<0 or 10<x<18.8 and -11.6<y<-3.4 or -32<y<-26.8 or not(-20<x<44 and -34<y<30): continue
        n+=1; tuft=math.sin(x*1.3)*math.cos(y*1.1); H0=r.uniform(.12,.34)*(1.25+.8*tuft); a=r.uniform(0,6.3); w=r.uniform(.004,.009); b=r.uniform(.2,.75)*H0; d=Vector((math.cos(a),math.sin(a),0)); s=Vector((-d.y,d.x,0))*w; o=Vector((x,y,GROUND-.01)); m=o+d*b*.35+Vector((0,0,H0*.62)); e=o+d*b+Vector((0,0,H0)); q=t["grass_dry" if r.random()<.6 else "grass_blade"]; v=[q.verts.new(c) for c in(o-s,o+s,m+s*.7,m-s*.7,e)]; q.faces.new((v[0],v[1],v[2],v[3])); q.faces.new((v[3],v[2],v[4]))
    for k,q in t.items():
        ge=bmesh.ops.duplicate(q,geom=q.verts[:]+q.edges[:]+q.faces[:]); bmesh.ops.reverse_faces(q,faces=[f for f in ge["geom"] if isinstance(f,bmesh.types.BMFace)]); p._add(q,k,Matrix())
    return p

# ---------------------------------------------------------------- what the years and the patients left
GRIME=("dc_grime","dc_grime2","dc_grime3")
def sheeted(p,x,y,z,yaw=0,seed=7):
    """Somebody under a sheet, head towards -y before turning."""
    c,s=math.cos(math.radians(yaw)),math.sin(math.radians(yaw))
    keys=((-.82,.03,.05),(-.72,.12,.17),(-.56,.09,.11),(-.40,.25,.15),(-.15,.20,.17),(.08,.23,.13),(.38,.16,.11),(.66,.12,.08),(.80,.13,.20),(.86,.03,.04))
    def at(v):
        i=min(len(keys)-2,max(0,next((k for k in range(len(keys)-1) if keys[k+1][0]>=v),len(keys)-2))); a,b=keys[i],keys[i+1]; g=(v-a[0])/(b[0]-a[0]); return a[1]+(b[1]-a[1])*g,a[2]+(b[2]-a[2])*g
    def f(u,v):
        yy=-.82+v*1.68; wd,ht=at(yy); a=math.pi*u; lx=-math.cos(a)*(wd+.05); lz=(math.sin(a)**.75)*ht+.006*math.sin(a*9+yy*23+seed)
        return (x+lx*c-yy*s,y+lx*s+yy*c,z+max(0,lz))
    p.sheet("sheet_cloth",f,18,34,two=False)
def dressing():
    p=Part("ward_dressing"); r=random.Random(77); h=W/2
    clear=lambda ops,u,w,z,hh:all(abs(u-o[0])>(w+o[1])/2+.12 or z-hh/2>o[3]+.14 or z+hh/2<o[2]-.14 for o in ops)
    def against(ax,ln,u):
        return any(q["tall"]>1.2 or q["kind"] in("bookshelf","closet","wardrobe","pantry","locker","clock","shelves","tv") for q in H["furniture"] if abs((q["x"] if ax=="x" else q["z"])-u)<.9 and abs((q["z"] if ax=="x" else q["x"])-ln)<.65)
    for R in H["rooms"]:
        pad=R["wall"]=="ward_padding"
        for ax,ln,a,b,f in(("x",R["z0"],R["x0"]+h,R["x1"]-h,1),("x",R["z1"],R["x0"]+h,R["x1"]-h,-1),("z",R["x0"],R["z0"]+h,R["z1"]-h,1),("z",R["x1"],R["z0"]+h,R["z1"]-h,-1)):
            ops=[o for o in openings(ax,ln) if a-.1<o[0]<b+.1]; off=.05 if pad else .004
            for u0,u1 in between(ops,a,b,.4):                                  # grime creeping up from the floor
                x=u0
                while u1-x>.12: n=min(1.5,u1-x); stick(p,r.choice(GRIME),ax,ln,f,x+n/2,.45,n,.60,0,off); x+=n
            x=a
            while b-x>.12:
                n=min(1.7,b-x)
                if clear(ops,x+n/2,n,C-.32,.4): stick(p,r.choice(GRIME),ax,ln,f,x+n/2,C-.32,n,.44,180,off)
                x+=n
            for _ in range(int((b-a)*1.25)):
                k=r.choice(("dc_drip","dc_drip","dc_damp","dc_damp","dc_crack","dc_crack","dc_hole")); w=r.uniform(.5,1.3)*(1 if k!="dc_hole" else .55)
                if b-a<=w or pad and k=="dc_hole": continue
                u=r.uniform(a+w/2,b-w/2); z=C-.1-w/2 if k=="dc_drip" else r.uniform(1.45,2.35)
                if not clear(ops,u,w,z,w) or k=="dc_hole" and against(ax,ln,u): continue
                stick(p,k+(r.choice(("","2","3")) if k=="dc_drip" else r.choice(("","2"))),ax,ln,f,u,z,w,w,0 if k in("dc_drip","dc_hole") else r.choice((0,90,180,270)),off+r.uniform(0,.003))
    for R in H["rooms"]:
        x0,x1,y0,y1=R["x0"]+h,R["x1"]-h,R["z0"]+h,R["z1"]-h; wet=R["wall"]=="ward_white_tile"; bare=R["wall"]=="ward_padding"
        for cx,cy,sx,sy in((x0,y0,1,1),(x1,y0,-1,1),(x0,y1,1,-1),(x1,y1,-1,-1)):
            if r.random()<.62:
                g=r.uniform(.35,.8); t=C-.11; pts=[(cx,cy,t),(cx+sx*g,cy,t),(cx+sx*g*.45,cy+sy*g*.45,t-g*.62),(cx,cy+sy*g,t)]; [p.quad("dc_web",*(pts if o else pts[::-1])) for o in(0,1)]
                for o in(0,1):
                    for l in p.bm.faces[-1-o].loops: c=l.vert.co; i=min(range(4),key=lambda i:(Vector(pts[i])-c).length); l[p.uv].uv=((0,1),(1,1),(.9,.1),(0,0))[i]
        for _ in range(int((x1-x0)*(y1-y0)/3.4)):
            w=min(r.uniform(.7,1.7),x1-x0-.05,y1-y0-.05); roof_(p,r.choice(("dc_damp","dc_damp2","dc_crack","dc_crack2")),r.uniform(x0+w/2,x1-w/2),r.uniform(y0+w/2,y1-w/2),w,w,r.choice((0,90,180,270)))
        for _ in range(int((x1-x0)*(y1-y0)*(.25 if bare else .8))):              # paper and fallen plaster
            x,y=r.uniform(x0+.15,x1-.15),r.uniform(y0+.15,y1-.15); k=r.random()
            if k<.34 and not wet and not bare: floor_(p,"dc_paper",x,y,.21,.29,r.uniform(0,360),.0145+r.uniform(0,.003))
            else: s=r.uniform(.006,.032); p.box(r.choice(("plaster","plaster","old_wood","dark_wood")),(x,y,s*.3),(s*r.uniform(1,2.2),s,s*.55),(0,0,r.uniform(0,180)),bevel=.001)
        if wet:
            for _ in range(int((x1-x0)*(y1-y0)/4)): w=r.uniform(.5,1.2); floor_(p,r.choice(("dc_damp","dc_damp2")),r.uniform(x0+.4,x1-.4),r.uniform(y0+.4,y1-.4),w,w*r.uniform(.6,1),r.uniform(0,360),.006+r.uniform(0,.003))
        for ax,ln,a,b,f in(("y",y0,x0,x1,1),("y",y1,x0,x1,-1),("x",x0,y0,y1,1),("x",x1,y0,y1,-1)):        # dirt in the corners of the floor
            n=(b-a)/max(1,round((b-a)/1.3))
            for i in range(round((b-a)/n)):
                u0,u1=a+i*n,a+(i+1)*n; q=[(u0,ln,.0045),(u1,ln,.0045),(u1,ln+f*.5,.0045),(u0,ln+f*.5,.0045)] if ax=="y" else [(ln,u1,.005),(ln,u0,.005),(ln+f*.5,u0,.005),(ln+f*.5,u1,.005)]
                if f<0: q=[q[1],q[0],q[3],q[2]]
                p.quad("dc_grime",*q,uv=1)
    # pipes the length of the corridor, and a run that has come down
    for y,rad,mat in((6.5,.045,"rust"),(6.68,.028,"metal"),(8.52,.06,"enamel")):
        p.tube(mat,[(.1,y,C-.16),(23.9,y,C-.16)],rad,8)
        for i in range(12): p.box("black_metal",(1.0+i*2,y,C-.1),(.035,rad*2.4,.12),bevel=.003)
    p.tube("black_plastic",[(13.6,6.5,C-.2),(13.75,6.7,2.4),(13.9,6.9,2.05),(13.88,7.0,1.9)],.012,6); p.tube("black_plastic",[(13.6,6.5,C-.2),(13.5,6.62,2.5),(13.44,6.7,2.3)],.012,6)
    # ceiling tiles that have let go, and what they broke
    for x,y,a in((2.6,7.7,20),(17.6,7.4,-35),(7.6,2.0,12),(11.0,10.6,50)):
        p.box("ceiling",(x,y,.025),(.6,.6,.016),(r.uniform(-4,4),r.uniform(-4,4),a),bevel=.002)
        for i in range(14): s=r.uniform(.02,.09); p.box("plaster",(x+r.uniform(-.6,.6),y+r.uniform(-.5,.5),s*.2),(s*1.6,s,s*.4),(0,0,r.uniform(0,180)),bevel=.002)
    # radiators under windows
    def radiator(x,y,ax):
        for i in range(9):
            u=-.36+.09*i; c=(x+u,y,.42) if ax=="x" else (x,y+u,.42); p.box("rust" if i%4==1 else "enamel",c,(.065,.11,.52) if ax=="x" else (.11,.065,.52),bevel=.028)
        for z in(.2,.64): p.tube("enamel",[(x-.4,y,z),(x+.4,y,z)] if ax=="x" else [(x,y-.4,z),(x,y+.4,z)],.022,6)
        p.tube("rust",[(x+.42,y,.2),(x+.5,y,.2),(x+.5,y,0)] if ax=="x" else [(x,y+.42,.2),(x,y+.5,.2),(x,y+.5,0)],.018,6)
    radiator(4.5,14.82,"x"); radiator(1.8,.19,"x"); radiator(4.8,.19,"x"); radiator(23.81,11.9,"z"); radiator(22.45,14.82,"x"); radiator(13.7,.19,"x")
    # names on the doors, painted by somebody with a stencil and no patience
    for name,x,z,nrm in(("DAY ROOM",4.6,6.2,1),("RECORDS",8.0,6.2,1),("TREATMENT",16.0,6.2,1),("MORGUE",21.5,6.2,1),("WARD  B",2.0,8.8,-1),("WARD  B",7.0,8.8,-1),("WASHROOM",10.75,8.8,-1),("LINEN",13.5,8.8,-1),("SECLUSION 1",15.6,8.8,-1),("SECLUSION 2",17.9,8.8,-1),("BATHS",21.5,8.8,-1)):
        y=z+nrm*(h+.014); p.box("white_paint",(x,y,2.37),(.72,.016,.17),bevel=.004); text(p,"black_metal",name,.085,(x,y+nrm*.01,2.37),(0,nrm))
    p.box("white_paint",(12,6.2+h+.014,2.52),(1.5,.016,.2),bevel=.004); text(p,"black_metal","ADMISSIONS",.12,(12,6.2+h+.024,2.52),(0,1))
    text(p,"black_metal","VISITING  SUNDAYS  2 TO 4",.085,(14.5-h-.006,3.1,1.75),(-1,0))
    # writing that nobody painted over
    text(p,"blood","bed four is\nnot empty",.24,(h+.012,12.95,1.75),(1,0),"hand.ttf",-4)
    text(p,"blood","SHE COUNTS US",.2,(15.62,15-h-.062,1.72),(0,-1),"hand.ttf",3)
    text(p,"black_metal","no no no no no\n  no no no no\nno no no no no no",.085,(14.5+h+.062,12.4,1.25),(1,0),"hand.ttf",-2)
    stick(p,"dc_tally","z",19,-1,11.2,1.35,.8,.8,2,.06); stick(p,"dc_tally","z",19,-1,12.05,1.42,.7,.7,-4,.061); stick(p,"dc_scratch","z",16.75,1,12.6,1.3,1.0,1.0,0,.06); stick(p,"dc_scratch","x",15,-1,17.5,1.4,.8,.8,0,.06)
    stick(p,"dc_drawing0","x",15,-1,16.5,1.25,.3,.3,-5,.062); stick(p,"dc_drawing1","x",15,-1,16.15,1.5,.26,.26,6,.062)
    # dragged, and from where to where
    floor_(p,"dc_drag",8.0,7.6,.8,2.4,90,.013); floor_(p,"dc_drag",16.2,7.5,.75,2.3,82,.0145); floor_(p,"dc_drag",19.9,7.3,.7,2.2,100,.0155); floor_(p,"dc_drag",21.5,5.3,.72,2.0,6,.013); floor_(p,"dc_drag",4.55,11.0,.7,2.2,0,.013)
    stick(p,"dc_spatter","x",6.2,-1,18.4,1.4,1.0,1.0); stick(p,"dc_spatter","z",19,1,1.2,1.5,.9,.9); stick(p,"dc_spatter","x",15,-1,23.6,1.1,.8,.8)
    # the morgue's last customer, on the spare gurney
    sheeted(p,23.4,4.7,.885)
    for x,y in((21.75,3.4),(20.95,3.32)): floor_(p,"dc_damp",x,y,.7,.55,0,.8775)
    # a drip stand by the ward bed, its bag long dry
    for x,y in((1.5,13.2),(17.3,2.2)):
        for a in range(5): q=a*math.tau/5; p.tube("metal",[(x,y,.07),(x+.26*math.cos(q),y+.26*math.sin(q),.03)],.012,5); p.ball("black_plastic",(x+.27*math.cos(q),y+.27*math.sin(q),.028),.026)
        p.tube("metal",[(x,y,.05),(x,y,1.78)],.012,8); p.tube("metal",[(x-.13,y,1.78),(x+.13,y,1.78)],.008,6); p.box("sheet_cloth",(x+.12,y,1.62),(.09,.03,.17),bevel=.012); p.tube("glass",[(x+.12,y,1.53),(x+.15,y+.04,1.1),(x+.05,y+.02,.72),(x+.16,y-.02,.55)],.004,5)
    # admissions: the counter's ledger, a dead phone, and a wire rack of forms
    p.box("black_plastic",(9.82,3.3,.975),(.16,.22,.08),bevel=.03); p.tube("black_plastic",[(9.78,3.2,1.04),(9.78,3.4,1.04)],.028,8); p.tube("black_plastic",[(9.8,3.38,1.02),(9.6,3.55,.94),(9.72,3.66,.7),(9.82,3.5,.45)],.006,5)
    p.box("paper",(9.8,4.05,.94),(.3,.4,.012),(0,0,-8),bevel=.002)
    for i in range(3): p.box("black_metal",(6.5+h+.05,1.9,1.3+i*.22),(.09,.5,.012)); p.box("paper",(6.5+h+.055,1.9,1.34+i*.22),(.05,.42,.09),(0,-8,0),bevel=.002)
    return p
