# Renders the exported .dam files exactly where the game puts them, so what ships can be looked at without Unity.
# usage: python3 preview.py shot out.png [width height samples]. Cycles on the CPU: keep it small.
import sys,os,struct,math; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from kit import *
shot,out=sys.argv[1:3]; w,h,spp=[int(v) for v in (sys.argv[3:6] or (800,450,24))]; reset(); D=bpy.data; sc=bpy.context.scene
def dam(name):
    b=open(f"{RES}/Models/{name}.bytes","rb").read(); n,subs=struct.unpack_from("<ii",b,4); o=12
    P=np.frombuffer(b,"<f4",n*3,o).reshape(-1,3)[:,[0,2,1]]; o+=n*12; o+=n*12; UV=np.frombuffer(b,"<f4",n*2,o).reshape(-1,2); o+=n*8; T=[]; names=[]; idx=[]
    for i in range(subs):
        L,=struct.unpack_from("<H",b,o); o+=2; names.append(b[o:o+L].decode()); o+=L; c,=struct.unpack_from("<i",b,o); o+=4; t=np.frombuffer(b,"<i4",c,o).reshape(-1,3)[:,[0,2,1]]; o+=c*4; T.append(t); idx+=[i]*len(t)
    T=np.vstack(T); me=D.meshes.new(name); me.from_pydata(P.tolist(),[],T.tolist()); me.polygons.foreach_set("material_index",np.array(idx,"i4")); uv=me.uv_layers.new(name="UVMap"); uv.data.foreach_set("uv",UV[T.reshape(-1)].astype("f4").reshape(-1))
    for m in names: me.materials.append(material(m))
    return me
meshes={}
def put(name,x=0,y=0,z=0,rot=0,sx=1):
    """Unity coordinates and yaw, the way World.cs places things."""
    if name not in meshes: meshes[name]=dam(name)
    o=D.objects.new(name,meshes[name]); o.location=(x,z,y); o.rotation_euler[2]=math.radians(-rot); o.scale.x=sx; sc.collection.objects.link(o); return o
outdoors=shot.split("_")[0] in("yard","van","porch","barnout","back","swing","station","gear"); barn=shot.startswith("barn"); under=shot.startswith("cellar")
LOWER=[r for r in HOUSE["rooms"] if r.get("below")]
def floor(x,z):   # the height to stand a thing at, as House.FloorAt does
    for r in LOWER:
        if r["x0"]<=x<=r["x1"] and r["z0"]<=z<=r["z1"]:
            if r.get("rb",0)>r.get("ra",0): return r["y"]+(r["y1"]-r["y"])*min(1,max(0,(z-r["ra"])/(r["rb"]-r["ra"])))
            return r["y"]
    return 0
for n in("shell","outside","farm"): put(n)
if not outdoors: put("dressing")
if under or shot.startswith("hall"): put("cellar"); put("cellarsteps"); put("cellardress")
if outdoors and not os.environ.get("LIGHT"): put("grass"); put("corn")      # LIGHT=1 leaves out the fields when memory is short
put("van",HOUSE["truckX"],-.4,HOUSE["truckZ"],160); put("scarecrow",2.2,-.42,-15.6)
# the van fittings and the gear laid out on the tables, placed the way VanStation.cs places them
def vanspot(lx,ly,lz): a=math.radians(160); return (HOUSE["truckX"]+lx*math.cos(a)+lz*math.sin(a),-.4+ly,HOUSE["truckZ"]-lx*math.sin(a)+lz*math.cos(a))
if shot.split("_")[0] in("van","station","gear"):
    put("vanrig",HOUSE["truckX"],-.4,HOUSE["truckZ"],160)
    items=("emf","thermometer","radio","uvlight","camcorder","book","photocam","lighter","lighter","candle","candle","candle","salt","salt","smoke","smoke","ward","ward","motion","motion","listener","listener","tripodcam","tripodcam","pills","pills","pills","pills")
    rest=dict(camcorder=.08,emf=.026,radio=.03,uvlight=.03,thermometer=.09,ward=.02,smoke=.02,photocam=.045,lighter=.029,motion=.029,tripodcam=.09)
    for i,n in enumerate(items):
        t=vanspot(-1.08,0,.60-(i%10)*.30); put(n,t[0],-.4+(1.45,1.9,1.0)[i//10]+rest.get(n,0),t[2],160-90+((i*37)%17-8))
    if shot=="van_inside" or shot=="van_wall":
        for z in(-.9,1.1): t=vanspot(0,0,z); lamp=D.lights.new("v","POINT"); lamp.energy=26; lamp.color=(1,.87,.68); lamp.shadow_soft_size=.15; o=D.objects.new("v",lamp); o.location=(t[0],t[2],-.4+2.65); sc.collection.objects.link(o)
for f in HOUSE["furniture"]:
    if outdoors or barn: break
    fy=floor(f["x"],f["z"]); put(f["kind"],f["x"],fy,f["z"],f["rot"])
    if f["hide"]:
        hw,d={"wardrobe":(.69,.325),"pantry":(.54,.3),"closet":(.64,.3)}[f["kind"]]; a=math.radians(f["rot"])
        for s in(1,-1): lx,lz=-s*hw,d; put(f["kind"]+"_door",f["x"]+lx*math.cos(a)+lz*math.sin(a),fy+.09,f["z"]-lx*math.sin(a)+lz*math.cos(a),f["rot"],s)
for p in HOUSE["props"]:
    if p["kind"]=="clutter" and (outdoors or barn): continue
    put(p["kind"],p["x"],p["y"],p["z"],p["rot"])
for d in HOUSE["doors"]:
    if d["arch"]: continue
    x=d["axis"]=="x"; openness={"Front Door":0,"Living Door":.8,"Kitchen Door":.2,"Bedroom Door":.1,"Bathroom Door":.75,"Nursery Door":.6,"Utility Door":.5,"Cellar Door":.9,"Coal Room Door":.55,"Root Cellar Door":.35}.get(d["name"],0)
    put("door",d["x"]-d["width"]/2+.012 if x else d["x"],floor(d["x"],d["z"])+.008,d["z"] if x else d["z"]-d["width"]/2+.012,(0 if x else -90)-openness*98)
for wd in HOUSE["windows"]:
    ax=wd["axis"]; ins=1 if (wd["z"] if ax=="x" else wd["x"])<1 else -1; line=(wd["z"] if ax=="x" else wd["x"])+ins*(HOUSE["wall"]/2+.07); u0=wd["x"] if ax=="x" else wd["z"]
    for s in(-1,1):
        wide=wd["width"]*.33; u=u0+s*(wd["width"]/2+.16-wide/2); put("curtain",u if ax=="x" else line,2.27,line if ax=="x" else u,0 if ax=="x" else 90,wide)
def light(kind,pos,e,color,at=None,**k):
    l=D.lights.new("l",kind); l.energy=e; l.color=color; o=D.objects.new("l",l); o.location=(pos[0],pos[2],pos[1]); sc.collection.objects.link(o)
    if at: o.rotation_euler=(Vector((at[0],at[2],at[1]))-o.location).to_track_quat("-Z","Y").to_euler()
    for a,v in k.items(): setattr(l,a,v)
    return o
sun=light("SUN",(0,20,0),.28,(.55,.68,1),angle=.01); sun.rotation_euler=(math.radians(52),0,math.radians(-28))
wo=D.worlds.new("w"); sc.world=wo; wo.use_nodes=True; bg=wo.node_tree.nodes["Background"]; bg.inputs[0].default_value=(.012,.018,.032,1); bg.inputs[1].default_value=.6
def torch(pos,at,e): light("SPOT",pos,e,(1,.93,.80),at,spot_size=math.radians(58),spot_blend=.8,shadow_soft_size=.02)
def point(pos,e,c=(1,.68,.38),r=.07): light("POINT",pos,e,c,shadow_soft_size=r)
point((11.2-.0,1.8,-7.6),4,(.78,.88,1))
# the van's own lamps, in its own space
a=math.radians(160); V_=lambda lx,ly,lz:(HOUSE["truckX"]+lx*math.cos(a)+lz*math.sin(a),-.4+ly,HOUSE["truckZ"]-lx*math.sin(a)+lz*math.cos(a))
point(V_(0,1.8,-2.6),38,(.78,.88,1),.1); point(V_(0,1.9,-.7),26,(1,.86,.66),.05)
point((7.85,1.9,-.33),22); point((-15.5,[p for p in HOUSE["props"] if p["kind"]=="barnlantern"][0]["y"]-1.2,1.5),45,(1,.6,.28),.03)
S=dict(station=((10.65,1.25,-4.1),(11.0,.85,-5.7),28,((10.6,1.2,-3.9),(11,.8,-5.7),12)),gear=((10.4,1.25,-3.4),(11.55,.3,-3.55),30,((10.3,1.3,-3.3),(11.6,.35,-3.55),18)),van=((8.9,1.6,-3.2),(11.3,1.0,-8.2),22,None),yard=((13.5,1.7,-12),(6,1.2,-2),22,((13.5,1.5,-11.8),(6,1,-3),160)),
 porch=((4.2,1.5,-6.0),(8.6,1.2,-.6),26,((4.4,1.4,-5.8),(8,1,-1),90)),swing=((7.2,1.45,-4.0),(9.4,.8,-.9),26,((7.2,1.3,-4),(9.4,.7,-1),60)),
 barnout=((-9.0,1.6,-9.5),(-14.8,2.0,-2),24,((-9.2,1.4,-9.3),(-14.6,1.2,-3),260)),barn=((-14.7,1.62,-2.5),(-16.2,1.2,6),18,((-14.6,1.4,-2.3),(-16,.8,7),90)),
 barnhide=((-16.0,1.5,8.45),(-19.0,.35,9.45),18,((-15.9,1.45,8.4),(-18.8,.3,9.4),45)),barnbench=((-14.6,1.6,3.4),(-11.3,1.0,1.4),22,((-14.5,1.4,3.2),(-11.3,.9,1.6),60)),
 back=((3.8,1.6,12.0),(-3,1.4,15.8),22,((3.6,1.5,12.2),(-1,.4,15.8),260)),
 living=((5.5,1.6,4.4),(1.6,.8,1.2),20,((5.4,1.4,4.3),(2,.7,1.4),60)),hall=((6.75,1.62,1.0),(7.02,1.25,9),22,((6.9,1.42,.95),(7,1.15,7),110)),kitchen=((5.4,1.62,5.6),(1.0,.9,10),20,((5.3,1.4,5.6),(1.4,.8,9.5),80)),
 bedroom=((8.5,1.6,.9),(13,.9,2.8),20,((8.6,1.4,1.0),(12.6,.7,2.6),60)),utility=((11.2,1.6,4.8),(13,.9,6.7),18,((11.25,1.4,4.85),(12.6,.8,6.6),35)),nursery=((8.5,1.6,8.0),(13,.75,10),21,((8.6,1.4,8.1),(12.8,.7,9.6),60)))
vp=vanspot
S.update(van_inside=(vp(.55,2.3,-2.9),vp(-.15,1.6,1.6),19,None),van_wall=(vp(.85,2.15,1.0),vp(-1.1,1.35,-1.0),20,None),van_out=(vp(2.9,2.3,-6.2),vp(0,1.3,-1.0),32,None))
S.update(cellar_door=((7.15,1.62,8.9),(6.95,.55,13.2),20,((7.2,1.4,9.0),(6.95,0,13.0),30)),cellar_stairs=((7.0,1.35,11.35),(7.05,-2.3,16.4),17,((7.15,1.15,11.4),(7.0,-2.2,15.6),30)),
    cellar_in=((7.0,-1.6,16.25),(7.25,-2.75,20.8),18,((7.2,-1.85,16.3),(7.3,-2.8,20.4),28)),cellar_circle=((5.2,-1.35,17.6),(8.0,-3.1,20.6),19,((5.3,-1.6,17.7),(7.6,-3.2,20.0),24)),
    cellar_altar=((7.6,-1.55,20.5),(7.1,-2.35,23.0),24,((7.7,-1.8,20.5),(7.15,-2.4,23.0),14)),cellar_west=((7.4,-1.6,21.6),(3.6,-2.4,18.6),20,((7.2,-1.8,21.5),(3.8,-2.5,19.0),28)),
    cellar_east=((5.6,-1.6,20.6),(11.4,-2.3,17.8),20,((5.8,-1.8,20.5),(11.2,-2.4,18.2),30)),cellar_coal=((11.75,-1.55,19.1),(13.6,-2.7,16.5),17,((11.8,-1.8,19.0),(13.4,-2.7,16.8),24)),
    cellar_root=((11.75,-1.55,22.1),(13.9,-2.9,19.9),17,((11.8,-1.8,22.0),(12.8,-2.9,20.2),24)),cellar_up=((7.0,-1.55,16.6),(7.0,-.7,12.0),20,((7.15,-1.8,16.5),(7.0,-1.0,12.5),25)),
    cellar_yard=((2.6,1.55,18.6),(7.4,.4,12.4),24,((2.8,1.35,18.4),(7.0,.6,12.8),200)))
if shot=="cellar_yard": outdoors=True; put("cellar"); put("grass")
cam,at,lens,tl=S.get(shot) or S[shot.split("_")[0]]
if tl: torch(tl[0],tl[1],tl[2]*float(os.environ.get("TORCH","1")))
if under and shot!="cellar_yard":
    for f in HOUSE["flames"]: point((f["x"],f["y"]+.02,f["z"]),1.1,(1,.56,.22),.012)
    for l in HOUSE["lights"]:
        if l["room"].startswith("Cellar") and os.environ.get("LAMPS"): point((l["x"],floor(l["x"],l["z"])+1.95,l["z"]),14)
if not outdoors and not barn and not under:
    for l in HOUSE["lights"]:
        if l["room"].lower().startswith(shot[:4]) or (shot=="hall" and l["room"]=="Kitchen"): point((l["x"],2.25,l["z"]),14)
c=D.cameras.new("c"); c.lens=lens; co=D.objects.new("c",c); co.location=(cam[0],cam[2],cam[1]); co.rotation_euler=(Vector((at[0],at[2],at[1]))-co.location).to_track_quat("-Z","Y").to_euler(); sc.collection.objects.link(co); sc.camera=co
for im in D.images:
    if im.size[0]>(256 if os.environ.get("LIGHT") else 512): q=256 if os.environ.get("LIGHT") else 512; im.scale(q,q)
r=sc.render; r.engine="CYCLES"; r.use_simplify=True; sc.cycles.samples=spp; sc.cycles.use_denoising=True; sc.cycles.max_bounces=4; sc.cycles.sample_clamp_indirect=3; sc.cycles.debug_use_spatial_splits=False; sc.cycles.use_auto_tile=True; sc.cycles.tile_size=512
r.resolution_x,r.resolution_y=w,h; sc.view_settings.view_transform="AgX"; sc.view_settings.look="AgX - Medium High Contrast"; sc.view_settings.exposure=1.9; r.filepath=os.path.abspath(out); bpy.ops.render.render(write_still=True)
