# Furniture put together from free CC0 models. Same names and footprints as props.py, which stays as the fallback for anything not listed here.
import sys
from assets import *; import props
class Done:
    """Lets a finished object be used wherever a Part is expected."""
    def __init__(s,o): s.o=o
    def obj(s,loc=(0,0,0),rz=0): s.o.location=loc; s.o.rotation_euler[2]=math.radians(rz); return s.o
A=load; M=lambda n,*t:Done(merge(n,*t))
def sofa(): return M("sofa",A("Sofa_01",scale=(1.25,1.15,1.12),size=2048,tint=("green",(.50,.56,.44))),A("throw_pillows_01",parts=["pillow01"],scale=.85,loc=(-.55,.0,.47),rot=15,tint=("old",(.6,.5,.45))))
def armchair(): return M("armchair",A("ArmChair_01",scale=.95,size=2048,tint=("red",(.52,.30,.27))))
def stripped(tex):
    """The scan is painted bright turquoise. Farmhouse furniture isn't: the paint becomes dark varnished wood, keeping its wear and carving."""
    from PIL import Image; f=f"{TEX}/{tex}.jpg"; a=np.asarray(Image.open(f).convert("RGB"),float); r,g,b=a[...,0],a[...,1],a[...,2]; teal=np.clip((np.minimum(g,b)-r-12)/30,0,1)[...,None]
    if teal.mean()<.02: return
    lum=(a@np.array([.3,.55,.15]))/150; wood=np.array([128,82,52.])*np.clip(lum,0,1.3)[...,None]; Image.fromarray(np.clip(a*(1-teal)+wood*teal,0,255).astype("uint8")).save(f,quality=90)
def coffee_table(): t=A("CoffeeTable_01",scale=(.74,.66,.84),size=2048,tint=("old",(.55,.5,.46))); stripped("ph_coffeetable_01"); return M("coffee_table",t,A("chess_set",scale=.62,loc=(-.22,0,.437),rot=12,tris=9000),A("wine_bottles_01",parts=["bordeaux"],loc=(.34,.08,.437),tris=2500))
def tv(): return M("tv",A("small_wooden_table_01",scale=(.9,1.1,.95)),A("Television_01",loc=(0,0,.50),size=2048))
def bookshelf():
    t=[A("wooden_bookshelf_worn",scale=(.95,.68,.97),size=2048)]
    for i,(x,z,k) in enumerate(((-.25,.10,1),(.22,.46,1),(-.2,.80,1),(.25,1.13,1))): t.append(A("book_encyclopedia_set_01",loc=(x,.02,z),scale=k,tris=3200))
    return M("bookshelf",*t,A("antique_ceramic_vase_01",loc=(.36,0,.80),scale=.6,tris=1800),A("marble_bust_01",loc=(0,0,2.0),scale=.8,tris=5000))
def clock(): return M("clock",A("vintage_grandfather_clock_01",scale=(.78,.95,.96),size=2048))
def counter():
    p=Part("c"); p.box("old_wood",(0,.0,.925),(2.24,.66,.03),bevel=.008); p.box("enamel",(.3,.0,.94),(.60,.46,.012),bevel=.005); p.box("black_metal",(.3,.0,.9445),(.5,.36,.004)); p.tube("metal",[(.3,-.21,.94),(.3,-.21,1.14),(.3,-.14,1.20),(.3,-.05,1.18),(.3,-.04,1.14)],.012); [p.cyl("metal",(.3+s*.1,-.21,.97),.018,.06) for s in(-1,1)]
    return M("counter",*[A("painted_wooden_cabinet",loc=(s*.56,0,0),scale=(.935,1.0,.77),size=2048) for s in(-1,1)],p,A("vintage_microwave",loc=(-.72,-.04,.94),scale=.52),A("jug_01",loc=(.88,.05,.94)),A("russian_food_cans_01",loc=(-.2,-.12,.94)),A("bleach_bottle",loc=(.72,-.2,.94),tris=1500))
def stove(): return M("stove",A("electric_stove",scale=(1.24,1.0,1.06),size=2048),A("pot_enamel_01",loc=(.13,-.1,.92),tris=5000))
def table(): return M("table",A("WoodenTable_01",scale=(.89,1.38,1.36),size=2048),A("tea_set_01",loc=(.3,.05,.748),scale=.55,tris=9000),A("brass_candleholders",parts=["holder_01"],loc=(-.25,0,.748),scale=.7,tris=6000),A("wooden_bowl_01",loc=(-.58,.1,.748),tris=2500))
def chair(): return M("chair",A("painted_wooden_chair_01",size=2048,tint=("old",(.50,.45,.37))))
def bed(): return M("bed",A("GothicBed_01",scale=(1.08,1.0,1.0),size=2048,tint=("old",(.74,.66,.56))))
def nightstand(): return M("nightstand",A("ClassicNightstand_01",scale=(.86,1,.9)),A("vintage_oil_lamp",loc=(-.08,-.05,.63),scale=.62,tris=5000,drop=["flame"]),A("alarm_clock_01",loc=(.13,.06,.63),tris=3500))
def dresser():
    p=Part("m"); p.sheet("mirror",lambda u,v:((u-.5)*.86,-.158,1.02+v*(1.12-.32*abs(2*u-1)**3)),24,2,two=False)
    return M("dresser",A("GothicCommode_01",scale=(1.08,.85,.78),size=2048),A("ornate_mirror_01",loc=(0,-.17,.94),scale=(2.0,1.4,1.75)),p,A("standing_picture_frame_01",loc=(-.38,.05,.94)),A("jug_01",loc=(.42,.02,.94),scale=.7,tris=2500))
def rocking_chair(): return M("rocking_chair",A("Rockingchair_01",size=2048))
def toy_chest(): return M("toy_chest",A("treasure_chest",scale=(.9,.88,.75),size=2048,tris=9000),A("rubber_duck_toy",loc=(.2,0,.465),scale=.5,rot=20))
def dollhouse(): return M("dollhouse",A("cardboard_box_01",loc=(0,0,0),rot=8,tris=3000),A("cardboard_box_01",loc=(.03,0,.34),rot=-17,scale=.8,tris=3000),A("vintage_suitcase",parts=["01_"],loc=(-.42,.02,0),rot=80,scale=.8,tris=5000))
def hall_table(): return M("hall_table",A("ClassicConsole_01",scale=(.64,.54,.84)),A("vintage_oil_lamp",loc=(.30,0,.80),scale=.65,tris=5000,drop=["flame"]),A("mantel_clock_01",loc=(-.03,0,.80),tris=6000),A("standing_picture_frame_02",loc=(-.33,0,.80),scale=.9))
def coat_rack(): return M("coat_rack",A("vintage_crutches_01",loc=(.05,-.08,0),tilt=(7,0),tris=5000),A("rubber_boots",parts=["dirt"],loc=(-.05,.12,0),scale=.9,tris=7000))
def fusebox(): p=Part("f"); p.tube("metal",[(0,-.02,1.74),(0,-.02,2.7)],.02); return M("fusebox",A("power_box_01",loc=(0,.12,1.25),size=2048,tris=12000),p)
def fireplace():
    p=Part("f")
    for s in(-1,1): p.box("brick",(s*.55,0,.55),(.3,.5,1.1),bevel=.004)
    p.box("brick",(0,0,.98),(1.4,.5,.3),bevel=.004); p.box("brick",(0,-.03,1.95),(1.1,.42,1.5),bevel=.004); p.box("brick",(0,-.2,.45),(.84,.08,.9),bevel=0); p.box("concrete",(0,.33,.03),(1.6,.5,.06)); p.box("dark_wood",(0,.05,1.19),(1.66,.62,.08),bevel=.015); p.box("dark_wood",(0,.27,1.12),(1.5,.05,.07)); [p.cyl("black_metal",(-.25+.1*i,.1,.12),.008,.3,(90,0,0),n=6) for i in range(6)]; [p.cyl("bark",(-.02+.05*i,.0,.17+.07*(i%2)),.05,.55,(0,90,12*i-10),n=12) for i in range(3)]
    return M("fireplace",p,A("mantel_clock_01",loc=(0,.08,1.23),tris=7000),A("brass_candleholders",parts=["holder_03"],loc=(.55,.06,1.23),scale=.75,tris=9000),A("marble_bust_01",loc=(-.55,.05,1.23),scale=.72,tris=5000),A("fancy_picture_frame_01",loc=(0,.19,1.62),scale=1.2,size=2048))
def washer(): return M("washer",props.washer(),A("wicker_basket_01",loc=(0,.02,.93),tris=5000),A("cleaner_tin_01",loc=(.24,-.1,.93)))
def shelves():
    import clutter; return clutter.shelves()
def spinwheel():
    import clutter; return clutter.spinwheel()
def radiostand():
    import clutter; return clutter.radiostand()
# ---- what you carry: lying flat, face up, top edge pointing away from you (+y)
def screen(p,y,w,h,z): p.box("black_plastic",(0,y,z-.002),(w+.012,h+.012,.006),bevel=.002); p.box("lcd",(0,y,z+.0012),(w,h,.0015),bevel=0)
def flat(a,**k): o=A(a,feet=True,**k); me=o.data; me.transform(Matrix.Rotation(math.pi,4,"Z")@Matrix.Rotation(math.radians(90),4,"X")); z=[v.co.z for v in me.vertices]; y=[v.co.y for v in me.vertices]; x=[v.co.x for v in me.vertices]; me.transform(Matrix.Translation((-(max(x)+min(x))/2,-(max(y)+min(y))/2,-(max(z)+min(z))/2))); return o,max(z)-min(z)
def emf():
    o,t=flat("retro_multimeter",drop=["cable"],scale=.62); p=Part("e"); print("ET",t); p.box("black_plastic",(0,.035,t/2+.001),(.062,.016,.004),bevel=.001); return M("emf",o,p)
def radio():
    o,t=flat("portable_cassette_player",drop=["casette"],scale=1.0); p=Part("r"); screen(p,.022,.098,.046,t/2+.003); print("RT",t); p.tube("metal",[(.040,.055,0),(.050,.25,.02)],.0022,6); return M("radio",o,p)
def uvlight(): p=Part("u"); p.cyl("uv_glass",(0,.1145,0),.027,.004,(90,0,0)); o=A("small_plastic_torch",tint=("dark",(.16,.13,.2)),feet=False,tris=7000,loc=(-.022,0,0)); return M("uvlight",o,p)
def camcorder(): return M("camcorder",A("vintage_video_camera",scale=1.15,loc=(0,0,-.08),tris=14000))
def book(): return M("book",A("binder_notebook",drop=["closed"],scale=1.05))
def candle(): return M("candle",A("wooden_candlestick",tris=6500))
def flashlight(): return M("flashlight",A("small_plastic_torch",feet=False,tris=7000))
GEAR=dict(props.GEAR); GEAR.update({f.__name__:f for f in(emf,radio,uvlight,camcorder,book,candle,flashlight)})
FURN=dict(props.FURN); FURN.update({f.__name__:f for f in(sofa,armchair,coffee_table,tv,bookshelf,clock,counter,stove,table,chair,bed,nightstand,dresser,rocking_chair,toy_chest,dollhouse,hall_table,coat_rack,fusebox,fireplace,washer,shelves,spinwheel,radiostand)})
if __name__=="__main__":   # check sheet
    from PIL import Image; ims=[]; ALL={**GEAR,**FURN}
    for k in(sys.argv[1:] or [f for f in FURN if FURN[f] is not props.FURN.get(f)]):
        reset(); o=ALL[k]().obj(); o.data.calc_loop_triangles(); d=o.dimensions; print("ITEM %-14s %.2f %.2f %.2f tris %d"%(k,*d,len(o.data.loop_triangles)),flush=True); sc=bpy.context.scene; w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(.35,.36,.4,1); s=bpy.data.lights.new("s","SUN"); s.energy=2.5; so=bpy.data.objects.new("s",s); so.rotation_euler=(-.8,.3,.3); sc.collection.objects.link(so)
        P=[o.matrix_world@Vector(c) for c in o.bound_box]; c=sum(P,Vector())/8; v=(Vector((.12,-.35,1)) if k in GEAR else Vector((.5,1,.45))).normalized()*d.length*2.0; cd=bpy.data.cameras.new("c"); cd.lens=70; co=bpy.data.objects.new("c",cd); co.location=c+v; co.rotation_euler=(-v).to_track_quat("-Z","Y").to_euler(); sc.collection.objects.link(co); sc.camera=co; r=sc.render; r.engine="CYCLES"; sc.cycles.samples=14; sc.cycles.use_denoising=True; r.resolution_x=r.resolution_y=300; r.filepath="/tmp/f.png"; bpy.ops.render.render(write_still=True); ims.append(Image.open("/tmp/f.png").convert("RGB").copy())
    n=6; im=Image.new("RGB",(n*300,((len(ims)+n-1)//n)*300)); [im.paste(q,(i%n*300,i//n*300)) for i,q in enumerate(ims)]; im.save("/tmp/real.png"); commit()
