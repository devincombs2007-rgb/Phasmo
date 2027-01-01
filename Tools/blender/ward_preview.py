# Renders the East Ward's exported .dam files exactly where the game puts them, so what ships can be looked at without Unity.
# usage: python3 ward_preview.py shot[,shot...] outdir [width height samples]. Cycles on the CPU: keep it small.
import sys,os,struct,math; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from ward import *
shots,outdir=sys.argv[1:3]; w_,h_,spp=[int(v) for v in (sys.argv[3:6] or (800,450,20))]; os.makedirs(outdir,exist_ok=True)
def run(shot):
    reset(); D=bpy.data; sc=bpy.context.scene; meshes={}
    def dam(name):
        b=open(f"{RES}/Models/{name}.bytes","rb").read(); n,subs=struct.unpack_from("<ii",b,4); o=12
        P=np.frombuffer(b,"<f4",n*3,o).reshape(-1,3)[:,[0,2,1]]; o+=n*24; UV=np.frombuffer(b,"<f4",n*2,o).reshape(-1,2); o+=n*8; T=[]; names=[]; idx=[]
        for i in range(subs):
            L,=struct.unpack_from("<H",b,o); o+=2; names.append(b[o:o+L].decode()); o+=L; c,=struct.unpack_from("<i",b,o); o+=4; t=np.frombuffer(b,"<i4",c,o).reshape(-1,3)[:,[0,2,1]]; o+=c*4; T.append(t); idx+=[i]*len(t)
        T=np.vstack(T); me=D.meshes.new(name); me.from_pydata(P.tolist(),[],T.tolist()); me.polygons.foreach_set("material_index",np.array(idx,"i4")); uv=me.uv_layers.new(name="UVMap"); uv.data.foreach_set("uv",UV[T.reshape(-1)].astype("f4").reshape(-1))
        for m in names: me.materials.append(material(m))
        return me
    def put(name,x=0,y=0,z=0,rot=0,sx=1):
        """Unity coordinates and yaw, the way World.cs places things."""
        if name not in meshes: meshes[name]=dam(name)
        o=D.objects.new(name,meshes[name]); o.location=(x,z,y); o.rotation_euler[2]=math.radians(-rot); o.scale.x=sx; sc.collection.objects.link(o); return o
    outdoors=shot in("front","porch","yard","road","aerial","cut_lane","cut_house","cut_leave","cut_stood")
    for n in("ward_shell","ward_outside"): put(n)
    if not outdoors or not os.environ.get("LIGHT"): put("ward_dressing")
    if outdoors: put("ward_grass")
    put("van",H["truckX"],-.4,H["truckZ"],160)
    for f in H["furniture"]:
        if outdoors: break
        put(f["kind"],f["x"],0,f["z"],f["rot"])
        if f["hide"]:
            hw={"wardrobe":.69,"pantry":.54,"closet":.64,"locker":.48}[f["kind"]]; d={"wardrobe":.325}.get(f["kind"],.3); a=math.radians(f["rot"])
            for s in(1,-1): lx,lz=-s*hw,d; put(f["kind"]+"_door",f["x"]+lx*math.cos(a)+lz*math.sin(a),.09,f["z"]-lx*math.sin(a)+lz*math.cos(a),f["rot"],s)
    if not outdoors: put("wheelchair",H["creep"][0]["x"],0,H["creep"][0]["z"],H["creep"][0]["rot"])
    for i,d in enumerate(H["doors"]):
        if d["arch"]: continue
        x=d["axis"]=="x"; openness=0 if d["b"]=="Outside" else (.85,.1,.65,.35,.8)[i%5]; k=(d["width"]-.024)/.93
        put("door",d["x"]-d["width"]/2+.012 if x else d["x"],.008,d["z"] if x else d["z"]-d["width"]/2+.012,(0 if x else -90)-openness*98,k)
    for wd in H["windows"]:
        if wd["bare"]: continue
        ax=wd["axis"]; ins=1 if (wd["z"] if ax=="x" else wd["x"])<1 else -1; line=(wd["z"] if ax=="x" else wd["x"])+ins*(H["wall"]/2+.07); u0=wd["x"] if ax=="x" else wd["z"]
        for s in(-1,1): wide=wd["width"]*.33; u=u0+s*(wd["width"]/2+.16-wide/2); put("curtain",u if ax=="x" else line,2.27,line if ax=="x" else u,0 if ax=="x" else 90,wide)
    def light(kind,pos,e,color,at=None,**k):
        l=D.lights.new("l",kind); l.energy=e; l.color=color; o=D.objects.new("l",l); o.location=(pos[0],pos[2],pos[1]); sc.collection.objects.link(o)
        if at: o.rotation_euler=(Vector((at[0],at[2],at[1]))-o.location).to_track_quat("-Z","Y").to_euler()
        for a,v in k.items(): setattr(l,a,v)
        return o
    sun=light("SUN",(0,20,0),.3 if outdoors else .25,(.55,.68,1),angle=.01); sun.rotation_euler=(math.radians(52),0,math.radians(-28))
    wo=D.worlds.new("w"); sc.world=wo; wo.use_nodes=True; bg=wo.node_tree.nodes["Background"]; bg.inputs[0].default_value=(.012,.018,.032,1); bg.inputs[1].default_value=.7
    def torch(pos,at,e): light("SPOT",pos,e,(1,.93,.80),at,spot_size=math.radians(62),spot_blend=.8,shadow_soft_size=.02)
    def point(pos,e,c=(1,.68,.38),r=.07): light("POINT",pos,e,c,shadow_soft_size=r)
    # camera, target, lens, lit rooms, torch power
    S=dict(corridor=((1.0,1.65,7.4),(12,1.25,7.6),22,("Corridor",),40),corridor2=((23.2,1.6,7.0),(12,1.2,7.8),22,("Corridor",),40),
     dayroom=((5.9,1.65,5.6),(1.6,.8,1.6),19,("Day Room",),30),records=((9.0,1.65,5.6),(7.2,.9,1.8),18,("Records",),25),admissions=((13.6,1.65,.7),(10.6,1.2,5.6),18,("Admissions",),25),
     treatment=((18.5,1.7,5.6),(15.6,.9,1.8),18,("Treatment",),25),morgue=((20.4,1.7,5.7),(22.2,.8,1.4),17,("Morgue",),25),morgue2=((19.6,1.7,.7),(23.2,1.0,5.2),19,("Morgue",),25),
     ward=((8.5,1.75,12.4),(1.0,.8,11.4),18,("Long Ward",),30),ward2=((.6,1.65,11.2),(7.5,.9,13.8),19,("Long Ward",),30),washroom=((9.4,1.65,9.2),(12.0,.9,13.2),18,("Washroom",),25),
     linen=((13.45,1.65,9.75),(13.55,.9,14.4),18,("Linen Room",),20),seclusion=((16.4,1.65,9.2),(15.0,1.2,14.6),17,("Seclusion One",),25),hydro=((19.5,1.75,9.2),(22.8,.6,14.0),18,("Hydrotherapy",),30),
     front=((10.6,1.6,-10.5),(12.2,1.8,0),24,(),60),porch=((9.3,1.6,-5.2),(12.6,1.4,0),24,(),60),yard=((24,1.7,-10),(9,2,2),22,(),90),road=((12,1.7,-26),(12,2.4,0),34,(),220),
     # where the cutscene cameras stand here (the farm's positions, moved along to this front door)
     cut_lane=((12.25,1.2,-23.5),(11.9,1.05,0),22,(),260),cut_house=((8.4,.8,-8.1),(11.2,1.3,0),22,(),70),cut_leave=((12.6,1.3,-5.4),(12,1.2,0),18,(),60),
     cut_stood=((11.15,1.55,-1.55),(12.2,.7,-22),18,(),90),cut_hall=((12,1.55,8.4),(12,1.35,0),19.4,("Admissions",),0),aerial=((-14,18,-24),(13,0,7),28,(),0))
    cam,at,lens,lit,tp=S[shot]
    dark=os.environ.get("DARK")
    if tp: torch((cam[0]+.15,cam[1]-.2,cam[2]),at,tp*(2.4 if dark else 1))
    for l in H["lights"]:
        if l["room"] in lit and not dark: point((l["x"],C-.36,l["z"]),34)
    if outdoors:
        for g in H["glows"][:1]: point((g["x"],g["y"],g["z"]),45,(g["r"],g["g"],g["b"]))
    for g in H["glows"][1:]: point((g["x"],g["y"],g["z"]),5,(g["r"],g["g"],g["b"]))
    c=D.cameras.new("c"); c.lens=lens; co=D.objects.new("c",c); co.location=(cam[0],cam[2],cam[1]); co.rotation_euler=(Vector((at[0],at[2],at[1]))-co.location).to_track_quat("-Z","Y").to_euler(); sc.collection.objects.link(co); sc.camera=co
    for im in D.images:
        if im.size[0]>512: im.scale(512,512)
    R=sc.render; R.engine="CYCLES"; R.use_simplify=True; sc.cycles.samples=spp; sc.cycles.use_denoising=True; sc.cycles.max_bounces=3; sc.cycles.sample_clamp_indirect=3; sc.cycles.debug_use_spatial_splits=False
    R.resolution_x,R.resolution_y=w_,h_; sc.view_settings.view_transform="AgX"; sc.view_settings.look="AgX - Medium High Contrast"; sc.view_settings.exposure=1.6; R.filepath=os.path.abspath(f"{outdir}/{shot}.png"); bpy.ops.render.render(write_still=True); print("SHOT",shot,flush=True)
for s in shots.split(","): run(s)
