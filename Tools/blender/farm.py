import math
# The farm you can see from the yard and the windows: barn, silo, dead corn, power line, a car nobody came back for. Real scanned surfaces and props.
import random; from assets import *; from real import Done; import house
G=-.42; hg=lambda x,y:G if (-4<x<18 and -12<y<14) else G+.35*math.sin(x*.21)*math.cos(y*.17)+.012*max(0,abs(x-7)-14)**1.6
def barn(p,cx,cy,w=9,d=13,h=4.2):
    z0=hg(cx,cy)-.3; x0,x1,y0,y1=cx-w/2,cx+w/2,cy-d/2,cy+d/2; r1=h+2.1; r2=h+3.5; k=w*.29; T=.12
    for y,s in((y0,-1),(y1,1)):
        for a,b in((x0,cx-1.6),(cx+1.6,x1)): p.box("barn_wood",((a+b)/2,y,z0+h/2),(b-a,T,h),bevel=0)
        p.box("barn_wood",(cx,y,z0+3.55+(h-3.55)/2),(3.2,T,h-3.55),bevel=0)
        pr=[(x0,z0+h),(x1,z0+h),(cx+w/2-w/2+k,z0+r1),(cx-k,z0+r1)]; q=[(a,y+s*.0,z) for a,z in pr]; p.quad("barn_wood",*(q if s<0 else q[::-1])); q=[(cx-k,y,z0+r1),(cx+k,y,z0+r1),(cx+.01,y,z0+r2),(cx-.01,y,z0+r2)]; p.quad("barn_wood",*(q if s<0 else q[::-1])); p.box("black_metal",(cx,y+s*.07,z0+h+.9),(1.1,.03,1.2),bevel=0); [p.box("white_paint",(cx+a,y+s*.1,z0+h+.9),(.1,.04,1.36),bevel=.004) for a in(-.6,.6)]
    for x in(x0,x1): p.box("barn_wood",(x,cy,z0+h/2),(T,d,h),bevel=0)
    for s in(-1,1):
        a,b=(cx+s*(w/2+.35),z0+h-.25),(cx+s*k,z0+r1); c=(cx,z0+r2); yy=(y0-.5,y1+.5)
        for (xa,za),(xb,zb) in((a,b),(b,c)):
            q=[(xa,yy[0],za+.06),(xa,yy[1],za+.06),(xb,yy[1],zb+.06),(xb,yy[0],zb+.06)]; p.quad("tin_roof",*(q if s<0 else q[::-1])); q=[(x,y,z-.05) for x,y,z in q]; p.quad("old_wood",*(q[::-1] if s<0 else q))
    # doors: one hangs open, black behind it
    for s,ang in((-1,8),):                                   # the other half swings, so the game hangs it
        o=Part("d"); a=math.radians(-90-ang) if s<0 else math.radians(ang); hx=cx+s*1.6
        for i in range(8): u=.1+.2*i; dx=(-s*u)*math.cos(math.radians(ang)); dy=-u*math.sin(math.radians(ang)); p.box("barn_wood",(hx+dx,y0-.08+dy,z0+1.75),(.19,.05,3.4),(0,0,s*ang),bevel=.004)
        p.tube("white_paint",[(hx,y0-.12,z0+.2),(hx-s*1.55*math.cos(math.radians(ang)),y0-.12-1.55*math.sin(math.radians(ang)),z0+3.3)],.05,4)
    p.box("bark",(cx,cy,z0+.31),(w-.3,d-.3,.02),bevel=0)
    for x,y,a in((cx+2.6,cy+1,14),(cx+2.9,cy+2.2,-9),(cx-2.8,cy+3,30)): p.cyl("hay",(x,y,z0+.95),.62,1.2,(0,90,a),n=22,bevel=.05)
def silo(p,x,y,r=1.75,h=9):
    z=hg(x,y)-.3; p.cyl("silo_metal",(x,y,z+h/2),r,h,n=36,bevel=0); p.lathe("silo_metal",(x,y,z+h),[(r+.05,0),(r*.92,.55),(r*.62,1.15),(r*.2,1.5),(0,1.55)],36); [p.lathe("black_metal",(x,y,z+.9*i+.4),[(r+.005,0),(r+.03,.02),(r+.03,.06),(r+.005,.08)],36) for i in range(9)]
    for s in(-1,1): p.tube("black_metal",[(x+s*.2,y-r-.12,z),(x+s*.2,y-r-.12,z+h)],.018,5)
    [p.tube("black_metal",[(x-.2,y-r-.12,z+.3*i),(x+.2,y-r-.12,z+.3*i)],.012,4) for i in range(1,30)]
def weather(p,cx,cy,sx,sy,w=9,d=13):
    """Rust weeping down the silo's seams, and damp climbing the foot of the barn."""
    r=random.Random(63)
    def card(mat,c,across,wide,tall): c=Vector(c); t=Vector(across)*wide/2; u=Vector((0,0,tall/2)); p.quad(mat,c-t-u,c+t-u,c+t+u,c-t+u,uv=1)
    zs=hg(sx,sy)-.3
    for _ in range(22):
        a=r.uniform(0,6.28); hh=r.uniform(.7,2.6); top=zs+.9*r.randint(3,9)+.42; R=1.75+.045
        card("dc_rust",(sx+R*math.cos(a),sy+R*math.sin(a),top-hh/2),(-math.sin(a),math.cos(a),0),hh*.13,hh)
    zb=hg(cx,cy)-.3; x0,x1,y0,y1=cx-w/2,cx+w/2,cy-d/2,cy+d/2
    for a,b,n in(((x0,y0),(cx-1.65,y0),(0,-1)),((cx+1.65,y0),(x1,y0),(0,-1)),((x1,y0),(x1,y1),(1,0)),((x1,y1),(x0,y1),(0,1)),((x0,y1),(x0,y0),(-1,0))):
        a,b,o=Vector((*a,0)),Vector((*b,0)),Vector((*n,0))*.068; L=(b-a).length; k=max(1,round(L/1.7)); t=(b-a)/L
        for i in range(k):
            m=a+(b-a)*((i+.5)/k)+o; g=hg(m.x,m.y); card(r.choice(("dc_grime","dc_grime2","dc_grime3")),(m.x,m.y,g+.45),t,L/k,.95)
def farm():
    p=Part("farm"); r=random.Random(77); barn(p,-15.5,3.5); silo(p,-14.4,13.4); weather(p,-15.5,3.5,-14.4,13.4)
    # far fields and the road out
    for x0,y0,x1,y1,m in((-90,-90,104,-26,"field"),(-90,30,104,100,"field"),(-90,-26,-22,30,"field"),(36,-26,104,30,"field")): z=G+(.1 if m=="field" else 0); p.quad(m,(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z))
    p.quad("gravel",(-90,-31.5,G+.14),(104,-31.5,G+.14),(104,-27.2,G+.14),(-90,-27.2,G+.14))
    # power line along the road and one drop to the house
    tops=[]
    for i in range(7):
        x=-44+i*17; y=-26.2; z=G; p.cyl("grey_wood",(x,y,z+4),.13,8.4,(r.uniform(-2,2),r.uniform(-2,2),0),n=10,r2=.10); p.box("grey_wood",(x,y,z+7.5),(2.1,.1,.12)); [p.lathe("glass",(x+a,y,z+7.56),[(.03,0),(.045,.05),(.02,.1)],8) for a in(-.9,-.3,.9)]; tops.append((x,y,z+7.66))
    for a,b in zip(tops,tops[1:]):
        for o in(-.9,-.3,.9): p.tube("black_metal",[(a[0]+o+(b[0]-a[0])*t,a[1],a[2]-3.2*t*(1-t)) for t in [k/10 for k in range(11)]],.012,3)
    a,b=tops[3],(13.6,.0,2.85); p.tube("black_metal",[(a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,a[2]+(b[2]-a[2])*t-2.6*t*(1-t)) for t in [k/14 for k in range(15)]],.014,3)
    # tyre swing
    tx,ty=-2.6,-8.2; z=hg(tx,ty); br=[(tx-2.4,ty+.2,z-.1),(tx-2.3,ty+.15,z+1.6),(tx-2.0,ty+.1,z+3.0),(tx-1.0,ty,z+3.9),(tx+.4,ty-.1,z+4.25),(tx+1.6,ty-.1,z+4.4)]; p.tube("bark",br,.26,10,r2=.07); p.tube("bark",[(tx-2.0,ty+.1,z+3.0),(tx-2.5,ty+.6,z+4.6),(tx-2.2,ty+1.0,z+6.2)],.16,8,r2=.04)
    # outhouse, clothesline with a sheet left on it
    ox,oy=18.6,9.6; oz=hg(ox,oy); [p.box("grey_wood",(ox+a,oy+b,oz+1.05),(c,d,2.2),bevel=.004) for a,b,c,d in((-.55,0,.05,1.1),(.55,0,.05,1.1),(0,.55,1.1,.05))]; p.box("grey_wood",(ox-.62,oy-.85,oz+1.0),(.05,.62,2.0),(0,0,24),bevel=.004); p.box("tin_roof",(ox,oy,oz+2.25),(1.4,1.5,.04),(7,0,0),bevel=0)
    for x in(16.6,21.0): p.cyl("grey_wood",(x,2.6,hg(x,2.6)+1),.05,2.2,n=8); 
    p.tube("canvas",[(16.6,2.6,hg(16.6,2.6)+2.02),(18.8,2.6,hg(18.8,2.6)+1.86),(21.0,2.6,hg(21,2.6)+2.02)],.007,4)
    T=[p]
    T.append(A("covered_car",loc=(20.2,-6.6,hg(20.2,-6.6)-.02),rot=-22,size=2048)); T.append(A("portable_generator",loc=(13.9,-8.4,G),rot=30,tris=9000)); T.append(A("metal_jerrycan",loc=(13.3,-9.0,G),rot=70,tris=4000)); T.append(A("Barrel_01",loc=(-9.9,-2.0,hg(-9.9,-2)))); T.append(A("Barrel_01",loc=(-9.2,-2.5,hg(-9.2,-2.5)),rot=80)); T.append(A("wooden_ladder",loc=(-10.6,4.2,hg(-10.6,4.2)),rot=80)); T.append(A("rusted_spade_01",loc=(3.2,-1.0,-.0),tilt=(-12,0),rot=170,tris=4000)); T.append(A("wooden_axe",loc=(-2.0,3.0,hg(-2,3)+.42),tilt=(160,0),rot=40)); T.append(A("tree_stump_01",loc=(-2.1,3.0,hg(-2,3)-.04),size=1024,tris=7000,scale=.8) if os.path.exists(SRC+"/polyhaven-models-nature-5/tree_stump_01/2k") else p if False else A("Barrel_01",loc=(-2.2,3,hg(-2,3)-.5)))
    T.append(A("old_tyre",loc=(16.2,-9.3,hg(16.2,-9.3)-.04),tilt=(88,0))); T.append(A("large_iron_gate",loc=(7.0,-13.0,G),rot=0,tris=22000,size=2048)); T.append(A("wheelchair_01",loc=(4.6,-1.7,.0),rot=150,tris=14000)); T.append(A("trashbag",loc=(10.9,-.55,.0),rot=40)); T.append(A("cardboard_box_01",loc=(3.9,-.6,.0),rot=20,tris=3000)); T.append(A("dead_tree_trunk_02",loc=(-3.4,12.6,hg(-3.4,12.6)-.1),rot=20,tris=9000)); return Done(merge("farm",*T))
from assets import load as A
MATS["corn"]["two"]=1; ADDED["corn"]=MATS["corn"]
def corn():
    """A dead cornfield nobody cut."""
    p=Part("corn"); r=random.Random(5); t=bmesh.new(); uv=t.loops.layers.uv.new("UVMap"); n=0
    def leaf(b,d,l,w,dr):
        s=Vector((-d.y,d.x,0))*w; pts=[]; 
        for k in range(5): q=k/4; pts.append(b+d*l*q*(1-.25*q)+Vector((0,0,l*(.55*q-dr*q*q))))
        pv=None
        for k,c in enumerate(pts):
            ww=s*(1-(k/4)**1.6)*(.5+min(1,k)); a,e=t.verts.new(c-ww),t.verts.new(c+ww)
            if pv:
                f=t.faces.new((pv[0],pv[1],e,a)); 
                for lp,u in zip(f.loops,((0,(k-1)/4),(1,(k-1)/4),(1,k/4),(0,k/4))): lp[uv].uv=(u[0]*.12,u[1]*.5)
            pv=(a,e)
    def field(x0,x1,y0,y1,rows,along):
        nonlocal n
        for i in range(rows):
            c=(y0 if along else x0)+((y1-y0) if along else (x1-x0))*(i+.5)/rows; q=x0 if along else y0; e=x1 if along else y1
            while q<e:
                q+=r.uniform(.20,.34); 
                if r.random()<.10: continue
                x,y=(q,c+r.uniform(-.06,.06)) if along else (c+r.uniform(-.06,.06),q); z=hg(x,y)-.02; H=r.uniform(1.75,2.5)*(.5 if r.random()<.06 else 1); lean=Vector((r.uniform(-.12,.12),r.uniform(-.12,.12),1)); tip=Vector((x,y,z))+lean*H; o=Vector((x,y,z)); rad=.012; a0=r.uniform(0,6.3); v=[[t.verts.new(P+Vector((math.cos(a0+k*2.094),math.sin(a0+k*2.094),0))*R) for k in range(3)] for P,R in((o,rad),(tip,rad*.5))]; [t.faces.new((v[0][k],v[0][(k+1)%3],v[1][(k+1)%3],v[1][k])) for k in range(3)]; n+=1
                for k in range(r.randint(4,6)): g=r.uniform(.22,.92); a=r.uniform(0,6.3); leaf(o+lean*H*g,Vector((math.cos(a),math.sin(a),0)),r.uniform(.45,.85),r.uniform(.018,.034),r.uniform(.7,1.5))
    field(-20,3.6,-25.2,-14.4,13,True); field(10.6,30,-25.2,-14.4,13,True); field(23.8,34,-13,24,13,False)
    p._add(t,"corn",Matrix(),0,True,uv="keep"); print("stalks",n); return p
def scarecrow():
    """On a cross in the corn. It is a person's shape, because it wants you to wonder."""
    import people as Q; o,J,d=Q.body("Male_Adult_18"); Q.subdivide(o,1); a=Q.attach(o,J); X=Q.Pose(J,a); X.start(); X.aim("R UpperArm",(1,-.02,.06)).aim("R Forearm",(1,.05,-.10)).aim("handR",(.35,.1,-1)).aim("L UpperArm",(-1,-.02,.02)).aim("L Forearm",(-1,.05,-.22)).aim("handL",(-.3,.1,-1)).turn("Neck",x=-16).turn("head",x=-24,z=14,y=12).aim("R Thigh",(.06,.03,-1)).aim("L Thigh",(-.04,.05,-1)).aim("R Foot",(.1,.35,-1)).aim("L Foot",(-.1,.35,-1)); X.at.z+=.55; X.put(); bpy.context.view_layer.update(); me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); q=bpy.data.objects.new("s",me); bpy.context.collection.objects.link(q); bpy.data.objects.remove(o); bpy.data.objects.remove(a); pre=os.path.basename(glob.glob(d+"/Textures/*_body_color.tga")[0])[:-15]
    for k in("body","head"):
        c=Q.img(f"{d}/Textures/{pre}_{k}_color.tga"); h=np.asarray(Image.open(TEX+"/canvas.jpg").convert("L").resize(c.shape[1::-1]),float)/255; import spirit as S; l=c@np.array([.3,.55,.15]); o2=c*.55+l[...,None]*np.array([.20,.16,.10]); 
        if k=="head": o2=(l[...,None]**.6)*np.array([.36,.27,.16])*(.5+h)[...,None]; Y,XX=np.mgrid[0:c.shape[0],0:c.shape[0]]/c.shape[0]; e=np.clip(S.g(XX,Y,.435,.281,.028,.024)*1.8,0,1)+np.clip(S.g(XX,Y,.565,.281,.028,.024)*1.8,0,1)+np.clip(S.g(XX,Y,.5,.41,.075,.012)*1.6,0,1); o2*=1-.97*np.clip(e,0,1)[...,None]
        dirt=S.st(-.2,1.4,S.fbm(c.shape[0],6,61))[...,None]; o2*=1-.55*dirt; im=Image.fromarray((np.clip(o2,0,1)*255).astype('uint8')).resize((1024,1024)); Q.tex("crow_"+k,np.asarray(im,float)/255,Image.open(f"{d}/Textures/{pre}_{k}_normal.tga").resize((1024,1024)),np.full((1024,1024),.92))
    Q.commit(); ADDED.update(Q.ADD); 
    for i,m in enumerate(me.materials): me.materials[i]=material("crow_head" if "head" in m.name else "crow_body")
    while len(me.uv_layers)>1: me.uv_layers.remove(me.uv_layers[-1])
    p=Part("x"); sh=J["R UpperArm"][1].to_translation().z+.55; p.box("grey_wood",(0,-.12,1.5),(.10,.08,3.1)); p.box("grey_wood",(0,-.12,sh-.02),(2.0,.07,.09)); r=random.Random(2)
    for c in((.93,.0,sh-.12),(-.93,0,sh-.20),(.09,.02,.72),(-.09,.02,.70),(0,.06,sh+.05)): [p.tube("hay",[Vector(c)+Vector((r.uniform(-.03,.03),r.uniform(-.03,.03),0)),Vector(c)+Vector((r.uniform(-.13,.13),r.uniform(-.1,.13),r.uniform(-.26,.04)))],.0022,3) for _ in range(26)]
    return Done(merge("scarecrow",p,q))
def van():
    """A walk-in box truck with its ramp down: where the job starts. Inside is 2.5 wide, 4.6 long and 2.3 tall,
    floor at .55. VanStation.cs and World.cs carry the same numbers."""
    p=Part("van"); W="van_paint"
    p.box("black_metal",(0,-.1,.49),(2.62,4.6,.12),bevel=.012); p.box("black_metal",(0,.3,.34),(1.9,4.6,.2),bevel=.02)
    p.box("black_plastic",(0,-.1,.553),(2.44,4.56,.006),bevel=0)
    for i in range(12): p.box("black_metal",(0,-2.2+i*.38,.558),(2.3,.022,.006),bevel=.001)
    for s in(-1,1):
        p.box(W,(s*1.295,-.1,1.70),(.05,4.6,2.3),bevel=.012); p.box("grey_wood",(s*1.262,-.1,1.05),(.016,4.56,.98),bevel=.002)
        for y in(-2.34,-1.4,-.5,.4,1.3,2.14): p.box("black_metal",(s*1.248,y,1.70),(.022,.06,2.29),bevel=.005)
        p.box("metal",(s*1.245,-.1,1.56),(.02,4.55,.05),bevel=.004)
        p.box("black_metal",(s*1.29,-2.42,1.70),(.09,.07,2.36),bevel=.012)                       # rear posts
        a=math.radians(35); h=(s*1.31,-2.44); c=(h[0]+s*math.cos(a)*.625,h[1]-math.sin(a)*.625)   # doors swung open
        p.box(W,(c[0],c[1],1.70),(1.25,.05,2.3),(0,0,-s*35),bevel=.015)
        for z in(.9,1.7,2.5): p.box("metal",(h[0],h[1],z),(.07,.07,.14),bevel=.01)
        for u in(.45,1.05): p.cyl("metal",(h[0]+s*math.cos(a)*u,h[1]-math.sin(a)*u-.045,1.70),.014,2.2,n=10)
        p.box("led_red",(s*1.29,-2.462,2.74),(.09,.018,.14))
    p.box(W,(0,2.235,1.70),(2.62,.05,2.3),bevel=.012); p.box("grey_wood",(0,2.205,1.05),(2.48,.012,.98),bevel=.002)
    p.box(W,(0,-.1,2.89),(2.66,4.68,.08),bevel=.03); p.box("black_metal",(0,-2.42,2.82),(2.66,.07,.14),bevel=.012)
    for y in(-1.4,-.5,.4,1.3): p.box("black_metal",(0,y,2.835),(2.5,.05,.03),bevel=.004)
    for y in(-.9,1.1): p.box("black_metal",(0,y,2.83),(.2,1.0,.035),bevel=.008); p.box("lens",(0,y,2.808),(.13,.9,.012),bevel=0)
    # the ramp
    a=math.atan2(.57,1.68); L=math.hypot(1.68,.57)
    p.box("black_metal",(0,-3.26,.24),(1.7,L,.05),(math.degrees(a),0,0),bevel=.008)
    for i in range(9): t=(i+.5)/9; p.box("metal",(0,-4.1+1.68*t,-.02+.57*t+.006),(1.58,.03,.014),(math.degrees(a),0,0),bevel=.003)
    for s in(-1,1): p.box("yellow_plastic",(s*.82,-3.26,.268),(.06,L,.012),(math.degrees(a),0,0),bevel=.002)
    # cab
    p.box(W,(0,3.0,1.0),(2.45,1.45,.9),bevel=.1); p.sheet(W,lambda u,v:((u-.5)*2.4,2.3+1.35*v,2.28-.12*v if v<.55 else 2.21-.9*((v-.55)/.45)**1.3),10,12,two=True)
    p.box("screen",(0,3.45,1.78),(2.1,.04,.72),(34,0,0),bevel=.012)
    for s in(-1,1): p.box(W,(s*1.195,2.75,1.6),(.06,.95,.95),bevel=.02); p.box("screen",(s*1.228,2.8,1.72),(.02,.62,.44),bevel=.01); p.box("black_plastic",(s*1.42,3.35,1.62),(.14,.06,.3),bevel=.02); p.cyl("lens",(s*.9,3.735,1.02),.11,.03,(90,0,0))
    p.box("black_plastic",(0,3.73,.62),(2.5,.14,.22),bevel=.03); p.box("black_plastic",(0,3.73,1.0),(1.2,.03,.3))
    T=[p]+[A("old_tyre",loc=(s*1.13,y,0),rot=90,scale=(1.08,1.3,1.08)) for s in(-1,1) for y in(2.95,-1.3)]+[A("rusted_wheel_rim_01",loc=(s*1.22,y,.10),rot=90 if s<0 else -90,scale=1.12,tris=3500) for s in(-1,1) for y in(2.95,-1.3)]
    return Done(merge("van",*T))
