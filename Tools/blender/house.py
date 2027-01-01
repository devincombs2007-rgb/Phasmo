# The farmhouse shell, porch, yard, fence, trees and the van. Coordinates are the same metres Unity uses.
from kit import *; import random
H=HOUSE; C=H["ceiling"]; W=H["wall"]; DH=H["doorHeight"]; S0=H["windowSill"]; S1=H["windowTop"]
GROUND=[r for r in H["rooms"] if not r.get("below")]          # the cellar is cellar.py's
BULK=(6.09,7.91,10.9,15.45)                                    # where the cellar stairs go down through the yard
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
def stick(p,mat,axis,line,face,u,z,w,h,rot=0,d=.004):
    """Lays a flat picture or stain on a wall. axis/line/face as in side()."""
    y=line+face*(W/2+d); c,s=math.cos(math.radians(rot)),math.sin(math.radians(rot)); fl=-1 if (face>0)==(axis=="x") else 1; pts=[(u+fl*(a*w/2*c-b*h/2*s),z+a*w/2*s+b*h/2*c) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))]; P=[(q,y,v) if axis=="x" else (y,q,v) for q,v in pts]; p.quad(mat,*P,uv=1)
def floor_(p,mat,x,y,w,h,rot=0,z=.004): c,s=math.cos(math.radians(rot)),math.sin(math.radians(rot)); p.quad(mat,*[(x+a*w/2*c-b*h/2*s,y+a*w/2*s+b*h/2*c,z) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))],uv=1)
def roof_(p,mat,x,y,w,h,rot=0): c,s=math.cos(math.radians(rot)),math.sin(math.radians(rot)); p.quad(mat,*[(x+a*w/2*c-b*h/2*s,y+a*w/2*s+b*h/2*c,C-.004) for a,b in((1,-1),(-1,-1),(-1,1),(1,1))],uv=1)
GRIME=("dc_grime","dc_grime2","dc_grime3")
def dressing():
    """Years of rot, and what has been living here since."""
    p=Part("dressing"); r=random.Random(21); h=W/2; walls=[]
    for R in GROUND:
        for ax,ln,a,b,f in(("x",R["z0"],R["x0"],R["x1"],1),("x",R["z1"],R["x0"],R["x1"],-1),("z",R["x0"],R["z0"],R["z1"],1),("z",R["x1"],R["z0"],R["z1"],-1)): walls.append((R,ax,ln,a+h,b-h,f,[o for o in openings(ax,ln) if a<o[0]<b]))
    clear=lambda ops,u,w,z,hh:all(abs(u-o[0])>(w+o[1])/2+.1 or z-hh/2>o[3]+.12 or z+hh/2<o[2]-.12 for o in ops); tall=lambda R,ax,ln,u:any(abs((q["x"] if ax=="x" else q["z"])-u)<.75 and abs((q["z"] if ax=="x" else q["x"])-ln)<.55 and q["kind"] in("bookshelf","fireplace","pantry","wardrobe","closet","clock") for q in H["furniture"])
    for R,ax,ln,a,b,f,ops in walls:
        x=a                                                     # grime creeping up from the skirting and down from the ceiling
        for u,w,lo,hi,k in [o for o in ops if o[4]!="win"]+[(b+9,18-.18,0,0,"e")]:
            e=min(b,u-w/2-.09)
            while e-x>.12: n=min(1.5,e-x); stick(p,r.choice(GRIME),ax,ln,f,x+n/2,.2+.30,n,.60); x+=n
            x=u+w/2+.09
        x=a
        while b-x>.12:
            n=min(1.7,b-x); 
            if clear(ops,x+n/2,n,C-.32,.5): stick(p,r.choice(GRIME),ax,ln,f,x+n/2,C-.10-.20,n,.40,180)
            x+=n
        for _ in range(int((b-a)*1.6)):
            k=r.choice(("dc_drip","dc_drip","dc_damp","dc_crack","dc_crack","dc_hole")); w=r.uniform(.5,1.3)*(1 if k!="dc_hole" else .62); z=C-.1-w/2-.01 if k=="dc_drip" else r.uniform(1.15,2.1); u=r.uniform(a+w/2,b-w/2) if b-a>w else None
            if u is None or not clear(ops,u,w,z,w) or (k=="dc_hole" and tall(R,ax,ln,u)): continue
            stick(p,k+(r.choice(("","2","3")) if k=="dc_drip" else r.choice(("","2"))),ax,ln,f,u,z,w,w,0 if k in("dc_drip","dc_hole") else r.choice((0,90,180,270)),.005+r.uniform(0,.003))
            if k=="dc_hole":                                    # what fell out of it
                for i in range(16): q=u+r.uniform(-.45,.45); d=r.uniform(.10,.75); s=r.uniform(.012,.075); pos=(q,ln+f*(h+d)) if ax=="x" else (ln+f*(h+d),q); p.box("plaster",(*pos,s*.25+.003),(s*r.uniform(.7,1.6),s,s*.45),(r.uniform(-20,20),r.uniform(-20,20),r.uniform(0,180)),bevel=.002)
        if R["wall"].startswith("wallpaper"):                   # paper peeling off and curling into the room
            for _ in range(int((b-a)*.75)):
                w=r.uniform(.14,.36); u=r.uniform(a+w,b-w); z0=r.uniform(1.35,2.05); L=C-.12-z0
                if not clear(ops,u,w,z0+L/2,L) or tall(R,ax,ln,u): continue
                fold=r.uniform(.30,.75)*L; rad=r.uniform(.05,.12); tw=r.uniform(-.12,.12); top=z0+L-fold
                def fn(i,j,back=0):
                    q=u+(i-.5)*w*(1-.35*j*r0); s=j*fold; a1=min(s/rad,math.pi*.93); rest=max(0,s-rad*math.pi*.93); d=rad*(1-math.cos(a1))+rest*.10+.006+back; z=top+rad*math.sin(a1)-rest*.99; q+=tw*j*fold; return (q,ln+f*(h+d),z) if ax=="x" else (ln+f*(h+d),q,z)
                r0=r.uniform(0,1); p.sheet("paper",fn,4,18); stick(p,"dc_bare",ax,ln,f,u,top+fold*.5,w*1.25,fold*1.25,0,.0035)
    for R in GROUND:
        x0,x1,y0,y1=R["x0"]+h,R["x1"]-h,R["z0"]+h,R["z1"]-h
        for cx,cy,sx,sy in((x0,y0,1,1),(x1,y0,-1,1),(x0,y1,1,-1),(x1,y1,-1,-1)):      # cobwebs across the ceiling corners
            if r.random()<.72:
                g=r.uniform(.4,.85); t=C-.11; pts=[(cx,cy,t),(cx+sx*g,cy,t),(cx+sx*g*.45,cy+sy*g*.45,t-g*.62),(cx,cy+sy*g,t)]; [p.quad("dc_web",*(pts if o else pts[::-1])) for o in(0,1)]
                for o in(0,1):
                    fc=p.bm.faces[-1-o]
                    for l in fc.loops: c=l.vert.co; i=min(range(4),key=lambda i:(Vector(pts[i])-c).length); l[p.uv].uv=((0,1),(1,1),(.9,.1),(0,0))[i]
        for _ in range(int((x1-x0)*(y1-y0)/3.2)): w=r.uniform(.7,1.7); roof_(p,r.choice(("dc_damp","dc_damp2","dc_crack","dc_crack2")),r.uniform(x0+w/2,x1-w/2) if x1-x0>w else (x0+x1)/2,r.uniform(y0+w/2,y1-w/2) if y1-y0>w else (y0+y1)/2,min(w,x1-x0),min(w,x1-x0),r.choice((0,90,180,270)))
        for _ in range(int((x1-x0)*(y1-y0)*1.1)):               # paper, leaves and grit on the floor
            x,y=r.uniform(x0+.15,x1-.15),r.uniform(y0+.15,y1-.15); k=r.random()
            if k<.20: floor_(p,"dc_paper",x,y,.21,.29,r.uniform(0,360),.0145+r.uniform(0,.003))
            elif k<.62: s=r.uniform(.055,.11); a=r.uniform(0,6.3); t=r.uniform(.006,.022); [p.quad(leafname,*(q if o else q[::-1]),uv=1) for leafname in[r.choice(("dc_leaf","dc_leaf2","dc_leaf3"))] for q in[[(x+s*math.cos(a+i*math.pi/2),y+s*math.sin(a+i*math.pi/2),.016+t*(i%2)) for i in range(4)]] for o in(1,0)]
            else: s=r.uniform(.006,.028); p.box(r.choice(("plaster","old_wood","dark_wood")),(x,y,s*.3),(s*2,s,s*.6),(0,0,r.uniform(0,180)),bevel=.001)
        for ax,ln,a,b,f in(("y",y0,x0,x1,1),("y",y1,x0,x1,-1)): n=(b-a)/max(1,round((b-a)/1.3)); [p.quad("dc_grime",*([(a+i*n,ln,.0045),(a+(i+1)*n,ln,.0045),(a+(i+1)*n,ln+f*.55,.0045),(a+i*n,ln+f*.55,.0045)] if f>0 else [(a+(i+1)*n,ln,.0045),(a+i*n,ln,.0045),(a+i*n,ln+f*.55,.0045),(a+(i+1)*n,ln+f*.55,.0045)]),uv=1) for i in range(round((b-a)/n))]
        for ax,ln,a,b,f in(("x",x0,y0,y1,1),("x",x1,y0,y1,-1)): n=(b-a)/max(1,round((b-a)/1.3)); [p.quad("dc_grime",*([(ln,a+(i+1)*n,.005),(ln,a+i*n,.005),(ln+f*.55,a+i*n,.005),(ln+f*.55,a+(i+1)*n,.005)] if f>0 else [(ln,a+i*n,.005),(ln,a+(i+1)*n,.005),(ln+f*.55,a+(i+1)*n,.005),(ln+f*.55,a+i*n,.005)]),uv=1) for i in range(round((b-a)/n))]
    # the story
    floor_(p,"dc_drag",7.02,10.05,.66,1.7,3,.0165)                  # and one that goes to the cellar door
    floor_(p,"dc_drag",10.3,5.0,.8,2.1,90,.013); floor_(p,"dc_drag",12.55,3.75,.72,2.3,180,.0155); floor_(p,"dc_drag",7.35,8.55,.75,2.4,35,.0155); stick(p,"dc_spatter","z",14,-1,5.75,1.45,1.1,1.1); stick(p,"dc_spatter","x",7,1,9.35,1.35,.8,.8)
    stick(p,"dc_scratch","z",8,1,7.9,1.35,.95,.95); stick(p,"dc_scratch","x",4.5,-1,11.3,1.5,.8,.8); stick(p,"dc_tally","x",4.5,1,11.7,1.45,.62,.62,2); stick(p,"dc_tally","z",11,1,6.6,1.5,.55,.55,-3)
    for x,z,w,k,t in((8.75,1.30,.30,0,-4),(9.15,1.52,.27,1,3),(9.5,1.18,.29,1,-7)): stick(p,f"dc_drawing{k}","x",7,1,x,z,w,w,t,.006)
    stick(p,"dc_drawing1","z",14,-1,8.0,1.3,.30,.30,5,.006)
    return p
def grass():
    p=Part("grass"); r=random.Random(31); t={"grass_blade":bmesh.new(),"grass_dry":bmesh.new()}; n=0
    while n<15500:
        x,y=r.gauss(7,9),r.gauss(-2,9)
        if -1.0<x<15.0 and -3.2<y<12 or abs(x-7)<1.25+.25*math.sin(y*1.7) and y<0 or not(-13<x<27 and -17<y<20) or -20.2<x<-10.8 and -3.2<y<10.2 or abs(x-HOUSE["truckX"])<1.4 and abs(y-HOUSE["truckZ"])<2.7 or BULK[0]-.25<x<BULK[1]+.25 and BULK[2]<y<BULK[3]+.2: continue
        n+=1; tuft=math.sin(x*1.3)*math.cos(y*1.1); H0=r.uniform(.10,.30)*(1.25+.8*tuft); a=r.uniform(0,6.3); w=r.uniform(.004,.009); b=r.uniform(.2,.75)*H0; d=Vector((math.cos(a),math.sin(a),0)); s=Vector((-d.y,d.x,0))*w; g=-.43 if(-4<x<18 and -12<y<14) else -.43+.35*math.sin(x*.21)*math.cos(y*.17)+.012*max(0,abs(x-7)-14)**1.6; o=Vector((x,y,g)); m=o+d*b*.35+Vector((0,0,H0*.62)); e=o+d*b+Vector((0,0,H0)); q=t["grass_dry" if r.random()<.42 else "grass_blade"]; v=[q.verts.new(c) for c in(o-s,o+s,m+s*.7,m-s*.7,e)]; q.faces.new((v[0],v[1],v[2],v[3])); q.faces.new((v[3],v[2],v[4]))
    for k,q in t.items():
        ge=bmesh.ops.duplicate(q,geom=q.verts[:]+q.edges[:]+q.faces[:]); bmesh.ops.reverse_faces(q,faces=[f for f in ge["geom"] if isinstance(f,bmesh.types.BMFace)]); p._add(q,k,Matrix())
    return p
def shell():
    p=Part("shell"); X=max(r["x1"] for r in GROUND); Z=max(r["z1"] for r in GROUND); h=W/2
    for r in GROUND:
        a,b,c,d=r["x0"]+h,r["x1"]-h,r["z0"]+h,r["z1"]-h; w=r["wall"]; p.quad(r["floor"],(r["x0"],r["z0"],0),(r["x1"],r["z0"],0),(r["x1"],r["z1"],0),(r["x0"],r["z1"],0)); p.quad("ceiling",(r["x0"],r["z0"],C),(r["x0"],r["z1"],C),(r["x1"],r["z1"],C),(r["x1"],r["z0"],C))
        side(p,w,"x",r["z0"],a,b,1); side(p,w,"x",r["z1"],a,b,-1); side(p,w,"z",r["x0"],c,d,1); side(p,w,"z",r["x1"],c,d,-1)
    side(p,"siding","x",0,-h,X+h,-1,-.4,C+.2,False); side(p,"siding","x",Z,-h,X+h,1,-.4,C+.2,False); side(p,"siding","z",0,-h,Z+h,-1,-.4,C+.2,False); side(p,"siding","z",X,-h,Z+h,1,-.4,C+.2,False)
    for l in(0,5,Z,4.5,7): reveals(p,"x",l)
    for l in(0,6,8,X,11): reveals(p,"z",l)
    # curtain rods (the cloth is hung by the game, so it can move)
    for w in H["windows"]:
        ins=1 if (w["z"] if w["axis"]=="x" else w["x"])<1 else -1; ax=w["axis"]; ln=(w["z"] if ax=="x" else w["x"])+ins*(W/2+.07); u0=w["x"] if ax=="x" else w["z"]; Q=lambda u,d,z:(u,ln+ins*d,z) if ax=="x" else (ln+ins*d,u,z); p.tube("brass",[Q(u0-w["width"]/2-.2,0,2.28),Q(u0+w["width"]/2+.2,0,2.28)],.011)
    # picture frames
    for u,ax,ln,f,z,w,h2,k,t in ((1.15,"z",6,1,1.58,.36,.44,"dc_photo0",0),(3.95,"z",8,-1,1.6,.46,.46,"dc_photo2",4),(7.35,"z",8,-1,1.62,.32,.40,"dc_photo3",-2),(6.7,"z",6,1,1.6,.46,.38,"dc_photo1",0),(3.6,"z",14,-1,1.6,.42,.52,"dc_photo1",3),(1.6,"z",0,1,1.62,.40,.48,"dc_photo2",-3)):
        y=ln+f*(W/2+.013); c=(u,y,z) if ax=="x" else (y,u,z); rx=(t*(-f),0,0) if ax=="z" else (0,t*f,0)
        for s2 in(-1,1): p.box("dark_wood",Vector(c)+Vector((0,s2*(w/2+.018),0)) if ax=="z" else Vector(c)+Vector((s2*(w/2+.018),0,0)),(.028,.036,h2+.072) if ax=="z" else (.036,.028,h2+.072),bevel=.007); p.box("dark_wood",Vector(c)+Vector((0,0,s2*(h2/2+.018))),(.028,w+.072,.036) if ax=="z" else (w+.072,.028,.036),bevel=.007)
        stick(p,k,ax,ln,f,u,z,w,h2,0,.012)
    hung=[l for l in H["lights"] if l["room"] in[r["name"] for r in GROUND]]
    for l in hung: p.lathe("brass",(l["x"],l["z"],C-.10),[(.02,0),(.02,.06),(.09,.085),(.09,.1)],16)
    for l in hung: p.lathe("enamel",(l["x"],l["z"],C-.33),[(.02,.24),(.11,.17),(.145,.06),(.13,.01),(.12,.01),(.13,.06),(.10,.15)],24)
    return p
def weather(p,X,Z):
    """Damp rising from the ground, run-off under every sill, rust weeping from old nails."""
    r=random.Random(52)
    for ax,ln,f,L in(("x",0,-1,X),("x",Z,1,X),("z",0,-1,Z),("z",X,1,Z)):
        ops=openings(ax,ln); x=0
        while x<L-.3:
            n=min(1.6,L-x)
            if not any(abs(x+n/2-o[0])<(n+o[1])/2 and o[4]!="win" for o in ops): stick(p,r.choice(GRIME),ax,ln,f,x+n/2,-.40+.34,n,.68)
            x+=n
        for u,w,lo,hi,k in ops:
            if k=="win": stick(p,"dc_drip"+r.choice(("","2","3")),ax,ln,f,u,lo-.04-.32,w*.95,.64,0,.006)
        for _ in range(int(L*.7)):
            u=r.uniform(.2,L-.2); z=r.uniform(.7,2.4); hh=r.uniform(.2,.55)
            if all(abs(u-o[0])>o[1]/2+.25 for o in ops): stick(p,"dc_rust",ax,ln,f,u,z,hh*.22,hh,0,.007)
def lie(x,y,xs,ys,hg):
    """The height of that grid at a spot, whichever way each square was cut into triangles: what lies on it goes here."""
    i=max(0,min(len(xs)-2,next((k for k in range(len(xs)-1) if x<xs[k+1]),len(xs)-2))); j=max(0,min(len(ys)-2,next((k for k in range(len(ys)-1) if y<ys[k+1]),len(ys)-2)))
    x0,x1,y0,y1=xs[i],xs[i+1],ys[j],ys[j+1]; a,b=(x-x0)/(x1-x0),(y-y0)/(y1-y0); h00,h10,h01,h11=hg(x0,y0),hg(x1,y0),hg(x0,y1),hg(x1,y1)
    d1=h00+(h10-h00)*a+(h11-h10)*b if a>b else h00+(h11-h01)*a+(h01-h00)*b
    d2=h00+(h10-h00)*a+(h01-h00)*b if a+b<1 else h11+(h01-h11)*(1-a)+(h10-h11)*(1-b)
    return max(d1,d2)
def ground(p,mat,xs,ys,hg,hole):
    """The yard as a grid of quads, cut away where the stairs go down."""
    t=bmesh.new(); V={}
    def v(x,y,z):
        k=(round(x,4),round(y,4))
        if k not in V: V[k]=t.verts.new((x,y,z))
        return V[k]
    hx0,hx1,hy0,hy1=hole
    for y0,y1 in zip(ys,ys[1:]):
        for x0,x1 in zip(xs,xs[1:]):
            c=(hg(x0,y0),hg(x1,y0),hg(x1,y1),hg(x0,y1)); Z=lambda x,y:(lambda a,b:(c[0]*(1-a)+c[1]*a)*(1-b)+(c[3]*(1-a)+c[2]*a)*b)((x-x0)/(x1-x0),(y-y0)/(y1-y0))
            if x1<=hx0 or x0>=hx1 or y1<=hy0 or y0>=hy1: rects=[(x0,x1,y0,y1)]
            else:
                m0,m1=max(x0,hx0),min(x1,hx1); rects=[(x0,m0,y0,y1),(m1,x1,y0,y1),(m0,m1,y0,max(y0,hy0)),(m0,m1,min(y1,hy1),y1)]
            for a,b,d,e in rects:
                if b-a>.001 and e-d>.001: t.faces.new([v(x,y,Z(x,y)) for x,y in((a,d),(b,d),(b,e),(a,e))])
    p._add(t,mat,Matrix(),0,True)
def outside():
    p=Part("outside"); X,Z=14,11; h=W/2; r=random.Random(12); ridge=C+2.6; weather(p,X,Z)
    for s in(-1,1): e=(0-1.0 if s<0 else Z+1.0); a=[(-.6,e,C-.35),(X+.6,e,C-.35),(X+.6,Z/2,ridge),(-.6,Z/2,ridge)]; p.quad("roof",*(a if s<0 else a[::-1])); b=[(x,y,z-.06) for x,y,z in a]; p.quad("old_wood",*(b[::-1] if s<0 else b)); p.box("white_paint",(X/2,e,C-.38),(X+1.2,.04,.18))
    for x,s in((-h,-1),(X+h,1)):
        t=[(x,-h,C+.19),(x,Z+h,C+.19),(x,Z/2,ridge-.08)]; p.quad("siding",*((t[1],t[0],t[2],t[2]) if False else ((t[1],t[0],(x,Z/2-.01,ridge-.1),(x,Z/2+.01,ridge-.1)) if s<0 else (t[0],t[1],(x,Z/2+.01,ridge-.1),(x,Z/2-.01,ridge-.1)))))
    p.box("brick",(-.35,4.05,3),(.6,1.0,7),bevel=.01)
    for i in range(14): p.box("old_wood",(3.55+i*.5+.0,-1.35,-.03),(.488,2.45,.05),bevel=.004,uv="swap")
    for x in(3.5,5.7,8.3,10.4): p.lathe("white_paint",(x,-2.45,0),[(.07,0),(.07,.12),(.045,.18),(.05,1.1),(.045,2.0),(.07,2.1),(.07,2.45)],14)
    a=[(3,-2.95,2.35),(11,-2.95,2.35),(11,0,2.95),(3,0,2.95)]; p.quad("roof",*a); p.quad("blue_paint",*[(x,y,z-.05) for x,y,z in a][::-1]); p.box("white_paint",(7,-2.5,2.5),(7.6,.08,.16))
    for x0,x1 in((3.5,5.7),(8.3,10.4)): [p.box("white_paint",((x0+x1)/2,-2.45,z),(x1-x0,.05,.05)) for z in(.85,.18)]; [p.box("white_paint",(x0+.2+.16*i,-2.45,.5),(.03,.03,.66),bevel=.003) for i in range(int((x1-x0-.2)/.16))]
    for i in range(3): p.box("old_wood",(7,-2.75-.3*i,-.12-.13*i),(1.6,.32,.05))
    n=26; gx=lambda u:-22+u*58; gy=lambda v:-26+v*56; hg=lambda x,y:-.42 if (-4<x<18 and -12<y<14) else min(-.06 if (-21.5<x<-9.6 and -4.5<y<11.5) else 9,-.42+.35*math.sin(x*.21)*math.cos(y*.17)+.012*max(0,abs(x-7)-14)**1.6)   # kept under the barn floor
    ground(p,"grass",[gx(i/n) for i in range(n+1)],[gy(i/n) for i in range(n+1)],hg,BULK); drive=lambda u,v:(7+(u-.5)*(2.0+v*4)+math.sin(v*4)*.4,-3.1-v*22); p.sheet("gravel",lambda u,v:(*drive(u,v),lie(*drive(u,v),[gx(i/n) for i in range(n+1)],[gy(i/n) for i in range(n+1)],hg)+.025),6,24,two=False)
    spots=[]; k=0
    while len(spots)<34 and k<900:
        k+=1; x,y=r.uniform(-20,34),r.uniform(-24,28)
        if -3.5<x<17.5 and -11<y<14 or abs(x-7)<4.5 and y<0 or any((x-a)**2+(y-b)**2<7 for a,b in spots): continue
        spots.append((x,y))
    spots=[(x,y) for x,y in spots if not(-21.5<x<-9.5 and -5<y<12) and not(-9.5<x<-5 and 12.5<y<17) and not(-3<x<3.6 and 13.5<y<18)]      # not through the barn, the wind pump or the graves
    def branch(q,d,l,rad,dep):
        pts=[q]; 
        for i in range(4): d=(d+Vector((r.uniform(-.28,.28),r.uniform(-.28,.28),r.uniform(-.1,.16)))).normalized(); pts.append(pts[-1]+d*l/4)
        p.tube("bark",pts,rad,7 if dep>1 else 4,rad*.5)
        if dep>0:
            for i in range(3 if dep>1 else 2): branch(pts[r.choice((2,3,4))],(d*.7+Vector((r.uniform(-1,1),r.uniform(-1,1),r.uniform(-.1,.7)))).normalized(),l*r.uniform(.5,.72),rad*.48,dep-1)
    for x,y in spots: branch(Vector((x,y,hg(x,y)-.1)),Vector((r.uniform(-.1,.1),r.uniform(-.1,.1),1)),r.uniform(3.2,5),r.uniform(.12,.24),3)
    for s in(-1,1):
        for i in range(9): x=7+s*(3.2+1.6*i); p.box("grey_wood",(x,-11.5,.05),(.09,.09,1.1),(r.uniform(-5,5),r.uniform(-4,4),0)); i<8 and [p.box("grey_wood",(x+s*.8,-11.5,z),(1.62,.03,.1),(0,r.uniform(-3,3),0)) for z in(.15,.45)]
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
