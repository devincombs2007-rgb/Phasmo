# Everything past the yard: ground out to the horizon, the treeline, what stands against the sky, and the fence that
# says how far you can go. One pair of models per map. Own art only: the two tree textures are drawn here.
#   python3 horizon.py [farm] [ward]          (nothing named = both)
# Coordinates: x and y are Unity's x and z; z is up.
import os,sys,json,math,random
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
from PIL import Image, ImageDraw
OWN=RES+"/materials_maps.json"; TEX=RES+"/Textures"; FONTS=RES+"/Fonts"
MINE={
 "hz_trees":dict(tex="hz_trees",meters=0,metal=0,color=[.34,.35,.38],smooth=.02,own=1,leaf=1),
 "hz_treeline":dict(tex="hz_treeline",meters=0,metal=0,color=[.26,.28,.32],smooth=.02,own=1,leaf=1),
 "hz_dark":dict(tex="",meters=1,metal=0,color=[.055,.062,.075],smooth=.02),
 "hz_window":dict(tex="",meters=1,metal=0,color=[.40,.27,.12],smooth=.2,glow=[.85,.50,.17]),
}
if os.path.exists(OWN): MATS.update(json.load(open(OWN)))
MATS.update(MINE)
def record():
    old=json.load(open(OWN)) if os.path.exists(OWN) else {}; old.update(MINE)
    open(OWN,"w").write("{\n"+",\n".join(f'"{k}":{json.dumps(v,separators=(",",":"))}' for k,v in sorted(old.items()))+"\n}\n")

# ---------------------------------------------------------------- the two drawings
BARK=(92,86,76)
def _bare(d,r,x,y,a,l,w,depth):
    """A leafless tree: each limb throws off shorter, thinner ones."""
    x1,y1=x+math.sin(a)*l,y-math.cos(a)*l; d.line((x,y,x1,y1),fill=255,width=max(1,int(round(w))))
    if depth<=0 or l<5: return
    for k in range(r.randint(2,3)):
        t=r.uniform(.45,1.0); _bare(d,r,x+(x1-x)*t,y+(y1-y)*t,a+r.choice((-1,1))*r.uniform(.35,1.0),l*r.uniform(.56,.74),w*.58,depth-1)
    _bare(d,r,x1,y1,a+r.uniform(-.22,.22),l*.76,w*.68,depth-1)
def _pine(d,r,x,base,h,w):
    d.line((x,base,x,base-h*.97),fill=255,width=max(2,int(w*.08)))
    n=int(h/7)
    for i in range(n):
        t=i/n; y=base-h*(.08+.92*t); half=w*.5*(1-t)**.85+2
        for s in(-1,1):
            reach=half*r.uniform(.65,1.15); drop=r.uniform(4,11)
            d.polygon((x,y-7,x+s*reach,y+drop,x+s*reach*.45,y+2,x,y+5),fill=255)
def _save(mask,name):
    rgb=Image.new("RGB",mask.size,BARK); rgb.putalpha(mask); rgb.save(f"{TEX}/{name}.png",optimize=True); open(f"{TEX}/{name}.leaf","w").write("alpha-cut: keep the mips' coverage\n")
def draw():
    r=random.Random(91); S=2
    atlas=Image.new("L",(1024*S,512*S),0)
    for k,kind in enumerate(("bare","pine","bare","pine")):
        cell=Image.new("L",(256*S,512*S),0); d=ImageDraw.Draw(cell)
        if kind=="bare": _bare(d,r,128*S,511*S,r.uniform(-.05,.05),150*S,17*S,6)
        else: _pine(d,r,128*S,511*S,490*S,(200 if k==1 else 150)*S)
        atlas.paste(cell,(256*S*k,0))
    _save(atlas.resize((1024,512),Image.LANCZOS),"hz_trees")
    strip=Image.new("L",(1024*S,256*S),0); d=ImageDraw.Draw(strip)
    # trees stood shoulder to shoulder; anything that runs off one end comes back on the other
    for i in range(125):
        x=r.uniform(0,1024); h=r.uniform(60,232)*(1 if r.random()<.8 else .6); pine=r.random()<.48; seed=r.random()
        for wrap in(-1024,0,1024):
            q=random.Random(seed)
            if not -260<x+wrap<1284: continue
            if pine: _pine(d,q,(x+wrap)*S,256*S,h*S,h*.48*S)
            else: _bare(d,q,(x+wrap)*S,256*S,q.uniform(-.1,.1),h*.34*S,h*.045*S,5)
    for i in range(420):                                   # brush along the bottom, so nothing shows between the trunks
        x=r.uniform(0,1024); y=256-r.uniform(0,22); q=r.uniform(6,22)
        for wrap in(-1024,0,1024): d.ellipse(((x+wrap-q)*S,(y-q*.7)*S,(x+wrap+q)*S,(y+q)*S),fill=255)
    d.rectangle((0,244*S,1024*S,256*S),fill=255); d.rectangle((0,0,1024*S,3*S),fill=0)
    _save(strip.resize((1024,256),Image.LANCZOS),"hz_treeline")

# ---------------------------------------------------------------- pieces
def card(p,mat,a,b,c,d,uv):
    p.quad(mat,a,b,c,d); f=p.bm.faces[-1]
    for l,q in zip(f.loops,uv): l[p.uv].uv=q
def tree_card(p,r,x,y,z,h,yaw):
    k=r.randrange(4); u0,u1=k/4+.002,(k+1)/4-.002; w=h*.5
    for a in(yaw,yaw+math.pi/2):
        dx,dy=math.cos(a)*w/2,math.sin(a)*w/2
        card(p,"hz_trees",(x-dx,y-dy,z),(x+dx,y+dy,z),(x+dx,y+dy,z+h),(x-dx,y-dy,z+h),((u0,.004),(u1,.004),(u1,.996),(u0,.996)))
def wall_of_trees(p,r,ground,pts,height,step,skip):
    """A curtain of forest along a closed line."""
    run=0
    for (ax,ay),(bx,by) in zip(pts,pts[1:]+pts[:1]):
        L=math.hypot(bx-ax,by-ay); n=max(1,int(L/step))
        for i in range(n):
            x0,y0=ax+(bx-ax)*i/n,ay+(by-ay)*i/n; x1,y1=ax+(bx-ax)*(i+1)/n,ay+(by-ay)*(i+1)/n; seg=math.hypot(x1-x0,y1-y0)
            h=height*r.uniform(.7,1.3); u0=run/(height*4); run+=seg; u1=run/(height*4)
            if skip((x0+x1)/2,(y0+y1)/2,seg/2): continue
            z0,z1=ground(x0,y0)-.5,ground(x1,y1)-.5
            card(p,"hz_treeline",(x0,y0,z0),(x1,y1,z1),(x1,y1,z1+h),(x0,y0,z0+h),((u0,.004),(u1,.004),(u1,.996),(u0,.996)))
def ring(r,bounds,off,jitter,every=13):
    """The line `off` metres outside a rectangle, roughened."""
    x0,y0,x1,y1=bounds[0]-off,bounds[1]-off,bounds[2]+off,bounds[3]+off; out=[]
    for (ax,ay),(bx,by) in (((x0,y0),(x1,y0)),((x1,y0),(x1,y1)),((x1,y1),(x0,y1)),((x0,y1),(x0,y0))):
        n=max(2,int(math.hypot(bx-ax,by-ay)/every))
        for i in range(n): out.append((ax+(bx-ax)*i/n+r.uniform(-jitter,jitter),ay+(by-ay)*i/n+r.uniform(-jitter,jitter)))
    return out
def hills(p,r,cx,cy,radius,low,high,n=96):
    """The far ridge: a jagged dark band right round, so the sky never meets flat ground."""
    pts=[]
    for i in range(n):
        a=i/n*math.tau; h=low+(high-low)*(.5+.3*math.sin(a*3+1.3)+.2*math.sin(a*7+.4)); pts.append((cx+math.cos(a)*radius,cy+math.sin(a)*radius,h))
    for (ax,ay,ah),(bx,by,bh) in zip(pts,pts[1:]+pts[:1]):
        mx,my,mh=(ax+bx)/2,(ay+by)/2,(ah+bh)/2+r.uniform(.4,2.2)
        p.quad("hz_dark",(ax,ay,-6),(mx,my,-6),(mx,my,mh),(ax,ay,ah)); p.quad("hz_dark",(mx,my,-6),(bx,by,-6),(bx,by,bh),(mx,my,mh))
def gable(p,x,y,z,yaw,w,d,eave,ridge,windows=()):
    """A house seen from far off: black against black, and perhaps somebody still up."""
    c,s=math.cos(yaw),math.sin(yaw); P=lambda u,v,h:(x+u*c-v*s,y+u*s+v*c,z+h)
    p.box("hz_dark",P(0,0,eave/2),(w,d,eave),(0,0,math.degrees(yaw)),bevel=0)
    for side in(-1,1): p.quad("hz_dark",P(-w/2,side*d/2,eave),P(w/2,side*d/2,eave),P(w/2,0,ridge),P(-w/2,0,ridge))
    for end in(-1,1): p.quad("hz_dark",P(end*w/2,-d/2,eave),P(end*w/2,d/2,eave),P(end*w/2,.01,ridge),P(end*w/2,-.01,ridge))
    p.box("hz_dark",P(w*.3,0,ridge-.2),(.5,.5,1.4),(0,0,math.degrees(yaw)),bevel=0)
    for u,h,ww,hh in windows:                               # on the face towards +v
        v=d/2+.06; p.quad("hz_window",P(u-ww/2,v,h),P(u+ww/2,v,h),P(u+ww/2,v,h+hh),P(u-ww/2,v,h+hh))
        p.box("hz_dark",P(u,v+.02,h+hh/2),(.07,.03,hh),(0,0,math.degrees(yaw)),bevel=0); p.box("hz_dark",P(u,v+.02,h+hh/2),(ww,.03,.07),(0,0,math.degrees(yaw)),bevel=0)
def facing(x,y,tx,ty): return math.atan2(ty-y,tx-x)-math.pi/2        # so that +v looks at (tx,ty)
def mast(p,x,y,z,h):
    legs=[(x+math.cos(a)*1.3,y+math.sin(a)*1.3) for a in(0,2.094,4.189)]
    for lx,ly in legs: p.tube("hz_dark",[(lx,ly,z),(x,y,z+h)],.09,3)
    for k in range(1,9):
        t=k/9; q=[(lx+(x-lx)*t,ly+(y-ly)*t,z+h*t) for lx,ly in legs]
        for i in range(3): p.tube("hz_dark",[q[i],q[(i+1)%3]],.04,3)
    p.box("led_red",(x,y,z+h+.25),(.42,.42,.42),bevel=0); p.box("led_red",(x,y,z+h*.55),(.3,.3,.3),bevel=0)
def lettering(p,mat,s,size,at,normal):
    cu=bpy.data.curves.new("t","FONT"); cu.body=s; cu.font=bpy.data.fonts.load(os.path.join(FONTS,"type.ttf"),check_existing=True); cu.size=size; cu.align_x="CENTER"; cu.align_y="CENTER"; cu.resolution_u=1
    o=bpy.data.objects.new("t",cu); bpy.context.collection.objects.link(o); me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); bpy.data.curves.remove(cu)
    bm=bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    for l in list(bm.loops.layers.uv.values()): bm.loops.layers.uv.remove(l)
    p._add(bm,mat,Matrix.Translation(at)@Matrix.Rotation(math.atan2(normal[0],-normal[1]),4,"Z")@Matrix.Rotation(math.radians(90),4,"X"))
def barrier(p,r,ground,x0,x1,y,words="ROAD CLOSED"):
    """Sawhorses across the way out, chevrons and a notice."""
    n=max(1,round((x1-x0)/2.4)); w=(x1-x0)/n
    for i in range(n):
        cx=x0+w*(i+.5); z=ground(cx,y); tilt=r.uniform(-2.5,2.5); off=r.uniform(-.12,.12)
        for s in(-1,1):
            for q in(-1,1): p.box("grey_wood",(cx+s*(w/2-.18),y+off+q*.2,z+.5),(.09,.08,1.12),(q*19,0,0))
        for h in(.55,.98):
            p.box("white_paint",(cx,y+off,z+h),(w-.06,.05,.2),(0,tilt,0),bevel=.006)
            k=int((w-.3)/.34)
            for j in range(k):
                u=cx-(k-1)*.17+j*.34
                for face in(-1,1): p.box("red_plastic",(u,y+off+face*.028,z+h),(.11,.004,.24),(0,35+tilt,0),bevel=0)
        if i==n//2:
            p.box("white_paint",(cx,y+off,z+1.36),(1.5,.05,.38),bevel=.008)
            for face in(-1,1): lettering(p,"black_metal",words,.17,(cx,y+off+face*.032,z+1.36),(0,face))
def log(p,r,ground,x0,y0,x1,y1,rad):
    """A tree that came down and was never cleared."""
    pts=[]
    for i in range(7):
        t=i/6; x,y=x0+(x1-x0)*t+r.uniform(-.15,.15),y0+(y1-y0)*t+r.uniform(-.15,.15); pts.append((x,y,ground(x,y)+rad*(.8-.35*t)))
    p.tube("bark",pts,rad,9,rad*.4)
    for i in range(1,6):
        for _ in range(2):
            b=Vector(pts[i]); d=Vector((r.uniform(-1,1),r.uniform(-1,1),r.uniform(.2,1))).normalized(); l=r.uniform(.4,1.3)
            p.tube("bark",[b,b+d*l*.6,b+d*l+Vector((0,0,r.uniform(-.2,.3)))],rad*.22,4,.015)
    p.ball("old_wood",(x0,y0,ground(x0,y0)+rad*.8),rad*.9,(1,.35,1),(0,0,math.degrees(math.atan2(y1-y0,x1-x0))+90))
def brush(p,r,ground,x,y,size):
    z=ground(x,y)-.05
    for _ in range(int(16*size)):
        a=r.uniform(0,math.tau); q=Vector((x+r.uniform(-.25,.25),y+r.uniform(-.25,.25),z)); d=Vector((math.cos(a)*r.uniform(.1,.7),math.sin(a)*r.uniform(.1,.7),1)).normalized(); l=r.uniform(.45,1.25)*size
        m=q+d*l*.6; p.tube("bark",[q,m,m+Vector((d.x*l*.5+r.uniform(-.15,.15),d.y*l*.5+r.uniform(-.15,.15),d.z*l*.25))],.012,3,.004)
def wire_fence(p,r,ground,ax,ay,bx,by):
    """Leaning posts and three strands of wire."""
    L=math.hypot(bx-ax,by-ay); n=max(1,round(L/2.5)); posts=[]
    for i in range(n+1):
        x,y=ax+(bx-ax)*i/n,ay+(by-ay)*i/n; z=ground(x,y); lean=(r.uniform(-.05,.05),r.uniform(-.05,.05))
        p.box("grey_wood",(x+lean[0]/2,y+lean[1]/2,z+.6),(.11,.11,1.36),(-lean[1]*40,lean[0]*40,r.uniform(0,40)),bevel=.012); posts.append((x+lean[0],y+lean[1],z))
    for a,b in zip(posts,posts[1:]):
        for h in(.42,.78,1.15):
            sag=r.uniform(.01,.06); m=((a[0]+b[0])/2,(a[1]+b[1])/2,(a[2]+b[2])/2+h-sag)
            p.tube("rust",[(a[0],a[1],a[2]+h),m,(b[0],b[1],b[2]+h)],.007,3)

def terrain(p,mat_of,xs,ys,height,inside,lift=0):
    """One sheet of ground per material, sharing vertices, everywhere `inside` says is not already there."""
    meshes={}
    for y0,y1 in zip(ys,ys[1:]):
        for x0,x1 in zip(xs,xs[1:]):
            cx,cy=(x0+x1)/2,(y0+y1)/2
            if inside(cx,cy): continue
            m=mat_of(cx,cy)
            if m is None: continue
            t,V=meshes.setdefault(m,(bmesh.new(),{}))
            def v(x,y):
                k=(round(x,4),round(y,4))
                if k not in V: V[k]=t.verts.new((x,y,height(x,y)+lift))
                return V[k]
            t.faces.new((v(x0,y0),v(x1,y0),v(x1,y1),v(x0,y1)))
    for m,(t,V) in meshes.items(): p._add(t,m,Matrix(),0,True)
smooth=lambda t: 0 if t<=0 else 1 if t>=1 else t*t*(3-2*t)
def roll(x,y): return 1.1*math.sin(x*.043+1.1)*math.cos(y*.037)+.7*math.sin(x*.019+y*.023)

# ---------------------------------------------------------------- the farm
FARM_BOUNDS=(-21.8,-25.85,34.4,27.5)          # the same numbers as make_house.py's bounds
def yard(x,y):
    """The yard's own height, as house.outside() has it."""
    if -4<x<18 and -12<y<14: return -.42
    h=-.42+.35*math.sin(x*.21)*math.cos(y*.17)+.012*max(0,abs(x-7)-14)**1.6
    return min(-.06,h) if -21.5<x<-9.6 and -4.5<y<11.5 else h
GX=[-22+i/26*58 for i in range(27)]; GY=[-26+i/26*56 for i in range(27)]
def farm_ground(x,y):
    cx,cy=min(36,max(-22,x)),min(30,max(-26,y)); d=math.hypot(x-cx,y-cy)
    if d==0: return yard(x,y)
    t=smooth(d/14); h=yard(cx,cy)*(1-t)-.40*t
    return h+roll(x,y)*smooth((d-22)/45)*smooth((abs(y+29.35)-5)/14)          # the road stays level
FXS=[-170,-125,-92,-70,-54,-42,-34,-28,-25]+GX+[39,44,50,58,70,88,112,145,184]
FYS=[-170,-125,-92,-70,-54,-44,-37,-31.5,-29.35,-27.2]+GY+[33,37,43,51,62,78,100,132,170]
def farm_horizon():
    p=Part("farm_horizon"); r=random.Random(311); inside=lambda x,y:-22<x<36 and -26<y<30
    road=lambda x,y:-31.5<y<-27.2
    def mat(x,y):
        if road(x,y): return None
        if 3.8<x<10.6 and -27.2<y<-26: return "gravel"              # the drive, meeting the road
        d=math.hypot(x-min(36,max(-22,x)),y-min(30,max(-26,y))); return "grass" if d<12 else "field"
    terrain(p,mat,FXS,FYS,farm_ground,inside)
    terrain(p,lambda x,y:"gravel" if road(x,y) else None,FXS,FYS,farm_ground,inside,.035)
    terrain(p,lambda x,y:"field" if road(x,y) else None,FXS,FYS,farm_ground,inside,-.02)
    near_road=lambda x,y,m: -33.5-m<y<-25.5+m
    neighbour=(54,47)
    def in_the_way(x,y,half):                                                  # leave a gap to see the neighbour through
        ax,ay=7,5; bx,by=neighbour; t=max(0,min(1,((x-ax)*(bx-ax)+(y-ay)*(by-ay))/((bx-ax)**2+(by-ay)**2)))
        return near_road(x,y,half*.4) or math.hypot(x-ax-(bx-ax)*t,y-ay-(by-ay)*t)<half*.8+1.5 and t>.5
    # single trees and stands between the fence and the forest
    n=0; tries=0
    while n<230 and tries<4000:
        tries+=1; x,y=r.uniform(-50,62),r.uniform(-52,56)
        x0,y0,x1,y1=FARM_BOUNDS; d=math.hypot(x-min(x1,max(x0,x)),y-min(y1,max(y0,y)))
        if not 3.5<d<25 or near_road(x,y,1.5) or in_the_way(x,y,3): continue
        if r.random()>(.35 if d<10 else .9): continue
        n+=1; tree_card(p,r,x,y,farm_ground(x,y)-.25,r.uniform(3.6,6) if d<10 else r.uniform(5,9.5),r.uniform(0,math.pi))
    wall_of_trees(p,r,farm_ground,ring(r,FARM_BOUNDS,24,3),7.0,12,in_the_way)
    wall_of_trees(p,r,farm_ground,ring(r,FARM_BOUNDS,46,5,18),10.0,17,in_the_way)
    wall_of_trees(p,r,farm_ground,ring(r,FARM_BOUNDS,78,8,26),13.0,25,lambda x,y,h:near_road(x,y,0))
    hills(p,r,6,1,150,7,19)
    # what stands against the sky
    gable(p,*neighbour,farm_ground(*neighbour),facing(*neighbour,7,5),9,6.5,3.6,6.4,windows=((-2.4,1.3,.9,1.1),(2.1,1.3,.9,1.1)))
    gable(p,62,42,farm_ground(62,42),facing(62,42,7,5)+.5,11,8,3.0,5.6)
    cx,cy=-66,50; z=farm_ground(cx,cy); yaw=facing(cx,cy,7,5); gable(p,cx,cy,z,yaw,10,6,4.5,7.5)
    p.box("hz_dark",(cx-4,cy-3,z+6),(3,3,12),bevel=0); p.cyl("hz_dark",(cx-4,cy-3,z+15.5),2.1,7,r2=.05,n=4,bevel=0)
    ex,ey=74,-52; z=farm_ground(ex,ey)
    for k in(0,1): p.cyl("hz_dark",(ex+k*4.6,ey,z+7),2.2,14,n=14,bevel=0)
    p.box("hz_dark",(ex+2.3,ey,z+16),(3,2.6,4.4),bevel=0); p.box("hz_dark",(ex+7,ey,z+3),(6,5,6),bevel=0)
    mast(p,-58,-74,farm_ground(-58,-74),27)
    return p
def farm_fence():
    p=Part("farm_fence"); r=random.Random(57); x0,y0,x1,y1=FARM_BOUNDS; G=farm_ground; gap=(3.4,10.4)
    for a in(((x0,y0),(gap[0]-.15,y0)),((gap[1]+.15,y0),(x1,y0)),((x1,y0),(x1,y1)),((x1,y1),(x0,y1)),((x0,y1),(x0,y0))): wire_fence(p,r,G,*a[0],*a[1])
    barrier(p,r,G,gap[0],gap[1],y0)
    log(p,r,G,-14.5,y1+.42,-7.2,y1+.5,.36); log(p,r,G,12.5,y1+.5,19.6,y1+.36,.30); log(p,r,G,x1+.42,-2.0,x1+.36,4.6,.28); log(p,r,G,x0-.45,19.5,x0-.4,25.4,.33)
    # brush grown up through the wire, thickest where there is nothing else to look at
    for (ax,ay),(bx,by) in (((x0,y1),(x1,y1)),((x1,y0),(x1,y1)),((x0,y0),(x0,y1)),((x0,y0),(x1,y0))):
        L=math.hypot(bx-ax,by-ay); q=r.uniform(1,3)
        while q<L:
            x,y=ax+(bx-ax)*q/L,ay+(by-ay)*q/L; q+=r.uniform(2.2,6)
            if gap[0]-1<x<gap[1]+1 and y<y0+1: continue
            ox=-.4 if x==x0 else .4 if x==x1 else r.uniform(-.35,.35); oy=-.4 if y==y0 else .4 if y==y1 else r.uniform(-.35,.35); brush(p,r,G,x+ox,y+oy,r.uniform(.6,1.25))
    return p

# ---------------------------------------------------------------- the East Ward
WARD_BOUNDS=(-7,-26.4,31,22)
def sheet_z(u,v): return -.42-.004+max(0,math.hypot(-34+u*92-12,-44+v*92-7)-30)*.018*(1+math.sin(u*23)*math.cos(v*19))      # ward.outside()'s own ground
WX=[-34+i/40*92 for i in range(41)]; WY=[-44+i/40*92 for i in range(41)]
def ward_ground(x,y):
    """Inside the ward's sheet, the same triangles' corners; past it, carried out and rolled."""
    cx,cy=min(58,max(-34,x)),min(48,max(-44,y)); d=math.hypot(x-cx,y-cy)
    i=min(39,max(0,int((cx+34)/2.3))); j=min(39,max(0,int((cy+44)/2.3))); a,b=(cx-WX[i])/2.3,(cy-WY[j])/2.3
    H=lambda i,j:sheet_z(i/40,j/40); h=(H(i,j)*(1-a)+H(i+1,j)*a)*(1-b)+(H(i,j+1)*(1-a)+H(i+1,j+1)*a)*b
    return h if d==0 else h+roll(x,y)*smooth((d-4)/40)*smooth((abs(y+29.35)-5)/14)
def ward_horizon():
    p=Part("ward_horizon"); r=random.Random(812); G=ward_ground
    xs=[-170,-125,-92,-68,-50,-41]+WX+[66,76,90,112,145,184]; ys=[-170,-125,-92,-68,-54]+WY+[55,65,80,104,135,170]
    road=lambda x,y:-31.5<y<-27.2
    terrain(p,lambda x,y:"grass" if math.hypot(x-min(58,max(-34,x)),y-min(48,max(-44,y)))<14 else "field",xs,ys,G,lambda x,y:-34<x<58 and -44<y<48)
    # the road carries on both ways past the piece by the gate
    for a,b in((-170,-9),(33,184)):
        rx=[a]+[x for x in xs if a<x<b]+[b]; terrain(p,lambda x,y:"gravel",rx,[-31.5,-29.35,-27.2],G,lambda x,y:False,.06)
    near_road=lambda x,y,m: -33.5-m<y<-25.5+m
    n=0; tries=0
    while n<210 and tries<4000:
        tries+=1; x,y=r.uniform(-34,58),r.uniform(-52,50)
        x0,y0,x1,y1=WARD_BOUNDS; d=math.hypot(x-min(x1,max(x0,x)),y-min(y1,max(y0,y)))
        if not 4<d<28 or near_road(x,y,1.5) or math.hypot(x-36,y-34)<8: continue
        if r.random()>(.35 if d<11 else .9): continue
        n+=1; tree_card(p,r,x,y,G(x,y)-.25,r.uniform(3.6,6.5) if d<11 else r.uniform(5,10),r.uniform(0,math.pi))
    gap=lambda x,y,h:near_road(x,y,h*.4)
    wall_of_trees(p,r,G,ring(r,WARD_BOUNDS,28,3),7.5,12,gap)
    wall_of_trees(p,r,G,ring(r,WARD_BOUNDS,50,5,18),10.5,17,gap)
    wall_of_trees(p,r,G,ring(r,WARD_BOUNDS,80,8,26),13.5,25,lambda x,y,h:near_road(x,y,0))
    hills(p,r,12,0,150,7,18)
    # the county town, the laundry chimney and a mast
    for x,y,w,lit in((-66,36,16,((-4,3.4,.9,1.2),(2,1.2,.9,1.2),(5,3.4,.9,1.2))),(-74,18,9,((1,1.4,.9,1.1),)),(-70,52,11,())):
        gable(p,x,y,G(x,y),facing(x,y,12,7),w,8,5.4,8.2,windows=lit)
    z=G(70,58); p.cyl("hz_dark",(70,58,z+11),1.5,22,r2=1.0,n=12,bevel=0); gable(p,62,54,G(62,54),facing(62,54,12,7),14,9,4.5,7)
    mast(p,-40,-92,G(-40,-92),30)
    return p
def ward_fence():
    p=Part("ward_fence"); r=random.Random(23); x0,y0,x1,y1=WARD_BOUNDS; G=ward_ground; gap=(9.4,15.0)
    for a in(((x0,y0),(gap[0]-.15,y0)),((gap[1]+.15,y0),(x1,y0)),((x0,-12.5),(x0,y0)),((x1,y0),(x1,-12.5))): wire_fence(p,r,G,*a[0],*a[1])
    barrier(p,r,G,gap[0],gap[1],y0)
    log(p,r,G,-5.8,y0-.5,1.4,y0-.42,.34); log(p,r,G,20.5,y0-.4,28,y0-.48,.30)
    for (ax,ay),(bx,by) in (((x0,y0),(x1,y0)),((x0,y0),(x0,-12.8)),((x1,y0),(x1,-12.8))):
        L=math.hypot(bx-ax,by-ay); q=r.uniform(1,3)
        while q<L:
            x,y=ax+(bx-ax)*q/L,ay+(by-ay)*q/L; q+=r.uniform(2.2,5.5)
            if gap[0]-1<x<gap[1]+1 and y<y0+1: continue
            ox=-.4 if x==x0 else .4 if x==x1 else r.uniform(-.3,.3); oy=-.4 if y==y0 else r.uniform(-.3,.3); brush(p,r,G,x+ox,y+oy,r.uniform(.6,1.2))
    return p

if __name__=="__main__":
    only=sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else sys.argv[1:]
    draw(); record()
    for which in("farm","ward"):
        if only and which not in only: continue
        for f in((farm_horizon,farm_fence) if which=="farm" else (ward_horizon,ward_fence)):
            reset(); o=f().obj(); sharp(o); v,t=export(f"{RES}/Models/{f.__name__}.bytes",o); print(f.__name__,"vertices",v,"triangles",t)
