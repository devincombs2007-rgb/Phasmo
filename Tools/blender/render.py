# Lights the real game assets in Blender so the look can be checked without Unity. usage: render.py shot out [w h samples]
import sys,os,random; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from kit import *; import house,props,real,farm
shot,out=sys.argv[1:3]; w,h,spp=[int(v) for v in (sys.argv[3:6] or (1280,720,72))]; reset(); D=bpy.data; sc=bpy.context.scene
def add(part,x=0,y=0,z=0,rz=0): o=part.obj((x,y,z),rz); sharp(o); return o
add(house.shell()); add(house.outside()); shot.startswith(("yard","van","outside")) or add(house.dressing()); add(house.grass()); add(farm.van(),HOUSE["truckX"],HOUSE["truckZ"],-.4,-160)

if shot.startswith(("outside","living","yard")): add(farm.farm()); add(farm.corn()); add(farm.scarecrow(),2.2,-15.6,-.42,8)
openness={"Front Door":0,"Living Door":80,"Kitchen Door":20,"Bedroom Door":12,"Bathroom Door":-75,"Nursery Door":62,"Utility Door":50}
for d in HOUSE["doors"]:
    if d["arch"]: continue
    if d["axis"]=="x": add(house.door(),d["x"]-d["width"]/2+.01,d["z"],.005,openness[d["name"]])
    else: add(house.door(),d["x"],d["z"]-d["width"]/2+.01,.005,90+openness[d["name"]])
for f in HOUSE["furniture"]:
    if shot.startswith(("yard","van","outside")) and f["kind"] not in("sofa","rug"): continue
    o=add(real.FURN[f["kind"]](),f["x"],f["z"],0,-f["rot"]); k=f["kind"]
    if f["hide"]:
        W2,D2={"pantry":(.54,.3),"wardrobe":(.69,.325),"closet":(.64,.3)}[k]
        for s in(1,-1):
            q=props.CUPS[k+"_door"]().obj((0,0,0)); a=(18 if s>0 else 4); q.scale.x=s; q.parent=o; q.location=(-s*W2,D2,.09); q.rotation_euler[2]=math.radians(s*a)
def light(kind,loc,e,color,**k):
    l=D.lights.new("l",kind); l.energy=e; l.color=color; o=D.objects.new("l",l); o.location=loc; bpy.context.collection.objects.link(o)
    for a,v in k.items():
        if a=="aim": o.rotation_euler=(Vector(v)-Vector(loc)).to_track_quat("-Z","Y").to_euler()
        else: setattr(l,a,v)
    return o
sun=light("SUN",(0,0,20),.22,(.55,.68,1),aim=(6,9,0),angle=.01); sun.rotation_euler=(math.radians(52),0,math.radians(28))
wd=D.worlds.new("w"); sc.world=wd; wd.use_nodes=True; wd.node_tree.nodes["Background"].inputs[0].default_value=(.012,.018,.032,1); wd.node_tree.nodes["Background"].inputs[1].default_value=.55
def lamp_on(n,e=26): l=next(q for q in HOUSE["lights"] if q["room"]==n); light("POINT",(l["x"],l["z"],2.25),e,(1,.66,.34),shadow_soft_size=.07)
def torch(loc,aim,e=260): light("SPOT",loc,e,(1,.93,.80),aim=aim,spot_size=math.radians(48),spot_blend=.75,shadow_soft_size=.02)
def ghost(x,y,rz,clip,t):
    import spirit as G; o,a,_=G.woman(); a.location=(x,y,0); a.rotation_euler[2]=math.radians(rz); G.CLIPS[clip][2](t); return a
S=dict(yard=dict(cam=(9.2,-12.2,1.45),at=(-6,1,1.6),fl=20),van=dict(cam=(8.9,-13.4,1.3),at=(11.3,-7.4,.9),fl=26),
 hall=dict(cam=(6.75,1.0,1.62),at=(7.02,9,1.25),fl=22),living=dict(cam=(5.5,4.4,1.6),at=(1.6,1.2,.8),fl=20),kitchen=dict(cam=(5.4,5.6,1.62),at=(1.0,10,.9),fl=20),bedroom=dict(cam=(8.5,.9,1.6),at=(13,2.8,.9),fl=20),nursery=dict(cam=(8.5,8.0,1.6),at=(13,10,.75),fl=21),outside=dict(cam=(4.6,-9.4,1.3),at=(6.6,0,2.0),fl=22),bath=dict(cam=(8.4,6.6,1.6),at=(10.6,5.2,.5),fl=19))
v=S[shot.split("_")[0]]; mode=shot.split("_")[1] if "_" in shot else ""
if shot.startswith("hall"): torch((6.9,.95,1.42),(7,7,1.15),430); mode or lamp_on("Kitchen",18); mode=="ghost" and ghost(7.05,5.4,180,"stand",.3)
if shot.startswith("living"): torch((5.4,4.3,1.4),(2.0,1.4,.7),230); lamp_on("Living Room",9)
if shot.startswith("kitchen"): torch((5.3,5.6,1.4),(1.4,9.5,.8),300)
if shot.startswith("bedroom"): torch((8.6,1.0,1.4),(12.6,2.6,.7),230)
if shot.startswith("nursery"): torch((8.6,8.1,1.4),(12.8,9.6,.7),240); mode=="ghost" and ghost(11.9,10.2,155,"crawl",.35)
if shot.startswith("bath"): torch((8.5,6.5,1.4),(10.5,5.4,.4),150)
if shot.startswith("van"): light("POINT",(10.8,-8.8,1.45),16,(.85,.92,1),shadow_soft_size=.1); sun.data.energy=.5
if shot.startswith("yard"): sun.data.energy=1.1; lamp_on("Living Room",60); torch((9.2,-12.0,1.3),(0,-9,.6),900)
if shot.startswith("outside"): lamp_on("Living Room",60); lamp_on("Nursery",30); light("POINT",(9.4,-5.3,1.9),22,(.75,.85,1),shadow_soft_size=.2); sun.data.energy=.9; mode=="ghost" and ghost(7,.9,180,"stand",.2)
if "haze" in sys.argv:
    hz=Part("haze"); hz.box("plaster",(7,5,1.3),(26,30,6),bevel=0); ho=hz.obj(); vm=D.materials.new("vol"); vm.use_nodes=True; vt=vm.node_tree; vt.nodes.clear(); vs=vt.nodes.new("ShaderNodeVolumeScatter"); vs.inputs["Density"].default_value=.045; vs.inputs["Anisotropy"].default_value=.5; vo=vt.nodes.new("ShaderNodeOutputMaterial"); vt.links.new(vs.outputs[0],vo.inputs["Volume"]); ho.data.materials[0]=vm; sc.cycles.volume_bounces=0
if "hand" in sys.argv:
    cm=Matrix.LocRotScale(Vector(v["cam"]),(Vector(v["at"])-Vector(v["cam"])).to_track_quat("-Z","Y"),None); at=cm@Vector((.17,-.17,-.40)); fw=(Vector(v["at"])-Vector(v["cam"])); yw=math.degrees(math.atan2(-fw.x,fw.y))
    hs=[(props.fphand(),0,Vector((.018,-.055,.03))),(props.radio().obj(),60,Vector((0,0,0)))]; col=D.collections.new('nohand'); [col.objects.link(q) for q in sc.objects if q.type=='MESH' and q not in [h[0] for h in hs]]
    for q in sc.objects:
        if q.type=='LIGHT' and q.data.type=='SPOT': q.light_linking.receiver_collection=col; q.light_linking.blocker_collection=col
    hc=D.collections.new('hand'); [hc.objects.link(h[0]) for h in hs]; hl=light('POINT',cm@Vector((-.05,.16,-.12)),.9,(1,.93,.82),shadow_soft_size=.05); hl.light_linking.receiver_collection=hc
    for o,rot,off in hs: o.location=cm@(Vector((.16,-.13,-.44))+off); o.rotation_euler=(math.radians(rot+math.degrees(math.atan2(fw.z,math.hypot(fw.x,fw.y)))),0,math.radians(yw))
c=D.cameras.new("c"); c.lens=v["fl"]; co=D.objects.new("c",c); co.location=v["cam"]; co.rotation_euler=(Vector(v["at"])-Vector(v["cam"])).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(co); sc.camera=co
r=sc.render
if shot.startswith(('yard','van','outside')): [im.scale(512,512) for im in D.images if im.size[0]>512]
sc.cycles.texture_limit_render='1024' if shot.startswith(('yard','van','outside')) else 'OFF'; r.use_simplify=True; sc.cycles.debug_use_spatial_splits=False; sc.cycles.debug_use_compact_bvh=True; sc.cycles.use_auto_tile=True; sc.cycles.tile_size=512; bpy.ops.outliner.orphans_purge(do_recursive=True); r.engine="CYCLES"; sc.cycles.samples=spp; sc.cycles.use_denoising=True; sc.cycles.max_bounces=5; sc.cycles.sample_clamp_indirect=3; r.resolution_x,r.resolution_y=w,h; sc.view_settings.view_transform="AgX"; sc.view_settings.look="AgX - Medium High Contrast"; sc.view_settings.exposure=1.9; r.filepath=out; bpy.ops.render.render(write_still=True)
