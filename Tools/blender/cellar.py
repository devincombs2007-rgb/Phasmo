# The cellar under the yard behind the farmhouse, and what was done down there. Layout and candle positions come from
# house.json (Tools/make_house.py). Blender coordinates are Unity x, z, y: "y" below is north, "z" is up.
import random, bmesh; from assets import *; from real import Done; import house
A=load; H=HOUSE; W=H["wall"]; DH=H["doorHeight"]; h=W/2
ROOMS={r["name"]:r for r in H["rooms"] if r.get("below")}; ST=ROOMS["Cellar Stairs"]; LOW=ROOMS["Cellar"]["y"]; DEEP=ROOMS["Cellar"]["height"]; TOP=LOW+DEEP
RX,RY=H["ritualX"],H["ritualZ"]
def floor_at(y): t=min(1,max(0,(y-ST["ra"])/(ST["rb"]-ST["ra"]))); return ST["y"]+(ST["y1"]-ST["y"])*t
for n,src,m,col in(("cellar_stone","mossy_brick",1.5,(.66,.62,.56)),("cellar_earth","dirt",2.0,(.50,.43,.37)),("cellar_planks","weathered_planks",1.5,(.50,.45,.40))):
    if n not in MATS: surface(n,src,m,1024,col)
for n,d in(("coal",dict(tex="",meters=1,metal=0,color=[.075,.072,.078],smooth=.46)),("cellar_cloth",dict(tex="fabric_dark",meters=.45,metal=0,color=[.17,.14,.15],own=1)),("sacking",dict(tex="fabric_cream",meters=.5,metal=0,color=[.46,.36,.24],own=1))):
    if n not in MATS: MATS[n]=ADDED[n]=d
# ---- the stone, earth and timber you walk into (this model collides)
def gaps(axis,line,a,b):
    return [(u,wd,(DH if not arch else {"Stair Arch":2.12,"Crawlway":1.92}.get(nm,2.2))) for nm,u,wd,arch in sorted(((d["name"],d["x"] if axis=="x" else d["z"],d["width"],d["arch"]) for d in H["doors"] if d["axis"]==axis and abs((d["z"] if axis=="x" else d["x"])-line)<.01),key=lambda q:q[1]) if a<u<b]
def wall(p,axis,line,a,b,face,z0,z1):
    """One face of a cellar wall from z0 to z1, with its door holes. a..b is the room's whole side."""
    at=line+face*h; P=lambda u,z:(u,at,z) if axis=="x" else (at,u,z); flip=(face>0)==(axis=="x")
    def q(u0,u1,v0,v1):
        if u1-u0>.002 and v1-v0>.002: c=[P(u0,v0),P(u1,v0),P(u1,v1),P(u0,v1)]; p.quad("cellar_stone",*(c[::-1] if flip else c))
    x=a
    for u,wd,hi in gaps(axis,line,a,b): q(x,u-wd/2,z0,z1); q(u-wd/2,u+wd/2,z0+hi,z1); x=u+wd/2
    q(x,b,z0,z1)
def quoins(p,r,axis,line,a,b,face,z0,top):
    """Stones that have crept out of line, and rubble along the foot of the wall."""
    at=line+face*h; P=lambda u,d,z:(u,at+face*d,z) if axis=="x" else (at+face*d,u,z); ops=gaps(axis,line,a,b); free=lambda u,m:all(abs(u-o[0])>o[1]/2+m for o in ops)
    for _ in range(int((b-a)*2.2)):
        u=r.uniform(a+.2,b-.2)
        if not free(u,.2): continue
        s=r.uniform(.05,.14); p.box("cellar_stone",P(u,s*.2,z0+s*.22),(s*r.uniform(1,1.7),s,s*.6) if axis=="x" else (s,s*r.uniform(1,1.7),s*.6),(r.uniform(-14,14),r.uniform(-14,14),r.uniform(-30,30)),bevel=.012)
HOLE=1.25                                             # under the circle the floor is a separate plug: the game takes it away
def holed(p,x0,x1,y0,y1):
    """The cellar floor with a round hole where the circle is."""
    Q=1.4; q=lambda a,b,c,d:p.quad("cellar_earth",(a,c,LOW),(b,c,LOW),(b,d,LOW),(a,d,LOW))
    q(x0,RX-Q,y0,y1); q(RX+Q,x1,y0,y1); q(RX-Q,RX+Q,y0,RY-Q); q(RX-Q,RX+Q,RY+Q,y1)
    t=bmesh.new(); n=64; A=[2*math.pi*i/n for i in range(n)]
    inner=[t.verts.new((RX+HOLE*math.cos(a),RY+HOLE*math.sin(a),LOW)) for a in A]
    outer=[t.verts.new((RX+math.cos(a)*Q/max(abs(math.cos(a)),abs(math.sin(a))),RY+math.sin(a)*Q/max(abs(math.cos(a)),abs(math.sin(a))),LOW)) for a in A]
    for i in range(n): j=(i+1)%n; t.faces.new((inner[i],outer[i],outer[j],inner[j]))
    p._add(t,"cellar_earth",Matrix())
def ring_decal(p,mat,w,rot,z,r0,r1,n=64):
    """The part of a floor decal (w wide, turned rot, centred on the circle) that lies between two radii."""
    c,s=math.cos(math.radians(rot)),math.sin(math.radians(rot)); steps=max(1,int(math.ceil((r1-r0)/.2)))
    uv=lambda v:(((v.x-RX)*c+(v.y-RY)*s)/w+.5,(-(v.x-RX)*s+(v.y-RY)*c)/w+.5)
    for k in range(steps):
        a0=r0+(r1-r0)*k/steps; a1=r0+(r1-r0)*(k+1)/steps
        for i in range(n):
            t0,t1=2*math.pi*i/n,2*math.pi*(i+1)/n; P=lambda r,a:(RX+r*math.cos(a),RY+r*math.sin(a),LOW+z)
            pts=[P(a0,t0),P(a1,t0),P(a1,t1),P(a0,t1)] if a0>0 else [P(0,0),P(a1,t0),P(a1,t1)]
            t=bmesh.new(); t.faces.new([t.verts.new(q) for q in pts]); p._add(t,mat,Matrix())
            f=p.bm.faces[-1]
            for l in f.loops: l[p.uv].uv=uv(l.vert.co)
def cellar():
    p=Part("cellar"); r=random.Random(71)
    for nm,R in ROOMS.items():
        if nm=="Cellar Stairs": continue
        x0,x1,y0,y1=R["x0"],R["x1"],R["z0"],R["z1"]
        if nm=="Cellar": holed(p,x0,x1,y0,y1)
        else: p.quad("cellar_earth",(x0,y0,LOW),(x1,y0,LOW),(x1,y1,LOW),(x0,y1,LOW))
        p.quad("cellar_planks",(x0,y0,TOP),(x0,y1,TOP),(x1,y1,TOP),(x1,y0,TOP))
        for ax,ln,a,b,f in(("x",y0,x0,x1,1),("x",y1,x0,x1,-1),("z",x0,y0,y1,1),("z",x1,y0,y1,-1)): wall(p,ax,ln,a+h,b-h,f,LOW,TOP); quoins(p,r,ax,ln,a+h,b-h,f,LOW,TOP)
        y=y0+.55                                                                       # floor joists of nothing: the yard is up there
        while y<y1-.2: p.box("dark_wood",((x0+x1)/2,y,TOP-.085),(x1-x0-W,.11,.17),(0,r.uniform(-.4,.4),0),bevel=.012); y+=.92
    # the stairwell
    x0,x1=ST["x0"]+h,ST["x1"]-h; cuts=(ST["z0"],ST["ra"],ST["rb"],ST["z1"])
    for a,b in zip(cuts,cuts[1:]):
        for x,f in((x0,1),(x1,-1)):
            q=[(x,a,floor_at(a)-.25),(x,b,floor_at(b)-.25),(x,b,floor_at(b)+DEEP),(x,a,floor_at(a)+DEEP)]; p.quad("cellar_stone",*(q if f>0 else q[::-1]))
        q=[(x0,a,floor_at(a)+DEEP),(x0,b,floor_at(b)+DEEP),(x1,b,floor_at(b)+DEEP),(x1,a,floor_at(a)+DEEP)]; p.quad("cellar_planks",*q)
        y=a+.35
        while y<b: p.box("dark_wood",((x0+x1)/2,y,floor_at(y)+DEEP-.03),(x1-x0,.09,.1),bevel=.008); y+=.95
    q=[(x0,ST["z0"],0),(x1,ST["z0"],0),(x1,ST["ra"],0),(x0,ST["ra"],0)]; p.quad("cellar_planks",*q)
    p.quad("cellar_planks",(x0,ST["rb"],LOW),(x1,ST["rb"],LOW),(x1,ST["z1"],LOW),(x0,ST["z1"],LOW))
    # the bottom wall, where the stairs come out under a timber lintel (the Cellar drew its own side of it)
    wall(p,"x",ST["z1"],x0,x1,-1,LOW,TOP)
    # the top wall, seen from the stairs: stone each side of the hallway door
    d=next(d for d in H["doors"] if d["name"]=="Cellar Door"); y=ST["z0"]+h+.002
    for a,b,z0,z1 in((x0,d["x"]-d["width"]/2,0,DEEP),(d["x"]+d["width"]/2,x1,0,DEEP),(d["x"]-d["width"]/2,d["x"]+d["width"]/2,DH,DEEP),(x0,x1,-.5,0)): p.quad("cellar_stone",(b,y,z0),(a,y,z0),(a,y,z1),(b,y,z1))
    for x,s in((x0+.07,1),(x1-.07,-1)):                                                 # an iron rail on one side, its stubs on the other
        if s>0: p.tube("black_metal",[(x,ST["ra"],.92),(x,ST["rb"],LOW+.92),(x,ST["z1"]-.08,LOW+.92)],.022,7); [p.tube("black_metal",[(x,y,floor_at(y)+.92),(x0,y,floor_at(y)+.86)],.012,5) for y in(11.55,12.9,14.25,15.4)]
        else: [p.tube("black_metal",[(x1,y,floor_at(y)+.9),(x1-.05,y,floor_at(y)+.9),(x1-.06,y,floor_at(y)+.84)],.012,5) for y in(11.7,13.3,14.9)]
    # frames round every doorway down here
    for d in H["doors"]:
        if d["name"] not in("Stair Arch","Coal Room Door","Root Cellar Door","Crawlway"): continue
        ax=d["axis"]; ln=d["z"] if ax=="x" else d["x"]; u=d["x"] if ax=="x" else d["z"]; wd=d["width"]; hi={"Stair Arch":2.12,"Crawlway":1.92}.get(d["name"],DH); T=W+.07
        for s in(-1,1): c=u+s*(wd/2+.035); p.box("dark_wood",(c,ln,LOW+hi/2) if ax=="x" else (ln,c,LOW+hi/2),(.09,T,hi) if ax=="x" else (T,.09,hi),(0,0,0),bevel=.012)
        p.box("dark_wood",(u,ln,LOW+hi+.075) if ax=="x" else (ln,u,LOW+hi+.075),(wd+.42,T+.02,.15) if ax=="x" else (T+.02,wd+.42,.15),bevel=.016)
    # the lean-to over the stairs, which is all the yard shows of any of this
    a,b=ST["z0"]+h,15.5; xa,xb=ST["x0"]-.08,ST["x1"]+.08; za,zb=2.56,-.36; foot=-.85; roof=lambda y:za+(zb-za)*(y-a)/(b-a)
    for x,f in((xa,-1),(xb,1)): q=[(x,a,foot),(x,b,foot),(x,b,zb),(x,a,za)]; p.quad("siding",*(q if f>0 else q[::-1])); p.box("white_paint",(x,a+.04,(za-.45)/2),(.07,.09,za+.45),bevel=.006)
    p.quad("siding",(xb,b,foot),(xa,b,foot),(xa,b,zb),(xb,b,zb))
    q=[(xa-.14,a,za+.03),(xa-.14,b+.16,roof(b+.16)+.03),(xb+.14,b+.16,roof(b+.16)+.03),(xb+.14,a,za+.03)]; p.quad("tin_roof",*q[::-1]); p.quad("old_wood",*[(x,y,z-.025) for x,y,z in q])
    for x in(xa-.14,xb+.14): p.tube("old_wood",[(x,a,za),(x,b+.16,roof(b+.16))],.028,4)
    return p
def steps():
    """Treads the feet never quite touch: the game walks you down a smooth ramp through them."""
    p=Part("cellarsteps"); r=random.Random(72); x0,x1=ST["x0"]+h,ST["x1"]-h; n=16; run=(ST["rb"]-ST["ra"])/n; rise=(ST["y"]-ST["y1"])/n
    p.box("old_wood",((x0+x1)/2,ST["ra"]-.011,ST["y"]-.07),(x1-x0-.01,.022,.138),bevel=.003)
    for i in range(n):
        y=ST["ra"]+i*run; z=ST["y"]-(i+.5)*rise
        p.box("cellar_planks",((x0+x1)/2,y+run/2+.012,z-.022),(x1-x0-.02,run+.035,.044),(r.uniform(-1.2,1.2),r.uniform(-.9,.9),r.uniform(-.6,.6)),bevel=.006,uv=None)
        p.box("old_wood",((x0+x1)/2,y+run-.012,z-.044-rise/2),(x1-x0-.04,.022,rise),bevel=.003)
        for s in(-1,1): p.cyl("black_metal",((x0+x1)/2+s*((x1-x0)/2-.09),y+run*.55,z+.001),.009,.004,n=8)
    return p
# ---- what is lying about down there (no collision)
def flat(p,mat,x,y,w,d,rot=0,z=.006): house.floor_(p,mat,x,y,w,d,rot,LOW+z)
def on_wall(p,mat,axis,line,face,u,z,w,hh,rot=0,d=.005): house.stick(p,mat,axis,line,face,u,LOW+z,w,hh,rot,d)
def candle(p,r,x,y,base,tall):
    rad=r.uniform(.022,.034); z=LOW+base
    p.lathe("wax",(x,y,z),[(rad*1.9,0),(rad*1.5,.004),(rad*1.05,.014),(rad,tall*.55),(rad*1.04,tall-.006),(rad*.86,tall),(rad*.5,tall-.007),(0,tall-.008)],12)
    for _ in range(int(2+tall*22)):                                                  # runs of wax down the sides
        a=r.uniform(0,6.3); top=tall-r.uniform(0,tall*.25); n=max(.015,r.uniform(.2,.8)*top); p.tube("wax",[(x+math.cos(a)*rad*.99,y+math.sin(a)*rad*.99,z+top),(x+math.cos(a)*rad*1.06,y+math.sin(a)*rad*1.06,z+top-n*.5),(x+math.cos(a)*rad*1.02,y+math.sin(a)*rad*1.02,z+top-n)],.0045,5,.0065)
    for _ in range(5): a=r.uniform(0,6.3); q=r.uniform(rad*1.2,rad*2.8); p.ball("wax",(x+math.cos(a)*q,y+math.sin(a)*q,z+.002),r.uniform(.008,.022),(1,1,.22),n=8)
    p.tube("black_metal",[(x,y,z+tall-.01),(x+.002,y,z+tall+.006),(x+.007,y+.002,z+tall+.011)],.0022,5)
def effigy(p,r,x,y,low,top):
    """Twigs, twine and a rag, about the length of a forearm."""
    L=r.uniform(.26,.36); a=r.uniform(0,6.3); c,s=math.cos(a),math.sin(a); P=lambda u,z:(x+u*c,y+u*s,low+z*L); j=lambda:r.uniform(-.04,.04)
    stickk=lambda pts,rad:p.tube("bark",pts,rad,5,rad*.7)
    stickk([P(j(),.18),P(j()*.4,.5),P(0,.9)],.011); stickk([P(-.55*L,.58+j()),P(0,.66),P(.55*L,.6+j())],.0085)
    for side in(-1,1): stickk([P(0,.26),P(side*.2*L,.08),P(side*.34*L,-.22+j())],.0085)
    p.tube("sacking",[P(.075*math.cos(t/10*6.283),1.0+.075*math.sin(t/10*6.283)/L) for t in range(11)],.0065,5)
    for z in(.6,.66,.72): p.tube("sacking",[(x+.021*math.cos(t/8*6.283),y+.021*math.sin(t/8*6.283),low+z*L+j()*.05) for t in range(9)],.0035,4)
    p.tube("sacking",[P(0,1.0+.075/L),(x,y,(low+L*1.25+top)/2),(x+j()*.2,y+j()*.2,top)],.0026,4)
    if r.random()<.6:
        f=lambda u,v:(x+(u-.5)*.09*c*(1+v*.6)-s*(.018+.006*math.sin(u*9)),y+(u-.5)*.09*s*(1+v*.6)+c*(.018+.006*math.sin(u*9)),low+L*(.62-v*.52)-.012*math.sin(u*14)*v)
        p.sheet("cellar_cloth",f,6,5)
def cut_rope(p,r):
    """Cut rope where the chair went over."""
    for x0_,y0_,turns,rr in((7.78,19.72,2.6,.13),(6.9,20.05,1.4,.09)):
        pts=[(x0_+(rr+.012*i/8)*math.cos(i/8*6.283/1.6),y0_+(rr*.72+.006*i/8)*math.sin(i/8*6.283/1.6),LOW+.013+.004*(i%3==0)) for i in range(int(turns*13))]; p.tube("sacking",pts,.0095,6)
        for end in(pts[0],pts[-1]): [p.tube("sacking",[end,(end[0]+r.uniform(-.05,.05),end[1]+r.uniform(-.05,.05),LOW+.008)],.0028,4) for _ in range(5)]
def ritualfloor():
    """The plug in the middle of the circle, with everything that lies on it. It drops away when the portal opens."""
    p=Part("ritualfloor"); r=random.Random(80)
    t=bmesh.new(); n=64; ring=[t.verts.new((RX+HOLE*math.cos(2*math.pi*i/n),RY+HOLE*math.sin(2*math.pi*i/n),LOW)) for i in range(n)]
    t.faces.new(ring); p._add(t,"cellar_earth",Matrix())
    ring_decal(p,"dc_chalk_circle",3.5,0,.007,0,HOLE); ring_decal(p,"dc_scorch",1.25,40,.005,0,.72)
    cut_rope(p,r)
    for _ in range(40):
        a=r.uniform(0,6.283); d=r.uniform(.1,1.15); s=r.uniform(.006,.022); p.box(r.choice(("cellar_stone","cellar_earth","old_wood")),(RX+math.cos(a)*d,RY+math.sin(a)*d,LOW+s*.3),(s*1.8,s,s*.55),(0,0,r.uniform(0,180)),bevel=0)
    chair=A("painted_wooden_chair_01",tint=("cellar",(.17,.125,.09)),tris=5000); chair.data.transform(Matrix.Rotation(math.radians(-96),4,"X")); lo=min(v.co.z for v in chair.data.vertices); cy=sum(v.co.y for v in chair.data.vertices)/len(chair.data.vertices)
    chair.data.transform(Matrix.Translation((7.55,19.35,LOW-lo+.004))@Matrix.Rotation(math.radians(37),4,"Z")@Matrix.Translation((0,-cy,0)))
    return Done(merge("ritualfloor",p,chair))
def dressing():
    p=Part("cellardress"); r=random.Random(73)
    # the circle, the burn at its heart, and the way out of it
    ring_decal(p,"dc_chalk_circle",3.5,0,.007,HOLE,1.75)
    flat(p,"dc_drag",9.35,19.35,.62,2.2,-112,.009); flat(p,"dc_drag",10.75,17.95,.55,1.7,-138,.0105); flat(p,"dc_drag",12.35,17.35,.6,1.9,-90,.009)
    for x,y,w in((5.4,17.3,1.3),(9.6,21.8,1.1),(6.0,22.2,.9),(13.1,21.4,1.2),(13.0,17.9,1.4),(4.6,20.6,1.0)): flat(p,r.choice(("dc_damp","dc_damp2")),x,y,w,w,r.choice((0,90,180,270)),.004)
    for x,y in((6.3,18.1),(10.1,20.2),(5.9,21.3)): flat(p,"dc_wet",x,y,.7,.7,r.uniform(0,360),.0055)
    # candles stand on the two chalk rings and crowd one end of the altar
    for f in H["flames"]:
        base=.93 if f["y"]>LOW+.8 else 0; candle(p,r,f["x"],f["z"],base,f["y"]-LOW-base-.012)
    for x,y,a in((8.55,20.75,40),(5.7,19.05,-25),(6.65,21.2,110)):                  # knocked over, and burnt out where they lay
        c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); p.tube("wax",[(x,y,LOW+.028),(x+c*.17,y+s*.17,LOW+.028)],.026,10); p.tube("black_metal",[(x+c*.17,y+s*.17,LOW+.028),(x+c*.19,y+s*.19,LOW+.022)],.003,5)
        for i in range(7): p.ball("wax",(x+c*.19+r.uniform(-.07,.09),y+s*.19+r.uniform(-.07,.07),LOW+.003),r.uniform(.018,.05),(1,1,.14),n=9)
    for _ in range(420):                                                              # grit, straw and crumbs of mortar
        x,y=r.uniform(3.55,14.45),r.uniform(15.95,23.05)
        if math.hypot(x-RX,y-RY)<1.75 and r.random()<.85: continue
        s=r.uniform(.006,.03); m=r.choice(("cellar_stone","cellar_earth","old_wood")); a=r.uniform(0,180)
        if math.hypot(x-RX,y-RY)>HOLE+.15: p.box(m,(x,y,LOW+s*.3),(s*1.8,s,s*.55),(0,0,a),bevel=0)
    # marks on the walls
    on_wall(p,"dc_sigil3","x",23.2,-1,7.2,1.62,1.15,1.15); on_wall(p,"dc_sigil2","z",3.4,1,21.0,1.5,1.5,1.5,-2); on_wall(p,"dc_sigil2","z",3.4,1,17.6,1.05,.9,.9,4,.007)
    on_wall(p,"dc_sigil0","z",11.4,-1,19.2,1.52,.95,.95); on_wall(p,"dc_sigil1","x",15.8,1,9.35,1.35,1.0,1.0,3); on_wall(p,"dc_sigil1","x",23.2,-1,4.9,1.5,.75,.75,-6); on_wall(p,"dc_sigil0","x",23.2,-1,10.2,1.45,.8,.8,5)
    for k,u,z,s,t in(("dc_photo0",5.9,1.46,.25,-5),("dc_photo2",6.24,1.22,.23,4),("dc_photo3",8.2,1.5,.22,6),("dc_photo1",8.52,1.24,.27,-3),("dc_drawing1",6.05,1.86,.27,3),("dc_drawing2" if "dc_drawing2" in MATS else "dc_drawing0",8.38,1.84,.27,-6)):
        on_wall(p,k,"x",23.2,-1,u,z,s,s,t,.008); p.cyl("black_metal",(u,23.12-.012,LOW+z+s*.43),.008,.01,(90,0,0),n=8)
    # somebody wanted out of the coal room, and somebody counted the days in the root cellar
    on_wall(p,"dc_scratch","z",11.4,1,18.35,1.05,.95,.95); on_wall(p,"dc_scratch","z",11.4,1,16.35,1.35,.7,.7,25)
    on_wall(p,"dc_tally","x",23.2,-1,14.0,.9,.6,.6,-3); on_wall(p,"dc_tally","z",11.4,1,20.05,.75,.62,.62,4); on_wall(p,"dc_tally","z",11.4,1,22.25,.85,.7,.7,-2); on_wall(p,"dc_tally","x",19.6,1,11.95,.8,.55,.55,2)
    for x,y in((3.48,15.88),(11.32,23.12),(3.48,23.12),(14.52,15.88),(14.52,23.12),(11.48,19.52)):
        sx=1 if x in(3.48,11.48) else -1; sy=1 if y==15.88 else -1; g=r.uniform(.4,.75); t=TOP-.17; pts=[(x,y,t),(x+sx*g,y,t),(x+sx*g*.45,y+sy*g*.45,t-g*.62),(x,y+sy*g,t)]
        for o in(0,1):
            p.quad("dc_web",*(pts if o else pts[::-1])); p.bm.faces.ensure_lookup_table(); fc=p.bm.faces[-1]
            for l in fc.loops: i=min(range(4),key=lambda i:(Vector(pts[i])-l.vert.co).length); l[p.uv].uv=((0,1),(1,1),(.9,.1),(0,0))[i]
    # effigies hang round the circle; one has come down
    for x,y,z in((5.75,18.35,1.62),(8.9,18.35,1.7),(9.45,20.25,1.55),(9.05,22.2,1.48),(5.55,21.9,1.55),(5.35,19.9,1.75),(7.2,21.45,1.72),(10.2,17.35,1.6),(13.5,21.9,1.6)):
        effigy(p,r,x,y,LOW+z,TOP-.17)
    for a,b in(((0,0),(.3,.08)),((.12,.14),(.17,-.16)),((.17,.04),(.05,.19)),((.17,.04),(.31,.24))): p.tube("bark",[(8.85+a[0],17.9+a[1],LOW+.014),(8.85+b[0],17.9+b[1],LOW+.012)],.01,5)
    cut_rope(Part("spare"),r)                                                          # (the rope itself is on the plug)
    # a bed of sacks in the root cellar, and the cup that went with it
    p.sheet("sacking",lambda u,v:(11.55+u*.86,19.76+v*.62,LOW+.035+.03*math.sin(u*3.14)*math.sin(v*3.14)+.012*math.sin(u*11+v*7)),12,10,two=False)
    p.sheet("cellar_cloth",lambda u,v:(11.66+u*.62+.07*v,19.9+v*.5,LOW+.062+.045*math.sin(v*3.14)*(1-u*.6)+.014*math.sin(u*15)*math.sin(v*6)),14,10,two=False)
    p.lathe("rust",(12.55,20.05,LOW),[(0,.006),(.038,.002),(.045,.09),(.041,.09),(.035,.012),(0,.012)],14)
    # a bare bulb on its flex wherever there is a lamp (the game hangs the light and the glass itself)
    for l in H["lights"]:
        if l["room"] not in ROOMS: continue
        R=ROOMS[l["room"]]; z=(floor_at(l["z"]) if l["room"]=="Cellar Stairs" else R["y"])+DEEP
        p.tube("black_plastic",[(l["x"],l["z"],z),(l["x"]+.008,l["z"],z-.09),(l["x"],l["z"],z-.17)],.006,6); p.cyl("black_metal",(l["x"],l["z"],z-.19),.028,.06,n=14)
    mirror=A("ornate_mirror_01",scale=(1.5,1.1,1.5),tris=7000); mirror.data.transform(Matrix.Translation((3.6,19.55,LOW+.01))@Matrix.Rotation(math.radians(-90),4,"Z")@Matrix.Rotation(math.radians(7),4,"X"))
    lo=Vector([min(v.co[i] for v in mirror.data.vertices) for i in range(3)]); hi=Vector([max(v.co[i] for v in mirror.data.vertices) for i in range(3)])
    p.quad("mirror",(3.575,lo.y+.09,lo.z+.08),(3.575,hi.y-.09,lo.z+.08),(3.575+.055,hi.y-.09,hi.z-.12),(3.575+.055,lo.y+.09,hi.z-.12))
    p.sheet("cellar_cloth",lambda u,v:(hi.x+.012+.025*math.sin(u*13)+.05*v*(1-v),lo.y-.05+u*(hi.y-lo.y+.1),hi.z+.03-v*(.28+.62*(1-u)**2+.03*math.sin(u*21))),24,14)
    shovel=A("rusted_spade_01",tris=3500); shovel.data.transform(Matrix.Translation((11.75,17.98,LOW))@Matrix.Rotation(math.radians(90),4,"Z")@Matrix.Rotation(math.radians(-13),4,"X"))
    return Done(merge("cellardress",p,mirror,shovel))
# ---- furniture, built round its own origin, front toward +y, to the footprints in house.json
def fit(a,dims,loc=(0,0,0),rot=0,**k):
    """A scanned thing squeezed into a box of the given size (None keeps that side's own proportion)."""
    o=A(a,**k); me=o.data; lo=[min(v.co[i] for v in me.vertices) for i in range(3)]; hi=[max(v.co[i] for v in me.vertices) for i in range(3)]; s=[None if q is None else q/(hi[i]-lo[i]) for i,q in enumerate(dims)]; m=min(v for v in s if v); s=[v or m for v in s]
    me.transform(Matrix.Translation(loc)@Matrix.Rotation(math.radians(rot),4,"Z")@Matrix.Diagonal((*s,1))@Matrix.Translation((-(lo[0]+hi[0])/2,-(lo[1]+hi[1])/2,-lo[2]))); return o
def altar():
    p=Part("altar"); r=random.Random(74); T=.90
    for s in(-1,1):                                                    # two stacks of bricks
        for i in range(12): z=.036+i*.072; p.box("brick",(s*.68+r.uniform(-.012,.012),r.uniform(-.015,.015),z),(.3,.56,.068),(0,0,r.uniform(-4,4)+(90 if i%2 else 0)*0),bevel=.008)
    p.box("old_wood",(0,0,T-.008),(1.86,.74,.05),bevel=.006,uv="swap")
    for x,w in((-.52,.42),(0,.42),(.52,.42)): p.box("dark_wood",(x,0,T+.019),(w,.52,.008),bevel=.004)
    # the black cloth: over the top, down the front in folds, short at one corner where it was pulled
    def drape(u,v):
        x=(u-.5)*1.5; edge=.375; run=v*(.37+edge+.40+.1*math.sin(u*5+1)-.28*max(0,u-.78)/.22)
        if run<.375+edge: return (x,-.375+run,T+.028+.004*math.sin(u*31)*math.sin(run*23))
        d=run-.375-edge; return (x+.015*math.sin(d*11+u*7),edge+.012+.035*math.sin(u*27)*min(1,d*5)+.016*math.sin(u*61),T+.028-d)
    p.sheet("cellar_cloth",drape,60,30)
    p.lathe("black_metal",(0,-.02,T+.032),[(.05,0),(.06,.012),(.135,.05),(.165,.1),(.155,.1),(.12,.055),(0,.04)],28); p.cyl("coal",(0,-.02,T+.11),.11,.012,n=20)
    for i in range(9): p.box("coal",(r.uniform(-.07,.07),-.02+r.uniform(-.07,.07),T+.122),(.02,.016,.012),(r.uniform(-40,40),r.uniform(-40,40),r.uniform(0,180)),bevel=.002)
    for x,y,a in((.39,.17,-12),(-.36,.2,7)): p.tube("sacking",[(x,y,T+.035),(x+.12,y+.03,T+.035)],.006,6)
    p.box("black_metal",(.4,.08,T+.036),(.2,.03,.007),(0,0,24),bevel=.002); p.box("dark_wood",(.29,.031,T+.04),(.11,.028,.022),(0,0,24),bevel=.008); p.box("brass",(.335,.051,T+.04),(.016,.06,.016),(0,0,24),bevel=.003)
    book=A("binder_notebook",drop=["closed"],scale=1.15,loc=(-.34,.02,T+.033),rot=14,tris=5000)
    return Done(merge("altar",p,book))
def cellar_rack():
    r=random.Random(75); t=[fit("steel_frame_shelves_01",(2.14,.52,1.98),tris=7000)]
    lv=[.16,.62,1.08,1.54]
    ims=(("wooden_crate_01",(.5,.4,.3)),("cardboard_box_01",(.46,.38,.32)),("wooden_crate_02",(.52,.42,.34)),("russian_food_cans_01",(.34,.2,None)),("wine_bottles_01",(.42,.16,None)),("metal_jerrycan",(.34,.18,.42)),("wooden_bucket_01",(.3,.3,.3)),("pot_enamel_01",(.3,.26,None)))
    p=Part("c")
    for i,z in enumerate(lv):
        p.box("old_wood",(0,0,z-.015),(2.1,.5,.03),bevel=.005); x=-.98
        while x<.9:
            a,s=ims[r.randrange(len(ims))]
            if x+s[0]>1.0: break
            t.append(fit(a,(s[0]*.96,s[1],None if s[2] is None else min(s[2],.4)),(x+s[0]/2,r.uniform(-.04,.04),z),r.uniform(-9,9),tris=1400,size=512)); x+=s[0]+r.uniform(.03,.14)
    for x in(-1.05,1.05):
        for y in(-.24,.24): p.box("black_metal",(x,y,.99),(.035,.035,1.98),bevel=.004)
    return Done(merge("cellar_rack",p,*t))
def crates():
    return Done(merge("crates",fit("wooden_crate_02",(.5,.68,.46),(-.19,0,0),3,tris=2500),fit("wooden_crate_01",(.38,.52,.34),(.24,-.03,0),-8,tris=2500),fit("wooden_crate_01",(.46,.5,.36),(-.17,.02,.46),14,tris=2500),fit("cardboard_box_01",(.34,.38,.26),(.23,0,.34),-17,tris=2000)))
def cellar_bench():
    p=Part("b"); p.box("old_wood",(0,0,.86),(1.48,.58,.08),bevel=.012,uv="swap"); p.box("old_wood",(0,-.27,1.0),(1.48,.03,.2),bevel=.006); p.box("dark_wood",(0,0,.28),(1.34,.48,.035),bevel=.005)
    for sx in(-1,1):
        for sy in(-1,1): p.box("dark_wood",(sx*.66,sy*.23,.41),(.085,.085,.82),bevel=.008)
    return Done(merge("cellar_bench",p,fit("bench_vice_01",(.26,None,None),(-.52,.12,.90),0,tris=3500),fit("handsaw_wood",(.56,None,None),(.12,.02,.90),8,tris=2000),fit("cross_pein_hammer",(None,.3,None),(.46,.06,.90),64,tris=1500),fit("metal_toolbox",(.44,.2,None),(.42,0,.297),5,tris=2500),fit("russian_food_cans_01",(.3,None,None),(-.28,-.15,.90),0,tris=1800)))
def barrels():
    return Done(merge("barrels",fit("Barrel_01",(.52,.52,.88),(-.2,-.2,0),20,tris=3500),fit("Barrel_01",(.5,.5,.82),(.2,.18,0),205,tris=3500),fit("wooden_bucket_01",(.32,.32,None),(.25,-.24,0),0,tris=2500)))
def coalheap():
    p=Part("coalheap"); r=random.Random(76)
    for i in range(460):
        a=r.uniform(0,6.283); q=r.random()**.62; x=math.cos(a)*q*.52; y=math.sin(a)*q*.34-.02; top=max(0,(1-q*q))*.44; s=r.uniform(.035,.1)*(1.15-.35*q)
        p.box("coal",(x+r.uniform(-.02,.02),max(-.34,y),max(s*.3,top*r.uniform(.55,1.0))),(s*r.uniform(.8,1.4),s,s*r.uniform(.6,1)),(r.uniform(-45,45),r.uniform(-45,45),r.uniform(0,180)),bevel=0)
    for x in(-.53,.53): p.box("old_wood",(x,-.04,.14),(.04,.66,.28),bevel=.006)
    p.box("old_wood",(0,-.36,.2),(1.1,.03,.4),bevel=.006); return p
def furnace():
    p=Part("furnace"); r=random.Random(77)
    p.box("black_metal",(0,0,.06),(.9,.86,.12),bevel=.015); p.cyl("rust",(0,-.04,.76),.38,1.28,n=32,bevel=.02); p.lathe("rust",(0,-.04,1.4),[(.38,0),(.34,.09),(.22,.16),(.1,.19),(0,.19)],32)
    for z in(.18,.76,1.36): p.lathe("black_metal",(0,-.04,z),[(.382,0),(.397,.008),(.397,.052),(.382,.06)],32); [p.ball("black_metal",(.397*math.cos(a),-.04+.397*math.sin(a),z+.03),.012,n=8) for a in[i/18*6.283 for i in range(18)]]
    p.box("black_metal",(0,.335,.55),(.4,.07,.36),bevel=.02); p.box("coal",(0,.373,.55),(.3,.006,.26),bevel=0)
    for i in range(6): p.box("black_metal",(-.125+i*.05,.385,.55),(.014,.014,.27),bevel=.003)
    p.box("black_metal",(0,.35,.22),(.34,.05,.16),bevel=.012); p.tube("black_metal",[(-.08,.39,.22),(-.08,.43,.22),(.08,.43,.22),(.08,.39,.22)],.01,6)
    for s in(-1,1): p.tube("black_metal",[(s*.17,.35,.66),(s*.17,.40,.66)],.02,8)
    p.tube("rust",[(0,-.04,1.55),(0,-.04,1.85),(0,-.12,2.0),(0,-.34,2.08),(0,-.46,2.12)],.11,14)
    p.tube("rust",[(.3,.0,1.35),(.44,.0,1.45),(.44,.0,2.34)],.035,10); p.tube("rust",[(-.3,.0,1.3),(-.44,.0,1.4),(-.44,.0,2.34)],.035,10)
    p.cyl("brass",(-.22,.29,1.12),.07,.035,(90,0,0),n=20); p.cyl("paper",(-.22,.31,1.12),.056,.004,(90,0,0),n=20); p.box("black_metal",(-.205,.314,1.135),(.008,.003,.05),(0,40,0),bevel=0)
    return p
def jarshelf():
    p=Part("jarshelf"); r=random.Random(78)
    for x in(-.88,0,.88):
        for y in(-.19,.19): p.box("old_wood",(x,y,.9),(.045,.045,1.8),bevel=.005)
    for z in(.12,.58,1.04,1.5):
        p.box("old_wood",(0,0,z),(1.82,.43,.032),(0,r.uniform(-.5,.5),0),bevel=.005); x=-.8
        while x<.8:
            rad=r.uniform(.045,.082); tall=r.uniform(.14,.3); y=r.uniform(-.08,.1); base=z+.018; k=r.random()
            if abs(x)<.08: x+=.12; continue
            if k<.08:
                for i in range(6): p.quad("glass",*[(x+r.uniform(-.06,.06),y+r.uniform(-.06,.06),base+.004+.03*(j==2)) for j in range(4)])
            elif k<.9:
                fill=r.uniform(.3,.85); p.cyl(r.choice(("coal","wax","bark","blood","sacking","coal")),(x,y,base+tall*fill/2),rad*.82,tall*fill,n=12,bevel=.004)
                p.lathe("glass",(x,y,base),[(rad*.9,0),(rad,.012),(rad,tall*.86),(rad*.72,tall*.93),(rad*.72,tall)],14); p.cyl("rust",(x,y,base+tall+.012),rad*.78,.028,n=14)
                if r.random()<.55: p.box("paper",(x,y+rad+.002,base+tall*.45),(rad*1.1,.002,tall*.3),(0,r.uniform(-9,9),0),bevel=0)
            x+=rad*2+r.uniform(.015,.09)
    return p
def rootbin():
    p=Part("rootbin"); r=random.Random(79)
    for x in(-.28,.28):
        for y in(-.38,.38): p.box("old_wood",(x,y,.27),(.04,.04,.54),bevel=.004)
    for z in(.08,.2,.32,.44):
        for y in(-.39,.39): p.box("old_wood",(0,y,z),(.58,.02,.08),bevel=.003)
        for x in(-.29,.29): p.box("old_wood",(x,0,z),(.02,.76,.08),bevel=.003)
    p.box("sacking",(0,0,.2),(.53,.72,.3),bevel=.09)
    for i in range(80): p.ball(r.choice(("bark","cellar_earth","bark")),(r.uniform(-.23,.23),r.uniform(-.33,.33),.35+r.uniform(-.01,.05)),r.uniform(.028,.055),(1,r.uniform(.7,1.2),.75),(0,0,r.uniform(0,180)),n=8)
    return p
MODELS=dict(cellar=cellar,cellarsteps=steps,cellardress=dressing,ritualfloor=ritualfloor)
FURN={f.__name__:f for f in(altar,cellar_rack,crates,cellar_bench,barrels,coalheap,furnace,jarshelf,rootbin)}
ALL={**MODELS,**FURN}
