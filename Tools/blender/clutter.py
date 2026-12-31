# What makes the place lived in: the barn and its hideout, the back yard, things left lying around the house, and the parts that move.
# Static sets are built in world coordinates and placed at the origin. Moving parts are built around the point they swing or turn on.
import math, random
from kit import *
from assets import load as A, merge
from real import Done
import house
C=HOUSE["ceiling"]; h=HOUSE["wall"]/2
def hg(x,y): return -.42 if (-4<x<18 and -12<y<14) else -.42+.35*math.sin(x*.21)*math.cos(y*.17)+.012*max(0,abs(x-7)-14)**1.6
BARN=(-20,-11,-3,10); BF=hg(-15.5,3.5)+.02                      # the barn's walls and the height of its floor
V=lambda *a:Vector(a)
def link(p,c,r=.028,turn=False,mat="rust"):
    """One link of a chain: a squashed ring standing up, every other one turned. A closed torus, so it shades cleanly."""
    across=V(0,1,0) if turn else V(1,0,0); up=V(0,0,1); n=across.cross(up); t=bmesh.new(); rings=[]
    for k in range(10):
        a=k/10*6.2832; q=V(*c)+across*math.cos(a)*r*.62+up*math.sin(a)*r; out=(across*math.cos(a)*r+up*math.sin(a)*r*.62).normalized()
        rings.append([t.verts.new(q+(out*math.cos(b)+n*math.sin(b))*.0048) for b in [j/5*6.2832 for j in range(5)]])
    for k in range(10):
        a,b=rings[k],rings[(k+1)%10]
        for j in range(5): t.faces.new((a[j],b[j],b[(j+1)%5],a[(j+1)%5]))
    bmesh.ops.recalc_face_normals(t,faces=t.faces); p._add(t,mat,Matrix(),0,True)
def chain(p,a,b,step=.047):
    a,b=V(*a),V(*b); n=max(1,int((b-a).length/step))
    for i in range(n+1): link(p,a.lerp(b,i/n),.028,i%2==1)
def scatter(p,r,x0,x1,y0,y1,z,n,mat="hay",l=.16):
    for _ in range(n):
        c=V(r.uniform(x0,x1),r.uniform(y0,y1),z+r.uniform(.002,.012)); a=r.uniform(0,6.3); d=V(math.cos(a),math.sin(a),r.uniform(-.03,.05))*l*r.uniform(.4,1); p.tube(mat,[c,c+d],.0022,3)
def bale(p,r,x,y,z,a=0):
    """A square bale: two cords and loose ends."""
    c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); p.box("hay",(x,y,z+.21),(.95,.48,.42),(0,0,a),bevel=.05)
    for u in(-.24,.24): p.box("canvas",(x+u*c,y+u*s,z+.21),(.012,.492,.432),(0,0,a),bevel=.004)
    for _ in range(46):
        u,v,w=r.uniform(-.47,.47),r.choice((-.24,.24)),r.uniform(.03,.4); o=V(x+u*c-v*s,y+u*s+v*c,z+w); p.tube("hay",[o,o+V(r.uniform(-.06,.06),r.uniform(-.06,.06),r.uniform(-.04,.08))],.002,3)
def decal(p,mat,face,x,y,z,w,hh,rot=0):
    """A picture flat on a wall that looks along face: +x,-x,+y,-y."""
    ax="x" if face[1]=="y" else "z"; f=1 if face[0]=="+" else -1; line=(y if ax=="x" else x)-f*house.W/2; house.stick(p,mat,ax,line,f,x if ax=="x" else y,z,w,hh,rot,0)

# ---------------------------------------------------------------- the barn
def barnstuff():
    p=Part("barnstuff"); r=random.Random(41); x0,x1,y0,y1=BARN; z=BF
    for y in(-.5,3.5,7.5): p.box("grey_wood",(-15.5,y,z+3.34),(8.9,.16,.2),bevel=.01)
    for x in(-17.75,-13.25):
        for y in(-.5,3.5,7.5): p.box("grey_wood",(x,y,z+1.68),(.17,.17,3.35),bevel=.012); [p.box("grey_wood",(x+s*.28,y,z+3.05),(.66,.09,.09),(0,s*42,0)) for s in(-1,1)]
    # the north end is boarded up: what is behind the bales stays hidden from the fields
    for i in range(16): p.box("barn_wood",(-17.0+.2*i,y1,z+1.76),(.193,.06,3.56),(0,0,r.uniform(-1,1)),bevel=.004)
    for h_ in(.5,2.6): p.box("grey_wood",(-15.5,y1-.07,z+h_),(3.3,.07,.14),bevel=.008)
    # three stalls down the west side
    for y in(.8,3.5,6.2):
        for k in range(4): p.box("barn_wood",(-18.85,y,z+.22+.31*k),(2.1,.055,.24),(0,r.uniform(-1.2,1.2),0),bevel=.006)
        p.box("grey_wood",(-17.77,y,z+.72),(.12,.12,1.45),bevel=.01)
    for y in(-.9,2.1,4.9):
        p.box("old_wood",(-19.66,y,z+.55),(.42,1.0,.04)); p.box("old_wood",(-19.46,y,z+.66),(.03,1.0,.2),(0,18,0)); scatter(p,r,-19.85,-19.5,y-.45,y+.45,z+.58,60)
    # bales: a wall of them at the back with a gap someone could squeeze through
    for i in range(6):
        for k in range(3):
            if i==3 or (i,k) in((5,2),(0,2),(4,2)): continue
            bale(p,r,-19.35+i*1.0+r.uniform(-.04,.04),7.95+r.uniform(-.05,.05),z+.425*k,r.uniform(-5,5))
    for x,y,k,a in((-11.6,6.0,0,88),(-11.6,6.55,0,92),(-11.62,6.28,1,90),(-18.9,2.2,0,24),(-12.1,-2.2,0,12),(-11.55,-2.25,0,80)): bale(p,r,x,y,z+.425*k,a)
    scatter(p,r,-19.6,-11.4,-2.6,9.6,z,900); scatter(p,r,-19,-16,7.0,8.9,z,200)
    # behind the bales, somebody lived for a while
    p.box("fabric_dark",(-18.6,9.35,z+.07),(1.75,.82,.12),(0,0,3),bevel=.05); p.box("fabric_cream",(-19.25,9.35,z+.17),(.36,.6,.11),(0,0,9),bevel=.05)
    p.sheet("fabric_red",lambda u,v:(-18.95+u*1.25+.03*math.sin(v*9),8.98+v*.72,z+.155+.025*math.sin(u*11+v*4)*math.sin(v*7)),24,14)
    for x,y,n in((-17.45,9.55,1),(-17.3,9.4,1),(-17.55,9.3,0),(-17.2,9.62,0)): p.lathe("wax",(x,y,z),[(.05,0),(.04,.008),(.019,.012),(.018,.05+.07*n),(.012,.06+.07*n),(0,.055+.07*n)],10)
    p.box("old_wood",(-16.6,9.62,z+.34),(.62,.4,.05)); [p.box("old_wood",(-16.6+a,9.62+b,z+.16),(.05,.05,.32)) for a in(-.26,.26) for b in(-.15,.15)]
    for x,y,a in((-16.75,9.6,14),(-16.45,9.66,-21),(-17.9,9.05,70)): p.box("paper",(x,y,z+(.37 if y>9.3 else .008)),(.21,.29,.004),(0,0,a),bevel=0)
    decal(p,"dc_tally","-y",-18.3,9.94,z+1.05,.9,.9); decal(p,"dc_tally","-y",-17.45,9.94,z+.95,.6,.6,6); decal(p,"dc_scratch","+x",-19.94,9.1,z+1.0,.9,.9)
    decal(p,"dc_drawing0","-y",-16.75,9.94,z+1.15,.34,.34,-5); decal(p,"dc_drawing0","-y",-16.28,9.94,z+1.02,.3,.3,7); decal(p,"dc_drawing1","-y",-15.85,9.94,z+1.2,.3,.3,-2)
    decal(p,"dc_spatter","-x",-11.06,4.6,z+1.2,1.0,1.0); p.quad("dc_drag",*[(x,y,z+.012) for x,y in((-15.4,1.0),(-14.7,1.0),(-14.7,7.2),(-15.4,7.2))],uv=1)
    # the workbench
    p.box("old_wood",(-11.45,1.5,z+.88),(.72,2.3,.07),bevel=.008,uv="swap"); [p.box("grey_wood",(-11.45+a,1.5+b,z+.43),(.08,.08,.86)) for a in(-.3,.3) for b in(-1.05,1.05)]; p.box("old_wood",(-11.45,1.5,z+.25),(.66,2.2,.03))
    for i in range(3): p.box("old_wood",(-11.1,1.5,z+1.35+.22*i),(.03,2.2,.14))
    # hooks, a saw blade and a scythe on the wall
    for y,L in((3.0,.34),(3.25,.5),(3.5,.28)): p.box("black_metal",(-11.085,y,z+1.75),(.05,.02,.02)); p.tube("rust",[(-11.12,y,z+1.75),(-11.12,y,z+1.75-L),(-11.14,y,z+1.75-L-.05),(-11.17,y,z+1.75-L-.02)],.009,5)
    p.tube("grey_wood",[(-11.14,4.4,z+.35),(-11.12,4.55,z+1.3),(-11.13,4.72,z+1.95)],.02,6); p.tube("rust",[(-11.13,4.72,z+1.95),(-11.13,4.35,z+2.05),(-11.13,3.95,z+1.98),(-11.13,3.72,z+1.8)],.016,4,.002)
    for y,a in((5.0,-9),(5.35,6)):        # pitchforks leaning
        top=V(-11.14,y+a*.004,z+1.62); foot=V(-11.5,y,z+.02); d=(top-foot).normalized(); p.tube("grey_wood",[foot+d*.34,top],.017,7); p.tube("black_metal",[foot+d*.34+V(0,-.11,0),foot+d*.34+V(0,.11,0)],.012,5)
        for s in(-.11,0,.11): p.tube("black_metal",[foot+d*.34+V(0,s,0),foot+d*.02+V(0,s,0)],.008,5,.002)
    p.tube("canvas",[(-13.25,7.5,z+3.2),(-13.3,7.42,z+2.2),(-13.27,7.4,z+1.5)],.011,5)
    for y in(8.3,8.9): p.lathe("rust",(-11.5,y,z),[(.17,0),(.18,.03),(.18,.42),(.13,.5),(.085,.55),(.085,.62),(.1,.63),(0,.64)],18)
    for x,y in((-12.25,9.45),(-11.6,9.55)): p.ball("canvas",(x,y,z+.27),.3,(1,.85,1.05)); p.cyl("canvas",(x,y,z+.62),.07,.1); p.cyl("leather",(x,y,z+.59),.075,.025)
    T=[p,A("bench_vice_01",loc=(-11.5,2.45,z+.915),rot=90,size=512),A("cross_pein_hammer",loc=(-11.4,1.9,z+.915),tilt=(90,0),rot=35,size=512),A("handsaw_wood",loc=(-11.45,1.2,z+.915),tilt=(0,90),rot=8,size=512),
       A("crowbar_01",loc=(-11.3,.75,z+.915),tilt=(0,90),rot=60,size=512),A("vintage_oil_lamp",loc=(-11.3,.55,z+.915),scale=.7,drop=["flame"],tris=4000),A("sledgehammer_01",loc=(-11.3,-.45,z),tilt=(0,7),rot=90,size=512),
       A("metal_toolbox",loc=(-11.45,1.6,z+.265),rot=80,tris=4000),A("metal_jerrycan",loc=(-11.45,.8,z+.265),rot=95,tris=3000),A("wooden_crate_02",loc=(-12.35,7.05,z),rot=20,size=512,tris=3000),
       A("wooden_crate_01",loc=(-19.45,5.0,z),rot=92,size=512,tris=4000),A("Barrel_01",loc=(-19.5,-2.45,z),rot=30),A("Barrel_01",loc=(-18.85,-2.55,z),rot=110),A("old_tyre",loc=(-19.82,-1.1,z),tilt=(0,8),rot=90),
       A("rubber_duck_toy",loc=(-17.8,9.15,z+.135),scale=.45,rot=140),A("book_encyclopedia_set_01",loc=(-16.55,9.66,z+.365),rot=170,scale=.7,tris=1600),A("russian_food_cans_01",loc=(-17.0,9.65,z),rot=40),A("old_gas_mask",loc=(-18.05,9.9,z+1.6),tris=5000,size=512,feet="top")]
    return Done(merge("barnstuff",*T))

# ---------------------------------------------------------------- outside
def yard():
    p=Part("yard"); r=random.Random(43)
    # wind pump tower (its wheel is separate)
    wx,wy=WIND; g=hg(wx,wy); H=6.4
    leg=lambda sx,sy,t:V(wx+sx*(1.05-.85*t),wy+sy*(1.05-.85*t),g+H*t)
    for sx in(-1,1):
        for sy in(-1,1): p.tube("rust",[leg(sx,sy,-.02),leg(sx,sy,1)],.04,6)
    for k in range(4):
        a,b=k*.25,(k+1)*.25
        for s,t in(((-1,-1),(1,-1)),((1,-1),(1,1)),((1,1),(-1,1)),((-1,1),(-1,-1))): p.tube("rust",[leg(*s,a),leg(*t,b)],.014,4); p.tube("rust",[leg(*t,a),leg(*s,b)],.014,4); p.tube("rust",[leg(*s,b),leg(*t,b)],.022,4)
    p.box("grey_wood",(wx,wy,g+H+.02),(.55,.55,.05)); p.box("rust",(wx,wy-.02,g+H+.2),(.2,.5,.2),bevel=.03); p.tube("rust",[(wx,wy,g+H+.2),(wx,wy+1.3,g+H+.2)],.02,6); p.box("tin_roof",(wx,wy+1.55,g+H+.22),(.03,.75,.55),bevel=.004)
    p.tube("black_metal",[(wx,wy,g),(wx,wy,g+H)],.012,4); p.lathe("rust",(wx+1.5,wy-.4,g),[(.62,0),(.66,.45),(.68,.48),(.62,.48),(.58,.06),(0,.05)],28)
    # a well
    wx,wy=18.4,-2.3; g=hg(wx,wy)
    p.lathe("brick",(wx,wy,g-.1),[(.78,0),(.78,.95),(.82,.97),(.82,1.04),(.58,1.04),(.56,.2),(0,.12)],26); p.cyl("mouth",(wx,wy,g+.55),.57,.01,n=26)
    for s in(-1,1): p.box("grey_wood",(wx+s*.72,wy,g+1.35),(.11,.11,2.2),bevel=.012); p.box("tin_roof",(wx,wy+s*.34,g+2.52),(1.85,.8,.03),(-s*30,0,0),bevel=0)
    p.cyl("grey_wood",(wx,wy,g+1.95),.075,1.34,(0,90,0),n=14); p.tube("black_metal",[(wx+.68,wy,g+1.95),(wx+.86,wy,g+1.95),(wx+.86,wy,g+1.75),(wx+.98,wy,g+1.75)],.014,5); p.tube("canvas",[(wx+.1,wy-.08,g+1.95),(wx+.1,wy-.08,g+1.4)],.01,5)
    # behind the house: three crosses, and a fourth grave that is still open
    def mound(x,y,a,b,hh,mat="field"):
        p.sheet(mat,lambda u,v:(x+(u-.5)*a,y+(v-.5)*b,hg(x,y)+.015+hh*max(0,math.sin(math.pi*u))**.6*max(0,math.sin(math.pi*v))**.6*(1+.18*math.sin(u*17+v*11))),14,18,two=False)
    for x,y,s,tl in((-1.9,16.0,1.0,4),(-.6,16.2,1.0,-7),(.55,15.7,.62,11)):
        g=hg(x,y); p.box("grey_wood",(x,y,g+.42*s),(.085*s,.05,.95*s),(0,tl,0),bevel=.008); p.box("grey_wood",(x+math.sin(math.radians(tl))*.2*s,y-.028,g+.62*s),(.46*s,.035,.08*s),(0,tl+r.uniform(-4,4),0),bevel=.006); mound(x,y-.95*s,.72*s,1.6*s,.13*s)
        for _ in range(9): o=V(x+r.uniform(-.25,.25),y-r.uniform(.15,.5),g+.12*s); p.tube("grass_dry",[o,o+V(r.uniform(-.14,.14),r.uniform(-.1,.1),r.uniform(.0,.09))],.003,3); p.ball("leather",o+V(0,0,.09*s),.012)
    g=hg(1.9,15.2); p.quad("mouth",*[(x,y,g+.012) for x,y in((1.5,14.3),(2.35,14.3),(2.35,16.15),(1.5,16.15))])
    for x,y,a,b in((1.46,15.22,.09,1.9),(2.39,15.22,.09,1.9),(1.92,14.27,.95,.09),(1.92,16.18,.95,.09)): mound(x,y,a*2.2,b*1.12,.075)
    mound(3.05,15.3,1.15,1.9,.46); p.box("grey_wood",(1.9,16.45,g+.02),(.09,.95,.05),(0,0,78),bevel=.008)
    # the dog's house; no dog
    dx,dy=12.7,-1.9; g=hg(dx,dy)
    for a,b,c,d in((-.45,0,.04,1.0),(.45,0,.04,1.0),(0,.48,.94,.04)): p.box("barn_wood",(dx+a,dy+b,g+.34),(c,d,.68),bevel=.006)
    for s in(-1,1): p.box("barn_wood",(dx+s*.32,dy-.48,g+.34),(.3,.04,.68)); p.box("tin_roof",(dx+s*.27,dy,g+.83),(.66,1.18,.025),(0,s*33,0),bevel=0)
    p.box("barn_wood",(dx,dy-.48,g+.62),(.36,.04,.13)); p.quad("mouth",*[(x,dy+.2,z) for x,z in((dx-.4,g+.01),(dx+.4,g+.01),(dx+.4,g+.68),(dx-.4,g+.68))])
    p.cyl("grey_wood",(13.7,-2.6,g+.2),.045,.42,n=8); last=V(13.7,-2.6,g+.12)
    for q in((13.45,-2.95,g+.02),(12.9,-3.1,g+.02),(12.55,-2.8,g+.02),(12.6,-2.5,g+.02)): chain(p,last,q); last=V(*q)
    p.lathe("leather",(12.6,-2.45,g+.02),[(.07,0),(.075,.035),(.06,.035),(.055,0)],14); p.lathe("enamel",(11.8,-2.55,g),[(.09,0),(.13,.06),(.115,.06),(.085,.015),(0,.012)],18)
    # split wood against the east wall
    g=hg(14.5,6)
    for k in range(4):
        for i in range(12-k): p.cyl("bark",(14.55,4.6+i*.21+k*.1,g+.1+k*.18),.098+r.uniform(-.012,.008),.62+r.uniform(-.06,.05),(0,90,r.uniform(-4,4)),n=9,bevel=.008)
    p.cyl("bark",(15.6,8.2,g+.24),.27,.5,n=14,bevel=.02)
    for _ in range(40): x,y=15.6+r.gauss(0,.45),8.2+r.gauss(0,.45); p.box(r.choice(("old_wood","bark")),(x,y,hg(x,y)+.02),(r.uniform(.04,.16),.025,.015),(0,0,r.uniform(0,180)),bevel=.001)
    # left on the porch
    for i,(x,y) in enumerate(((4.15,-.3),(4.3,-.38),(4.22,-.55),(8.25,-.28))): p.lathe("glass",(x,y,-.004),[(.036,0),(.04,.02),(.04,.15),(.015,.2),(.014,.25),(.017,.255)],12)
    p.box("leather",(7.0,-.62,.004),(.72,.42,.012),(0,0,2),bevel=.004)
    gx,gy=15.6,8.2; T=[p,A("wooden_axe",loc=(gx,gy,hg(gx,gy)+.48),tilt=(158,0),rot=25),A("wooden_broom",loc=(5.0,-.2,-.005),tilt=(8,0),size=512,tris=4000),A("rubber_boots",parts=["dirt"],loc=(7.95,-.3,-.005),rot=20,scale=.9,tris=4000),
       A("wooden_bucket_01",loc=(18.55,-2.4,hg(18.4,-2.3)+1.02),size=512),A("wooden_bucket_01",loc=(17.45,-1.7,hg(17.45,-1.7)),rot=70,size=512),A("wooden_crate_02",loc=(4.55,-.42,-.005),rot=-8,size=512,tris=3000),
       A("rusted_spade_01",loc=(3.55,15.0,hg(3.55,15)+.12),tilt=(-9,4),rot=60,tris=3000),A("metal_trash_can",loc=(-.65,9.6,hg(-.65,9.6)),rot=20,size=512,tris=5000)]
    return Done(merge("yard",*T))
WIND=(-7.4,14.6)

# ---------------------------------------------------------------- indoors
def indoor():
    p=Part("clutter"); r=random.Random(47)
    def can(x,y,z,lying=False,a=0):
        if lying: p.cyl("rust",(x,y,z+.038),.038,.105,(90,0,a),n=14)
        else: p.cyl("rust",(x,y,z+.053),.038,.105,n=14); p.cyl("metal",(x,y,z+.107),.033,.004,n=14)
    def shards(x,y,n,mat="enamel",z=.006):
        for _ in range(n): o=V(x+r.gauss(0,.17),y+r.gauss(0,.17),z+r.uniform(0,.006)); a=r.uniform(0,6.3); s=r.uniform(.018,.07); p.quad(mat,o,o+V(math.cos(a),math.sin(a),0)*s,o+V(math.cos(a+1.3),math.sin(a+1.3),.12)*s*.8,o+V(math.cos(a+2.6),math.sin(a+2.6),0)*s*.5)
    def heap(x,y,w,d,hh,mat,seed):
        q=random.Random(seed); a,b,c=q.uniform(5,9),q.uniform(6,11),q.uniform(0,6)
        p.sheet(mat,lambda u,v:(x+(u-.5)*w*(1+.16*math.sin(v*a+c)),y+(v-.5)*d*(1+.16*math.sin(u*b+c)),.015+hh*(math.sin(math.pi*u)*math.sin(math.pi*v))**.6*(1+.5*math.sin(u*a+v*b)*math.sin(u*3-v*7))),22,18,two=False)
    def paper(x,y,n,spread=.3,z=.018):
        for _ in range(n): p.box("paper",(x+r.gauss(0,spread),y+r.gauss(0,spread),z+r.uniform(0,.004)),(.16,.11,.0016),(0,0,r.uniform(0,180)),bevel=0)
    # hall: post nobody opened, a case packed and left by the door, a telephone off its hook
    paper(7.05,.45,16,.22); p.tube("black_plastic",[(6.1,3.72,1.36),(6.16,3.66,1.05),(6.19,3.74,.72),(6.2,3.9,.38),(6.24,4.04,.24)],.006,5); p.cyl("black_plastic",(6.25,4.06,.22),.024,.17,(62,0,30),n=10)
    decal(p,"dc_scratch","-x",7.92,3.4,.55,.7,.5,4)
    # living room
    for x,y in((.95,3.55),(1.05,4.6),(.82,3.9),(1.2,3.75),(.8,4.4)): p.box("brick",(x,y,.028),(r.uniform(.09,.22),.09,.055),(0,0,r.uniform(0,180)),bevel=.006)
    shards(1.15,4.0,14,"brick"); shards(4.4,1.7,26,"glass"); paper(2.2,3.3,7,.35); paper(4.6,2.9,4,.2)
    for x,y,a in((2.45,1.05,8),(3.45,1.1,-14)): p.box("paper",(x,y,.575),(.29,.2,.004),(0,0,a),bevel=0)
    # kitchen: a meal that stopped in the middle
    for x,y in((3.25,7.95),(4.15,8.45),(3.3,8.5)): p.lathe("enamel",(x,y,.752),[(0,0),(.07,.003),(.115,.018),(.11,.021),(0,.008)],20)
    for x,y in((3.55,7.88),(4.05,8.3),(3.05,8.3)): p.lathe("glass",(x,y,.752),[(.03,0),(.035,.1),(.031,.1),(.027,.01),(0,.01)],12)
    p.lathe("glass",(2.55,8.7,.04),[(.036,0),(.04,.02),(.04,.15),(.015,.2),(.014,.25)],12,(90,0,37)); p.quad("dc_damp",*[(x,y,.009) for x,y in((2.05,8.25),(2.75,8.25),(2.75,8.95),(2.05,8.95))],uv=1)
    for x,y,a in((1.05,7.3,20),(1.3,7.75,115),(.95,8.15,75),(1.65,7.55,160)): can(x,y,.01,True,a)
    for x,y in((.2,6.1),(.22,6.21),(.18,6.33)): can(x,y,.945)
    shards(1.3,8.35,34)
    p.tube("black_metal",[(.11,6.0,1.86),(.11,7.75,1.86)],.011,8); [p.tube("black_metal",[(.085,y,1.86),(.11,y,1.86)],.008,5) for y in(6.0,7.75)]
    for y,L,rr in((6.2,.1,.11),(6.55,.14,.085),(6.9,.08,.13),(7.25,.16,.07)): p.tube("black_metal",[(.11,y,1.87),(.11,y,1.86-L)],.005,4); p.cyl("brass" if y!=6.9 else "black_metal",(.135,y,1.86-L-rr),rr,.045,(0,90,0),n=24,bevel=.01); p.box("black_metal",(.135,y,1.86-L+.0),(.014,.03,.09),bevel=.003)
    # bedroom: clothes half out of the wardrobe, a bag never finished
    heap(9.35,3.45,.95,.62,.11,"fabric_cream",3); heap(10.1,3.25,.55,.5,.07,"fabric_dark",4); heap(11.55,.75,.6,.5,.06,"fabric_red",5)
    for x,y,a in((11.6,2.75,70),(11.45,2.95,100)): p.box("leather",(x,y,.04),(.1,.26,.065),(0,0,a),bevel=.03); p.box("leather",(x,y,.09),(.095,.11,.08),(0,0,a),bevel=.025)
    paper(10.6,1.2,5,.3)
    # bathroom
    heap(9.9,4.95,.5,.42,.07,"fabric_cream",6); shards(9.05,5.35,20,"mirror"); p.quad("dc_damp",*[(x,y,.009) for x,y in((9.1,4.95),(9.95,4.95),(9.95,5.8),(9.1,5.8))],uv=1)
    for x,z in((8.95,1.0),(9.03,1.0)): p.cyl("paper",(x,4.66,.935),.006,.16,(0,90,70),n=6)
    # utility: what's on the shelves and under them
    for x,y,z in((11.9,6.75,.45),(12.0,6.75,.45),(12.1,6.72,.45),(12.45,6.78,.905),(12.55,6.74,.905),(11.85,6.76,1.36),(12.2,6.78,1.36)): can(x,y,z)
    heap(13.0,6.3,.42,.36,.07,"canvas",7)
    # nursery: toys where they fell
    for x,y,m,a in((11.2,9.6,"red_plastic",10),(11.45,9.85,"yellow_plastic",37),(11.32,9.35,"blue_paint",72),(12.3,9.0,"red_plastic",20),(10.2,8.9,"yellow_plastic",55),(9.6,9.8,"blue_paint",5),(11.0,10.3,"wax",44)): p.box(m,(x,y,.047),(.075,.075,.075),(0,0,a),bevel=.008)
    p.ball("red_plastic",(10.55,10.45,.105),.095)
    for x,y,a,k in((10.7,9.2,24,0),(11.9,8.55,-40,1),(9.3,8.3,75,3)): house.floor_(p,f"dc_drawing{k%2}",x,y,.3,.3,a,.018);
    decal(p,"dc_drawing0","-y",12.0,10.92,.62,.26,.26,9)
    # mousetraps say the rats were already a problem
    T=[p,A("mousetrap",loc=(5.75,6.4,.01),rot=80,size=512,tris=1500),A("mousetrap",loc=(11.3,6.75,.01),rot=200,size=512,tris=1500),
       A("vintage_telephone_wall_clock",loc=(6.17,3.9,1.28),rot=-90,size=512,tris=5000),
       A("vintage_suitcase",parts=["01_"],loc=(6.3,.42,0),rot=96,scale=.85,tris=4000),A("rubber_boots",parts=["dirt"],loc=(7.72,.95,0),rot=-70,scale=.9,tris=4000),
       A("hanging_picture_frame_01",loc=(5.9,3.55,1.15),rot=90,size=512,feet=True),A("hanging_picture_frame_02",loc=(11.25,4.395,1.42),rot=180,size=512),A("hanging_picture_frame_03",loc=(6.105,10.0,1.3),rot=-90,size=512,tris=4000),
       A("wall_clock",loc=(5.89,6.6,1.75),rot=90,size=512),
       A("wooden_bucket_01",loc=(9.55,4.82,0),rot=15,size=512),A("old_gas_mask",loc=(13.86,5.9,1.75),rot=90,tris=5000,size=512,feet="top"),A("wooden_broom",loc=(11.2,6.75,0),tilt=(-6,0),size=512,tris=3000),
       A("russian_food_cans_01",loc=(12.35,6.76,.45),rot=10),A("cleaner_tin_01",loc=(11.95,6.75,.905)),A("bleach_bottle",loc=(12.15,6.75,.905),tris=1500),A("plastic_crate_01",loc=(12.3,6.75,.02),scale=.9,tris=3000),
       A("WoodenChair_01",loc=(2.0,10.6,.03),scale=.43,tilt=(0,88),rot=14,size=512,tris=5000),A("brass_pot_01",loc=(.33,9.52,.93),scale=.75,size=512)]
    return Done(merge("clutter",*T))

# ---------------------------------------------------------------- things with their own place
def shelves(): o=A("steel_frame_shelves_01",scale=.085,size=512); return Done(o)
def spinwheel(): return Done(A("spinning_wheel_01",size=1024,tris=12000))
def radiostand(): return Done(merge("radiostand",A("wooden_stool_01",size=512,tris=4000),A("vintage_radio_transceiver",loc=(0,0,.44),scale=.85,size=512,tris=9000)))
def rat(): return Done(A("street_rat",scale=1.6,size=512,tris=3500))

# ---------------------------------------------------------------- things that move
def tyreswing():
    p=Part("tyreswing"); p.tube("canvas",[(0,0,.03),(.015,0,-1.4),(0,0,-2.8)],.015,6); link(p,(0,0,-2.79),.04)
    return Done(merge("tyreswing",p,A("old_tyre",loc=(.03,0,-3.37),rot=25)))
def linen():
    p=Part("linen"); zz=0.0
    p.sheet("gown",lambda u,v:(-.75+u*1.5,(.04+.09*v)*math.sin(u*8+v*2.2)+.1*v*v,zz-v*1.55-.02*v*math.sin(u*13)),26,20)
    for u in(.08,.5,.92): p.box("old_wood",(-.75+u*1.5,(.04)*math.sin(u*8),.0),(.022,.03,.085),bevel=.004)
    return p
def barndoor():
    """The loose half of the barn doors, hinged at the origin."""
    p=Part("barndoor")
    for i in range(8): p.box("barn_wood",(-(.1+.2*i),0,1.75),(.19,.05,3.4),bevel=.004)
    for z in(.45,3.05): p.box("black_metal",(-.55,-.035,z),(1.1,.012,.09),bevel=.003)
    p.tube("white_paint",[(0,-.04,.2),(-1.55,-.04,3.3)],.05,4); p.box("black_metal",(-1.45,-.04,1.3),(.05,.03,.26),bevel=.006)
    return p
def porchswing():
    """Hangs from the porch roof; origin is on the line the hooks turn about."""
    p=Part("porchswing"); D=2.2
    for i in range(5): p.box("white_paint",(0,-.2+.1*i,-D),(1.3,.085,.03),bevel=.006)
    for k in range(3): p.box("white_paint",(0,.27+.02*k,-D+.16+.14*k),(1.3,.028,.1),(-10,0,0),bevel=.006)
    for s in(-1,1):
        p.box("white_paint",(s*.66,.05,-D+.21),(.07,.55,.035),bevel=.008); [p.box("white_paint",(s*.66,y,-D+.09),(.04,.04,.24),bevel=.006) for y in(-.19,.3)]
        for y in(-.19,.29): chain(p,(s*.66,y,-D+.22),(s*.66,y*.2,-D+1.1))
        chain(p,(s*.66,.01,-D+1.12),(s*.66,0,0)); link(p,(s*.66,0,0),.04,False,"black_metal")
    return p
def porchlamp():
    """A lantern on an iron bracket; origin where the bracket meets the wall."""
    p=Part("porchlamp"); p.box("black_metal",(0,-.012,0),(.09,.02,.26),bevel=.004); p.tube("black_metal",[(0,0,.08),(0,-.1,.16),(0,-.2,.13),(0,-.22,.08)],.01,6); p.tube("black_metal",[(0,0,-.09),(0,-.13,.06),(0,-.19,.13)],.006,5)
    return Done(merge("porchlamp",p,A("Lantern_01",loc=(0,-.22,-.21),size=512,tris=6000)))
def barnlantern():
    p=Part("barnlantern"); chain(p,(0,0,0),(0,0,-.95)); return Done(merge("barnlantern",p,A("Lantern_01",loc=(0,0,-1.36),scale=1.45,size=512,tris=6000)))
def hookchain():
    p=Part("hookchain"); chain(p,(0,0,0),(0,0,-1.05)); p.tube("rust",[(0,0,-1.07),(0,0,-1.2),(.035,0,-1.28),(.09,0,-1.25),(.095,0,-1.17)],.011,6,.003); return p
def rotor():
    """The wind pump's wheel, turning about its own depth axis."""
    p=Part("rotor"); n=15
    for k in range(n):
        a=k/n*6.2832; d=V(math.cos(a),0,math.sin(a)); s=V(-math.sin(a),0,math.cos(a)); q=[d*.32+s*.035,d*1.28+s*.19+V(0,.09,0),d*1.28-s*.07-V(0,.03,0),d*.32-s*.03]; p.quad("tin_roof",*q); p.quad("tin_roof",*q[::-1])
    for rr in(.5,1.12): p.tube("rust",[V(math.cos(a)*rr,0,math.sin(a)*rr) for a in [k/30*6.2832 for k in range(31)]],.012,4)
    for k in range(5): a=k/5*6.2832; p.tube("rust",[(0,0,0),(math.cos(a)*1.14,0,math.sin(a)*1.14)],.014,4)
    p.cyl("rust",(0,0,0),.11,.2,(90,0,0),n=16); return p
def curtain():
    """One panel, a metre wide, hanging from its top edge. The game stretches it to fit each window."""
    p=Part("curtain"); p.sheet("fabric_cream",lambda u,v:((u-.5)*(1-.15*math.sin(v*3)),.03*math.sin(u*34)*(.5+.5*v),-v*(1.62+.05*math.sin(u*7))),34,10); return p
def mobile():
    """Turns slowly over the crib; origin where it hangs from."""
    p=Part("mobile"); p.tube("metal",[(0,0,0),(0,0,-.2)],.004,4)
    for a in(0,1.571):
        d=V(math.cos(a),math.sin(a),0)*.17; p.tube("metal",[V(0,0,-.2)-d,V(0,0,-.2)+d],.004,4)
        for i,s in enumerate((-1,1)):
            q=V(0,0,-.2)+d*s; p.tube("paper",[q,q-V(0,0,.13+.03*i)],.0012,3); c=q-V(0,0,.15+.03*i); p.quad("wax",c+V(0,0,.033),c+V(.025,0,0),c-V(0,0,.033),c-V(.025,0,0)); p.quad("wax",c-V(.025,0,0),c-V(0,0,.033),c+V(.025,0,0),c+V(0,0,.033))
    return p

ALL=dict(barnstuff=barnstuff,yard=yard,clutter=indoor,shelves=shelves,spinwheel=spinwheel,radiostand=radiostand,rat=rat,tyreswing=tyreswing,linen=linen,barndoor=barndoor,porchswing=porchswing,porchlamp=porchlamp,barnlantern=barnlantern,hookchain=hookchain,rotor=rotor,curtain=curtain,mobile=mobile)
