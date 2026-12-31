# Real scanned CC0 surfaces (Poly Haven) under the names the house already uses. Run once after changing the list.
from assets import *
S=[("wood_floor","wood_floor_worn",1.9,(.62,.55,.5)),("dark_wood","wood_cabinet_worn_long",1.1,(.55,.5,.5)),("old_wood","wood_table_worn",1.3,(1,1,1)),("white_paint","distressed_painted_planks",1.5,(1.18,1.14,1.02)),("blue_paint","blue_painted_planks",1.3,(1,1,1)),("green_paint","green_rough_planks",1.3,(.9,1,.88)),
("plaster","worn_plaster_wall",2.6,(1.1,1.02,.88)),("ceiling","peeling_painted_wall",3.0,(.95,1.15,1.05)),("tile","long_white_tiles",1.2,(.72,.74,.66)),("tile_floor","worn_tile_floor",1.6,(1.1,1.08,1)),("concrete","concrete_floor_worn_001",2.4,(1,.97,.92)),
("fabric_cream","rough_linen",.5,(1.25,.98,.62)),("fabric_dark","caban",.5,(.5,.5,.55)),("fabric_red","velour_velvet",.6,(.55,.4,.4)),("canvas","hessian_230",.6,(.8,.78,.7)),("leather","fabric_leather_02",.6,(.55,.42,.34)),("rug","dirty_carpet",1.6,(1,1,1)),
("brick","red_brick",1.6,(.62,.55,.5)),("siding","dark_planks",1.8,(1.25,1.25,1.2)),("roof","grey_roof_01",2.4,(.6,.58,.56)),("rust","rusty_metal_04",1.2,(1,1,1)),("bark","pine_bark",1.1,(1,1,1)),("gravel","gravel_floor_02",2.2,(.75,.72,.66)),("grass","leafy_grass",3.0,(.55,.62,.45)),("field","farm_furrows",4.0,(.7,.65,.6)),("barn_wood","worn_planks",2.4,(.62,.36,.3)),("tin_roof","worn_corrugated_iron",2.2,(.9,.85,.8)),("silo_metal","corrugated_iron_02",1.8,(1.2,1.2,1.2)),("grey_wood","weathered_planks",1.6,(1,1,1)),("hay","reed_roof_03",1.2,(.8,.7,.5)),("corn","reed_roof_03",.5,(.95,.82,.55))]
for n,s,m,c in S: surface(n,s,m,2048,c)
def van_paint():
    """Faded cream work-van paint: the scratches and rust of a scanned painted steel sheet, under a paint colour that can still be seen at night."""
    d=glob.glob(f"{SRC}/polyhaven-textures-*/green_metal_rust/2k/")[0]; q=lambda k,m="RGB":np.asarray(Image.open(f"{d}green_metal_rust_{k}_2k.jpg").convert(m).resize((1024,1024),Image.LANCZOS),float)
    a=q("diff"); l=a@np.array([.3,.55,.15]); rust=np.clip(((a[...,0]-a[...,1])+14)/34,0,1)[...,None]; paint=np.array([150,145,128.])*np.clip(1+(l/l.mean()-1)*.85,.5,1.25)[...,None]
    # years parked outdoors: scanned run-off streaks down the panels (ambientCG Leaking001/003, CC0)
    S=lambda n:np.asarray(Image.open(f"{SRC}/ambientcg-decals/{n}/1K-JPG/{n}_1K-JPG_Opacity.jpg").convert("L").resize((1024,1024),Image.LANCZOS),float)/255
    fade=np.sin(np.pi*(np.arange(1024)+.5)/1024)[:,None]**.5
    run=np.clip(np.maximum(S("Leaking003")*fade,.7*np.roll(S("Leaking001")*fade,(512,310),(0,1)))*.68,0,1)[...,None]; body=paint*(1-rust)+a*1.25*rust; body=body*(1-run)+np.array([78,66,48.])*np.clip(l/l.mean(),.6,1.2)[...,None]*run
    Image.fromarray(np.clip(body,0,255).astype("uint8")).save(f"{TEX}/van_paint.jpg",quality=90); Image.fromarray(q("nor_gl").astype("uint8")).save(f"{TEX}/van_paint_n.jpg",quality=90)
    arm=q("arm"); arm[...,2]=0; Image.fromarray(arm.astype("uint8")).save(f"{TEX}/van_paint_arm.jpg",quality=90); MATS["van_paint"]=ADDED["van_paint"]=dict(tex="van_paint",meters=1.9,metal=0,color=[1,1,1],own=1)
van_paint()
for w,c in(("green",(.84,.97,.78)),("red",(1.02,.72,.66)),("blue",(.76,.88,1.0)),("yellow",(1.16,1.04,.78))): surface("wallpaper_"+w,"decrepit_wallpaper",2.0,2048,c)
import shutil
for w in("red","blue","yellow"):   # one picture, four tints
    ADDED["wallpaper_"+w]["tex"]="wallpaper_green"
    for e in("",'_n','_arm'): f=f"{TEX}/wallpaper_{w}{e}.jpg"; os.path.exists(f) and os.remove(f)
for n,b,c in(("metal","rust",None),): pass
commit(); print(len(ADDED),"surfaces")
